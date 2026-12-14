using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pirinç topunun yumuşak görünümü: yoğun, hafif yapışkan bir pirinç kütlesi gibi esner.
/// - Yerde: temas noktasında yerel yassılma (taşan hacim yanlara itilir).
/// - Hız yönünde uzama; havada dikey uzama; dash'te daha güçlü uzama.
/// - Yere ve duvara çarpınca ezilme; sönümlü yaylarla salınımsız geri dönüş.
/// Yalnızca görseldir: pirinç ve malzeme mesh'lerinin köşeleri her karede dünya uzayında deforme edilir.
/// Rigidbody, collider ve hareket değişmez. Ayarlar SoftBodySettings asset'indedir.
/// Mesh'lerin Read/Write ayarı açık olmalıdır; kapalı olan mesh atlanır (uyarı verilir).
/// Temari objesine eklenir; her levelde çalışır.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class TemariSoftBody : MonoBehaviour
{
    [SerializeField] SoftBodySettings settings;
    [Tooltip("Deforme edilecek görsellerin kökü. Boşsa topun kendi görseli ve 'ToppingAnchor' (yemek modeli ve malzemeler) kullanılır.")]
    [SerializeField] Transform visualRoot;

    class Target
    {
        public MeshFilter filter;
        public Renderer renderer;
        public Mesh original, mesh;
        public Vector3[] rest, restNormals, verts, normals;
        public bool atRest = true;
    }

    readonly List<Target> targets = new List<Target>();
    Rigidbody rb;
    TemariController controller;
    TemariHealth health;
    bool initialized;
    float radius = 0.5f;

    // Uzama: yön = eksen, büyüklük = oran. Ezilme: eksen boyunca kısalma oranı.
    Vector3 stretch, stretchVel;
    float squash, squashVel;
    Vector3 squashNormal = Vector3.up;

    // Temas (FixedUpdate'ten gelir).
    Vector3 supportNormal = Vector3.up, pendingNormal;
    float pendingBestY = float.NegativeInfinity, lastContactTime = float.NegativeInfinity;
    float contactWeight, dashHold;

    const float SubStep = 1f / 120f;

    /// <summary>Görselin fizik merkezine göre dünya uzayındaki kayması (ör. soya sosunda batma). Deformasyon merkezi buna göre kayar.</summary>
    public Vector3 VisualOffset { get; set; }
    /// <summary>0..1: görsel bir yüzeye değmiyorsa (sıvıda yüzüyorsa) temas yassılması bu oranda azalır.</summary>
    public float FloatWeight { get; set; }
    /// <summary>Pirinç görselinin yarıçapı (m). Kurulumdan önce 0'dır.</summary>
    public float VisualRadius => initialized ? radius : 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        controller = GetComponent<TemariController>();
        health = GetComponent<TemariHealth>();
        if (settings == null) Debug.LogError("TemariSoftBody: Settings alanı boş. SoftBodySettings asset'ini atayın.", this);
    }

    void OnEnable()
    {
        if (controller != null) controller.Dashed += OnDashed;
        if (health != null) health.Respawned += ResetState;
        foreach (Target t in targets) if (t.filter != null) t.filter.sharedMesh = t.mesh;
    }

    void OnDisable()
    {
        if (controller != null) controller.Dashed -= OnDashed;
        if (health != null) health.Respawned -= ResetState;
        // Kapatılınca orijinal mesh'lere dönülür.
        foreach (Target t in targets) if (t.filter != null) t.filter.sharedMesh = t.original;
    }

    void OnDestroy()
    {
        foreach (Target t in targets) if (t.mesh != null) Destroy(t.mesh);
    }

    void OnDashed() => dashHold = 0.22f;

    void ResetState()
    {
        stretch = stretchVel = Vector3.zero;
        squash = squashVel = 0f;
        contactWeight = 0f;
    }

    // ------------------------------------------------------------------ kurulum

    /// <summary>İlk LateUpdate'te kurulur: TemariToppings yemek modelini Start'ta eklemiş olur.</summary>
    void Initialize()
    {
        initialized = true;
        var filters = new List<MeshFilter>();
        if (visualRoot != null) filters.AddRange(visualRoot.GetComponentsInChildren<MeshFilter>(true));
        else
        {
            if (TryGetComponent(out MeshFilter own) && TryGetComponent(out MeshRenderer ownRenderer) && ownRenderer.enabled)
                filters.Add(own);
            Transform anchor = transform.Find("ToppingAnchor");
            if (anchor != null) filters.AddRange(anchor.GetComponentsInChildren<MeshFilter>(true));
        }

        int biggest = 0;
        foreach (MeshFilter f in filters)
        {
            Mesh m = f.sharedMesh;
            if (m == null) continue;
            if (!m.isReadable)
            {
                Debug.LogWarning("TemariSoftBody: '" + m.name + "' mesh'inin Read/Write ayarı kapalı; bu parça deforme edilmez.", f);
                continue;
            }
            var t = new Target { filter = f, renderer = f.GetComponent<Renderer>(), original = m };
            t.mesh = Instantiate(m);
            t.mesh.name = m.name + " (Soft)";
            t.mesh.MarkDynamic();
            t.rest = m.vertices;
            t.restNormals = m.normals;
            if (t.restNormals == null || t.restNormals.Length != t.rest.Length) t.restNormals = null;
            t.verts = new Vector3[t.rest.Length];
            t.normals = t.restNormals != null ? new Vector3[t.rest.Length] : null;
            // Deformasyon sınırlı olduğu için bounds bir kez genişletilir (her kare yeniden hesaplanmaz).
            Bounds b = m.bounds;
            b.Expand(b.size.magnitude * 0.35f);
            t.mesh.bounds = b;
            f.sharedMesh = t.mesh;
            targets.Add(t);

            // Görsel yarıçap: en çok köşeli mesh'in (pirinç) merkeze en uzak noktası.
            if (t.rest.Length > biggest)
            {
                biggest = t.rest.Length;
                float r = 0f;
                Matrix4x4 l = f.transform.localToWorldMatrix;
                Vector3 c0 = transform.position + VisualOffset;
                foreach (Vector3 v in t.rest) r = Mathf.Max(r, (l.MultiplyPoint3x4(v) - c0).magnitude);
                radius = Mathf.Max(0.05f, r);
            }
        }
    }

    // ------------------------------------------------------------------ temas

    void OnCollisionEnter(Collision c)
    {
        Collect(c);
        if (settings == null || c.contactCount == 0) return;

        Vector3 n = c.GetContact(0).normal;
        float speed = Mathf.Abs(Vector3.Dot(c.relativeVelocity, n));
        float amount = (speed - settings.impactThreshold) * settings.impactSquash;
        if (amount <= 0f) return;
        if (n.y < 0.5f) amount *= settings.wallSquashScale;
        Kick(n, Mathf.Min(amount, settings.maxSquash));
    }

    void OnCollisionStay(Collision c) => Collect(c);

    void Collect(Collision c)
    {
        for (int i = 0; i < c.contactCount; i++)
        {
            Vector3 n = c.GetContact(i).normal;
            // Destek normali: en çok yukarı bakan temas (yer). Yalnız duvar varsa o kullanılır.
            if (n.y > pendingBestY) { pendingBestY = n.y; pendingNormal = n; }
        }
        lastContactTime = Time.time;
    }

    /// <summary>Ezilme yayına, tepe değeri yaklaşık 'amount' olacak bir hız verir.</summary>
    void Kick(Vector3 normal, float amount)
    {
        float current = Mathf.Abs(squash);
        if (current < 0.02f) squashNormal = normal;
        else
        {
            if (Vector3.Dot(normal, squashNormal) < 0f) normal = -normal;
            squashNormal = (squashNormal * current + normal * amount).normalized;
        }
        float w = Mathf.Sqrt(settings.squashStiffness);
        float kick = amount * w / PeakFactor(settings.squashDamping);
        squashVel = Mathf.Max(squashVel, 0f) + kick;
    }

    /// <summary>Sönümlü yay: başlangıç hızı v0 için tepe yer değiştirmesi = v0 / ω * PeakFactor.</summary>
    static float PeakFactor(float zeta)
    {
        if (zeta >= 0.999f) return 0.3679f;
        float wd = Mathf.Sqrt(1f - zeta * zeta);
        return Mathf.Exp(-zeta / wd * Mathf.Atan2(wd, zeta));
    }

    // ------------------------------------------------------------------ her kare

    void LateUpdate()
    {
        if (settings == null) return;
        if (!initialized) Initialize();
        float dt = Time.deltaTime;
        if (dt <= 0f || targets.Count == 0) return;   // oyun duraklayınca şekil olduğu gibi kalır

        UpdateContact(dt);
        UpdateSprings(dt);
        Apply();
    }

    void UpdateContact(float dt)
    {
        bool touching = Time.time - lastContactTime <= Time.fixedDeltaTime * 2f + 0.01f;
        if (pendingBestY > float.NegativeInfinity)
        {
            supportNormal = contactWeight < 0.05f ? pendingNormal
                : Vector3.Slerp(supportNormal, pendingNormal, 1f - Mathf.Exp(-dt / 0.04f));
            pendingBestY = float.NegativeInfinity;
        }
        // Temas hızla kurulur, yavaşça bırakılır (hafif yapışkanlık).
        float tau = touching ? 0.03f : settings.releaseTime;
        contactWeight = Mathf.MoveTowards(contactWeight, touching ? 1f : 0f, dt / tau);
    }

    void UpdateSprings(float dt)
    {
        Vector3 v = rb.velocity;
        bool grounded = contactWeight > 0.5f;
        Vector3 along = v - Vector3.Project(v, supportNormal);   // yüzeye paralel hız

        Vector3 target = along * settings.rollStretch;
        if (!grounded) target = new Vector3(v.x, 0f, v.z) * settings.rollStretch + Vector3.up * (v.y * settings.airStretch);

        if (dashHold > 0f || (controller != null && controller.IsDashing))
        {
            Vector3 dir = new Vector3(v.x, 0f, v.z);
            if (dir.sqrMagnitude > 0.01f) target += dir.normalized * settings.dashStretch;
        }
        dashHold -= dt;
        target = Vector3.ClampMagnitude(target, settings.maxStretch);

        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / SubStep), 1, 8);
        float h = dt / steps;
        float ks = settings.stretchStiffness, cs = 2f * settings.stretchDamping * Mathf.Sqrt(ks);
        float kq = settings.squashStiffness, cq = 2f * settings.squashDamping * Mathf.Sqrt(kq);
        for (int i = 0; i < steps; i++)
        {
            stretchVel += ((target - stretch) * ks - stretchVel * cs) * h;
            stretch += stretchVel * h;
            squashVel += (-squash * kq - squashVel * cq) * h;
            squash += squashVel * h;
        }
        stretch = Vector3.ClampMagnitude(stretch, settings.maxStretch);
        squash = Mathf.Clamp(squash, -settings.maxSquash * 0.5f, settings.maxSquash);
    }

    /// <summary>Eksen boyunca f kadar ölçekler, dik yönlerde hacmi korur (det = 1).</summary>
    static Matrix4x4 AxisScale(Vector3 axis, float f)
    {
        float g = 1f / Mathf.Sqrt(f);
        Matrix4x4 m = Matrix4x4.identity;
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
                m[r, c] = (r == c ? g : 0f) + (f - g) * axis[r] * axis[c];
        return m;
    }

    void Apply()
    {
        Vector3 center = transform.position + VisualOffset;
        float speed = rb.velocity.magnitude;

        float flat = settings.contactFlatten * contactWeight * (1f - Mathf.Clamp01(FloatWeight)) *
                     Mathf.Lerp(1f, 0.4f, Mathf.Clamp01(speed * settings.flattenSpeedFalloff));
        float stretchAmount = stretch.magnitude;

        bool idle = flat < 1e-4f && stretchAmount < 1e-4f && Mathf.Abs(squash) < 1e-4f;
        if (idle)
        {
            foreach (Target t in targets) if (!t.atRest) Restore(t);
            return;
        }

        // Dünya uzayında: önce merkez etrafında uzama, sonra çarpma noktası etrafında ezilme,
        // sonra temas tarafına doğru küçük bir çökme; altta kalan köşeler yumuşakça yassılır.
        Matrix4x4 g = Matrix4x4.identity;
        if (stretchAmount > 1e-4f)
            g = Matrix4x4.Translate(center) * AxisScale(stretch / stretchAmount, 1f + stretchAmount) * Matrix4x4.Translate(-center);
        if (Mathf.Abs(squash) > 1e-4f)
        {
            Vector3 pivot = center - squashNormal * radius;
            g = Matrix4x4.Translate(pivot) * AxisScale(squashNormal, 1f - squash) * Matrix4x4.Translate(-pivot) * g;
        }
        Vector3 n = supportNormal;
        float sink = flat * radius;
        g = Matrix4x4.Translate(-n * sink) * g;
        Vector3 plane = center - n * radius;
        float band = settings.contactSoftness * radius;

        foreach (Target t in targets)
        {
            if (t.renderer == null || !t.renderer.enabled || !t.filter.gameObject.activeInHierarchy) continue;
            Transform tr = t.filter.transform;
            Matrix4x4 w2l = tr.worldToLocalMatrix;
            Matrix4x4 a = w2l * g * tr.localToWorldMatrix;
            Matrix4x4 normalMatrix = a.inverse.transpose;

            Vector3 nl = w2l.MultiplyVector(n);
            float toLocal = nl.magnitude;
            nl /= toLocal;
            Vector3 pl = w2l.MultiplyPoint3x4(plane);
            float b = band * toLocal;
            bool flatten = sink > 1e-5f;
            float bulge = settings.contactBulge, blend = settings.flattenNormalBlend;

            Vector3[] rest = t.rest, verts = t.verts, rn = t.restNormals, nn = t.normals;
            // Matris elemanları yerel değişkenlerde: köşe döngüsü her karede ~15 bin köşe işler.
            float a00 = a.m00, a01 = a.m01, a02 = a.m02, a03 = a.m03;
            float a10 = a.m10, a11 = a.m11, a12 = a.m12, a13 = a.m13;
            float a20 = a.m20, a21 = a.m21, a22 = a.m22, a23 = a.m23;
            float n00 = normalMatrix.m00, n01 = normalMatrix.m01, n02 = normalMatrix.m02;
            float n10 = normalMatrix.m10, n11 = normalMatrix.m11, n12 = normalMatrix.m12;
            float n20 = normalMatrix.m20, n21 = normalMatrix.m21, n22 = normalMatrix.m22;
            float nx = nl.x, ny = nl.y, nz = nl.z, px = pl.x, py = pl.y, pz = pl.z;
            float planeD = px * nx + py * ny + pz * nz, invB = 1f / b;
            bool hasNormals = nn != null;

            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 r = rest[i];
                float qx = a00 * r.x + a01 * r.y + a02 * r.z + a03;
                float qy = a10 * r.x + a11 * r.y + a12 * r.z + a13;
                float qz = a20 * r.x + a21 * r.y + a22 * r.z + a23;
                float mx = 0f, my = 0f, mz = 0f;
                if (hasNormals)
                {
                    Vector3 o = rn[i];
                    mx = n00 * o.x + n01 * o.y + n02 * o.z;
                    my = n10 * o.x + n11 * o.y + n12 * o.z;
                    mz = n20 * o.x + n21 * o.y + n22 * o.z;
                }
                if (flatten)
                {
                    float e = planeD - (qx * nx + qy * ny + qz * nz);   // düzlemin ne kadar altında
                    if (e > -b)
                    {
                        // Yumuşak sınır: düzleme yaklaştıkça köşeler yukarı kayar, düzlemi aşmaz.
                        float push = e + b * Mathf.Exp(-(e + b) * invB);
                        qx += nx * push; qy += ny * push; qz += nz * push;
                        // Taşan hacim yanlara: düzlem içindeki dışa doğru yön.
                        float sx = qx - px, sy = qy - py, sz = qz - pz;
                        float along = sx * nx + sy * ny + sz * nz;
                        sx -= nx * along; sy -= ny * along; sz -= nz * along;
                        float sm = Mathf.Sqrt(sx * sx + sy * sy + sz * sz);
                        if (sm > 1e-5f)
                        {
                            float k = push * bulge / sm;
                            qx += sx * k; qy += sy * k; qz += sz * k;
                        }
                        if (hasNormals)
                        {
                            float inv = 1f / Mathf.Sqrt(mx * mx + my * my + mz * mz + 1e-12f);
                            float w = Mathf.Clamp01(push * invB) * blend;
                            mx = mx * inv + (nx - mx * inv) * w;
                            my = my * inv + (ny - my * inv) * w;
                            mz = mz * inv + (nz - mz * inv) * w;
                        }
                    }
                }
                verts[i] = new Vector3(qx, qy, qz);
                if (hasNormals)
                {
                    float inv = 1f / Mathf.Sqrt(mx * mx + my * my + mz * mz + 1e-12f);
                    nn[i] = new Vector3(mx * inv, my * inv, mz * inv);
                }
            }
            t.mesh.SetVertices(verts);
            if (nn != null) t.mesh.SetNormals(nn);
            t.atRest = false;
        }
    }

    void Restore(Target t)
    {
        t.mesh.SetVertices(t.rest);
        if (t.restNormals != null) t.mesh.SetNormals(t.restNormals);
        t.atRest = true;
    }
}
