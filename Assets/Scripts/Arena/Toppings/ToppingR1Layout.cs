using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Bir R1 kompozisyonunun (ya da katmanlı bir kümenin) açısal ayak izi, kök uzayında (pirinç yarıçapı = 1, kuzey +Y,
/// ön +Z = Blender −Y). Ayak izi azimut başına, kompozisyon ekseninden açısal uzanımın bir yüzdeliğidir.
/// </summary>
public sealed class ToppingR1Footprint
{
    public const int Azimuths = 24;
    const int MaxSamples = 1600;

    public Vector3 axis, front, right;
    public readonly float[] support = new float[Azimuths];
    /// <summary>Köşelerin eksenden ortalama açısı (derece).</summary>
    public float meanAngle;
    /// <summary>Örneklenen köşeler (kök uzayı).</summary>
    public Vector3[] points;

    /// <summary>Prefab'ın bütün mesh köşelerinden (en fazla 1600 örnek) ayak izi.</summary>
    public static ToppingR1Footprint FromPrefab(GameObject prefab, float percentile)
    {
        var pts = new List<Vector3>();
        Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;
        MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
        int total = 0;
        foreach (MeshFilter mf in filters) if (mf.sharedMesh != null && mf.sharedMesh.isReadable) total += mf.sharedMesh.vertexCount;
        int stride = Mathf.Max(1, Mathf.CeilToInt(total / (float)MaxSamples));
        var buf = new List<Vector3>();
        foreach (MeshFilter mf in filters)
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            mf.sharedMesh.GetVertices(buf);
            Matrix4x4 m = toRoot * mf.transform.localToWorldMatrix;
            for (int i = 0; i < buf.Count; i += stride) pts.Add(m.MultiplyPoint3x4(buf[i]));
        }
        Vector3 sum = Vector3.zero;
        foreach (Vector3 p in pts) if (p.sqrMagnitude > 1e-10f) sum += p.normalized;
        Vector3 axis = sum.sqrMagnitude > 1e-8f ? sum.normalized : Vector3.up;
        return FromPoints(pts, axis, Vector3.forward, percentile);
    }

    /// <summary>Verilen eksen ve ön yönle (ön eksene dik izdüşürülür) noktalardan ayak izi.</summary>
    public static ToppingR1Footprint FromPoints(List<Vector3> pts, Vector3 axis, Vector3 frontHint, float percentile)
    {
        var f = new ToppingR1Footprint { axis = axis.normalized, points = pts.ToArray() };
        Vector3 fr = Vector3.ProjectOnPlane(frontHint, f.axis);
        if (fr.sqrMagnitude < 1e-8f) fr = Vector3.ProjectOnPlane(Vector3.right, f.axis);
        f.front = fr.normalized;
        f.right = Vector3.Cross(f.axis, f.front);
        int n = pts.Count;
        var theta = new float[n];
        var phi = new float[n];
        double mean = 0;
        for (int i = 0; i < n; i++)
        {
            Vector3 v = pts[i];
            if (v.sqrMagnitude < 1e-10f) { theta[i] = 0f; continue; }
            Vector3 d = v.normalized;
            theta[i] = Vector3.Angle(f.axis, d);
            Vector3 t = d - f.axis * Vector3.Dot(d, f.axis);
            phi[i] = Mathf.Atan2(Vector3.Dot(t, f.right), Vector3.Dot(t, f.front));
            mean += theta[i];
        }
        f.meanAngle = n > 0 ? (float)(mean / n) : 0f;
        var proj = new float[n];
        for (int a = 0; a < Azimuths; a++)
        {
            float psi = a * 2f * Mathf.PI / Azimuths;
            for (int i = 0; i < n; i++) proj[i] = theta[i] * Mathf.Cos(phi[i] - psi);
            System.Array.Sort(proj);
            f.support[a] = n == 0 ? 0f : Mathf.Max(0f, proj[Mathf.Clamp(Mathf.RoundToInt(percentile * (n - 1)), 0, n - 1)]);
        }
        return f;
    }

    /// <summary>
    /// Katmanlı küme ayak izi (sıralama yok): ev sahibinin çerçevesinde, her azimutta üyelerin uzanımlarının en büyüğü.
    /// Aynı yerdeki üyeler (üstte ve garnitür) aynı çerçevededir; alt katman eksen etrafında roll kadar döner ve ön yöne
    /// offset kadar kayar (uzanımı cos(ψ)·offset kadar değişir).
    /// </summary>
    public static ToppingR1Footprint Composite(ToppingR1Footprint host, List<ToppingR1Footprint> coLocated, ToppingR1Footprint under, float underRoll, float underOffset)
    {
        var f = new ToppingR1Footprint { axis = host.axis, front = host.front, right = host.right, meanAngle = host.meanAngle, points = host.points };
        for (int a = 0; a < Azimuths; a++)
        {
            float psi = a * 360f / Azimuths, s = host.support[a];
            foreach (ToppingR1Footprint c in coLocated) s = Mathf.Max(s, c.Support(psi));
            if (under != null) s = Mathf.Max(s, under.Support(psi - underRoll) + underOffset * Mathf.Cos(psi * Mathf.Deg2Rad));
            f.support[a] = s;
        }
        return f;
    }

    /// <summary>Açısal olarak k ile küçültülmüş ayak izi (uzanımlar k ile çarpılır).</summary>
    public static ToppingR1Footprint Scaled(ToppingR1Footprint src, float k)
    {
        var f = new ToppingR1Footprint { axis = src.axis, front = src.front, right = src.right, meanAngle = src.meanAngle * k, points = src.points };
        for (int a = 0; a < Azimuths; a++) f.support[a] = src.support[a] * k;
        return f;
    }

    /// <summary>Kök uzayında, eksene dik bir yöne (ψ: ön 0, sağ 90 derece) açısal uzanım (derece).</summary>
    public float Support(float psiDeg)
    {
        float x = Mathf.Repeat(psiDeg, 360f) / 360f * Azimuths;
        int i0 = Mathf.FloorToInt(x) % Azimuths, i1 = (i0 + 1) % Azimuths;
        return Mathf.Lerp(support[i0], support[i1], x - Mathf.Floor(x));
    }

    public float MaxSupport()
    {
        float m = 0f;
        foreach (float s in support) m = Mathf.Max(m, s);
        return m;
    }

    /// <summary>Kök uzayındaki bir yönün ayak izi azimutu (derece).</summary>
    public float Azimuth(Vector3 dirRoot)
    {
        Vector3 t = dirRoot - axis * Vector3.Dot(dirRoot, axis);
        return Mathf.Atan2(Vector3.Dot(t, right), Vector3.Dot(t, front)) * Mathf.Rad2Deg;
    }
}

/// <summary>Bir kökün pirinç merkezine göre yerleşimi (R1 birimi). Yerel dönüşüm:
/// konum = merkez + R·lift·pivot, dönüş = rotation, ölçek = R·lift·scale.</summary>
public struct ToppingR1Pose
{
    public Quaternion rotation;
    /// <summary>Açısal ölçek (1 = R1 boyutu). Küçültme pirinç yüzeyindeki bir pivot etrafında yapılır.</summary>
    public float scale;
    public Vector3 pivot;
    /// <summary>Pirinç merkezine göre dışa kaldırma (katman oturması).</summary>
    public float lift;
    public ToppingR1Region region;
    /// <summary>Katmanlıysa eşinin anahtarı.</summary>
    public string partner;

    public static ToppingR1Pose Identity => new ToppingR1Pose { rotation = Quaternion.identity, scale = 1f, lift = 1f };

    public bool Approximately(ToppingR1Pose o) =>
        Quaternion.Angle(rotation, o.rotation) < 0.01f && Mathf.Abs(scale - o.scale) < 1e-4f && Mathf.Abs(lift - o.lift) < 1e-4f &&
        (pivot - o.pivot).sqrMagnitude < 1e-8f;

    public override string ToString() =>
        $"{region}{(partner != null ? " on " + partner : "")} k {scale:0.00} lift {lift:0.000} up {rotation * Vector3.up}";
}

/// <summary>R1'in beş bölgesi (Placement.json "regions") ve katmanlı yerleşim türleri.</summary>
public enum ToppingR1Region { NorthGarnish, UpperShoulder, Equator, LowerShoulder, SouthGarnish, Stacked, Underlay, OnHost }

/// <summary>
/// SE417 Challenge: R1 kompozisyonlarının uyarlanabilir yerleşimi (saf veri; sahneye dokunmaz). Sonuç yalnız sıralı
/// benzersiz kümeye bağlıdır (toplama sırası ve tekrar değiştirmez). Kökler yalnız pirinç merkezi etrafında döndürülür,
/// küçültülür ya da dışa kaldırılır; aynalama, kopya ve geometri değişikliği yoktur.
/// 1) Şeritler ekvatordadır (tek şerit kendi varyantı, birden fazlası tek birleşik kök); bant enlemi köşelerden ölçülür.
/// 2) Katmanlar: ana kompozisyon eşinin üstünde aynen (Shrimp → Avocado), shiso eşinin altında (kaydırılmış, döndürülmüş),
///    garnitür eşinin üstünde (alt yüzeyi eşin üstüne oturacak kadar dışa kaldırılır). Her eş en fazla bir alt katman ve
///    bir garnitür alır.
/// 3) Kümeler (ana kompozisyon + katmanları) üst ve alt omuz halkalarına dağılır; eşsiz garnitürler kuzey, sonra güney
///    kutbuna. Kompozisyonların önü şeride bakar.
/// 4) Her yarımküre tek bir açısal ölçek alır (en büyük sığan, en az minFitScale): şerit, kutup ve halka komşuları
///    regionGap boşlukla sığar. Tek küme ve boş kutupta küme kutbun üstünde yazıldığı gibi durur (Aşama 3 ile aynı).
/// </summary>
public static class ToppingR1Layout
{
    public sealed class Item
    {
        public string key;
        public ToppingR1Layer layer;
        public string[] restsOn;
        public ToppingR1Footprint fp;
        /// <summary>İsteğe bağlı: A/B/C varyantlarının ayak izleri (şablon yerleşimi varyant seçer).</summary>
        public ToppingR1Footprint[] variants;
        /// <summary>Şerit ya da birleşik kök: temsil ettiği şerit malzemeleri.</summary>
        public string[] members;
    }

    sealed class Cluster
    {
        public Item host;
        public readonly List<Item> stacked = new List<Item>();
        public Item underlay, garnish;
        public Quaternion underRel = Quaternion.identity;
        public float hostLift = 1f, garnishLift = 1f, garnishScale = 1f;
        public ToppingR1Footprint fp;
        public float sBelt, sPole, sSide;
        public bool Contains(string k) => host.key == k || stacked.Exists(i => i.key == k);
    }

    sealed class Hemisphere
    {
        public bool north;
        public float beltEdge;
        public readonly List<Cluster> ring = new List<Cluster>();
        public readonly List<Item> pole = new List<Item>();
        public float scale = 1f, latitude, poleOff;
        public bool clusterAtPole;
        public float worstMargin = float.PositiveInfinity;
    }

    public sealed class Report
    {
        public float beltHi, beltLo;
        public float upperScale = 1f, lowerScale = 1f, upperLatitude, lowerLatitude;
        public int upperCount, lowerCount, northGarnish, southGarnish;
        /// <summary>Komşular arası en küçük açısal pay (derece; negatif = ayak izi örtüşmesi).</summary>
        public float worstMargin = float.PositiveInfinity;
        /// <summary>Şablon yerleşimi: seçilen Astra referansı, varyant değişimi, en küçük ölçek, eşinin üstünde taşınan garnitür.</summary>
        public string template;
        public int variantSwaps, hosted;
        public float minScale = 1f;
        public override string ToString() =>
            (template != null ? $"template {template}, swaps {variantSwaps}, hosted {hosted}, min k {minScale:0.00}; " : "") +
            $"belt {beltLo:0.0}..{beltHi:0.0}°, upper {upperCount}×k{upperScale:0.00} @{upperLatitude:0.0}°, lower {lowerCount}×k{lowerScale:0.00} @{lowerLatitude:0.0}°, " +
            $"poles N{northGarnish}/S{southGarnish}, worst margin {(float.IsPositiveInfinity(worstMargin) ? "—" : worstMargin.ToString("0.0") + "°")}";
    }

    /// <summary>items sıralı anahtar sırasındadır (şerit ya da birleşik kök dahil). Sonuç her item için bir poz içerir.</summary>
    public static Report Solve(List<Item> items, ToppingR1Set s, Dictionary<string, ToppingR1Pose> poses)
    {
        poses.Clear();
        var report = new Report();
        float gap = s.regionGap;

        // 1) Şerit bandı
        float hi = 0f, lo = 0f;
        bool anyRibbon = false;
        foreach (Item it in items)
        {
            if (it.layer != ToppingR1Layer.Ribbon) continue;
            anyRibbon = true;
            poses[it.key] = new ToppingR1Pose { rotation = Quaternion.identity, scale = 1f, lift = 1f, region = ToppingR1Region.Equator };
            var lats = new List<float>();
            foreach (Vector3 p in it.fp.points) if (p.sqrMagnitude > 1e-8f) lats.Add(Mathf.Asin(Mathf.Clamp(p.y / p.magnitude, -1f, 1f)) * Mathf.Rad2Deg);
            lats.Sort();
            if (lats.Count == 0) continue;
            hi = Mathf.Max(hi, lats[Mathf.RoundToInt(s.beltPercentile * (lats.Count - 1))]);
            lo = Mathf.Min(lo, lats[Mathf.RoundToInt((1f - s.beltPercentile) * (lats.Count - 1))]);
        }
        report.beltHi = hi; report.beltLo = lo;

        // 2) Katmanlar
        var present = new Dictionary<string, Item>();
        foreach (Item it in items) present[it.key] = it;
        var clusters = new List<Cluster>();
        var byKey = new Dictionary<string, Cluster>();
        var mains = items.FindAll(i => i.layer == ToppingR1Layer.Main);
        foreach (Item m in mains)
            if (StackPartner(m, present) == null) { var c = new Cluster { host = m }; clusters.Add(c); byKey[m.key] = c; }
        foreach (Item m in mains)
        {
            Item partner = StackPartner(m, present);
            if (partner == null) continue;
            Cluster c = byKey[partner.key];
            c.stacked.Add(m);
            byKey[m.key] = c;
        }
        foreach (Item u in items.FindAll(i => i.layer == ToppingR1Layer.Underlay))
        {
            Cluster target = null;
            if (u.restsOn != null)
                foreach (string k in u.restsOn)
                    if (present.ContainsKey(k) && byKey.TryGetValue(k, out Cluster c) && c.underlay == null) { target = c; break; }
            if (target != null) { target.underlay = u; continue; }
            var own = new Cluster { host = u };
            clusters.Add(own);
            byKey[u.key] = own;
        }
        var poleItems = new List<Item>();
        foreach (Item g in items.FindAll(i => i.layer == ToppingR1Layer.Garnish))
        {
            Cluster target = null;
            if (g.restsOn != null)
                foreach (string k in g.restsOn)
                    if (present.ContainsKey(k) && byKey.TryGetValue(k, out Cluster c) && c.Contains(k) && c.garnish == null) { target = c; break; }
            if (target != null) target.garnish = g; else poleItems.Add(g);
        }
        foreach (Cluster c in clusters) BuildCluster(c, s);

        // 3) Yarımküreler. Kümeler büyükten küçüğe (eşitse anahtar) sıralanır ve kapasitesi olan, toplam uzanımı küçük
        //    yarımküreye verilir. Aday bölüşümler (üst halka ve kuzey kutbu sayısı) arasından ortak ölçeği en büyük olan seçilir;
        //    eşitlikte üst yarımküresi kalabalık olan (önce denenen) kalır. İki yarımküre aynı ölçeği kullanır.
        clusters.Sort((a, b) =>
        {
            int c = Layers(b).CompareTo(Layers(a));   // en katmanlı küme önce (üst yarımküreye düşer)
            if (c == 0) c = Size(b).CompareTo(Size(a));
            return c != 0 ? c : string.CompareOrdinal(a.host.key, b.host.key);
        });
        int n = clusters.Count, ng = poleItems.Count;
        var nuOptions = new List<int> { n <= 2 ? n : (n + 1) / 2 };
        if (n >= 3 && n / 2 != nuOptions[0]) nuOptions.Add(n / 2);
        var ngOptions = new List<int> { (ng + 1) / 2 };
        if (ng / 2 != ngOptions[0]) ngOptions.Add(ng / 2);
        Hemisphere up = null, down = null;
        float bestK = -1f;
        foreach (int nu in nuOptions)
            foreach (int ngN in ngOptions)
            {
                var u = new Hemisphere { north = true, beltEdge = anyRibbon ? hi : 0f };
                var d = new Hemisphere { north = false, beltEdge = anyRibbon ? -lo : 0f };
                float su = 0f, sd = 0f;
                foreach (Cluster c in clusters)
                {
                    bool toUp = u.ring.Count < nu && (d.ring.Count >= n - nu || su <= sd);
                    if (toUp) { u.ring.Add(c); su += Size(c); } else { d.ring.Add(c); sd += Size(c); }
                }
                for (int i = 0; i < ng; i++) (i < ngN ? u : d).pole.Add(poleItems[i]);
                float k = Mathf.Min(FitScale(u, s, gap), FitScale(d, s, gap));
                if (k > bestK + 1e-4f) { bestK = k; up = u; down = d; }
            }
        if (up == null) { up = new Hemisphere { north = true }; down = new Hemisphere { north = false }; bestK = 1f; }
        Arrange(up, bestK, gap);
        Arrange(down, bestK, gap);
        Emit(up, s, poses);
        Emit(down, s, poses);

        report.upperScale = up.scale; report.lowerScale = down.scale;
        report.upperLatitude = up.clusterAtPole ? 90f : up.latitude; report.lowerLatitude = down.clusterAtPole ? -90f : -down.latitude;
        report.upperCount = up.ring.Count; report.lowerCount = down.ring.Count;
        report.northGarnish = up.pole.Count; report.southGarnish = down.pole.Count;
        report.worstMargin = Mathf.Min(up.worstMargin, down.worstMargin);
        return report;
    }

    /// <summary>Ana kompozisyonun aynen üstüne oturduğu, kendisi başka bir ana kompozisyona oturmayan ilk eş.</summary>
    static Item StackPartner(Item m, Dictionary<string, Item> present)
    {
        if (m.restsOn == null) return null;
        foreach (string k in m.restsOn)
        {
            if (!present.TryGetValue(k, out Item p) || p.layer != ToppingR1Layer.Main || p == m) continue;
            bool pStacked = false;
            if (p.restsOn != null) foreach (string k2 in p.restsOn) if (present.TryGetValue(k2, out Item q) && q.layer == ToppingR1Layer.Main && q != p) pStacked = true;
            if (!pStacked) return p;
        }
        return null;
    }

    static void BuildCluster(Cluster c, ToppingR1Set s)
    {
        Item h = c.host;
        var hostPts = new List<Vector3>(h.fp.points);
        foreach (Item st in c.stacked) hostPts.AddRange(st.fp.points);
        float off = 0f;
        if (c.underlay != null)
        {
            off = s.underlayOffset * h.fp.Support(0f);
            c.underRel = Quaternion.AngleAxis(off, Vector3.Cross(h.fp.axis, h.fp.front)) * Quaternion.AngleAxis(s.underlayRoll, h.fp.axis);
            var under = new List<Vector3>(c.underlay.fp.points.Length);
            foreach (Vector3 p in c.underlay.fp.points) under.Add(c.underRel * p);
            c.hostLift = SeatLift(hostPts, under, s);
        }
        var co = new List<ToppingR1Footprint>();
        foreach (Item st in c.stacked) co.Add(st.fp);
        if (c.garnish != null)
        {
            // Garnitür eşinin ayak izi içinde kalır: azimut başına oran, en küçüğü (garnishFit payıyla).
            ToppingR1Footprint gf = c.garnish.fp, hf = h.fp;
            float fit = 1f;
            for (int a = 0; a < ToppingR1Footprint.Azimuths; a++)
                if (gf.support[a] > 1f) fit = Mathf.Min(fit, s.garnishFit * hf.support[a] / gf.support[a]);
            c.garnishScale = Mathf.Clamp(fit, s.minFitScale, 1f);
            var gPts = new List<Vector3>(gf.points.Length);
            foreach (Vector3 p in gf.points) gPts.Add(gf.axis * (1f - c.garnishScale) + p * c.garnishScale);
            var liftedHost = new List<Vector3>(hostPts.Count);
            foreach (Vector3 p in hostPts) liftedHost.Add(p * c.hostLift);
            c.garnishLift = SeatLift(gPts, liftedHost, s);
            co.Add(ToppingR1Footprint.Scaled(gf, c.garnishScale));
        }
        // Dışa kaldırma açıları değiştirmez; küme ayak izi üyelerin uzanımlarından.
        c.fp = ToppingR1Footprint.Composite(h.fp, co, c.underlay?.fp, s.underlayRoll, off);
        c.sBelt = c.fp.Support(0f);
        c.sPole = c.fp.Support(180f);
        c.sSide = Mathf.Max(c.fp.Support(90f), c.fp.Support(270f));
    }

    /// <summary>
    /// Üstteki katmanın alt yüzey köşelerinin seatPercentile'ı desteğin üstüne gelecek dışa kaldırma (pirinç merkezine göre ölçek).
    /// Destek, kutup çevresindeki açısal ızgarada hücre başına en yüksek yarıçaptır.
    /// </summary>
    public static float SeatLift(List<Vector3> top, List<Vector3> support, ToppingR1Set s) =>
        SeatLift(top, support, s, s.seatPercentile, s.maxSeatLift);

    /// <summary>Yüzdelik ve üst sınırı verilen dışa kaldırma (şablon yerleşiminde örtüşen kenarlar için).</summary>
    public static float SeatLift(List<Vector3> top, List<Vector3> support, ToppingR1Set s, float percentile, float maxLift)
    {
        const float cell = 2.5f;
        var grid = new Dictionary<long, float>();
        foreach (Vector3 p in support)
        {
            long key = Cell(p, cell);
            float r = p.magnitude;
            if (!grid.TryGetValue(key, out float cur) || r > cur) grid[key] = r;
        }
        var radii = new List<float>(top.Count);
        foreach (Vector3 p in top) radii.Add(p.magnitude);
        radii.Sort();
        if (radii.Count == 0) return 1f;
        float under = radii[Mathf.RoundToInt(0.35f * (radii.Count - 1))];
        var need = new List<float>();
        foreach (Vector3 p in top)
        {
            float r = p.magnitude;
            if (r > under || r < 1e-4f) continue;
            // Kendi hücresi; boşsa komşu hücrelerin en yükseği (eğimde fazla kaldırmasın diye önce yalnız kendi hücresi).
            long c0 = Cell(p, cell);
            if (!grid.TryGetValue(c0, out float best))
            {
                best = 0f;
                int cx = (int)(c0 >> 32), cz = (int)(c0 & 0xffffffff);
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                        if (grid.TryGetValue(((long)(cx + dx) << 32) | (uint)(cz + dz), out float sr)) best = Mathf.Max(best, sr);
            }
            if (best > 0f) need.Add((best + s.seatClearance) / r);
        }
        if (need.Count < 5) return 1f;
        need.Sort();
        return Mathf.Clamp(need[Mathf.RoundToInt(Mathf.Clamp01(percentile) * (need.Count - 1))], 1f, maxLift);
    }

    /// <summary>
    /// Bir nokta kümesinin oturma hücreleri ve yarıçapları; SeatLift'in her çağrıda noktaları yeniden hücrelemesini önler.
    /// Değerler SeatLift'in kendi hesabıyla birebir aynıdır (aynı vektörden aynı Cell ve magnitude).
    /// </summary>
    public sealed class SeatCells
    {
        public long[] cell;
        public float[] r;
        public int Count => r.Length;

        public static SeatCells From(List<Vector3> pts)
        {
            var c = new SeatCells { cell = new long[pts.Count], r = new float[pts.Count] };
            for (int i = 0; i < pts.Count; i++) { c.cell[i] = Cell(pts[i], SeatCell); c.r[i] = pts[i].magnitude; }
            return c;
        }
    }

    const float SeatCell = 2.5f;
    // Hücre koordinatları |x|, |z| ≤ 72 (θ ≤ 180°, hücre 2,5°); komşular için ±1 pay. Boş hücre = −1 (yarıçaplar ≥ 0).
    const int GridOff = 75, GridSize = 151;
    static readonly float[] seatGrid = NewGrid();
    static readonly List<int> seatTouched = new List<int>();
    static float[] seatRadii = new float[2048], seatNeed = new float[2048];

    static float[] NewGrid() { var g = new float[GridSize * GridSize]; for (int i = 0; i < g.Length; i++) g[i] = -1f; return g; }

    static int GridIndex(long c)
    {
        int x = (int)(c >> 32) + GridOff, z = (int)(c & 0xffffffff) + GridOff;
        return x < 0 || z < 0 || x >= GridSize || z >= GridSize ? -1 : x * GridSize + z;
    }

    static int GridIndex(int cx, int cz)
    {
        int x = cx + GridOff, z = cz + GridOff;
        return x < 0 || z < 0 || x >= GridSize || z >= GridSize ? -1 : x * GridSize + z;
    }

    /// <summary>
    /// Sıralı dizideki k. elemanın değeri (Array.Sort sonrası a[k] ile aynı değer); yalnız ilk n eleman, yerinde.
    /// </summary>
    static float Select(float[] a, int n, int k)
    {
        int lo = 0, hi = n - 1;
        while (lo < hi)
        {
            float pivot = a[(lo + hi) >> 1];
            int i = lo, j = hi;
            while (i <= j)
            {
                while (a[i] < pivot) i++;
                while (a[j] > pivot) j--;
                if (i <= j) { float t = a[i]; a[i] = a[j]; a[j] = t; i++; j--; }
            }
            if (k <= j) hi = j;
            else if (k >= i) lo = i;
            else break;
        }
        return a[k];
    }

    /// <summary>SeatLift(top, support, …) ile aynı sonuç; noktalar önceden hücrelenmiş (destek birden çok kümenin birleşimi).</summary>
    public static float SeatLift(SeatCells top, List<SeatCells> support, ToppingR1Set s, float percentile, float maxLift)
    {
        float[] grid = seatGrid;
        List<int> touched = seatTouched;
        try
        {
            foreach (SeatCells sc in support)
                for (int i = 0; i < sc.r.Length; i++)
                {
                    int gi = GridIndex(sc.cell[i]);
                    if (gi < 0) continue;
                    float r = sc.r[i];
                    float cur = grid[gi];
                    if (cur < 0f) { touched.Add(gi); grid[gi] = r; }
                    else if (r > cur) grid[gi] = r;
                }
            int n = top.r.Length;
            if (n == 0) return 1f;
            if (seatRadii.Length < n) { seatRadii = new float[n]; seatNeed = new float[n]; }
            System.Array.Copy(top.r, seatRadii, n);
            float under = Select(seatRadii, n, Mathf.RoundToInt(0.35f * (n - 1)));
            int m = 0;
            for (int i = 0; i < n; i++)
            {
                float r = top.r[i];
                if (r > under || r < 1e-4f) continue;
                long c0 = top.cell[i];
                int g0 = GridIndex(c0);
                float best = g0 >= 0 ? grid[g0] : -1f;
                if (best < 0f)
                {
                    best = 0f;
                    int cx = (int)(c0 >> 32), cz = (int)(c0 & 0xffffffff);
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            int gi = GridIndex(cx + dx, cz + dz);
                            if (gi >= 0 && grid[gi] >= 0f) best = Mathf.Max(best, grid[gi]);
                        }
                }
                if (best > 0f) seatNeed[m++] = (best + s.seatClearance) / r;
            }
            if (m < 5) return 1f;
            return Mathf.Clamp(Select(seatNeed, m, Mathf.RoundToInt(Mathf.Clamp01(percentile) * (m - 1))), 1f, maxLift);
        }
        finally
        {
            foreach (int gi in touched) grid[gi] = -1f;
            touched.Clear();
        }
    }

    static long Cell(Vector3 p, float cell)
    {
        Vector3 d = p.normalized;
        float theta = Mathf.Acos(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
        float phi = Mathf.Atan2(d.z, d.x);
        int x = Mathf.FloorToInt(theta * Mathf.Cos(phi) / cell), z = Mathf.FloorToInt(theta * Mathf.Sin(phi) / cell);
        return ((long)x << 32) | (uint)z;
    }

    // ------------------------------------------------------------------ yarımküre

    static float PoleReach(Hemisphere h, float gap, out float off)
    {
        off = 0f;
        int m = h.pole.Count;
        if (m == 0) return 0f;
        if (m == 1) return h.pole[0].fp.MaxSupport();
        float away = 0f;
        foreach (Item g in h.pole) { off = Mathf.Max(off, g.fp.Support(180f) + gap * 0.5f); away = Mathf.Max(away, g.fp.Support(0f)); }
        return off + away;
    }

    static float RingDistance(float lat, int n)
    {
        float la = lat * Mathf.Deg2Rad, dl = 2f * Mathf.PI / n;
        float c = Mathf.Sin(la) * Mathf.Sin(la) + Mathf.Cos(la) * Mathf.Cos(la) * Mathf.Cos(dl);
        return Mathf.Acos(Mathf.Clamp(c, -1f, 1f)) * Mathf.Rad2Deg;
    }

    /// <summary>k ölçeğinde sığma: en kötü pay (derece; ≥ 0 sığar). Halka enlemini en düşük uygun değere koyar.</summary>
    static float Margin(Hemisphere h, float k, float gap, out float lat, out bool atPole)
    {
        float reach = PoleReach(h, gap, out _) * k;
        int n = h.ring.Count;
        float bottom = h.beltEdge + gap;
        lat = 0f; atPole = false;
        if (n == 0) return h.pole.Count == 0 ? float.PositiveInfinity : (90f - h.beltEdge - gap) - reach;
        if (n == 1 && h.pole.Count == 0)
        {
            atPole = true;
            return (90f - bottom) - k * h.ring[0].fp.MaxSupport();
        }
        float top = h.pole.Count > 0 ? 90f - reach - gap : 90f - gap * 0.5f;
        foreach (Cluster c in h.ring) lat = Mathf.Max(lat, bottom + k * c.sBelt);
        float margin = float.PositiveInfinity;
        foreach (Cluster c in h.ring) margin = Mathf.Min(margin, top - (lat + k * c.sPole));
        if (n >= 2)
        {
            float d = RingDistance(lat, n);
            for (int i = 0; i < n; i++)
            {
                Cluster a = h.ring[i], b = h.ring[(i + 1) % n];
                margin = Mathf.Min(margin, d - k * (a.sSide + b.sSide) - gap);
                if (n == 2) break;
            }
        }
        return margin;
    }

    static float Size(Cluster c) => c.sBelt + c.sPole + 2f * c.sSide;
    static int Layers(Cluster c) => 1 + c.stacked.Count + (c.underlay != null ? 1 : 0) + (c.garnish != null ? 1 : 0);

    /// <summary>Yarımkürenin sığdığı en büyük açısal ölçek (en az minFitScale; boşsa 1).</summary>
    static float FitScale(Hemisphere h, ToppingR1Set s, float gap)
    {
        if (h.ring.Count == 0 && h.pole.Count == 0) return 1f;
        if (Margin(h, 1f, gap, out _, out _) >= 0f) return 1f;
        float lo = s.minFitScale, hiK = 1f;
        if (Margin(h, lo, gap, out _, out _) < 0f) return lo;
        for (int it = 0; it < 24; it++) { float mid = (lo + hiK) * 0.5f; if (Margin(h, mid, gap, out _, out _) >= 0f) lo = mid; else hiK = mid; }
        return lo;
    }

    /// <summary>Ortak ölçekte halka enlemi: boşluk varsa şerit ile kutup arasında ortalanır (komşular sığmaya devam ederse).</summary>
    static void Arrange(Hemisphere h, float k, float gap)
    {
        h.scale = k;
        PoleReach(h, gap, out h.poleOff);
        h.worstMargin = Margin(h, k, gap, out h.latitude, out h.clusterAtPole);
        int n = h.ring.Count;
        if (n == 0 || h.clusterAtPole || h.worstMargin <= 0f) return;
        float reach = PoleReach(h, gap, out _) * k;
        float top = h.pole.Count > 0 ? 90f - reach - gap : 90f - gap * 0.5f;
        float highest = float.PositiveInfinity;
        foreach (Cluster c in h.ring) highest = Mathf.Min(highest, top - k * c.sPole);
        float mid = (h.latitude + highest) * 0.5f;
        if (mid <= h.latitude) return;
        if (n >= 2)
        {
            float d = RingDistance(mid, n);
            for (int i = 0; i < n; i++)
            {
                Cluster a = h.ring[i], b = h.ring[(i + 1) % n];
                if (d - k * (a.sSide + b.sSide) - gap < 0f) return;
                if (n == 2) break;
            }
        }
        h.latitude = mid;
    }

    // ------------------------------------------------------------------ pozlar

    static Vector3 Dir(float lat, float lon)
    {
        float la = lat * Mathf.Deg2Rad, lo = lon * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(la) * Mathf.Sin(lo), Mathf.Sin(la), Mathf.Cos(la) * Mathf.Cos(lo));
    }

    /// <summary>Hedef yönde, ekvatora bakan teğet (kutupta +Z ya da −Z).</summary>
    static Vector3 TowardEquator(Vector3 t, bool north)
    {
        Vector3 e = Vector3.Cross(Vector3.up, t);
        if (e.sqrMagnitude < 1e-6f) return north ? Vector3.forward : Vector3.back;
        Vector3 nt = Vector3.Cross(t, e.normalized);   // kuzeye teğet
        return north ? -nt : nt;
    }

    static Quaternion Orient(ToppingR1Footprint fp, Vector3 target, Vector3 front) =>
        Quaternion.LookRotation(front, target) * Quaternion.Inverse(Quaternion.LookRotation(fp.front, fp.axis));

    static Vector3 Pivot(Vector3 target, float k, float meanAngle, ToppingR1Set s)
    {
        if (k >= 0.9999f) return Vector3.zero;
        float sink = (1f - k) * (1f - Mathf.Cos(k * meanAngle * Mathf.Deg2Rad));
        return target * ((1f - k) + s.shrinkCenterLift * sink);
    }

    static void Emit(Hemisphere h, ToppingR1Set s, Dictionary<string, ToppingR1Pose> poses)
    {
        float k = h.scale;
        ToppingR1Region shoulder = h.north ? ToppingR1Region.UpperShoulder : ToppingR1Region.LowerShoulder;
        ToppingR1Region pole = h.north ? ToppingR1Region.NorthGarnish : ToppingR1Region.SouthGarnish;
        Quaternion flip = h.north ? Quaternion.identity : Quaternion.AngleAxis(180f, Vector3.right);
        int n = h.ring.Count;
        for (int i = 0; i < n; i++)
        {
            Cluster c = h.ring[i];
            Quaternion q;
            Vector3 t;
            if (h.clusterAtPole)
            {
                // Kutupta yazıldığı gibi (güneyde X ekseni etrafında 180°): Aşama 3'teki katmanlı yemek.
                q = flip;
                t = q * c.fp.axis;
            }
            else
            {
                float lon = h.north ? s.upperRingPhase + 360f * i / n : s.lowerRingPhase + 360f * (i + 0.5f) / n;
                t = Dir(h.north ? h.latitude : -h.latitude, lon);
                q = Orient(c.fp, t, TowardEquator(t, h.north));
            }
            Vector3 pv = Pivot(t, k, c.fp.meanAngle, s);
            poses[c.host.key] = new ToppingR1Pose { rotation = q, scale = k, pivot = pv, lift = c.hostLift, region = shoulder };
            foreach (Item st in c.stacked)
                poses[st.key] = new ToppingR1Pose { rotation = q, scale = k, pivot = pv, lift = c.hostLift, region = ToppingR1Region.Stacked, partner = c.host.key };
            if (c.underlay != null)
                poses[c.underlay.key] = new ToppingR1Pose { rotation = q * c.underRel, scale = k, pivot = pv, lift = 1f, region = ToppingR1Region.Underlay, partner = c.host.key };
            if (c.garnish != null)
            {
                float kg = k * c.garnishScale;
                poses[c.garnish.key] = new ToppingR1Pose { rotation = q, scale = kg, pivot = Pivot(t, kg, c.garnish.fp.meanAngle, s), lift = c.garnishLift, region = ToppingR1Region.OnHost, partner = c.host.key };
            }
        }
        int m = h.pole.Count;
        for (int j = 0; j < m; j++)
        {
            Item g = h.pole[j];
            Quaternion q;
            Vector3 t;
            if (m == 1) { q = flip; t = q * g.fp.axis; }
            else
            {
                float lat = 90f - k * h.poleOff;
                t = Dir(h.north ? lat : -lat, 360f * j / m + (h.north ? s.upperRingPhase : s.lowerRingPhase));
                q = Orient(g.fp, t, TowardEquator(t, h.north));
            }
            poses[g.key] = new ToppingR1Pose { rotation = q, scale = k, pivot = Pivot(t, k, g.fp.meanAngle, s), lift = 1f, region = pole };
        }
    }
}
