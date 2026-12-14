using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Soya sosu yüzeyi (yalnızca görsel). Kasedeki düz sıvı diskinin yerine oyun sırasında sık bir disk mesh'i üretir ve
/// üzerinde küçük bir dalga simülasyonu (yükseklik ızgarası) çalıştırır:
/// - Görsel batma: top kase collider'ının üstünde yuvarlanırken pirinç topu görseli (ToppingAnchor: yemek modeli ve
///   malzemeler) yumuşakça aşağı kayar ve sosa gömülür; çıkarken geri döner. Kasenin iç profili mesh'ten okunur ve
///   görsel top tabana, duvara ve kenara girmez. Rigidbody, collider, hareket ve kamera değişmez.
/// - Görsel topun sıvıda kapladığı hacim değiştikçe yüzey itilir: önünde kabarma (bow wave), arkasında iz (wake).
/// - Dalgalar kasenin içinde kalır (kenar hücreleri sabit), soya sosu koyu olduğu için çabuk söner.
/// - Yükseklikler küçük bir dokuya yazılır; Temari/SoySauce shader'ı köşeleri bu dokuyla yükseltir ve normali hesaplar.
/// - Sıçrama (hızla orantılı koyu damlacıklar) ve damlacıkların çizimi (SoyDroplets). Topa TemariSoyCoating'i
///   (tane kaplaması ve damlama) çalışma anında ekler; sahne değişmez.
/// Top uzaktayken simülasyon uyur. TemariSoftBody'nin LateUpdate'inden önce çalışır.
/// </summary>
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(MeshFilter), typeof(Renderer))]
public class SoySauceSurface : MonoBehaviour
{
    static readonly int HeightTexId = Shader.PropertyToID("_SoyHeightTex");
    static readonly int RectId = Shader.PropertyToID("_SoyRect");
    static readonly int GridId = Shader.PropertyToID("_SoyGrid");

    const float ProfileStep = 0.02f;

    [SerializeField] SoySauceSettings settings;
    [Tooltip("Kasenin görsel mesh'i (iç profil buradan okunur). Boşsa aynı ebeveynde 'GP_SoySauceBowl' aranır.")]
    [SerializeField] MeshFilter bowl;

    Renderer rend;
    MaterialPropertyBlock block;
    Texture2D heightTex;
    float[] h, v, occ, upload;
    bool[] inside;
    int n;
    float cell, worldRadius, restY, accumulator;
    Vector2 min, center;
    bool awake = true;

    // Kasenin iç yüzeyi: merkezden uzaklığa göre yükseklik (ProfileStep aralıklı).
    float[] profile;
    float profileRadius;

    TemariController temari;
    TemariSoftBody softBody;
    Rigidbody ballBody;
    Transform anchor;
    Vector3 anchorRestLocal;
    float sink, sinkVel;

    float[] delta, blurTmp;
    SoyDroplets droplets;
    float splashAccumulator;
    bool wasImmersed;

    /// <summary>Sıçrama ve damlama damlacıkları (TemariSoyCoating damlaları buraya ekler).</summary>
    public SoyDroplets Droplets => droplets;

    /// <summary>Sıvının dinlenme yüksekliği (dünya y).</summary>
    public float RestHeight => restY;
    /// <summary>Görselin şu anki batma kayması (m, aşağı).</summary>
    public float VisualSink => sink;
    /// <summary>Görsel topun merkezi (dünya). Kaplama gibi görsel sistemler için.</summary>
    public Vector3 VisualCenter { get; private set; }
    /// <summary>Görsel topun yarıçapı (m).</summary>
    public float VisualRadius { get; private set; }
    /// <summary>Görsel topun sıvı yüzeyinin altında kalan derinliği (m); sosun dışında 0.</summary>
    public float ImmersionDepth { get; private set; }

    void Awake()
    {
        rend = GetComponent<Renderer>();
        if (settings == null) { Debug.LogWarning("SoySauceSurface: Settings boş.", this); enabled = false; return; }

        var filter = GetComponent<MeshFilter>();
        Bounds local = filter.sharedMesh != null ? filter.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
        float localRadius = Mathf.Max(local.extents.x, local.extents.z);
        Vector3 s = transform.lossyScale;
        Vector3 discCenter = local.center + Vector3.up * (settings.surfaceRaise / Mathf.Max(1e-4f, Mathf.Abs(s.y)));
        filter.sharedMesh = BuildDisc(discCenter, localRadius);

        Vector3 c = transform.TransformPoint(discCenter);
        restY = c.y;
        center = new Vector2(c.x, c.z);
        worldRadius = localRadius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));

        n = settings.gridSize;
        cell = worldRadius * 2f / (n - 1);
        min = center - Vector2.one * worldRadius;
        h = new float[n * n]; v = new float[n * n]; occ = new float[n * n]; upload = new float[n * n];
        delta = new float[n * n]; blurTmp = new float[n * n];
        inside = new bool[n * n];
        droplets = new SoyDroplets(settings);
        float edge = worldRadius * settings.edgeRadius;
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
                inside[z * n + x] = Vector2.Distance(GridPoint(x, z), center) < edge;

        BuildProfile();

        heightTex = new Texture2D(n, n, TextureFormat.RFloat, false, true)
        {
            name = "SoyHeight", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
        };
        Upload();

        block = new MaterialPropertyBlock();
        rend.GetPropertyBlock(block);
        block.SetTexture(HeightTexId, heightTex);
        block.SetVector(RectId, new Vector4(min.x, min.y, 1f / (worldRadius * 2f), restY));
        block.SetVector(GridId, new Vector4(n, cell, settings.maxHeight, 0f));
        rend.SetPropertyBlock(block);
    }

    Vector2 GridPoint(int x, int z) => min + new Vector2(x, z) * cell;

    /// <summary>Nokta kasedeki sıvının üstünde/içinde mi (yatayda).</summary>
    public bool InsideLiquid(Vector3 world) =>
        h != null && Vector2.Distance(new Vector2(world.x, world.z), center) < worldRadius * settings.edgeRadius;

    /// <summary>Sıvı yüzeyinin o noktadaki yüksekliği (dünya y, dalgalar dahil).</summary>
    public float HeightAt(Vector3 world)
    {
        if (h == null) return restY;
        float fx = Mathf.Clamp((world.x - min.x) / cell, 0f, n - 1.001f);
        float fz = Mathf.Clamp((world.z - min.y) / cell, 0f, n - 1.001f);
        int x = (int)fx, z = (int)fz;
        float tx = fx - x, tz = fz - z;
        int i = z * n + x;
        float a = Mathf.Lerp(h[i], h[i + 1], tx), b = Mathf.Lerp(h[i + n], h[i + n + 1], tx);
        return restY + Mathf.Lerp(a, b, tz);
    }

    /// <summary>Yüzeye küçük, yumuşak bir itki (m; eksi = çukur). Damlacıklar sosa düşünce kullanılır.</summary>
    public void AddImpulse(Vector3 world, float amount)
    {
        if (h == null) return;
        int cx = Mathf.RoundToInt((world.x - min.x) / cell), cz = Mathf.RoundToInt((world.z - min.y) / cell);
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int x = cx + dx, z = cz + dz;
                if (x < 0 || z < 0 || x >= n || z >= n) continue;
                int i = z * n + x;
                if (inside[i]) h[i] += amount * (dx == 0 && dz == 0 ? 1f : (dx == 0 || dz == 0 ? 0.5f : 0.25f));
            }
        awake = true;
    }

    // ------------------------------------------------------------------ kase profili

    /// <summary>
    /// Kasenin yukarı bakan yüzeylerinden (iç taban, iç duvar, kenar üstü) her uzaklık için en yüksek noktayı alır;
    /// boş aralıklar doğrusal doldurulur. Profil yoksa görsel batma kapalıdır.
    /// </summary>
    void BuildProfile()
    {
        if (bowl == null && transform.parent != null)
            foreach (Transform t in transform.parent)
                if (t.name == "GP_SoySauceBowl" && t.TryGetComponent(out MeshFilter f)) { bowl = f; break; }
        if (bowl == null || bowl.sharedMesh == null || !bowl.sharedMesh.isReadable)
        {
            Debug.LogWarning("SoySauceSurface: Kase mesh'i bulunamadı ya da okunamıyor; görsel batma kapalı.", this);
            return;
        }

        Vector3[] verts = bowl.sharedMesh.vertices, normals = bowl.sharedMesh.normals;
        Matrix4x4 l2w = bowl.transform.localToWorldMatrix;
        var points = new List<Vector2>();
        float maxR = 0f;
        for (int i = 0; i < verts.Length; i++)
        {
            if (normals.Length == verts.Length && l2w.MultiplyVector(normals[i]).normalized.y < 0.2f) continue;
            Vector3 w = l2w.MultiplyPoint3x4(verts[i]);
            float r = Vector2.Distance(new Vector2(w.x, w.z), center);
            points.Add(new Vector2(r, w.y));
            maxR = Mathf.Max(maxR, r);
        }
        if (points.Count == 0) return;

        int count = Mathf.CeilToInt(maxR / ProfileStep) + 1;
        profile = new float[count];
        var filled = new bool[count];
        for (int i = 0; i < count; i++) profile[i] = float.NegativeInfinity;
        foreach (Vector2 p in points)
        {
            int b = Mathf.Clamp(Mathf.RoundToInt(p.x / ProfileStep), 0, count - 1);
            profile[b] = Mathf.Max(profile[b], p.y);
            filled[b] = true;
        }
        int last = -1;
        for (int i = 0; i < count; i++)
        {
            if (!filled[i]) continue;
            if (last < 0) for (int j = 0; j < i; j++) profile[j] = profile[i];
            else for (int j = last + 1; j < i; j++) profile[j] = Mathf.Lerp(profile[last], profile[i], (j - last) / (float)(i - last));
            last = i;
        }
        profileRadius = maxR;
    }

    float ProfileAt(float r)
    {
        float f = Mathf.Clamp(r / ProfileStep, 0f, profile.Length - 1);
        int i = Mathf.Min((int)f, profile.Length - 2);
        return Mathf.Lerp(profile[i], profile[i + 1], f - i);
    }

    /// <summary>
    /// Görsel topun kaseye girmeden ne kadar aşağı kayabileceği. Küre ile dönel yüzey arasındaki en yakın nokta
    /// kase ekseninden ve top merkezinden geçen kesit düzlemindedir; bu kesitte profil taranır.
    /// </summary>
    float MaxSinkAllowed(float d, float cy, float rv)
    {
        float allowed = settings.maxSink, r2 = rv * rv;
        for (int i = 0; i < profile.Length; i++)
        {
            float rb = i * ProfileStep;
            for (int side = 0; side < 2; side++)
            {
                float dx = side == 0 ? rb - d : rb + d;
                if (dx * dx >= r2) continue;
                float bottom = cy - Mathf.Sqrt(r2 - dx * dx);
                allowed = Mathf.Min(allowed, bottom - profile[i] - settings.bowlClearance);
            }
        }
        return Mathf.Max(0f, allowed);
    }

    // ------------------------------------------------------------------ her kare

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if (temari == null)
        {
            temari = FindObjectOfType<TemariController>();
            if (temari != null)
            {
                softBody = temari.GetComponent<TemariSoftBody>();
                ballBody = temari.GetComponent<Rigidbody>();
                // Kaplama ve damlama topun üzerinde çalışır; yalnız soya sosu olan levelde eklenir.
                if (!temari.TryGetComponent(out TemariSoyCoating coating)) coating = temari.gameObject.AddComponent<TemariSoyCoating>();
                coating.Bind(this, settings);
            }
        }

        bool near = false;
        if (temari != null)
        {
            Vector3 p = temari.transform.position;
            float horizontal = Vector2.Distance(new Vector2(p.x, p.z), center);
            float rv = softBody != null && softBody.VisualRadius > 0f ? softBody.VisualRadius : settings.visualRadiusFallback;
            float sinkBefore = sink;
            UpdateSink(p, horizontal, rv, dt);

            Vector3 visual = p + Vector3.down * sink;
            VisualCenter = visual;
            VisualRadius = rv;
            ImmersionDepth = horizontal < worldRadius ? Mathf.Max(0f, restY - (visual.y - rv)) : 0f;
            Splash(visual, rv, (sink - sinkBefore) / dt, dt);

            near = horizontal < worldRadius + rv && Mathf.Abs(visual.y - restY) < rv + settings.wakeDistance;
            if (near || awake) Displace(visual, rv);
        }

        droplets.Update(dt, this, ballBody);
        droplets.Draw();

        if (near) awake = true;
        if (!awake) return;

        accumulator = Mathf.Min(accumulator + dt, settings.stepSeconds * 4f);
        while (accumulator >= settings.stepSeconds)
        {
            Step(settings.stepSeconds);
            accumulator -= settings.stepSeconds;
        }

        float energy = 0f;
        for (int i = 0; i < h.Length; i++) energy = Mathf.Max(energy, Mathf.Abs(h[i]) + Mathf.Abs(v[i]) * settings.stepSeconds);
        Upload();
        if (!near && energy < settings.sleepThreshold)
        {
            System.Array.Clear(h, 0, h.Length); System.Array.Clear(v, 0, v.Length);
            System.Array.Clear(occ, 0, occ.Length);
            Upload();
            awake = false;
        }
    }

    /// <summary>Görsel batma: hedefe yumuşakça yaklaşır, kase sınırı ise her karede kesin uygulanır.</summary>
    void UpdateSink(Vector3 p, float horizontal, float rv, float dt)
    {
        if (profile == null) return;
        if (anchor == null)
        {
            anchor = temari.transform.Find("ToppingAnchor");
            if (anchor == null) return;   // TemariToppings henüz kurmadı
            anchorRestLocal = anchor.localPosition;
        }

        float target = 0f, limit = 0f;
        bool overBowl = horizontal - rv < profileRadius;
        if (overBowl)
        {
            limit = MaxSinkAllowed(horizontal, p.y, rv);
            if (horizontal < worldRadius)
            {
                // Görselin altı sıvıdan ne kadar yukarıda (batmadan önce).
                float gap = (p.y - rv) - restY;
                float full = Mathf.Max(0f, gap + settings.immersionDepth);
                float release = 1f - Mathf.Clamp01((gap - settings.catchHeight) / Mathf.Max(0.01f, settings.releaseHeight));
                target = Mathf.Min(full, settings.maxSink) * release;
            }
        }

        float time = target > sink ? settings.entryTime : settings.exitTime;
        sink = Mathf.SmoothDamp(sink, target, ref sinkVel, Mathf.Max(0.01f, time * 0.5f), Mathf.Infinity, dt);
        if (sink > limit) { sink = limit; sinkVel = Mathf.Min(sinkVel, 0f); }
        if (sink < 1e-4f && target <= 0f) { sink = 0f; sinkVel = 0f; }

        Vector3 offset = Vector3.down * sink;
        if (sink > 0f) anchor.position = temari.transform.position + offset;
        else anchor.localPosition = anchorRestLocal;
        if (softBody != null)
        {
            softBody.VisualOffset = offset;
            // Sosun içinde görsel bir yüzeye değmez: temas yassılması batma oranında azalır.
            softBody.FloatWeight = Mathf.Clamp01(ImmersionDepth / Mathf.Max(0.01f, settings.immersionDepth));
        }
    }

    /// <summary>
    /// Görsel topun sıvı yüzeyinin altında kalan kısmı (hücre başına derinlik). Bir önceki kareye göre artan hücreler
    /// yükselir (önde kabarma), azalan hücreler çöker (arkada iz). Top dururken kaynak yoktur.
    /// </summary>
    void Displace(Vector3 ball, float r)
    {
        float r2 = r * r;
        bool any = false;
        for (int z = 0; z < n; z++)
        {
            for (int x = 0; x < n; x++)
            {
                int i = z * n + x;
                float o = 0f;
                if (inside[i])
                {
                    Vector2 g = GridPoint(x, z);
                    float dx = g.x - ball.x, dz = g.y - ball.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < r2) o = Mathf.Max(0f, restY - (ball.y - Mathf.Sqrt(r2 - d2)));
                }
                delta[i] = o - occ[i];
                any |= delta[i] != 0f;
                occ[i] = o;
            }
        }
        if (!any) return;
        // İtilen hacim yumuşatılarak dağıtılır: tek hücrelik keskin tepeler yerine geniş, tutarlı bir kabarma.
        for (int pass = 0; pass < settings.sourceBlur; pass++) Blur(delta);
        float k = settings.displaceStrength;
        for (int i = 0; i < h.Length; i++) if (inside[i]) h[i] += delta[i] * k;
    }

    /// <summary>Ayrılabilir [1 2 1]/4 yumuşatma (hacim korunur; kenar dışı sıfır sayılır).</summary>
    void Blur(float[] a)
    {
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * n + x;
                float l = x > 0 ? a[i - 1] : 0f, r = x < n - 1 ? a[i + 1] : 0f;
                blurTmp[i] = (l + 2f * a[i] + r) * 0.25f;
            }
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * n + x;
                float d = z > 0 ? blurTmp[i - n] : 0f, u = z < n - 1 ? blurTmp[i + n] : 0f;
                a[i] = (d + 2f * blurTmp[i] + u) * 0.25f;
            }
    }

    /// <summary>
    /// Sıçrama: top sosun içinde hızla ilerlerken önündeki su hattından, hızla orantılı sayıda koyu damlacık fırlar;
    /// sosa girerken (görsel batma hızı ve yatay hıza göre) bir defalık küçük bir halka sıçrar. Yavaşta hiç olmaz.
    /// </summary>
    void Splash(Vector3 visual, float rv, float sinkSpeed, float dt)
    {
        float imm = ImmersionDepth;
        if (imm <= 0f || ballBody == null) { wasImmersed = false; splashAccumulator = 0f; return; }

        Vector3 vel = ballBody.velocity;
        Vector3 flat = new Vector3(vel.x, 0f, vel.z);
        float speed = flat.magnitude;
        Vector3 forward = speed > 0.01f ? flat / speed : Vector3.forward;
        float depth01 = Mathf.Clamp01(imm / Mathf.Max(0.01f, settings.immersionDepth));
        float waterline = Mathf.Sqrt(Mathf.Max(0f, rv * rv - (rv - imm) * (rv - imm)));

        if (!wasImmersed)
        {
            int burst = Mathf.RoundToInt(settings.entryBurstPerSpeed * (Mathf.Max(0f, sinkSpeed) + speed * 0.5f));
            for (int i = 0; i < burst; i++)
            {
                Vector3 dir = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up) * Vector3.forward;
                Vector3 at = new Vector3(visual.x, restY, visual.z) + dir * waterline;
                Vector3 v = dir * Random.Range(0.2f, 0.6f) + Vector3.up * Random.Range(0.5f, 1.0f) + flat * 0.3f;
                droplets.Spawn(at, v, Random.Range(settings.splashSize.x, settings.splashSize.y));
            }
        }
        wasImmersed = true;

        float rate = Mathf.Min(settings.splashMaxPerSecond, settings.splashRate * Mathf.Max(0f, speed - settings.splashMinSpeed) * depth01);
        splashAccumulator += rate * dt;
        while (splashAccumulator >= 1f)
        {
            splashAccumulator -= 1f;
            // Önde, hareket yönünün iki yanına açılan su hattından (bow wave'in sırtı).
            Vector3 dir = Quaternion.AngleAxis(Random.Range(-65f, 65f), Vector3.up) * forward;
            Vector3 at = new Vector3(visual.x, restY + 0.005f, visual.z) + dir * waterline;
            Vector3 side = dir - forward * Vector3.Dot(dir, forward);
            Vector3 v = forward * speed * settings.splashForward * Random.Range(0.6f, 1.1f)
                        + side * speed * 0.25f
                        + Vector3.up * speed * settings.splashUp * Random.Range(0.55f, 1.15f)
                        + Random.insideUnitSphere * settings.splashSpread;
            droplets.Spawn(at, v, Random.Range(settings.splashSize.x, settings.splashSize.y));
        }
    }

    void Step(float dt)
    {
        float k = settings.waveSpeed * settings.waveSpeed / (cell * cell) * dt;
        float damp = Mathf.Exp(-settings.damping * dt);
        float smooth = settings.smoothing * dt * 30f;
        float limit = settings.maxHeight;
        for (int z = 1; z < n - 1; z++)
        {
            for (int x = 1; x < n - 1; x++)
            {
                int i = z * n + x;
                if (!inside[i]) continue;
                float l = inside[i - 1] ? h[i - 1] : 0f, rr = inside[i + 1] ? h[i + 1] : 0f;
                float d = inside[i - n] ? h[i - n] : 0f, u = inside[i + n] ? h[i + n] : 0f;
                float lap = l + rr + d + u - 4f * h[i];
                v[i] = (v[i] + lap * k) * damp;
            }
        }
        // Yüzey gerilimi / viskozite: hız alanı komşu ortalamasına çekilir. Kısa dalgalar hızla söner, geniş dalgalar kalır.
        float tension = settings.surfaceTension;
        if (tension > 0f)
        {
            for (int z = 1; z < n - 1; z++)
                for (int x = 1; x < n - 1; x++)
                {
                    int i = z * n + x;
                    if (!inside[i]) continue;
                    float avg = ((inside[i - 1] ? v[i - 1] : 0f) + (inside[i + 1] ? v[i + 1] : 0f) +
                                 (inside[i - n] ? v[i - n] : 0f) + (inside[i + n] ? v[i + n] : 0f)) * 0.25f;
                    v[i] += (avg - v[i]) * tension;
                }
        }
        for (int i = 0; i < h.Length; i++)
        {
            if (!inside[i]) { h[i] = 0f; v[i] = 0f; continue; }
            h[i] = Mathf.Clamp(h[i] + v[i] * dt, -limit, limit);
        }
        // Yumuşatma: komşu ortalamasına doğru hafifçe çeker (jöle gibi kısa, keskin dalgacıkları alır).
        if (smooth <= 0f) return;
        for (int z = 1; z < n - 1; z++)
        {
            for (int x = 1; x < n - 1; x++)
            {
                int i = z * n + x;
                if (!inside[i]) continue;
                float avg = ((inside[i - 1] ? h[i - 1] : 0f) + (inside[i + 1] ? h[i + 1] : 0f) +
                             (inside[i - n] ? h[i - n] : 0f) + (inside[i + n] ? h[i + n] : 0f)) * 0.25f;
                h[i] += (avg - h[i]) * smooth;
            }
        }
    }

    void Upload()
    {
        float dip = settings.contactDip;
        for (int i = 0; i < h.Length; i++) upload[i] = h[i] - (occ[i] > 0f ? dip * Mathf.Min(1f, occ[i] / 0.05f) : 0f);
        heightTex.SetPixelData(upload, 0);
        heightTex.Apply(false);
    }

    /// <summary>Kutup ızgaralı disk (merkezde tek köşe). Köşeler dinlenme yüzeyindedir; yükseklik shader'da eklenir.</summary>
    Mesh BuildDisc(Vector3 c, float radius)
    {
        int rings = settings.rings, segs = settings.segments;
        var verts = new List<Vector3> { c };
        var tris = new List<int>();
        int prevStart = 0, prevCount = 1;
        for (int ring = 1; ring <= rings; ring++)
        {
            float t = ring / (float)rings;
            int count = Mathf.Max(6, Mathf.RoundToInt(segs * t));
            int start = verts.Count;
            for (int s = 0; s < count; s++)
            {
                float a = s / (float)count * Mathf.PI * 2f;
                verts.Add(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radius * t));
            }
            // İki halkayı açıya göre birleştir.
            int a0 = 0, b0 = 0;
            while (a0 < count || b0 < prevCount)
            {
                float fa = (a0 + 0.5f) / count, fb = (b0 + 0.5f) / prevCount;
                if (b0 >= prevCount || (a0 < count && fa <= fb))
                {
                    tris.Add(start + a0 % count); tris.Add(prevStart + b0 % prevCount); tris.Add(start + (a0 + 1) % count);
                    a0++;
                }
                else
                {
                    tris.Add(prevStart + b0 % prevCount); tris.Add(prevStart + (b0 + 1) % prevCount); tris.Add(start + a0 % count);
                    b0++;
                }
            }
            prevStart = start; prevCount = count;
        }
        var normals = new Vector3[verts.Count];
        for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
        var mesh = new Mesh { name = "SoySauceDisc" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.normals = normals;
        mesh.RecalculateBounds();
        Bounds b = mesh.bounds;
        b.Expand(new Vector3(0f, settings.maxHeight * 4f, 0f));
        mesh.bounds = b;
        return mesh;
    }

    void OnDisable()
    {
        // Kapatılınca görsel orijinal yerine döner.
        if (anchor != null) anchor.localPosition = anchorRestLocal;
        if (softBody != null) { softBody.VisualOffset = Vector3.zero; softBody.FloatWeight = 0f; }
        sink = sinkVel = 0f;
    }

    void OnDestroy()
    {
        droplets?.Clear();
        if (heightTex != null) Destroy(heightTex);
    }
}
