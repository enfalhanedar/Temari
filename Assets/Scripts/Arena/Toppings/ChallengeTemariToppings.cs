using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// SE417 Challenge akıllı küresel topping sistemi (prototip; SE417_ARENA.md "Smart spherical topping system").
/// ChallengeManager oyun başında Temari'ye ekler (ChallengeSettings.toppingLayout atanmışsa); sahnede bileşen yoktur.
/// - Kompozisyonlar TemariToppings'in kurduğu yemek modelindeki ToppingPart'lardır (ya da ToppingDefinition.compositionPrefab).
///   TemariToppings.ShowOnCollect kapatılır; parçaları bu bileşen gösterir.
/// - Malzeme ilk kez toplanınca toplanan küme ToppingLayoutSolver ile yeniden yerleştirilir (sıradan bağımsız).
///   Yer değiştiren kompozisyon küçülüp yeni yerinde büyür; tekrar toplama görüntüyü değiştirmez.
/// - Küresel uyum: kompozisyon pirinç zarfının üstündeki yüksekliğini koruyarak döndürülür (gerekirse en az minFitScale
///   açısal ölçekle); köşeler bileşenin kendi mesh kopyasına yazılır ve TemariSoftBody.Rebind ile yumuşak gövdeye yeniden bağlanır.
/// Collider, Rigidbody, hareket, kamera ve top boyutu değişmez. Puan bu bileşenin işi değildir (ChallengeManager).
/// </summary>
[DisallowMultipleComponent]
public class ChallengeTemariToppings : MonoBehaviour
{
    const float MinTransitionScale = 0.05f;   // sıfır ölçek tekil matris verir; bu boyutta kompozisyon görünmez

    public sealed class Part
    {
        public MeshFilter filter;
        public Mesh mesh;                     // bu bileşenin uyarlanmış kopyası
        public List<Vector3> srcV = new List<Vector3>(), srcN = new List<Vector3>();   // yemek uzayı
        public List<Vector3> outV = new List<Vector3>(), outN = new List<Vector3>();   // son uyarlama, yemek uzayı
        public Matrix4x4 fromDish;
    }

    public sealed class Composition
    {
        public ToppingDefinition def;
        public GameObject root;
        public readonly List<Part> parts = new List<Part>();
        public CompositionShape shape;
        public Vector3 restPos, restScale;
        public Quaternion restRot;
        public Vector3 originDish;            // kök origin'i, yemek uzayında
        public Matrix4x4 parentFromDish;

        public ToppingPlacement placement;    // çözücünün son kararı
        public bool shown;                    // görünür (ya da görünür olmak üzere)
        public bool hasApplied;
        public ConformParams applied;         // mesh'e yazılmış hal
        public Vector3 pivotDish;
        /// <summary>Son uyarlamada kaldırmadan önceki en derin tane gömülmesi ve uygulanan kaldırma (m).</summary>
        public float penetrationBeforeLift, penetrationAfterLift, lift;

        public int phase;                     // 0 boşta, 1 küçülüyor, 2 büyüyor
        public float u = 1f;                  // 0..1 ölçek ilerlemesi
        public bool pendingVisible;
        public ConformParams pending;
        public bool IsTransitioning => phase != 0;
    }

    public struct Timing
    {
        public int count;
        public double lastMs, maxMs, totalMs;
        public long lastBytes, maxBytes, totalBytes;
        public void Add(double ms, long bytes)
        {
            count++; lastMs = ms; totalMs += ms; if (ms > maxMs) maxMs = ms;
            lastBytes = bytes; totalBytes += bytes; if (bytes > maxBytes) maxBytes = bytes;
        }
        public override string ToString() => count == 0 ? "—" :
            $"n={count} last {lastMs:0.000} ms / {lastBytes} B, max {maxMs:0.000} ms / {maxBytes} B, avg {totalMs / count:0.000} ms";
    }

    ToppingLayoutSettings settings;
    TemariSoftBody softBody;
    Transform dish;
    RiceEnvelope envelope;
    bool initialized, subscribed;
    ToppingCapacities? capacityOverride;

    readonly Dictionary<ToppingDefinition, Composition> comps = new Dictionary<ToppingDefinition, Composition>();
    readonly List<Composition> compList = new List<Composition>();
    readonly HashSet<ToppingDefinition> collected = new HashSet<ToppingDefinition>();
    readonly Dictionary<ToppingDefinition, ToppingPlacement> solved = new Dictionary<ToppingDefinition, ToppingPlacement>();
    readonly Dictionary<ToppingDefinition, ConformParams> targets = new Dictionary<ToppingDefinition, ConformParams>();
    readonly List<Composition> scratch = new List<Composition>();
    readonly List<Vector3> tmpV = new List<Vector3>(), tmpN = new List<Vector3>();
    readonly List<List<Vector3>> outLists = new List<List<Vector3>>();
    readonly Stopwatch watch = new Stopwatch();

    public ToppingLayoutSettings Settings => settings;
    public bool Initialized => initialized;
    public Transform Dish => dish;
    public RiceEnvelope Envelope => envelope;
    public IReadOnlyCollection<ToppingDefinition> CollectedSet => collected;
    public IReadOnlyList<Composition> Compositions => compList;
    public ToppingCapacities Capacities => capacityOverride ?? (settings != null ? settings.capacities : ToppingCapacities.Default);
    public bool Busy { get { foreach (Composition c in compList) if (c.phase != 0) return true; return false; } }
    /// <summary>Çözücü + hedef hesabı + anında yapılan uyarlamalar (bir toplama başına).</summary>
    public Timing RelayoutTiming;
    /// <summary>Tek bir kompozisyonun uyarlanması + yumuşak gövdeye yeniden bağlanması.</summary>
    public Timing ApplyTiming;
    /// <summary>Yerleşim değişince (ön izleme aracı ve testler için).</summary>
    public event System.Action LayoutChanged;

    public void Bind(ToppingLayoutSettings layout)
    {
        settings = layout;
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
        foreach (Composition c in compList)
            foreach (Part p in c.parts)
                if (p.mesh != null) Destroy(p.mesh);
    }

    // ------------------------------------------------------------------ kurulum

    bool TryInitialize()
    {
        if (settings == null) return false;
        Transform anchor = transform.Find("ToppingAnchor");
        if (anchor == null || anchor.childCount == 0) return false;   // TemariToppings henüz kurmadı
        dish = anchor.GetChild(0);

        MeshFilter rice = null;
        foreach (MeshFilter mf in dish.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.GetComponentInParent<ToppingPart>() != null) continue;
            if (rice == null || mf.sharedMesh.vertexCount > rice.sharedMesh.vertexCount) rice = mf;
        }
        if (rice == null) { Debug.LogWarning("ChallengeTemariToppings: yemek modelinde okunabilir pirinç mesh'i yok.", this); enabled = false; return false; }
        if (softBody != null && softBody.VisualRadius > 0f)
            Debug.LogWarning("ChallengeTemariToppings: yumuşak gövde önce kuruldu; dinlenme mesh'leri yine de okunuyor.", this);
        Matrix4x4 dishFromWorld = dish.worldToLocalMatrix;
        envelope = new RiceEnvelope(rice.sharedMesh.vertices, dishFromWorld * rice.transform.localToWorldMatrix, settings.envelopeCellDegrees);

        ToppingPart[] partsInDish = dish.GetComponentsInChildren<ToppingPart>(true);
        var all = new List<Vector3>();
        foreach (ToppingDefinition def in settings.catalogue)
        {
            if (def == null || comps.ContainsKey(def)) continue;
            GameObject root = null;
            if (def.compositionPrefab != null)
            {
                root = Instantiate(def.compositionPrefab, dish);
                root.name = "Topping_" + def.name;
                root.transform.localPosition = Vector3.zero;
                root.transform.localRotation = Quaternion.identity;
                foreach (Collider col in root.GetComponentsInChildren<Collider>(true)) { col.enabled = false; Destroy(col); }
                foreach (Rigidbody body in root.GetComponentsInChildren<Rigidbody>(true)) Destroy(body);
                root.SetActive(false);
            }
            else
            {
                foreach (ToppingPart tp in partsInDish) if (tp.Ingredient == def.ingredient) { root = tp.gameObject; break; }
            }
            if (root == null) { Debug.LogWarning("ChallengeTemariToppings: '" + def.name + "' için kompozisyon yok (compositionPrefab ya da dishPrefab ToppingPart'ı).", this); continue; }

            var c = new Composition { def = def, root = root };
            Transform rt = root.transform;
            c.restPos = rt.localPosition; c.restRot = rt.localRotation; c.restScale = rt.localScale;
            Matrix4x4 parentToDish = dishFromWorld * (rt.parent != null ? rt.parent.localToWorldMatrix : Matrix4x4.identity);
            c.parentFromDish = parentToDish.inverse;
            c.originDish = dishFromWorld.MultiplyPoint3x4(rt.position);
            all.Clear();
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                if (!m.isReadable) { Debug.LogWarning("ChallengeTemariToppings: '" + m.name + "' Read/Write kapalı; atlandı.", mf); continue; }
                var p = new Part { filter = mf };
                Matrix4x4 toDish = dishFromWorld * mf.transform.localToWorldMatrix;
                p.fromDish = toDish.inverse;
                Vector3[] v = m.vertices, n = m.normals;
                bool hasN = n != null && n.Length == v.Length;
                for (int i = 0; i < v.Length; i++)
                {
                    p.srcV.Add(toDish.MultiplyPoint3x4(v[i]));
                    if (hasN) p.srcN.Add(toDish.MultiplyVector(n[i]).normalized);
                }
                p.mesh = Instantiate(m);
                p.mesh.name = m.name + " (Topping)";
                c.parts.Add(p);
                all.AddRange(p.srcV);
            }
            if (c.parts.Count == 0) continue;
            c.shape = new CompositionShape(all, envelope);
            comps[def] = c;
            compList.Add(c);
        }
        initialized = true;

        // Kurulumdan önce toplanmış olabilecekler (normalde yok).
        OrderManager order = OrderManager.Instance;
        if (order != null)
            foreach (ToppingDefinition def in settings.catalogue)
                if (def != null && def.ingredient != null && order.Collected(def.ingredient) > 0) collected.Add(def);
        if (collected.Count > 0) Relayout();
        return true;
    }

    // ------------------------------------------------------------------ toplama

    void OnIngredientCollected(Ingredient ingredient)
    {
        if (settings == null) return;
        ToppingDefinition def = settings.Find(ingredient);
        if (def == null) return;
        if (!initialized) TryInitialize();
        if (collected.Add(def) && initialized) Relayout();
    }

    /// <summary>Yalnız ön izleme ve test: toplanan kümeyi değiştirir (puan ve sipariş fişi değişmez).</summary>
    public void PreviewSet(IEnumerable<ToppingDefinition> set)
    {
        if (!initialized && !TryInitialize()) return;
        collected.Clear();
        foreach (ToppingDefinition d in set) if (d != null) collected.Add(d);
        Relayout();
    }

    /// <summary>Yalnız ön izleme ve test: kapasiteleri asset'e yazmadan değiştirir (null = asset).</summary>
    public void SetCapacityOverride(ToppingCapacities? capacities)
    {
        capacityOverride = capacities;
        if (initialized) Relayout();
    }

    public bool TryGetPlacement(ToppingDefinition def, out ToppingPlacement placement) => solved.TryGetValue(def, out placement);

    // ------------------------------------------------------------------ yerleşim

    void Relayout()
    {
        long bytes0 = System.GC.GetTotalMemory(false);
        watch.Restart();
        ToppingLayoutSolver.Solve(settings.catalogue, collected, Capacities, solved);
        ComputeTargets();

        foreach (Composition c in compList)
        {
            bool want = solved.TryGetValue(c.def, out ToppingPlacement p) && p.Visible && targets.ContainsKey(c.def);
            c.placement = want ? p : new ToppingPlacement { region = ToppingRegion.Hidden };
            ConformParams goal = want ? targets[c.def] : default;
            if (!c.shown && !want) continue;
            if (!c.shown)
            {
                // İlk görünüş (ya da gizlenmekte olanın geri dönüşü): yeni yerinde büyür.
                c.shown = true;
                if (c.phase == 1) { c.pending = goal; c.pendingVisible = true; continue; }
                ApplyConform(c, goal);
                c.root.SetActive(true);
                c.phase = 2; c.u = 0f;
                ApplyScale(c);
                continue;
            }
            if (!want)
            {
                c.shown = false;
                c.pendingVisible = false;
                c.phase = 1;
                continue;
            }
            if (c.phase == 1) { c.pending = goal; c.pendingVisible = true; continue; }
            if (c.hasApplied && c.applied.Approximately(goal)) continue;
            c.pending = goal; c.pendingVisible = true;
            c.phase = 1;   // büyüyorduysa bulunduğu ölçekten küçülmeye başlar
        }
        watch.Stop();
        RelayoutTiming.Add(watch.Elapsed.TotalMilliseconds, System.GC.GetTotalMemory(false) - bytes0);
        LayoutChanged?.Invoke();
    }

    /// <summary>Çözücünün bölge kararlarından açılar: sargı şeritleri, yüzey bantları, kutuplar, ev sahibi üstü.</summary>
    void ComputeTargets()
    {
        targets.Clear();
        float gap = settings.regionGap;

        // Sargılar: ekvator etrafında üst üste binmeyen şeritler.
        Collect(ToppingRegion.Equator);
        float total = 0f;
        foreach (Composition c in scratch) total += c.shape.WrapWidth;
        total += gap * Mathf.Max(0, scratch.Count - 1);
        float top = total * 0.5f, cursor = top;
        // Bantlar, ekvatorun alabileceği en geniş sargı kümesine göre yerleşir: sargı toplanınca yüzey topping'leri kaymaz.
        float wrapHi = Mathf.Max(scratch.Count > 0 ? top : 0f, ReservedWrapHalfWidth(gap)), wrapLo = -wrapHi;
        foreach (Composition c in scratch)
        {
            float centerLat = cursor - c.shape.WrapWidth * 0.5f;
            cursor -= c.shape.WrapWidth + gap;
            targets[c.def] = new ConformParams { wrap = true, latShift = centerLat - c.shape.WrapCenterLatitude, scale = 1f };
        }

        Band(ToppingRegion.UpperBand, true, wrapHi, gap);
        Band(ToppingRegion.LowerBand, false, wrapLo, gap);
        Pole(ToppingRegion.NorthPole, true, gap);
        Pole(ToppingRegion.SouthPole, false, gap);

        // Garnitür eşinin üstünde: eşin merkezinde, eşin kalınlığı kadar yukarıda.
        foreach (Composition c in compList)
        {
            if (!solved.TryGetValue(c.def, out ToppingPlacement p) || p.region != ToppingRegion.OnHost || p.host == null) continue;
            if (!targets.TryGetValue(p.host, out ConformParams h) || !comps.TryGetValue(p.host, out Composition hc)) continue;
            targets[c.def] = new ConformParams { target = h.target, twist = c.def.twistDegrees, scale = 1f, lift = hc.shape.topHeight + hc.lift };
        }
        scratch.Clear();
    }

    /// <summary>Katalogdaki en geniş 'equator kapasitesi' kadar sargının şeritleriyle kaplayacağı yarı genişlik (derece).</summary>
    float ReservedWrapHalfWidth(float gap)
    {
        int cap = Capacities.equator;
        if (cap <= 0) return 0f;
        widths.Clear();
        foreach (Composition c in compList) if (c.def.category == ToppingCategory.Wrap) widths.Add(c.shape.WrapWidth);
        if (widths.Count == 0) return 0f;
        widths.Sort();
        float sum = 0f;
        int n = Mathf.Min(cap, widths.Count);
        for (int i = 0; i < n; i++) sum += widths[widths.Count - 1 - i];
        return (sum + gap * (n - 1)) * 0.5f;
    }

    readonly List<float> widths = new List<float>();
    System.Comparison<Composition> bySlot;

    void Collect(ToppingRegion region)
    {
        scratch.Clear();
        foreach (Composition c in compList)
            if (solved.TryGetValue(c.def, out ToppingPlacement p) && p.region == region) scratch.Add(c);
        if (bySlot == null) bySlot = (a, b) => solved[a.def].slot.CompareTo(solved[b.def].slot);
        scratch.Sort(bySlot);
    }

    /// <summary>Hedef çerçevedeki teğet yöne (dünya yönü, hedefte) kompozisyonun açısal uzanımı (derece).</summary>
    static float SupportToward(Composition c, Vector3 target, float twist, Vector3 tangent)
    {
        Vector3 ua = Quaternion.Inverse(ToppingConform.RigidRotation(c.shape, target, twist)) * tangent;
        return c.shape.Support(Vector3.Dot(ua, c.shape.longAxis), Vector3.Dot(ua, c.shape.shortAxis));
    }

    void Band(ToppingRegion region, bool upper, float wrapEdge, float gap)
    {
        Collect(region);
        int n = scratch.Count;
        if (n == 0) return;
        var k = new float[n];
        var lon = new float[n];
        for (int i = 0; i < n; i++) { k[i] = 1f; lon[i] = i * 360f / n + (upper ? 0f : settings.lowerBandAzimuthOffset); }
        float sign = upper ? 1f : -1f, lat = settings.bandLatitude;
        for (int iter = 0; iter < 3; iter++)
        {
            // Enlem: ekvator tarafındaki uzanım sargıya (ya da ekvatora) regionGap'ten fazla yaklaşmasın.
            lat = settings.bandLatitude;
            for (int i = 0; i < n; i++)
            {
                Vector3 t = ToppingConform.Direction(sign * lat, lon[i]);
                ToppingConform.Frame(t, out _, out Vector3 north);
                float reach = SupportToward(scratch[i], t, scratch[i].def.twistDegrees, upper ? -north : north) * k[i];
                lat = Mathf.Max(lat, sign * wrapEdge + gap + reach);
            }
            lat = Mathf.Min(lat, settings.maxBandLatitude);
            if (n < 2) break;
            // Komşular: merkezler arası jeodezik, iki uzanım + boşluktan kısaysa açısal ölçek (en az minFitScale).
            bool changed = false;
            for (int i = 0; i < (n == 2 ? 1 : n); i++)
            {
                int j = (i + 1) % n;
                Vector3 ti = ToppingConform.Direction(sign * lat, lon[i]), tj = ToppingConform.Direction(sign * lat, lon[j]);
                float d = Vector3.Angle(ti, tj);
                Vector3 gi = (tj - ti * Vector3.Dot(ti, tj)).normalized, gj = (ti - tj * Vector3.Dot(ti, tj)).normalized;
                float hi = SupportToward(scratch[i], ti, scratch[i].def.twistDegrees, gi);
                float hj = SupportToward(scratch[j], tj, scratch[j].def.twistDegrees, gj);
                if (hi * k[i] + hj * k[j] + gap <= d || hi + hj < 1e-3f) continue;
                float f = Mathf.Clamp((d - gap) / (hi + hj), settings.minFitScale, 1f);
                if (f < k[i] - 1e-4f) { k[i] = f; changed = true; }
                if (f < k[j] - 1e-4f) { k[j] = f; changed = true; }
            }
            if (!changed) break;
        }
        for (int i = 0; i < n; i++)
            targets[scratch[i].def] = new ConformParams
            {
                target = ToppingConform.Direction(sign * lat, lon[i]), twist = scratch[i].def.twistDegrees, scale = k[i],
            };
    }

    void Pole(ToppingRegion region, bool north, float gap)
    {
        Collect(region);
        int n = scratch.Count;
        if (n == 0) return;
        Vector3 pole = north ? Vector3.up : Vector3.down;
        if (n == 1)
        {
            targets[scratch[0].def] = new ConformParams { target = pole, twist = scratch[0].def.twistDegrees, scale = 1f };
            return;
        }
        // Birden fazla garnitür: kutup etrafında halka; her biri kutba doğru uzanımı + yarım boşluk kadar uzakta.
        float off = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector3 t = ToppingConform.Direction(north ? 60f : -60f, i * 360f / n);
            ToppingConform.Frame(t, out _, out Vector3 up);
            off = Mathf.Max(off, SupportToward(scratch[i], t, scratch[i].def.twistDegrees, north ? up : -up) + gap * 0.5f);
        }
        float lat = 90f - Mathf.Clamp(off, 5f, 40f);
        for (int i = 0; i < n; i++)
            targets[scratch[i].def] = new ConformParams
            {
                target = ToppingConform.Direction(north ? lat : -lat, i * 360f / n), twist = scratch[i].def.twistDegrees, scale = 1f,
            };
    }

    // ------------------------------------------------------------------ uygulama

    void ApplyConform(Composition c, ConformParams p)
    {
        long bytes0 = System.GC.GetTotalMemory(false);
        var sw = Stopwatch.StartNew();
        // Rebind dinlenme pozunu okur: önce kök dinlenme transform'una döner.
        Transform rt = c.root.transform;
        rt.localPosition = c.restPos; rt.localRotation = c.restRot; rt.localScale = c.restScale;
        // 1) Uyarlama (yemek uzayı), 2) tane uçlarının deldiği yerlerde yerel kaldırma, 3) mesh'e yazma ve yeniden bağlama.
        float worst = float.NegativeInfinity;
        outLists.Clear();
        foreach (Part part in c.parts)
        {
            ToppingConform.Apply(c.shape, envelope, p, part.srcV, part.srcN, part.outV, part.outN);
            worst = Mathf.Max(worst, ToppingConform.Penetration(part.outV, envelope, settings.riceClearance));
            outLists.Add(part.outV);
        }
        c.penetrationBeforeLift = Mathf.Max(0f, worst);
        c.lift = ToppingConform.LiftOverGrains(outLists, envelope, settings.riceClearance, settings.grainLiftRadius, settings.maxRiceLift);
        worst = float.NegativeInfinity;
        foreach (Part part in c.parts) worst = Mathf.Max(worst, ToppingConform.Penetration(part.outV, envelope, settings.riceClearance));
        c.penetrationAfterLift = Mathf.Max(0f, worst);
        foreach (Part part in c.parts)
        {
            tmpV.Clear(); tmpN.Clear();
            for (int i = 0; i < part.outV.Count; i++) tmpV.Add(part.fromDish.MultiplyPoint3x4(part.outV[i]));
            for (int i = 0; i < part.outN.Count; i++) tmpN.Add(part.fromDish.MultiplyVector(part.outN[i]).normalized);
            part.mesh.SetVertices(tmpV);
            if (tmpN.Count == tmpV.Count) part.mesh.SetNormals(tmpN);
            part.mesh.RecalculateBounds();
            if (softBody == null || !softBody.Rebind(part.filter, part.mesh)) part.filter.sharedMesh = part.mesh;
        }
        c.applied = p;
        c.hasApplied = true;
        c.pivotDish = p.wrap ? Vector3.zero : p.target * envelope.Sample(p.target);
        sw.Stop();
        ApplyTiming.Add(sw.Elapsed.TotalMilliseconds, System.GC.GetTotalMemory(false) - bytes0);
    }

    /// <summary>Kökü, kompozisyonun yüzeydeki merkezi (sargıda top merkezi) etrafında ölçekler.</summary>
    void ApplyScale(Composition c)
    {
        Transform rt = c.root.transform;
        float s = Mathf.Lerp(MinTransitionScale, 1f, c.u * c.u * (3f - 2f * c.u));
        if (c.u >= 1f) { rt.localPosition = c.restPos; rt.localScale = c.restScale; return; }
        Vector3 o = c.pivotDish + (c.originDish - c.pivotDish) * s;
        rt.localPosition = c.parentFromDish.MultiplyPoint3x4(o);
        rt.localScale = c.restScale * s;
    }

    void Update()
    {
        if (!initialized)
        {
            Subscribe();
            if (!TryInitialize()) return;
        }
        Step(Time.unscaledDeltaTime);
    }

    void Step(float dt)
    {
        foreach (Composition c in compList)
        {
            if (c.phase == 1)
            {
                c.u -= settings.scaleOutSeconds > 0f ? dt / settings.scaleOutSeconds : 1f;
                if (c.u > 0f) { ApplyScale(c); continue; }
                c.u = 0f;
                if (!c.pendingVisible)
                {
                    c.phase = 0;
                    c.root.SetActive(false);
                    Transform rt = c.root.transform;
                    rt.localPosition = c.restPos; rt.localScale = c.restScale;
                    continue;
                }
                ApplyConform(c, c.pending);
                c.phase = 2;
                ApplyScale(c);
            }
            else if (c.phase == 2)
            {
                c.u += settings.scaleInSeconds > 0f ? dt / settings.scaleInSeconds : 1f;
                if (c.u >= 1f) { c.u = 1f; c.phase = 0; }
                ApplyScale(c);
            }
        }
    }

    /// <summary>Yalnız ön izleme ve test: süren geçişleri anında bitirir.</summary>
    public void FinishTransitions()
    {
        for (int guard = 0; guard < 4 && Busy; guard++) Step(10f);
    }
}
