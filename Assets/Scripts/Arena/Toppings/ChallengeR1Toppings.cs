using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// SE417 Challenge: R1 topping kompozisyonlarını Temari'de gösterir (deneysel; ToppingLayoutSettings.r1 atanınca
/// ChallengeManager ekler, sahnede bileşen yoktur).
/// - Kompozisyon kökleri pirinç merkezinde ve R1 ölçeğinde (pirinç yarıçapı = 1) kurulur; iç ofsetler korunur, geometri
///   değiştirilmez. Birden fazla şerit tek eşleşen birleşik kökle (EQ_*) gösterilir.
/// - Yerleşim ToppingR1Layout'tur (Aşama 6+): beş bölge, katman eşleri, ortak açısal ölçek. Kökler yalnız pirinç merkezi
///   etrafında döner, küçülür ya da dışa kalkar; poz değişince kök yeniden yerleşir ve bağları yeniden kurulur.
/// - Sonuç yalnız toplanan kümeye bağlıdır (sıra ve tekrar değiştirmez). Puan bu bileşenin işi değildir.
/// - Deformasyon ToppingR1Set.deformMode ile seçilir; onaylı mimari D2 (SparseGpu) + temas sıkıştırmasıdır.
/// Collider, Rigidbody, hareket, kamera ve top boyutu değişmez.
/// </summary>
[DefaultExecutionOrder(100)]   // TemariSoftBody.LateUpdate'ten sonra: katı parçalar o karenin kafesini okur
[DisallowMultipleComponent]
public class ChallengeR1Toppings : MonoBehaviour
{
    public sealed class Piece
    {
        public MeshFilter filter;
        public Transform tr;
        public bool perVertex;          // A ya da C'de geniş parça: TemariSoftBody.Register
        public bool registered, bound;
        public float halfAngle;         // parçanın merkezinden en geniş açısal uzanımı (derece)
        public Vector3 restLocalPos;
        public Quaternion restLocalRot;
        public readonly Vector3[] anchors = new Vector3[3];   // top uzayı (TemariSoftBody transform'u)
        public int[] idx;
        public float[] w;
        // Seyrek kontrol noktaları (D1, D2)
        public bool sparse, gpu;
        public ToppingSparseBinding binding;
        public Renderer renderer;
        public int[] cIdx;
        public float[] cW;
        public readonly Vector4[] ctrl = new Vector4[ToppingSparseBinding.MaxControls];   // mesh uzayı kaymalar
        public Vector3[] lastWorld;
        public float[] thick;   // kontrol noktasının pirinç yüzeyinin üstündeki dinlenme kalınlığı (m, dünya)
        public Mesh dynamicMesh;
        public Vector3[] dynamicVerts;
        public MaterialPropertyBlock block;
        public bool cpuDirty = true;
    }

    public sealed class Shown
    {
        public string key;
        public GameObject root;
        /// <summary>Gösterilen varyant ya da birleşim prefab'ı (şablon yerleşimi varyantı değiştirirse kök yeniden kurulur).</summary>
        public GameObject prefab;
        public ToppingR1Pose pose;
        public readonly List<Piece> pieces = new List<Piece>();
    }

    public struct Timing
    {
        public int count;
        public double lastMs, maxMs, totalMs;
        public long lastBytes, maxBytes;
        public void Add(double ms, long bytes)
        {
            count++; lastMs = ms; totalMs += ms; if (ms > maxMs) maxMs = ms;
            lastBytes = bytes; if (bytes > maxBytes) maxBytes = bytes;
        }
        public override string ToString() => count == 0 ? "—" : $"n={count} last {lastMs:0.000} ms, max {maxMs:0.000} ms, avg {totalMs / count:0.000} ms, max {maxBytes} B";
    }

    ToppingR1Set set;
    TemariSoftBody softBody;
    Transform dish;
    MeshFilter rice;
    Vector3 riceCenterDish;
    float riceRadiusDish;
    bool initialized, subscribed;
    ToppingDeformMode? modeOverride;

    readonly SortedSet<string> collected = new SortedSet<string>(System.StringComparer.Ordinal);
    readonly Dictionary<string, Shown> shown = new Dictionary<string, Shown>();
    readonly List<Shown> shownList = new List<Shown>();
    readonly List<string> desiredKeys = new List<string>();
    readonly Dictionary<string, GameObject> desired = new Dictionary<string, GameObject>();
    readonly List<string> wraps = new List<string>();
    readonly List<Vector3> tmp = new List<Vector3>();
    readonly Dictionary<string, ToppingR1Pose> poses = new Dictionary<string, ToppingR1Pose>();
    readonly Dictionary<string, int> chosenVariants = new Dictionary<string, int>();
    readonly List<ToppingR1Layout.Item> layoutItems = new List<ToppingR1Layout.Item>();
    static readonly Dictionary<GameObject, ToppingR1Footprint> footprints = new Dictionary<GameObject, ToppingR1Footprint>();
    static float footprintPercentile = -1f;
    readonly Stopwatch watch = new Stopwatch();

    static readonly Dictionary<Mesh, ToppingSparseBinding> sparseCache = new Dictionary<Mesh, ToppingSparseBinding>();
    static readonly int CtrlId = Shader.PropertyToID("_TCtrl");
    static readonly int PlaneId0 = Shader.PropertyToID("_TContactPlane0"), PlaneId1 = Shader.PropertyToID("_TContactPlane1"),
        BallId = Shader.PropertyToID("_TContactBall"), ContactParamsId = Shader.PropertyToID("_TContactParams");
    readonly Vector3[] planeP = new Vector3[8], planeN = new Vector3[8];
    int planeCount;
    float planeBand;
    Vector3 ballCentre;
    float riceRadiusWorld, keepNow;
    /// <summary>Yalnız ölçüm: korunacak kalınlık oranını asset'e yazmadan değiştirir (null = asset).</summary>
    public float? KeepThicknessOverride { get; set; }
    readonly List<Material> matBuf = new List<Material>();

    public ToppingR1Set Set => set;
    public bool Initialized => initialized;
    public Transform Dish => dish;
    public MeshFilter Rice => rice;
    public float RiceRadiusDish => riceRadiusDish;
    public Vector3 RiceCenterDish => riceCenterDish;
    public ToppingDeformMode Mode => modeOverride ?? (set != null ? set.deformMode : ToppingDeformMode.PerVertex);
    public IReadOnlyList<Shown> Visible => shownList;
    public IReadOnlyCollection<string> CollectedKeys => collected;
    /// <summary>Son yerleşim: anahtar başına poz (birleşik şerit kökü dahil).</summary>
    public IReadOnlyDictionary<string, ToppingR1Pose> Poses => poses;
    /// <summary>Son yerleşimin özeti (ölçek, enlemler, en kötü açısal pay).</summary>
    public ToppingR1Layout.Report LastLayout { get; private set; }
    /// <summary>Yerleşim hesabı + görünenlerin yeniden yerleştirilmesi, toplama başına.</summary>
    public Timing LayoutTiming;
    /// <summary>Bir kompozisyonun kurulması (Instantiate + bağlama), toplama başına.</summary>
    public Timing ShowTiming;
    /// <summary>Katı parçaların son karedeki güncellemesi (ms).</summary>
    public double LastRigidMs { get; private set; }
    /// <summary>Seyrek parçaların son karedeki güncellemesi (kontrol noktaları + D1 köşe yazımı; ms).</summary>
    public double LastSparseMs { get; private set; }
    /// <summary>Son karede D1'in yeniden yüklediği mesh sayısı.</summary>
    public int LastCpuUploads { get; private set; }
    /// <summary>Yalnız ölçüm: temas sıkıştırmasını asset'e yazmadan açar ya da kapatır (null = asset).</summary>
    public bool? CompressionOverride { get; set; }

    /// <summary>Yalnız ölçüm ve test: kaynak mesh başına seyrek bağ önbelleğini boşaltır (ilk toplama maliyeti için).</summary>
    public static void ClearSparseCache()
    {
        foreach (ToppingSparseBinding b in sparseCache.Values) b.Release();
        sparseCache.Clear();
    }

    /// <summary>İsteğe bağlı ısınma: verilen prefab'lardaki mesh'lerin seyrek bağını önceden kurar (toplama anı maliyetini düşürür).</summary>
    public static void PrewarmSparse(IEnumerable<GameObject> prefabs, int controls, bool gpu)
    {
        foreach (GameObject go in prefabs)
        {
            if (go == null) continue;
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                ToppingSparseBinding b = Binding(mf.sharedMesh, controls);
                if (gpu) b.GpuMesh(mf.sharedMesh);
            }
        }
    }

    static ToppingSparseBinding Binding(Mesh source, int controls)
    {
        if (!sparseCache.TryGetValue(source, out ToppingSparseBinding b) || b.ControlCount != Mathf.Clamp(controls, 1, Mathf.Min(ToppingSparseBinding.MaxControls, source.vertexCount)))
        {
            b?.Release();
            b = new ToppingSparseBinding(source.vertices, controls);
            sparseCache[source] = b;
        }
        return b;
    }

    /// <summary>Prefab'ın açısal ayak izi (kök uzayı, R1 birimi; statik önbellek, Retry'da kalır).</summary>
    public static ToppingR1Footprint Footprint(GameObject prefab, float percentile)
    {
        if (!Mathf.Approximately(percentile, footprintPercentile)) { footprints.Clear(); footprintPercentile = percentile; }
        if (!footprints.TryGetValue(prefab, out ToppingR1Footprint f)) { f = ToppingR1Footprint.FromPrefab(prefab, percentile); footprints[prefab] = f; }
        return f;
    }

    public void Bind(ToppingR1Set r1)
    {
        set = r1;
        if (TryGetComponent(out TemariToppings toppings)) toppings.ShowOnCollect = false;
    }

    void Awake()
    {
        softBody = GetComponent<TemariSoftBody>();
        if (TryGetComponent(out TemariToppings toppings)) toppings.ShowOnCollect = false;
    }

    void Start()
    {
        Subscribe();
        Prewarm();
    }

    /// <summary>Son ön ısıtmanın süresi (ms; arena yüklenirken). Bağlar statik önbellekte kalır: Retry'da yeniden kurulmaz.</summary>
    public double LastPrewarmMs { get; private set; }

    /// <summary>
    /// Seyrek modlarda (D1, D2) bütün varyant ve birleşim prefab'larının mesh bağlarını arena yüklenirken kurar;
    /// böylece ilk toplamada bağ kurulmaz (takılma olmaz). Kaynak mesh'ler değişmez.
    /// </summary>
    public void Prewarm()
    {
        if (set == null) return;
        ToppingDeformMode mode = Mode;
        var prefabs = new HashSet<GameObject>();
        foreach (ToppingR1Entry e in set.entries)
            if (e != null && e.variants != null) foreach (GameObject g in e.variants) if (g != null) prefabs.Add(g);
        foreach (ToppingR1Join j in set.joins) if (j != null && j.prefab != null) prefabs.Add(j.prefab);
        watch.Restart();
        // Yerleşim ayak izleri her modda; seyrek bağlar yalnız D1/D2'de.
        foreach (GameObject g in prefabs) Footprint(g, set.footprintPercentile);
        if (mode == ToppingDeformMode.SparseCpu || mode == ToppingDeformMode.SparseGpu)
            PrewarmSparse(prefabs, set.controlPoints, mode == ToppingDeformMode.SparseGpu);
        watch.Stop();
        LastPrewarmMs = watch.Elapsed.TotalMilliseconds;
    }

    void Subscribe()
    {
        if (subscribed || OrderManager.Instance == null) return;
        subscribed = true;
        OrderManager.Instance.IngredientCollected += OnIngredientCollected;
    }

    void OnDestroy()
    {
        if (subscribed && OrderManager.Instance != null) OrderManager.Instance.IngredientCollected -= OnIngredientCollected;
    }

    bool TryInitialize()
    {
        if (initialized) return true;
        if (set == null) return false;
        Transform anchor = transform.Find("ToppingAnchor");
        if (anchor == null || anchor.childCount == 0) return false;   // TemariToppings henüz kurmadı
        dish = anchor.GetChild(0);
        foreach (MeshFilter mf in dish.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh m = mf.sharedMesh;
            if (m == null || mf.GetComponentInParent<ToppingPart>() != null) continue;
            if (rice == null || m.vertexCount > rice.sharedMesh.vertexCount) rice = mf;
        }
        if (rice == null) { Debug.LogWarning("ChallengeR1Toppings: yemek modelinde pirinç mesh'i yok.", this); enabled = false; return false; }

        // Yumuşak gövde pirinci deforme kopyasıyla değiştirmiş olabilir: dinlenme köşeleri ondan okunur.
        Mesh rm = rice.sharedMesh;
        if (!rm.isReadable) { Debug.LogWarning("ChallengeR1Toppings: pirinç mesh'i okunamıyor.", this); enabled = false; return false; }
        if (softBody == null || !softBody.TryGetRestVertices(rice, tmp)) rm.GetVertices(tmp);
        Matrix4x4 toDish = dish.worldToLocalMatrix * rice.transform.localToWorldMatrix;
        Vector3 c = Vector3.zero;
        for (int i = 0; i < tmp.Count; i++) { tmp[i] = toDish.MultiplyPoint3x4(tmp[i]); c += tmp[i]; }
        // Merkez: TemariToppings modeli top merkezine koyar; köşe ortalaması tane dağılımından kayabileceği için top merkezi kullanılır.
        riceCenterDish = dish.InverseTransformPoint(transform.position + (softBody != null ? softBody.VisualOffset : Vector3.zero));
        var radii = new float[tmp.Count];
        for (int i = 0; i < tmp.Count; i++) radii[i] = (tmp[i] - riceCenterDish).magnitude;
        System.Array.Sort(radii);
        riceRadiusDish = radii.Length > 0 ? radii[Mathf.Clamp(Mathf.RoundToInt(set.riceRadiusPercentile * (radii.Length - 1)), 0, radii.Length - 1)] : 1f;
        tmp.Clear();
        initialized = true;

        OrderManager order = OrderManager.Instance;
        if (order != null)
            foreach (ToppingR1Entry e in set.entries)
                if (e != null && e.ingredient != null && order.Collected(e.ingredient) > 0) collected.Add(e.key);
        if (collected.Count > 0) Refresh();
        return true;
    }

    void OnIngredientCollected(Ingredient ingredient)
    {
        if (set == null) return;
        ToppingR1Entry e = set.Find(ingredient);
        if (e == null) return;
        if (!TryInitialize()) { collected.Add(e.key); return; }
        if (collected.Add(e.key)) Refresh();
    }

    /// <summary>Yalnız ön izleme ve test: toplanan kümeyi değiştirir (puan ve sipariş fişi değişmez).</summary>
    public void PreviewSet(IEnumerable<string> keys)
    {
        if (!TryInitialize()) return;
        collected.Clear();
        foreach (string k in keys) if (!string.IsNullOrEmpty(k) && set.Find(k) != null) collected.Add(k);
        Refresh();
    }

    /// <summary>Yalnız ön izleme ve test: deformasyon yolunu asset'e yazmadan değiştirir; görünenler yeniden kurulur.</summary>
    public void SetModeOverride(ToppingDeformMode? mode)
    {
        modeOverride = mode;
        if (!initialized) return;
        for (int i = shownList.Count - 1; i >= 0; i--) Hide(shownList[i]);
        Refresh();
    }

    // ------------------------------------------------------------------ yerleşim

    void Refresh()
    {
        desired.Clear();
        desiredKeys.Clear();
        wraps.Clear();
        int v = Mathf.Clamp(set.variantIndex, 0, 2);
        foreach (string k in collected)
        {
            ToppingR1Entry e = set.Find(k);
            if (e == null) continue;
            if (e.layer == ToppingR1Layer.Ribbon) { wraps.Add(k); continue; }
            GameObject p = Variant(e, v);
            if (p != null) { desired[k] = p; desiredKeys.Add(k); }
        }
        if (wraps.Count == 1)
        {
            GameObject p = Variant(set.Find(wraps[0]), v);
            if (p != null) { desired[wraps[0]] = p; desiredKeys.Add(wraps[0]); }
        }
        else if (wraps.Count > 1)
        {
            ToppingR1Join j = FindJoin(wraps);
            if (j != null && j.prefab != null) { desired[j.key] = j.prefab; desiredKeys.Add(j.key); }
            else
            {
                Debug.LogWarning("ChallengeR1Toppings: şerit kümesi için birleşik kök yok: " + string.Join(", ", wraps), this);
                foreach (string k in wraps) { GameObject p = Variant(set.Find(k), v); if (p != null) { desired[k] = p; desiredKeys.Add(k); } }
            }
        }

        long bytes0 = System.GC.GetTotalMemory(false);
        var lw = Stopwatch.StartNew();
        desiredKeys.Sort(System.StringComparer.Ordinal);
        layoutItems.Clear();
        bool templated = set.templates != null;
        foreach (string k in desiredKeys)
        {
            ToppingR1Entry e = set.Find(k);
            var item = new ToppingR1Layout.Item
            {
                key = k,
                layer = e != null ? e.layer : ToppingR1Layer.Ribbon,   // birleşik şerit kökü
                restsOn = e != null ? e.restsOn : null,
                fp = Footprint(desired[k], set.footprintPercentile),
            };
            if (templated)
            {
                if (e != null && e.layer != ToppingR1Layer.Ribbon && e.variants != null)
                {
                    item.variants = new ToppingR1Footprint[e.variants.Length];
                    for (int vi = 0; vi < e.variants.Length; vi++) item.variants[vi] = e.variants[vi] != null ? Footprint(e.variants[vi], set.footprintPercentile) : null;
                }
                item.members = e != null ? new[] { k } : JoinMembers(k);
            }
            layoutItems.Add(item);
        }
        if (templated)
        {
            LastLayout = ToppingR1TemplateLayout.Solve(layoutItems, set.templates, set, poses, chosenVariants);
            foreach (string k in desiredKeys)
            {
                ToppingR1Entry e = set.Find(k);
                if (e == null || e.layer == ToppingR1Layer.Ribbon || !chosenVariants.TryGetValue(k, out int cv)) continue;
                GameObject p = Variant(e, cv);
                if (p != null) desired[k] = p;
            }
        }
        else LastLayout = ToppingR1Layout.Solve(layoutItems, set, poses);

        for (int i = shownList.Count - 1; i >= 0; i--)
            if (!desired.TryGetValue(shownList[i].key, out GameObject want) || want != shownList[i].prefab) Hide(shownList[i]);
        foreach (Shown s in shownList)
            if (poses.TryGetValue(s.key, out ToppingR1Pose pose) && !pose.Approximately(s.pose)) Place(s, pose, true);
        lw.Stop();
        LayoutTiming.Add(lw.Elapsed.TotalMilliseconds, System.GC.GetTotalMemory(false) - bytes0);
        foreach (string k in desiredKeys)
            if (!shown.ContainsKey(k)) Show(k, desired[k]);
    }

    /// <summary>
    /// Kökü pozuna koyar: yalnız dönüş, düzgün ölçek ve konum (R1 geometrisi ve iç ofsetler değişmez).
    /// rebind: kafes bağları yeni dinlenme pozuna göre yeniden kurulur.
    /// </summary>
    void Place(Shown s, ToppingR1Pose pose, bool rebind)
    {
        s.pose = pose;
        float r = riceRadiusDish * set.radiusScale;
        Transform rt = s.root.transform;
        rt.localPosition = riceCenterDish + pose.pivot * (r * pose.lift);
        rt.localRotation = pose.rotation;
        rt.localScale = Vector3.one * (r * pose.lift * pose.scale);
        if (!rebind) return;
        foreach (Piece p in s.pieces)
        {
            if (p.registered && softBody != null) { softBody.Unregister(p.filter); p.registered = false; }
            if (!p.sparse) { p.tr.localPosition = p.restLocalPos; p.tr.localRotation = p.restLocalRot; }
            p.bound = false;
            p.cpuDirty = true;
        }
        BindPending(s);
    }

    static GameObject Variant(ToppingR1Entry e, int v)
    {
        if (e == null || e.variants == null || e.variants.Length == 0) return null;
        return e.variants[Mathf.Min(v, e.variants.Length - 1)] ?? e.variants[0];
    }

    ToppingR1Join FindJoin(List<string> members)
    {
        foreach (ToppingR1Join j in set.joins)
        {
            if (j == null || j.members == null || j.members.Length != members.Count) continue;
            bool all = true;
            foreach (string m in j.members) if (!members.Contains(m)) { all = false; break; }
            if (all) return j;
        }
        return null;
    }

    void Show(string key, GameObject prefab)
    {
        long bytes0 = System.GC.GetTotalMemory(false);
        watch.Restart();
        GameObject root = Instantiate(prefab, dish);
        root.name = "R1_" + key;
        var s = new Shown { key = key, root = root, prefab = prefab };
        Place(s, poses.TryGetValue(key, out ToppingR1Pose pose) ? pose : ToppingR1Pose.Identity, false);
        foreach (Collider col in root.GetComponentsInChildren<Collider>(true)) { col.enabled = false; Destroy(col); }
        foreach (Rigidbody body in root.GetComponentsInChildren<Rigidbody>(true)) Destroy(body);

        ToppingR1Entry entry = set.Find(key);
        bool ribbon = entry == null ? IsJoin(key) : entry.layer == ToppingR1Layer.Ribbon;
        ToppingDeformMode mode = Mode;
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var p = new Piece { filter = mf, tr = mf.transform, restLocalPos = mf.transform.localPosition, restLocalRot = mf.transform.localRotation };
            p.halfAngle = HalfAngle(mf);
            p.renderer = mf.GetComponent<Renderer>();
            if (mode == ToppingDeformMode.SparseCpu || mode == ToppingDeformMode.SparseGpu)
            {
                if (SetupSparse(p, mode == ToppingDeformMode.SparseGpu)) { s.pieces.Add(p); continue; }
            }
            p.perVertex = mode == ToppingDeformMode.PerVertex ||
                          (mode == ToppingDeformMode.Hybrid && ((ribbon && set.hybridRibbonsPerVertex) || p.halfAngle > set.hybridPerVertexDegrees));
            s.pieces.Add(p);
        }
        shown[key] = s;
        shownList.Add(s);
        BindPending(s);
        watch.Stop();
        ShowTiming.Add(watch.Elapsed.TotalMilliseconds, System.GC.GetTotalMemory(false) - bytes0);
    }

    string[] JoinMembers(string key)
    {
        foreach (ToppingR1Join j in set.joins) if (j != null && j.key == key) return j.members;
        return new[] { key };
    }

    /// <summary>Gösterilen kökün varyant indeksi (birleşim ve şeritte 0).</summary>
    public int ShownVariant(string key)
    {
        ToppingR1Entry e = set != null ? set.Find(key) : null;
        if (e == null || e.variants == null || !shown.TryGetValue(key, out Shown s)) return 0;
        return Mathf.Max(0, System.Array.IndexOf(e.variants, s.prefab));
    }

    bool IsJoin(string key)
    {
        foreach (ToppingR1Join j in set.joins) if (j != null && j.key == key) return true;
        return false;
    }

    void Hide(Shown s)
    {
        foreach (Piece p in s.pieces)
        {
            if (p.registered && softBody != null) softBody.Unregister(p.filter);
            if (p.dynamicMesh != null) Destroy(p.dynamicMesh);
        }
        Destroy(s.root);
        shown.Remove(s.key);
        shownList.Remove(s);
    }

    /// <summary>Parçanın top merkezinden görülen açısal yarı genişliği (merkez yönüne en uzak köşe).</summary>
    float HalfAngle(MeshFilter mf)
    {
        mf.sharedMesh.GetVertices(tmp);
        Matrix4x4 m = transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        Vector3 sum = Vector3.zero;
        for (int i = 0; i < tmp.Count; i++) { tmp[i] = m.MultiplyPoint3x4(tmp[i]); sum += tmp[i].normalized; }
        Vector3 axis = sum.sqrMagnitude > 1e-8f ? sum.normalized : Vector3.up;
        float worst = 0f;
        for (int i = 0; i < tmp.Count; i++) worst = Mathf.Max(worst, Vector3.Angle(axis, tmp[i]));
        tmp.Clear();
        return worst;
    }

    /// <summary>Yumuşak gövde hazırsa bekleyen parçaları bağlar (köşe başına: Register; katı: üç kafes bağ noktası).</summary>
    void BindPending(Shown s)
    {
        if (softBody == null || !softBody.IsInitialized) return;
        foreach (Piece p in s.pieces)
        {
            if (p.sparse)
            {
                if (p.bound || !softBody.LatticeReady) continue;
                int kk = TemariSoftBody.LatticeSkinK, mc = p.binding.ControlCount;
                p.cIdx = new int[mc * kk];
                p.cW = new float[mc * kk];
                Matrix4x4 toBallSparse = transform.worldToLocalMatrix * p.tr.localToWorldMatrix;
                for (int ci = 0; ci < mc; ci++) softBody.BindLatticePoint(toBallSparse.MultiplyPoint3x4(p.binding.controls[ci]), p.cIdx, p.cW, ci);
                p.lastWorld = new Vector3[mc];
                p.thick = new float[mc];
                Vector3 cw0 = transform.position + softBody.VisualOffset;
                float rr = riceRadiusDish * dish.lossyScale.x;
                Matrix4x4 l2wS = p.tr.localToWorldMatrix;
                for (int ci = 0; ci < mc; ci++) p.thick[ci] = Mathf.Max(0f, (l2wS.MultiplyPoint3x4(p.binding.controls[ci]) - cw0).magnitude - rr);
                p.bound = true;
                continue;
            }
            if (p.perVertex)
            {
                if (!p.registered) p.registered = softBody.Register(p.filter);
                continue;
            }
            if (p.bound || !softBody.LatticeReady) continue;
            Mesh m = p.filter.sharedMesh;
            if (!m.isReadable) continue;
            m.GetVertices(tmp);
            Matrix4x4 toBall = transform.worldToLocalMatrix * p.tr.localToWorldMatrix;
            // Bağ noktaları yüzeydeki gerçek köşelerdir (kapalı şeritte ağırlık merkezi top merkezine düşer):
            // a0 parçanın ortalama yönüne en yakın köşe, a1 ondan en uzak köşe, a2 a0–a1 doğrusuna en uzak köşe.
            Vector3 dirSum = Vector3.zero;
            for (int i = 0; i < tmp.Count; i++) { tmp[i] = toBall.MultiplyPoint3x4(tmp[i]); dirSum += tmp[i].normalized; }
            Vector3 axis = dirSum.sqrMagnitude > 1e-8f ? dirSum.normalized : tmp.Count > 0 ? tmp[0].normalized : Vector3.up;
            Vector3 c = tmp.Count > 0 ? tmp[0] : Vector3.zero, a1 = c, a2 = c;
            float best = -2f;
            for (int i = 0; i < tmp.Count; i++) { float d = Vector3.Dot(tmp[i].normalized, axis); if (d > best) { best = d; c = tmp[i]; } }
            best = -1f;
            for (int i = 0; i < tmp.Count; i++) { float d = (tmp[i] - c).sqrMagnitude; if (d > best) { best = d; a1 = tmp[i]; } }
            Vector3 line = (a1 - c).normalized;
            best = -1f;
            for (int i = 0; i < tmp.Count; i++)
            {
                Vector3 d = tmp[i] - c;
                float off = (d - line * Vector3.Dot(d, line)).sqrMagnitude;
                if (off > best) { best = off; a2 = tmp[i]; }
            }
            tmp.Clear();
            p.anchors[0] = c; p.anchors[1] = a1; p.anchors[2] = a2;
            int k = TemariSoftBody.LatticeSkinK;
            p.idx = new int[3 * k];
            p.w = new float[3 * k];
            for (int a = 0; a < 3; a++) softBody.BindLatticePoint(p.anchors[a], p.idx, p.w, a);
            p.bound = true;
        }
    }

    void LateUpdate()
    {
        if (!initialized)
        {
            Subscribe();
            if (!TryInitialize()) return;
        }
        if (softBody == null || shownList.Count == 0) { LastRigidMs = 0; return; }
        watch.Restart();
        foreach (Shown s in shownList)
        {
            BindPending(s);
            foreach (Piece p in s.pieces) if (p.bound && !p.sparse) UpdateRigid(p);
        }
        watch.Stop();
        LastRigidMs = watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        UpdateSparseAll();
        watch.Stop();
        LastSparseMs = watch.Elapsed.TotalMilliseconds;
    }

    // ------------------------------------------------------------------ seyrek kontrol noktaları (D1, D2)

    bool SetupSparse(Piece p, bool gpu)
    {
        Mesh src = p.filter.sharedMesh;
        if (!src.isReadable || p.renderer == null) return false;
        p.sparse = true;
        p.gpu = gpu;
        p.binding = Binding(src, set.controlPoints);
        if (gpu)
        {
            p.renderer.GetSharedMaterials(matBuf);
            for (int i = 0; i < matBuf.Count; i++)
            {
                Material dm = set.DeformMaterial(matBuf[i]);
                if (dm == null) { Debug.LogWarning("ChallengeR1Toppings: '" + (matBuf[i] != null ? matBuf[i].name : "?") + "' için deform materyali yok (Import R1 Package).", this); p.sparse = false; return false; }
                matBuf[i] = dm;
            }
            p.renderer.sharedMaterials = matBuf.ToArray();
            p.filter.sharedMesh = p.binding.GpuMesh(src);
            p.block = new MaterialPropertyBlock();
            System.Array.Clear(p.ctrl, 0, p.ctrl.Length);
            p.block.SetVectorArray(CtrlId, p.ctrl);
            p.renderer.SetPropertyBlock(p.block);
        }
        else
        {
            p.dynamicMesh = Instantiate(src);
            p.dynamicMesh.name = src.name + " (Sparse CPU)";
            p.dynamicMesh.MarkDynamic();
            Bounds b = src.bounds;
            b.Expand(b.size.magnitude * 0.35f);
            p.dynamicMesh.bounds = b;
            p.dynamicVerts = new Vector3[p.binding.rest.Length];
            p.filter.sharedMesh = p.dynamicMesh;
        }
        return true;
    }

    void UpdateSparseAll()
    {
        LastCpuUploads = 0;
        if (softBody == null || !softBody.LatticeReady) return;
        planeCount = 0;
        if (CompressionOverride ?? set.contactCompression)
        {
            int n = Mathf.Min(planeP.Length, softBody.LatticeContactCount);
            for (int i = 0; i < n; i++) softBody.GetLatticeContact(i, out planeP[i], out planeN[i]);
            planeCount = n;
        }
        planeBand = Mathf.Max(1e-4f, set.contactBand * softBody.VisualRadius);
        ballCentre = transform.position + softBody.VisualOffset;
        riceRadiusWorld = riceRadiusDish * dish.lossyScale.x;
        keepNow = Mathf.Clamp01(KeepThicknessOverride ?? set.contactKeepThickness);
        // D2: sıkıştırma köşe başına shader'da (en fazla iki düzlem: en dik zemin ve ilk duvar).
        int gpuPlanes = Mathf.Min(2, planeCount);
        Shader.SetGlobalVector(ContactParamsId, new Vector4(planeBand, keepNow, gpuPlanes, 0f));
        Shader.SetGlobalVector(BallId, new Vector4(ballCentre.x, ballCentre.y, ballCentre.z, riceRadiusWorld));
        if (gpuPlanes > 0) Shader.SetGlobalVector(PlaneId0, new Vector4(planeN[0].x, planeN[0].y, planeN[0].z, Vector3.Dot(planeN[0], planeP[0])));
        if (gpuPlanes > 1) Shader.SetGlobalVector(PlaneId1, new Vector4(planeN[1].x, planeN[1].y, planeN[1].z, Vector3.Dot(planeN[1], planeP[1])));
        foreach (Shown s in shownList)
            foreach (Piece p in s.pieces)
                if (p.sparse && p.bound) UpdateSparse(p);
    }

    void UpdateSparse(Piece p)
    {
        Matrix4x4 l2w = p.tr.localToWorldMatrix, w2l = p.tr.worldToLocalMatrix;
        int m = p.binding.ControlCount;
        float moved = 0f;
        for (int c = 0; c < m; c++)
        {
            Vector3 rw = l2w.MultiplyPoint3x4(p.binding.controls[c]);
            Vector3 pw = rw + softBody.LatticeDisplacement(p.cIdx, p.cW, c);
            if (!p.gpu) pw = CompressPoint(pw, p.thick[c], Mathf.Min(planeCount, 8));
            Vector3 dw = pw - rw;
            moved = Mathf.Max(moved, (dw - p.lastWorld[c]).sqrMagnitude);
            p.lastWorld[c] = dw;
            p.ctrl[c] = w2l.MultiplyVector(dw);
        }
        if (p.gpu)
        {
            p.block.SetVectorArray(CtrlId, p.ctrl);
            p.renderer.SetPropertyBlock(p.block);
            return;
        }
        float th = set.cpuUpdateThreshold;
        if (!p.cpuDirty && moved <= th * th) return;
        p.cpuDirty = false;
        p.binding.Evaluate(p.ctrl, p.dynamicVerts);
        p.dynamicMesh.SetVertices(p.dynamicVerts);
        LastCpuUploads++;
    }

    /// <summary>
    /// Temas sıkıştırması (yalnız görsel): düzlemden yükseklik g, bant b içinde üstel olarak sıkıştırılır
    /// (g' = b·e^((g−b)/b)); ama nokta pirinç yüzeyine kalınlığının keep oranından fazla yaklaşamaz
    /// (g' ≥ taban). İki eşleme de g'de tekdüze olduğundan alttaki katman alttada kalır; topping pirince girmez.
    /// </summary>
    Vector3 CompressPoint(Vector3 pw, float thick, int planes)
    {
        if (planes == 0) return pw;
        float keep = keepNow;
        Vector3 dir = pw - ballCentre;
        float len = dir.magnitude;
        if (len < 1e-6f) return pw;
        dir /= len;
        Vector3 rice = pw - dir * thick;   // altındaki pirinç yüzeyi (yaklaşık)
        for (int i = 0; i < planes; i++)
        {
            Vector3 n = planeN[i];
            float g = Vector3.Dot(pw - planeP[i], n);
            if (g >= planeBand) continue;
            float target = planeBand * Mathf.Exp((g - planeBand) / planeBand);
            // Taban: pirinç noktasından düzlem yönünde en fazla keep·kalınlık aşağıda.
            float down = Mathf.Max(0f, -Vector3.Dot(dir, n));
            float floor = Mathf.Max(Vector3.Dot(rice - planeP[i], n), 0f) - keep * thick * down;   // pirinç de düzlemin altına inmez
            float gNew = Mathf.Max(g, Mathf.Min(target, Mathf.Max(floor, g)));
            if (gNew > g) pw += n * (gNew - g);
        }
        return pw;
    }

    /// <summary>Yalnız ölçüm: parçanın görünen köşeleri (mesh uzayı). D2'de shader'ın hesabı CPU'da tekrarlanır.</summary>
    public void ReadDeformed(Piece p, List<Vector3> into)
    {
        if (p.sparse && p.gpu)
        {
            var buf = new Vector3[p.binding.rest.Length];
            p.binding.Evaluate(p.ctrl, buf);
            int gp = Mathf.Min(2, planeCount);
            if (gp > 0)
            {
                Matrix4x4 l2w = p.tr.localToWorldMatrix, w2l = p.tr.worldToLocalMatrix;
                for (int i = 0; i < buf.Length; i++)
                {
                    float thick = Mathf.Max(0f, (l2w.MultiplyPoint3x4(p.binding.rest[i]) - ballCentre).magnitude - riceRadiusWorld);
                    buf[i] = w2l.MultiplyPoint3x4(CompressPoint(l2w.MultiplyPoint3x4(buf[i]), thick, gp));
                }
            }
            into.Clear();
            into.AddRange(buf);
            return;
        }
        p.filter.sharedMesh.GetVertices(into);
    }

    /// <summary>Yalnız ölçüm: seyrek parçaları bir kez günceller (süre ölçümü; D1 her seferinde yazar).</summary>
    public void UpdateSparseOnce(bool forceCpu)
    {
        if (forceCpu) foreach (Shown s in shownList) foreach (Piece p in s.pieces) p.cpuDirty = true;
        UpdateSparseAll();
    }

    /// <summary>Katı parça: bağ noktalarının kafes kaymasından öteleme ve dönüş (yalnız ölçek yok).</summary>
    void UpdateRigid(Piece p)
    {
        Transform parent = p.tr.parent;
        Vector3 r0 = transform.TransformPoint(p.anchors[0]), r1 = transform.TransformPoint(p.anchors[1]), r2 = transform.TransformPoint(p.anchors[2]);
        Vector3 q0 = r0 + softBody.LatticeDisplacement(p.idx, p.w, 0);
        Vector3 q1 = r1 + softBody.LatticeDisplacement(p.idx, p.w, 1);
        Vector3 q2 = r2 + softBody.LatticeDisplacement(p.idx, p.w, 2);
        Vector3 u0 = r1 - r0, v0 = r2 - r0, u1 = q1 - q0, v1 = q2 - q0;
        Quaternion r = Quaternion.identity;
        if (Vector3.Cross(u0, v0).sqrMagnitude > 1e-12f && Vector3.Cross(u1, v1).sqrMagnitude > 1e-12f)
            r = Quaternion.LookRotation(u1, Vector3.Cross(u1, v1)) * Quaternion.Inverse(Quaternion.LookRotation(u0, Vector3.Cross(u0, v0)));
        Vector3 restMean = (r0 + r1 + r2) / 3f, nowMean = (q0 + q1 + q2) / 3f;
        Vector3 restPos = parent.TransformPoint(p.restLocalPos);
        Quaternion restRot = parent.rotation * p.restLocalRot;
        p.tr.SetPositionAndRotation(nowMean + r * (restPos - restMean), r * restRot);
    }

    /// <summary>Yalnız ölçüm: katı parçaları bir kez günceller (süre ölçümü için).</summary>
    public void UpdateRigidOnce()
    {
        foreach (Shown s in shownList) foreach (Piece p in s.pieces) if (p.bound && !p.sparse) UpdateRigid(p);
    }
}
