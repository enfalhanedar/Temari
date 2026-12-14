using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pirinç tanelerinin soya sosuyla kaplanması ve damlama (yalnızca görsel).
/// - Pirinç mesh'indeki her tane (bağlı köşe adası) ayrı takip edilir. Tane yalnız sos yüzeyinin altına girdiğinde boyanır;
///   her dalışta ve sosun içinde kaldıkça kahverengi boya birikir (tekrar tekrar yuvarlandıkça kaplama artar).
/// - Kaplama geçicidir: sostan çıkınca her tane kendi gecikmesiyle solar (önce ıslak parlaklık, sonra boya) ve
///   coatingSeconds içinde pirinç ilk haline döner. Yeniden dalış kaplamayı tazeler.
/// - Değerler köşe renklerine yazılır (R = 1 - boya, G = 1 - ıslaklık, B = tane başına rastgelelik). Köşe renkleri
///   mesh'in kendisinde olduğu için top döndükçe ve TemariSoftBody deforme ettikçe kaplama yerinde kalır.
/// - Kaseden çıktıktan sonra ıslak, aşağıda kalan tanelerden küçük damlalar düşer.
/// Malzeme parçalarına ve TemariDirt kırıntılarına dokunulmaz; topun fiziği değişmez.
/// SoySauceSurface tarafından top üzerine eklenir; ilk temasta kurulur (o ana kadar hiçbir şey değişmez).
/// </summary>
public class TemariSoyCoating : MonoBehaviour
{
    SoySauceSurface surface;
    SoySauceSettings settings;
    TemariSoftBody softBody;
    Rigidbody body;

    MeshFilter rice;
    Mesh mesh;
    bool initialized, failed;

    // Tane (grup) verileri
    int[] vertexGroup;
    Vector3[] groupCenter;     // mesh uzayında
    float[] groupReach;        // merkezden en alt noktaya yaklaşık uzaklık (mesh uzayı)
    float[] stain, wet, absorb;
    float[] peak, dryTime, delay;   // sostan çıkıştaki boya, çıkıştan beri geçen süre, solmaya başlama gecikmesi (0..1)
    bool[] submerged;
    byte[] noise;
    Color32[] colors;
    float colorTimer, drip, dripAccumulator;
    bool dirty, anySubmerged;

    /// <summary>Ortalama kaplama (0..1).</summary>
    public float Coverage { get; private set; }

    public void Bind(SoySauceSurface s, SoySauceSettings soy)
    {
        surface = s;
        settings = soy;
    }

    void Awake()
    {
        softBody = GetComponent<TemariSoftBody>();
        body = GetComponent<Rigidbody>();
    }

    void LateUpdate()
    {
        if (surface == null || settings == null || failed) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        bool inLiquid = surface.ImmersionDepth > 0f;
        if (!initialized)
        {
            if (!inLiquid) return;
            // Yumuşak gövde kendi mesh kopyasını kurmuş olmalı: kaplama o kopyanın köşe renklerine yazılır.
            if (softBody != null && softBody.enabled && softBody.VisualRadius <= 0f) return;
            Initialize();
            if (!initialized) return;
        }

        if (inLiquid) Contact(dt);
        else if (anySubmerged)
        {
            // Top sostan çıktı: son karede sosta kalan taneler de kurumaya başlar.
            System.Array.Clear(submerged, 0, submerged.Length);
            anySubmerged = false;
        }
        Dry(dt);
        Drip(dt, inLiquid);

        colorTimer -= dt;
        if (dirty && colorTimer <= 0f)
        {
            WriteColors();
            colorTimer = 1f / Mathf.Max(1f, settings.coatUpdateHz);
        }
    }

    // ------------------------------------------------------------------ kurulum

    void Initialize()
    {
        Transform anchor = transform.Find("ToppingAnchor");
        if (anchor == null) { failed = true; return; }
        // Pirinç: ToppingAnchor altında en çok köşeli mesh (malzeme parçaları değil).
        foreach (MeshFilter f in anchor.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null || f.GetComponentInParent<ToppingPart>() != null) continue;
            if (rice == null || f.sharedMesh.vertexCount > rice.sharedMesh.vertexCount) rice = f;
        }
        if (rice == null || !rice.sharedMesh.isReadable || settings.coatingShader == null)
        {
            Debug.LogWarning("TemariSoyCoating: Pirinç mesh'i okunamıyor ya da kaplama shader'ı atanmamış; kaplama kapalı.", this);
            failed = true;
            return;
        }

        // Yumuşak gövde yoksa mesh asset'ini değiştirmemek için kopya alınır.
        mesh = rice.sharedMesh;
        if (softBody == null || !softBody.enabled)
        {
            mesh = Instantiate(mesh);
            rice.sharedMesh = mesh;
        }

        BuildGroups(mesh);
        colors = new Color32[mesh.vertexCount];
        for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, noise[vertexGroup[i]], 255);
        mesh.SetColors(colors);

        // Taneler kaplama shader'ına geçer; orijinal renk ve parlaklık korunur.
        Renderer r = rice.GetComponent<Renderer>();
        Material[] mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            Material src = mats[i];
            if (src == null) continue;
            var m = new Material(settings.coatingShader) { name = src.name + " (Soy)" };
            if (src.HasProperty("_Color")) m.SetColor("_Color", src.GetColor("_Color"));
            if (src.HasProperty("_MainTex") && src.GetTexture("_MainTex") != null) m.SetTexture("_MainTex", src.GetTexture("_MainTex"));
            if (src.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", src.GetFloat("_Glossiness"));
            if (src.HasProperty("_Metallic")) m.SetFloat("_Metallic", src.GetFloat("_Metallic"));
            m.SetColor("_SoyColor", settings.stainColor);
            m.SetFloat("_StainStrength", settings.stainStrength);
            m.SetFloat("_WetDarken", settings.wetDarken);
            m.SetFloat("_WetGloss", settings.wetGloss);
            m.SetFloat("_StainGloss", settings.stainGloss);
            mats[i] = m;
        }
        r.sharedMaterials = mats;
        initialized = true;
    }

    /// <summary>
    /// Taneler: tane alt mesh'lerinde (1..) üçgenle bağlı ve aynı konumda duran köşeler tek grup olur.
    /// İlk alt mesh (pirinç çekirdeği) büyük tek parça olduğu için köşe başına takip edilir.
    /// </summary>
    void BuildGroups(Mesh m)
    {
        Vector3[] verts = m.vertices;
        int count = verts.Length;
        var parent = new int[count];
        for (int i = 0; i < count; i++) parent[i] = i;
        int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }

        var perVertex = new bool[count];
        for (int s = 0; s < m.subMeshCount; s++)
        {
            int[] tris = m.GetTriangles(s);
            if (s == 0 && m.subMeshCount > 1) { foreach (int t in tris) perVertex[t] = true; continue; }
            for (int i = 0; i < tris.Length; i += 3) { Union(tris[i], tris[i + 1]); Union(tris[i + 1], tris[i + 2]); }
        }
        // Dikiş köşeleri (aynı konum, farklı normal/UV) birleştirilir.
        var weld = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < count; i++)
        {
            if (perVertex[i]) continue;
            Vector3Int key = Vector3Int.RoundToInt(verts[i] * 10000f);
            if (weld.TryGetValue(key, out int j)) Union(i, j); else weld[key] = i;
        }

        vertexGroup = new int[count];
        var rootToGroup = new Dictionary<int, int>();
        var sums = new List<Vector3>();
        var counts = new List<int>();
        for (int i = 0; i < count; i++)
        {
            int root = perVertex[i] ? -1 - i : Find(i);
            if (!rootToGroup.TryGetValue(root, out int g))
            {
                g = sums.Count; rootToGroup[root] = g;
                sums.Add(Vector3.zero); counts.Add(0);
            }
            vertexGroup[i] = g;
            sums[g] += verts[i]; counts[g]++;
        }

        int groups = sums.Count;
        groupCenter = new Vector3[groups];
        groupReach = new float[groups];
        stain = new float[groups]; wet = new float[groups]; absorb = new float[groups];
        submerged = new bool[groups]; noise = new byte[groups];
        peak = new float[groups]; dryTime = new float[groups]; delay = new float[groups];
        for (int g = 0; g < groups; g++) groupCenter[g] = sums[g] / counts[g];
        for (int i = 0; i < count; i++)
        {
            int g = vertexGroup[i];
            groupReach[g] = Mathf.Max(groupReach[g], (verts[i] - groupCenter[g]).magnitude);
        }
        var random = new System.Random(4711);
        for (int g = 0; g < groups; g++)
        {
            // Taneler sosu farklı emer: organik, lekeli görünüm.
            absorb[g] = 0.6f + (float)random.NextDouble() * 0.5f;
            noise[g] = (byte)random.Next(0, 256);
            delay[g] = (float)random.NextDouble();
            groupReach[g] *= 0.6f;
        }
    }

    // ------------------------------------------------------------------ kaplama

    void Contact(float dt)
    {
        Matrix4x4 l2w = rice.transform.localToWorldMatrix;
        float scale = rice.transform.lossyScale.x;
        float top = surface.RestHeight + settings.maxHeight;
        float dip = settings.stainPerDip, perSecond = settings.stainPerSecond * dt;
        for (int g = 0; g < groupCenter.Length; g++)
        {
            Vector3 w = l2w.MultiplyPoint3x4(groupCenter[g]);
            float low = w.y - groupReach[g] * scale;
            bool inside = low < top && low < surface.HeightAt(w);
            if (inside)
            {
                float a = absorb[g];
                float s = stain[g];
                if (!submerged[g]) s += (1f - s) * dip * a;      // yeni dalış
                s += (1f - s) * perSecond * a;                    // sosun içinde kaldıkça
                stain[g] = Mathf.Min(1f, s);
                // Yeniden dalış kaplamayı tazeler: solma baştan başlar (birikmiş boya korunur).
                peak[g] = stain[g];
                dryTime[g] = 0f;
                wet[g] = 1f;
                dirty = true;
            }
            submerged[g] = inside;
            anySubmerged |= inside;
        }
    }

    /// <summary>
    /// Kaplama geçicidir: sostan çıkan tane, kendi rastgele gecikmesinden sonra yumuşakça solar. Islak parlaklık
    /// önce, kahverengi boya sonra geçer; her tane coatingSeconds içinde pirincin ilk haline döner.
    /// </summary>
    void Dry(float dt)
    {
        float total = Mathf.Max(0.1f, settings.coatingSeconds);
        float variation = Mathf.Clamp(settings.coatingFadeVariation, 0f, 0.8f);
        float span = total * (1f - variation);
        float wetFraction = Mathf.Clamp(settings.wetFadeFraction, 0.1f, 1f);
        bool any = false;
        for (int g = 0; g < wet.Length; g++)
        {
            if (submerged[g] || (stain[g] <= 0f && wet[g] <= 0f)) continue;
            dryTime[g] += dt;
            float p = Mathf.Clamp01((dryTime[g] - delay[g] * variation * total) / span);
            if (p >= 1f) { stain[g] = 0f; wet[g] = 0f; peak[g] = 0f; }
            else
            {
                float q = Mathf.Clamp01(p / wetFraction);
                wet[g] = 1f - q * q * (3f - 2f * q);
                stain[g] = peak[g] * (1f - p * p * (3f - 2f * p));
            }
            any = true;
        }
        if (any) dirty = true;
    }

    void WriteColors()
    {
        dirty = false;
        float total = 0f;
        for (int g = 0; g < stain.Length; g++) total += stain[g];
        Coverage = stain.Length > 0 ? total / stain.Length : 0f;
        for (int i = 0; i < colors.Length; i++)
        {
            int g = vertexGroup[i];
            colors[i].r = (byte)(255f - stain[g] * 255f);
            colors[i].g = (byte)(255f - wet[g] * 255f);
        }
        mesh.SetColors(colors);
    }

    // ------------------------------------------------------------------ damlama

    /// <summary>
    /// Kaseden çıkınca damlama başlar ve dripSeconds ile azalır. Damla, ıslak tanelerden en aşağıdakinden kopar
    /// (rastgele birkaç aday arasından), topun hızının bir kısmını alır.
    /// </summary>
    void Drip(float dt, bool inLiquid)
    {
        if (inLiquid) { drip = 1f; dripAccumulator = 0f; return; }
        if (drip <= 0.02f) return;
        drip *= Mathf.Exp(-dt / Mathf.Max(0.1f, settings.dripSeconds));
        dripAccumulator += settings.dripRate * drip * dt;
        if (dripAccumulator < 1f) return;
        dripAccumulator -= 1f;

        Matrix4x4 l2w = rice.transform.localToWorldMatrix;
        int best = -1;
        float bestY = float.MaxValue;
        for (int attempt = 0; attempt < 24; attempt++)
        {
            int g = Random.Range(0, groupCenter.Length);
            if (wet[g] < 0.4f) continue;
            float y = l2w.MultiplyPoint3x4(groupCenter[g]).y;
            if (y < bestY) { bestY = y; best = g; }
        }
        if (best < 0) return;
        Vector3 at = l2w.MultiplyPoint3x4(groupCenter[best]) + Vector3.down * groupReach[best] * rice.transform.lossyScale.x;
        Vector3 v = (body != null ? body.velocity * 0.7f : Vector3.zero) + Random.insideUnitSphere * 0.05f;
        surface.Droplets.Spawn(at, v, Random.Range(settings.dripSize.x, settings.dripSize.y));
    }
}
