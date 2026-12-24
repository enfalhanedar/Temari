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
/// Pirinç kütlesi modu (SoftBodySettings.riceMass, varsayılan kapalı): elipsoid ezilme yerine temas noktasında yerel
/// sıkışma (üst siluet yuvarlak kalır), kalıcı alt sıkışma, tane tane yassılma/yayılma ve gecikmeli toparlanma,
/// organik uzama. Malzemeler aynı yumuşak alanla deforme edildiği için yüzeyde kalır.
/// Pirinç kafesi v2 (riceMass + riceLattice; TemariSoftBodyLattice.cs): global elipsoid ölçek yerine topa bağlı
/// 162 düğümlü viskoelastik kafes (yerel sıkışma, yanlara kütle yayılması, plastik hafıza, kalkışta yapışma).
/// riceLattice kapalıyken v1 pirinç yolu, riceMass kapalıyken orijinal yol çalışır.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public partial class TemariSoftBody : MonoBehaviour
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
        public float[] noise;   // pirinç kütlesi: topa sabit, yavaş değişen gürültü (-1..1)
        public bool excluded;   // SetExcluded kancası: deforme edilmez, dinlenme şeklinde kalır
    }

    // ------------------------------------------------------------------ pirinç kütlesi durumu
    struct Dent { public Vector3 normal; public float amount, goal; }
    const int MaxDents = 4;
    readonly Dent[] dents = new Dent[MaxDents];
    bool riceBuilt;
    Target riceTarget;
    int initialTargetCount;      // kurulumda toplanan parça sayısı (Register ile eklenenler bundan sonra)
    int[] grainOf;               // köşe -> tane (-1: çekirdek)
    Vector3[] grainRest;         // tane merkezi (mesh uzayı)
    Vector3[] grainNormal;       // tanenin sıkışma yönü (mesh uzayı)
    float[] grainState, grainLag;
    float grainMax;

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

    /// <summary>Tek karede işlenen en uzun süre (sahne yükleme takılmaları için güvenlik sınırı, ayar değildir).</summary>
    const float MaxStepSeconds = 0.05f;

    void OnDashed() => dashHold = 0.22f;

    void ResetState()
    {
        stretch = stretchVel = Vector3.zero;
        squash = squashVel = 0f;
        contactWeight = 0f;
        System.Array.Clear(dents, 0, dents.Length);
        if (grainState != null) System.Array.Clear(grainState, 0, grainState.Length);
        grainMax = 0f;
        ResetLattice();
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

        int biggest = 0, biggestPart = 0;
        MeshFilter radiusFilter = null, partFilter = null;
        Target radiusTarget = null, partTarget = null;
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

            // Görsel yarıçap: en çok köşeli mesh'in (pirinç) merkeze en uzak noktası. Malzeme parçaları (ToppingPart altı)
            // pirinçten daha çok köşeli olabilir (Challenge topping'leri): pirinç adayı varsa yalnız adaylar sayılır.
            bool topping = f.GetComponentsInParent<ToppingPart>(true).Length > 0;
            if (topping) { if (t.rest.Length > biggestPart) { biggestPart = t.rest.Length; partFilter = f; partTarget = t; } }
            else if (t.rest.Length > biggest) { biggest = t.rest.Length; radiusFilter = f; radiusTarget = t; }
        }
        initialTargetCount = targets.Count;
        if (radiusTarget == null) { radiusFilter = partFilter; radiusTarget = partTarget; }   // yalnız parça varsa eski davranış
        if (radiusTarget != null)
        {
            float r = 0f;
            Matrix4x4 l = radiusFilter.transform.localToWorldMatrix;
            Vector3 c0 = transform.position + VisualOffset;
            foreach (Vector3 v in radiusTarget.rest) r = Mathf.Max(r, (l.MultiplyPoint3x4(v) - c0).magnitude);
            radius = Mathf.Max(0.05f, r);
        }
    }

    /// <summary>
    /// İsteğe bağlı kanca (yalnız çağıranı etkiler; kimse çağırmazsa davranış aynıdır). Kurulumdan sonra bir parçanın
    /// dinlenme geometrisi değiştiğinde (Challenge topping'leri yeni bölgeye uyarlanınca) çağrılır: 'source' yeni dinlenme
    /// mesh'idir. Dinlenme köşeleri, normaller, gürültü ve kafes bağı yeniden okunur. Parçanın transform'u çağrı anında
    /// dinlenme pozunda olmalıdır. Pirinç parçası ve kurulumda olmayan parçalar desteklenmez (false döner; çağıran
    /// mesh'i kendisi atar). Kurulumdan önce false döner: Initialize atanmış mesh'i zaten okur.
    /// </summary>
    public bool Rebind(MeshFilter filter, Mesh source)
    {
        if (!initialized || filter == null || source == null || !source.isReadable) return false;
        Target t = null;
        for (int i = 0; i < targets.Count; i++) if (targets[i].filter == filter) { t = targets[i]; break; }
        if (t == null || t == riceTarget) return false;

        t.original = source;
        t.rest = source.vertices;
        Vector3[] rn = source.normals;
        t.restNormals = rn != null && rn.Length == t.rest.Length ? rn : null;
        if (t.verts.Length != t.rest.Length || t.mesh.vertexCount != t.rest.Length)
        {
            if (t.mesh != null) Destroy(t.mesh);
            t.mesh = Instantiate(source);
            t.mesh.name = source.name + " (Soft)";
            t.mesh.MarkDynamic();
            t.verts = new Vector3[t.rest.Length];
            t.normals = null;
        }
        if (t.restNormals != null && (t.normals == null || t.normals.Length != t.rest.Length)) t.normals = new Vector3[t.rest.Length];
        Bounds b = source.bounds;
        b.Expand(b.size.magnitude * 0.35f);
        t.mesh.bounds = b;
        t.mesh.SetVertices(t.rest);
        if (t.restNormals != null) t.mesh.SetNormals(t.restNormals);
        t.atRest = true;
        filter.sharedMesh = isActiveAndEnabled ? t.mesh : t.original;

        if (riceBuilt)
        {
            Matrix4x4 m = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            float inv = 1f / Mathf.Max(0.05f, radius);
            if (t.noise == null || t.noise.Length != t.rest.Length) t.noise = new float[t.rest.Length];
            for (int i = 0; i < t.rest.Length; i++) t.noise[i] = Noise(m.MultiplyPoint3x4(t.rest[i]) * inv);
        }
        RebindLatticeSkin(t);
        return true;
    }

    /// <summary>
    /// İsteğe bağlı kanca (kimse çağırmazsa davranış aynıdır). Bir parçayı köşe başına deformasyondan çıkarır ya da geri
    /// alır. Çıkarılan parça dinlenme şekline döner ve her karede atlanır (çağıran onu kendisi taşıyabilir, ör. Challenge
    /// topping'leri parça başına kafes izleme). Pirinç parçası çıkarılamaz. Kurulumdan önce ya da parça yoksa false.
    /// </summary>
    public bool SetExcluded(MeshFilter filter, bool excluded)
    {
        if (!initialized || filter == null) return false;
        for (int i = 0; i < targets.Count; i++)
        {
            Target t = targets[i];
            if (t.filter != filter) continue;
            if (t == riceTarget) return false;
            if (excluded && !t.atRest) Restore(t);
            t.excluded = excluded;
            return true;
        }
        return false;
    }

    /// <summary>
    /// İsteğe bağlı kanca (kimse çağırmazsa davranış aynıdır). Kurulumdan sonra oluşturulan bir parçayı (Challenge
    /// topping'i) köşe başına deformasyona ekler: dinlenme köşeleri, gürültü ve kafes bağı o anki transform'dan okunur
    /// (çağrı anında parça dinlenme pozunda olmalıdır). Zaten kayıtlıysa Rebind gibi davranır. Pirinç tespiti ve görsel
    /// yarıçap değişmez. Kurulumdan önce, mesh okunamıyorsa ya da parça yoksa false (kurulum parçayı zaten okur).
    /// </summary>
    public bool Register(MeshFilter filter)
    {
        if (!initialized || filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) return false;
        for (int i = 0; i < targets.Count; i++) if (targets[i].filter == filter) return Rebind(filter, targets[i].original);
        Mesh m = filter.sharedMesh;
        var t = new Target { filter = filter, renderer = filter.GetComponent<Renderer>(), original = m };
        t.mesh = Instantiate(m);
        t.mesh.name = m.name + " (Soft)";
        t.mesh.MarkDynamic();
        t.rest = m.vertices;
        t.restNormals = m.normals;
        if (t.restNormals == null || t.restNormals.Length != t.rest.Length) t.restNormals = null;
        t.verts = new Vector3[t.rest.Length];
        t.normals = t.restNormals != null ? new Vector3[t.rest.Length] : null;
        Bounds b = m.bounds;
        b.Expand(b.size.magnitude * 0.35f);
        t.mesh.bounds = b;
        filter.sharedMesh = isActiveAndEnabled ? t.mesh : t.original;
        targets.Add(t);
        if (riceBuilt)
        {
            Matrix4x4 mb = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            float inv = 1f / Mathf.Max(0.05f, radius);
            t.noise = new float[t.rest.Length];
            for (int i = 0; i < t.rest.Length; i++) t.noise[i] = Noise(mb.MultiplyPoint3x4(t.rest[i]) * inv);
        }
        RebindLatticeSkin(t);
        return true;
    }

    /// <summary>
    /// Kanca (salt okunur): parçanın dinlenme köşelerini (mesh uzayı) verir. Yumuşak gövde mesh'i kopyasıyla değiştirdiği için
    /// sharedMesh deforme olmuş olabilir. Kurulumdan önce ya da parça kayıtlı değilse false.
    /// </summary>
    public bool TryGetRestVertices(MeshFilter filter, List<Vector3> into)
    {
        if (!initialized || filter == null || into == null) return false;
        foreach (Target t in targets)
        {
            if (t.filter != filter) continue;
            into.Clear();
            into.AddRange(t.rest);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Kanca: Register ile eklenen bir parçayı çıkarır (orijinal mesh'e döner, kopya silinir). Kurulumdaki parçalar ve
    /// pirinç için false. Parça yok edilmeden önce çağrılmalıdır.
    /// </summary>
    public bool Unregister(MeshFilter filter)
    {
        if (!initialized || filter == null) return false;
        for (int i = 0; i < targets.Count; i++)
        {
            Target t = targets[i];
            if (t.filter != filter) continue;
            if (t == riceTarget || i < initialTargetCount) return false;
            filter.sharedMesh = t.original;
            if (t.mesh != null) { if (Application.isPlaying) Destroy(t.mesh); else DestroyImmediate(t.mesh); }
            skins.Remove(t);
            targets.RemoveAt(i);
            return true;
        }
        return false;
    }

    /// <summary>Kanca: yumuşak gövde kuruldu mu (parçalar toplandı). Rebind ve SetExcluded yalnız bundan sonra çalışır.</summary>
    public bool IsInitialized => initialized;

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
        amount = Mathf.Min(amount, settings.maxSquash);
        if (settings.riceMass && settings.riceLattice) return;   // v2: çarpma, hız değişiminden ve temas düzlemlerinden okunur
        if (settings.riceMass)
        {
            // Sıkışma ekseni temas normalinden çarpma yönüne doğru döner.
            Vector3 dir = n;
            Vector3 rv = c.relativeVelocity;
            if (rv.sqrMagnitude > 0.01f)
            {
                rv.Normalize();
                if (Vector3.Dot(rv, n) < 0f) rv = -rv;
                dir = Vector3.Slerp(n, rv, settings.impactDirectionBlend).normalized;
            }
            AddDent(dir, amount);
            return;
        }
        Kick(n, amount);
    }

    /// <summary>Pirinç kütlesi: çarpma yönündeki yerel sıkışmaya ekler (yakın yönler birleşir).</summary>
    void AddDent(Vector3 normal, float amount)
    {
        int slot = -1;
        float best = 0.8f;
        for (int i = 0; i < MaxDents; i++)
        {
            if (dents[i].amount + dents[i].goal < 1e-4f) continue;
            float d = Vector3.Dot(dents[i].normal, normal);
            if (d > best) { best = d; slot = i; }
        }
        if (slot >= 0)
        {
            Dent e = dents[slot];
            float w = Mathf.Max(e.amount, 1e-4f);
            e.normal = (e.normal * w + normal * amount).normalized;
            e.goal = Mathf.Max(e.goal, Mathf.Max(e.amount, amount));
            dents[slot] = e;
            return;
        }
        slot = 0;
        for (int i = 1; i < MaxDents; i++) if (dents[i].amount + dents[i].goal < dents[slot].amount + dents[slot].goal) slot = i;
        dents[slot] = new Dent { normal = normal, amount = 0f, goal = amount };
    }

    void UpdateDents(float dt)
    {
        float attack = 1f - Mathf.Exp(-dt / settings.impactAttackTime);
        float decay = Mathf.Exp(-dt / settings.impactRecoveryTime);
        for (int i = 0; i < MaxDents; i++)
        {
            Dent e = dents[i];
            if (e.goal > 0f)
            {
                e.amount += (e.goal - e.amount) * attack;
                if (e.amount >= e.goal * 0.92f) e.goal = 0f;   // tepeye ulaştı: salınımsız geri dönüş başlar
            }
            else
            {
                e.amount *= decay;
                if (e.amount < 1e-4f) e.amount = 0f;
            }
            dents[i] = e;
        }
    }

    void OnCollisionStay(Collision c) => Collect(c);

    void Collect(Collision c)
    {
        for (int i = 0; i < c.contactCount; i++)
        {
            Vector3 n = c.GetContact(i).normal;
            // Destek normali: en çok yukarı bakan temas (yer). Yalnız duvar varsa o kullanılır.
            if (n.y > pendingBestY) { pendingBestY = n.y; pendingNormal = n; }
            RecordContact(c.GetContact(i).point, n);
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
        // Sahne yükleme gibi takılma karelerinde (≈0.33 s) kafes tek adımda aşırı sıçramasın:
        // adım en fazla 1/20 s işlenir. 20 fps üstünde davranış aynıdır.
        Step(Mathf.Min(dt, MaxStepSeconds));
    }

    /// <summary>
    /// Oyun durdurulmadan hemen önce (ör. öğretici giriş kartı) görseli doğal dinlenme şekline getirir.
    /// Sahne yüklenirken uzun karelerle yere inen topun deformasyonu donmuş kalmasın diye: durum sıfırlanır,
    /// yerdeyse hız sıfırken settings.settleSeconds kadar dinlenme adımı işlenir, havadaysa katı küre gösterilir.
    /// Oyun sırasındaki deformasyon değerleri değişmez.
    /// </summary>
    public void SettleToRest()
    {
        if (settings == null || !isActiveAndEnabled) return;
        if (!initialized) Initialize();
        if (targets.Count == 0) return;
        bool grounded = contactWeight > 0.5f || Time.time - lastContactTime <= Time.fixedDeltaTime * 2f + 0.01f;
        ResetState();
        const float h = 1f / 60f;
        if (grounded) contactWeight = 1f;
        int steps = grounded && rb.velocity.sqrMagnitude < 0.25f ? Mathf.CeilToInt(settings.settleSeconds / h) : 0;
        for (int i = 0; i < steps; i++) Step(h);
        if (steps == 0) Step(1e-4f);   // katı küre: sıfırlanmış durumla mesh yeniden yazılır
    }

    void Step(float dt)
    {
        UpdateContact(dt);
        UpdateSprings(dt);
        if (settings.riceMass && settings.riceLattice)
        {
            if (!riceBuilt) BuildRice();
            ApplyLattice(dt);
        }
        else if (settings.riceMass)
        {
            if (!riceBuilt) BuildRice();
            UpdateDents(dt);
            ApplyRice(dt);
        }
        else Apply();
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
            if (t.excluded || t.renderer == null || !t.renderer.enabled || !t.filter.gameObject.activeInHierarchy) continue;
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

    // ------------------------------------------------------------------ pirinç kütlesi

    /// <summary>Taneleri (bağlı köşe adaları) ve her parça için topa sabit gürültüyü bir kez hazırlar.</summary>
    void BuildRice()
    {
        riceBuilt = true;
        foreach (Target t in targets)
        {
            if (t.original.subMeshCount < 2 || t.filter.GetComponentInParent<ToppingPart>() != null) continue;
            if (riceTarget == null || t.rest.Length > riceTarget.rest.Length) riceTarget = t;
        }
        if (riceTarget != null) BuildGrains(riceTarget);

        // Gürültü topun kendi uzayında hesaplanır: top döndükçe desen yüzeyle birlikte döner.
        Matrix4x4 toBall = transform.worldToLocalMatrix;
        float inv = 1f / Mathf.Max(0.05f, radius);
        foreach (Target t in targets)
        {
            Matrix4x4 m = toBall * t.filter.transform.localToWorldMatrix;
            t.noise = new float[t.rest.Length];
            for (int i = 0; i < t.rest.Length; i++)
            {
                // Tane köşeleri tanenin merkezini kullanır: tane bütün halinde kayar, aralık açılmaz.
                Vector3 p = t == riceTarget && grainOf[i] >= 0 ? grainRest[grainOf[i]] : t.rest[i];
                t.noise[i] = Noise(m.MultiplyPoint3x4(p) * inv);
            }
        }
    }

    static float Noise(Vector3 q)
    {
        // Düşük frekanslı, sürekli: komşu taneler benzer değer alır (topaklı ama kopuksuz).
        float a = Mathf.Sin(q.x * 2.7f + 1.3f) * Mathf.Sin(q.y * 3.1f + 0.7f);
        float b = Mathf.Sin(q.z * 2.3f + 2.1f) * Mathf.Sin((q.x + q.y) * 1.9f + 0.4f);
        return (a + b) * 0.5f;
    }

    void BuildGrains(Target t)
    {
        // Alt mesh 0 pirincin çekirdeğidir (tane değil); diğer alt mesh'lerdeki bağlı adalar tanedir.
        grainOf = RiceGrainGroups.Build(t.original, t.rest, RiceGrainGroups.CoreMode.ExcludeSubmesh0, out grainRest);
        int n = grainRest.Length;
        grainNormal = new Vector3[n];
        grainState = new float[n];
        grainLag = new float[n];
        var random = new System.Random(5113);
        for (int g = 0; g < n; g++)
        {
            grainNormal[g] = grainRest[g].sqrMagnitude > 1e-8f ? grainRest[g].normalized : Vector3.up;
            grainLag[g] = (float)random.NextDouble();
        }
    }

    /// <summary>0..1: temas noktasından (h = 1) yukarı doğru azalan yerel ağırlık.</summary>
    static float Reach(float h, float h0, float invSpan, float power)
    {
        float w = (h - h0) * invSpan;
        if (w <= 0f) return 0f;
        if (w >= 1f) return 1f;
        return Mathf.Pow(w, power);
    }

    /// <summary>Her tanenin sıkışma hedefi: hızlı yassılır, kendi gecikmesiyle yavaşça toparlanır.</summary>
    void UpdateGrains(float dt, Vector3 center, Vector3 support, float flat, float h0, float invSpan)
    {
        grainMax = 0f;
        if (riceTarget == null || grainState == null) return;
        Transform tr = riceTarget.filter.transform;
        Matrix4x4 l2w = tr.localToWorldMatrix, w2l = tr.worldToLocalMatrix;
        float invR = 1f / radius, power = settings.compressionFalloff, response = settings.grainResponse;
        float attack = 1f - Mathf.Exp(-dt / 0.025f);
        float baseRecovery = settings.grainRecoveryTime, jitter = settings.grainRecoveryJitter;

        for (int g = 0; g < grainState.Length; g++)
        {
            Vector3 p = l2w.MultiplyPoint3x4(grainRest[g]) - center;
            float c = 0f;
            Vector3 dir = Vector3.zero;
            if (flat > 1e-4f)
            {
                float w = Reach(-Vector3.Dot(p, support) * invR, h0, invSpan, power) * flat;
                c += w; dir += support * w;
            }
            for (int k = 0; k < MaxDents; k++)
            {
                if (dents[k].amount <= 1e-4f) continue;
                float w = Reach(-Vector3.Dot(p, dents[k].normal) * invR, h0, invSpan, power) * dents[k].amount;
                c += w; dir += dents[k].normal * w;
            }
            float target = Mathf.Clamp01(c * response);
            float s = grainState[g];
            if (target > s)
            {
                s += (target - s) * attack;
                if (dir.sqrMagnitude > 1e-10f) grainNormal[g] = w2l.MultiplyVector(dir).normalized;
            }
            else if (s > 0f)
            {
                // Toparlanma: sıkışma yönü mesh'e bağlı kalır; top dönerken ezik taneler yukarı taşınıp yavaşça açılır.
                float tau = baseRecovery * (1f + jitter * grainLag[g]);
                s = target + (s - target) * Mathf.Exp(-dt / tau);
                if (s < 1e-3f) s = 0f;
            }
            grainState[g] = s;
            if (s > grainMax) grainMax = s;
        }
    }

    void ApplyRice(float dt)
    {
        Vector3 center = transform.position + VisualOffset;
        float speed = rb.velocity.magnitude;
        float support = contactWeight * (1f - Mathf.Clamp01(FloatWeight));
        // Kalıcı alt sıkışma hızdan bağımsızdır; eski yassılma hızla azalmaya devam eder.
        float flat = (settings.contactFlatten * Mathf.Lerp(1f, 0.4f, Mathf.Clamp01(speed * settings.flattenSpeedFalloff)) +
                      settings.restCompression) * support;
        float stretchAmount = stretch.magnitude;
        Vector3 n = supportNormal;

        float reach = settings.compressionReach;
        float h0 = 1f - 2f * reach, invSpan = 1f / (2f * reach), power = settings.compressionFalloff;
        UpdateGrains(dt, center, n, flat, h0, invSpan);

        bool anyDent = false;
        for (int k = 0; k < MaxDents; k++) if (dents[k].amount > 1e-4f) anyDent = true;
        if (flat < 1e-4f && stretchAmount < 1e-4f && !anyDent && grainMax < 1e-3f)
        {
            foreach (Target t in targets) if (!t.atRest) Restore(t);
            return;
        }

        float sink = flat * radius;
        Vector3 plane = center - n * radius;
        float band = settings.contactSoftness * radius;
        Vector3 axis = stretchAmount > 1e-4f ? stretch / stretchAmount : Vector3.up;
        float asym = settings.stretchAsymmetry, organic = settings.organicStretch;
        float perp = 1f / Mathf.Sqrt(1f + stretchAmount);
        float spread = settings.localSpread, bulge = settings.contactBulge, blend = settings.flattenNormalBlend;
        float gSquash = settings.grainSquash, gSpread = settings.grainSpread;
        Matrix4x4 stretchMatrix = stretchAmount > 1e-4f ? AxisScale(axis, 1f + stretchAmount) : Matrix4x4.identity;

        var dn = new Vector3[MaxDents];
        var da = new float[MaxDents];

        foreach (Target t in targets)
        {
            if (t.excluded || t.renderer == null || !t.renderer.enabled || !t.filter.gameObject.activeInHierarchy) continue;
            Transform tr = t.filter.transform;
            Matrix4x4 w2l = tr.worldToLocalMatrix, l2w = tr.localToWorldMatrix;
            Vector3 nl = w2l.MultiplyVector(n);
            float toLocal = nl.magnitude;
            nl /= toLocal;
            float R = radius * toLocal, invR = 1f / R;
            Vector3 c0 = w2l.MultiplyPoint3x4(center);              // deformasyon merkezi
            Vector3 cl = w2l.MultiplyPoint3x4(center - n * sink);   // ağırlıkla çökmüş merkez
            Vector3 al = w2l.MultiplyVector(axis).normalized;
            Vector3 pl = w2l.MultiplyPoint3x4(plane);
            float b = band * toLocal, invB = 1f / b;
            float planeD = Vector3.Dot(pl, nl);
            bool flatten = sink > 1e-5f;

            int dc = 0;
            for (int k = 0; k < MaxDents; k++)
            {
                if (dents[k].amount <= 1e-4f) continue;
                dn[dc] = w2l.MultiplyVector(dents[k].normal).normalized;
                da[dc] = dents[k].amount * R;
                dc++;
            }

            // Normaller için yaklaşık dönüşüm: ortalama uzama (tane ve temas düzeltmeleri ayrıca uygulanır).
            Matrix4x4 nm = (w2l * stretchMatrix * l2w).inverse.transpose;
            bool grains = t == riceTarget && grainOf != null && grainMax >= 1e-3f;
            bool doStretch = stretchAmount > 1e-4f;

            Vector3[] rest = t.rest, verts = t.verts, rn = t.restNormals, nn = t.normals;
            float[] noise = t.noise;
            bool hasNormals = nn != null;

            // Sıcak döngü (~15 bin köşe/kare): Vector3 operatörleri yerine yerel float'lar.
            float c0x = c0.x, c0y = c0.y, c0z = c0.z, clx = cl.x, cly = cl.y, clz = cl.z;
            float ax = al.x, ay = al.y, az = al.z;
            float n00 = nm.m00, n01 = nm.m01, n02 = nm.m02, n10 = nm.m10, n11 = nm.m11, n12 = nm.m12, n20 = nm.m20, n21 = nm.m21, n22 = nm.m22;
            float spreadInvR = spread * invR;

            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 r = rest[i];
                float rx = r.x, ry = r.y, rz = r.z, ox = 0f, oy = 0f, oz = 0f;
                if (hasNormals) { Vector3 o = rn[i]; ox = o.x; oy = o.y; oz = o.z; }

                // 1) Tane: sıkışma yönünde yassılır, yüzey boyunca yayılır (tane merkezi yerinde kalır).
                if (grains)
                {
                    int g = grainOf[i];
                    if (g >= 0)
                    {
                        float s = grainState[g];
                        if (s > 1e-3f)
                        {
                            Vector3 gn = grainNormal[g], gc = grainRest[g];
                            float gx = gn.x, gy = gn.y, gz = gn.z;
                            float dx = rx - gc.x, dy = ry - gc.y, dz = rz - gc.z;
                            float dd = dx * gx + dy * gy + dz * gz;
                            float sq = -dd * s * gSquash, sp = s * gSpread;
                            rx = gc.x + dx + gx * sq + (dx - gx * dd) * sp;
                            ry = gc.y + dy + gy * sq + (dy - gy * dd) * sp;
                            rz = gc.z + dz + gz * sq + (dz - gz * dd) * sp;
                            if (hasNormals)
                            {
                                float on = ox * gx + oy * gy + oz * gz;
                                float ti = 1f / (1f + sp), ni = on / (1f - s * gSquash);
                                ox = (ox - gx * on) * ti + gx * ni;
                                oy = (oy - gy * on) * ti + gy * ni;
                                oz = (oz - gz * on) * ti + gz * ni;
                            }
                        }
                    }
                }

                float px = rx - c0x, py = ry - c0y, pz = rz - c0z;

                // 2) Organik uzama: ön taraf daha çok, yüzey boyunca düzensiz; dik yönlerde hacim korunur.
                if (doStretch)
                {
                    float along = px * ax + py * ay + pz * az;
                    float proj = along * invR;
                    if (proj > 1f) proj = 1f; else if (proj < -1f) proj = -1f;
                    float fa = 1f + stretchAmount * (1f + asym * proj) * (1f + organic * noise[i]);
                    float ka = along * fa - along * perp;
                    px = px * perp + ax * ka;
                    py = py * perp + ay * ka;
                    pz = pz * perp + az * ka;
                }

                // 3) Yerel sıkışma: temas tarafı yerinde kalır, kütle temasa doğru çöker ve yanlara yayılır;
                //    üst taraf bütün halinde kayar, yuvarlak siluet bozulmaz.
                for (int k = 0; k < dc; k++)
                {
                    Vector3 dk = dn[k];
                    float kx = dk.x, ky = dk.y, kz = dk.z;
                    float pd = px * kx + py * ky + pz * kz;
                    float w = Reach(-pd * invR, h0, invSpan, power);
                    float shift = da[k] * (1f - w);
                    px -= kx * shift; py -= ky * shift; pz -= kz * shift;
                    if (w > 0f)
                    {
                        float pd2 = pd - shift;
                        float f = da[k] * spreadInvR * w;
                        px += (px - kx * pd2) * f; py += (py - ky * pd2) * f; pz += (pz - kz * pd2) * f;
                    }
                }

                float qx = clx + px, qy = cly + py, qz = clz + pz;
                float mx = 0f, my = 0f, mz = 0f;
                if (hasNormals)
                {
                    mx = n00 * ox + n01 * oy + n02 * oz;
                    my = n10 * ox + n11 * oy + n12 * oz;
                    mz = n20 * ox + n21 * oy + n22 * oz;
                }

                // 4) Yer düzlemi: alt taraf yumuşakça yassılır, zemine girmez (orijinal temas yassılması).
                if (flatten)
                {
                    float e = planeD - (qx * nl.x + qy * nl.y + qz * nl.z);
                    if (e > -b)
                    {
                        float push = e + b * Mathf.Exp(-(e + b) * invB);
                        qx += nl.x * push; qy += nl.y * push; qz += nl.z * push;
                        float sx = qx - pl.x, sy = qy - pl.y, sz = qz - pl.z;
                        float a2 = sx * nl.x + sy * nl.y + sz * nl.z;
                        sx -= nl.x * a2; sy -= nl.y * a2; sz -= nl.z * a2;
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
                            mx = mx * inv + (nl.x - mx * inv) * w;
                            my = my * inv + (nl.y - my * inv) * w;
                            mz = mz * inv + (nl.z - mz * inv) * w;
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
