using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// SE417 Challenge: R1 topping kompozisyonlarını Temari'de gösterir (Aşama 3, deneysel; ToppingLayoutSettings.r1 atanınca
/// ChallengeManager ekler, sahnede bileşen yoktur).
/// - Kompozisyon kökleri pirinç merkezinde, yazıldıkları yönde ve R1 ölçeğinde (pirinç yarıçapı = 1) kurulur; iç ofsetler
///   korunur, geometri değiştirilmez. Birden fazla şerit tek eşleşen birleşik kökle (EQ_*) gösterilir.
/// - Sonuç yalnız toplanan kümeye bağlıdır (sıra ve tekrar değiştirmez). Puan bu bileşenin işi değildir.
/// - Deformasyon ToppingR1Set.deformMode ile seçilir (A köşe başına, B parça başına katı, C hibrit); mimari kararı
///   Aşama 3 ölçümlerinden sonra kullanıcı verir.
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
    }

    public sealed class Shown
    {
        public string key;
        public GameObject root;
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
    readonly Stopwatch watch = new Stopwatch();

    public ToppingR1Set Set => set;
    public bool Initialized => initialized;
    public Transform Dish => dish;
    public MeshFilter Rice => rice;
    public float RiceRadiusDish => riceRadiusDish;
    public Vector3 RiceCenterDish => riceCenterDish;
    public ToppingDeformMode Mode => modeOverride ?? (set != null ? set.deformMode : ToppingDeformMode.PerVertex);
    public IReadOnlyList<Shown> Visible => shownList;
    public IReadOnlyCollection<string> CollectedKeys => collected;
    /// <summary>Bir kompozisyonun kurulması (Instantiate + bağlama), toplama başına.</summary>
    public Timing ShowTiming;
    /// <summary>Katı parçaların son karedeki güncellemesi (ms).</summary>
    public double LastRigidMs { get; private set; }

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

    void Start() => Subscribe();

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

        for (int i = shownList.Count - 1; i >= 0; i--)
            if (!desired.ContainsKey(shownList[i].key)) Hide(shownList[i]);
        foreach (string k in desiredKeys)
            if (!shown.ContainsKey(k)) Show(k, desired[k]);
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
        Transform rt = root.transform;
        rt.localPosition = riceCenterDish;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one * (riceRadiusDish * set.radiusScale);
        foreach (Collider col in root.GetComponentsInChildren<Collider>(true)) { col.enabled = false; Destroy(col); }
        foreach (Rigidbody body in root.GetComponentsInChildren<Rigidbody>(true)) Destroy(body);

        var s = new Shown { key = key, root = root };
        ToppingR1Entry entry = set.Find(key);
        bool ribbon = entry == null ? IsJoin(key) : entry.layer == ToppingR1Layer.Ribbon;
        ToppingDeformMode mode = Mode;
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var p = new Piece { filter = mf, tr = mf.transform, restLocalPos = mf.transform.localPosition, restLocalRot = mf.transform.localRotation };
            p.halfAngle = HalfAngle(mf);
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

    bool IsJoin(string key)
    {
        foreach (ToppingR1Join j in set.joins) if (j != null && j.key == key) return true;
        return false;
    }

    void Hide(Shown s)
    {
        foreach (Piece p in s.pieces)
            if (p.registered && softBody != null) softBody.Unregister(p.filter);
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
            foreach (Piece p in s.pieces) if (p.bound) UpdateRigid(p);
        }
        watch.Stop();
        LastRigidMs = watch.Elapsed.TotalMilliseconds;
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
        foreach (Shown s in shownList) foreach (Piece p in s.pieces) if (p.bound) UpdateRigid(p);
    }
}
