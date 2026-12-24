using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SE417 Challenge: R1 kompozisyonlarının Astra V3 şablonlarından uyarlanan yerleşimi (saf veri; sahneye dokunmaz).
/// Sonuç yalnız sıralı benzersiz kümeye bağlıdır. Kökler yalnız pirinç merkezi etrafında döner, gerekirse az küçülür
/// ya da dışa kalkar; R1 geometrisi, aynalama ve kopya yok.
/// 1) Kümeye en benzeyen Astra referansı seçilir (Jaccard). Her malzeme dönüşünü ve varyantını o referanstan, yoksa onu
///    içeren en benzer referanstan alır. Referansla aynı yarımküre kümesi şablondaki gibi kalır.
/// 2) Şeritler ekvatorda; birleşik kök Astra'daki dikiş yerine döner (beltYaw).
/// 3) Garnitür şablonda eşinin üstündeyse (Kinpaku → Maguro) eşiyle birlikte taşınır; kutup garnitürleri kutupta kalır.
/// 4) Diğer yarımkürelerde halka enlemi sayıya göre (Astra), boylamlar şablon sırasını koruyarak ayak izi genişliğine göre
///    dağılır; her kompozisyon şablondaki duruşunu (meridyene göre) korur.
/// 5) Doğal örtüşmeyi aşan komşularda önce A/B/C varyantı, sonra (minScale'e kadar) ölçek uyarlanır.
/// 6) Örtüşen kenarlarda öncelik sırası yüksek olan alttakinin üstüne oturacak kadar (sınırlı) dışa kalkar.
/// </summary>
public static class ToppingR1TemplateLayout
{
    sealed class P
    {
        public ToppingR1Layout.Item it;
        public int variant;
        public Quaternion q = Quaternion.identity;
        public float k = 1f, lift = 1f;
        public Vector3 pivot;
        public bool north, pole, exact, hostedFlag;
        public P host;
        public Quaternion rel = Quaternion.identity;
        public ToppingR1TemplatePlacement tp;
        public ToppingR1TemplateReference r;
        public float templateLon;
        public int priority;
        public ToppingR1Footprint Fp => it.variants != null && variant < it.variants.Length && it.variants[variant] != null ? it.variants[variant] : it.fp;
        public Vector3 T => q * Fp.axis;
    }

    public static ToppingR1Layout.Report Solve(List<ToppingR1Layout.Item> items, ToppingR1Templates tpl, ToppingR1Set s,
        Dictionary<string, ToppingR1Pose> poses, Dictionary<string, int> variants)
    {
        poses.Clear();
        variants.Clear();
        var report = new ToppingR1Layout.Report();

        // Küme (şerit üyeleri dahil) ve referans.
        var keys = new HashSet<string>();
        foreach (ToppingR1Layout.Item it in items)
        {
            if (it.layer == ToppingR1Layer.Ribbon && it.members != null) foreach (string m in it.members) keys.Add(m);
            else keys.Add(it.key);
        }
        ToppingR1TemplateReference chosen = Best(tpl, keys, null);
        bool exactSet = chosen != null && chosen.placements.Count == keys.Count && chosen.placements.TrueForAll(tp => tp != null && keys.Contains(tp.key));
        report.template = chosen != null ? chosen.name : "—";

        // 1) Şeritler
        float beltHi = 0f, beltLo = 0f;
        var beltPts = new List<Vector3>();
        foreach (ToppingR1Layout.Item it in items)
        {
            if (it.layer != ToppingR1Layer.Ribbon) continue;
            Quaternion q = Quaternion.AngleAxis(tpl.BeltYaw(it.key), Vector3.up);
            poses[it.key] = new ToppingR1Pose { rotation = q, scale = 1f, lift = 1f, region = ToppingR1Region.Equator };
            variants[it.key] = 0;
            var lats = new List<float>();
            foreach (Vector3 p in it.fp.points)
            {
                if (p.sqrMagnitude < 1e-8f) continue;
                beltPts.Add(q * p);
                lats.Add(Mathf.Asin(Mathf.Clamp(p.y / p.magnitude, -1f, 1f)) * Mathf.Rad2Deg);
            }
            if (lats.Count == 0) continue;
            lats.Sort();
            beltHi = Mathf.Max(beltHi, lats[Mathf.RoundToInt(s.beltPercentile * (lats.Count - 1))]);
            beltLo = Mathf.Min(beltLo, lats[Mathf.RoundToInt((1f - s.beltPercentile) * (lats.Count - 1))]);
        }
        report.beltHi = beltHi; report.beltLo = beltLo;

        // 2) Şablon dönüşleri
        var all = new List<P>();
        var byKey = new Dictionary<string, P>();
        foreach (ToppingR1Layout.Item it in items)
        {
            if (it.layer == ToppingR1Layer.Ribbon) continue;
            ToppingR1TemplateReference r = chosen != null && chosen.Find(it.key) != null ? chosen : Best(tpl, keys, it.key);
            var p = new P { it = it, r = r, tp = r?.Find(it.key), priority = tpl.Priority(it.key, it.layer) };
            p.exact = r == chosen && p.tp != null;
            int nv = it.variants != null ? it.variants.Length : 1;
            p.variant = p.tp != null ? Mathf.Clamp(p.tp.variant, 0, Mathf.Max(0, nv - 1)) : 0;
            if (p.Fp == null) p.variant = 0;
            p.q = p.tp != null ? p.tp.rotation : Quaternion.identity;
            all.Add(p);
            byKey[it.key] = p;
        }

        // 3) Eşinin üstünde taşınan garnitürler
        foreach (P g in all)
        {
            if (g.it.layer != ToppingR1Layer.Garnish) continue;
            if (Lat(g.T) > 60f || Lat(g.T) < -60f)
            {
                // Kutup garnitürü; ancak şablonda eşinin hemen üstündeyse (Set06 Ikura → Salmon) eşiyle gider.
                if (TryTemplateHost(g, byKey, tpl, out P h, out Quaternion rel)) { g.host = h; g.rel = rel; }
                continue;
            }
            if (TryTemplateHost(g, byKey, tpl, out P host, out Quaternion r2)) { g.host = host; g.rel = r2; continue; }
            // Şablonda eşi yok: ilk bulunan uyumlu eş, yoksa en öncelikli ana kompozisyon (Kinpaku "en dıştaki yüzey").
            P first = null;
            if (g.it.restsOn != null) foreach (string k in g.it.restsOn) if (byKey.TryGetValue(k, out P c) && c.it.layer == ToppingR1Layer.Main) { first = c; break; }
            if (first == null)
                foreach (P c in all)
                    if (c.it.layer == ToppingR1Layer.Main && (first == null || c.priority > first.priority || (c.priority == first.priority && string.CompareOrdinal(c.it.key, first.it.key) < 0))) first = c;
            if (first != null) { g.host = first; g.rel = Quaternion.identity; }
            else { g.q = Quaternion.identity; g.exact = false; }
        }
        foreach (P p in all) p.hostedFlag = p.host != null;

        // 4) Sınıflandırma
        var ring = new List<P>();
        foreach (P p in all)
        {
            if (p.hostedFlag) continue;
            float lat = Lat(p.T);
            p.north = lat >= 0f;
            p.pole = p.it.layer == ToppingR1Layer.Garnish;
            if (!p.pole) ring.Add(p);
        }

        // 5) Yarımküre dengesi
        for (int guard = 0; guard < 8; guard++)
        {
            int nu = ring.FindAll(p => p.north).Count, nl = ring.Count - nu;
            if (Mathf.Abs(nu - nl) <= tpl.maxHemisphereImbalance) break;
            bool fromNorth = nu > nl;
            P move = null;
            foreach (P p in ring)
                if (p.north == fromNorth && (move == null || p.Fp.MaxSupport() < move.Fp.MaxSupport() - 1e-4f ||
                    (Mathf.Abs(p.Fp.MaxSupport() - move.Fp.MaxSupport()) <= 1e-4f && string.CompareOrdinal(p.it.key, move.it.key) < 0))) move = p;
            if (move == null) break;
            Vector3 t = move.T, t2 = new Vector3(t.x, -t.y, t.z).normalized;
            move.q = Quaternion.AngleAxis(180f, t2) * Quaternion.FromToRotation(t, t2) * move.q;
            move.north = !move.north;
            move.exact = false;
        }

        // 6) Halkalar
        int swaps = 0;
        float minK = 1f;
        foreach (bool north in new[] { true, false })
        {
            List<P> h = ring.FindAll(p => p.north == north);
            if (h.Count == 0) continue;
            bool exact = exactSet && h.TrueForAll(p => p.exact);
            float edge = north ? beltHi : -beltLo;
            bool poleBusy = all.Exists(p => p.pole && !p.hostedFlag && p.north == north);
            if (!exact)
            {
                int nEff = h.Count == 1 && poleBusy ? Mathf.Max(1, tpl.poleOccupiedCount) : h.Count;
                float lat = ToppingR1Templates.ByCount(north ? tpl.upperLatitudeByCount : tpl.lowerLatitudeByCount, nEff);
                foreach (P p in h) p.templateLon = Lon(p.T);
                h.Sort((a, b) => { int c = a.templateLon.CompareTo(b.templateLon); return c != 0 ? c : string.CompareOrdinal(a.it.key, b.it.key); });
                for (int pass = 0; pass < 2; pass++)
                {
                    Arrange(h, north ? lat : -lat);
                    // Varyant: doğal örtüşmeyi aşan kompozisyon en az örtüşen varyanta geçer.
                    bool changed = false;
                    foreach (P p in h)
                    {
                        if (p.it.variants == null || p.it.variants.Length < 2) continue;
                        float allowed = tpl.naturalOverlap;
                        if (Worst(p, h, edge, tpl, all) + allowed >= 0f) continue;
                        int best = p.variant; float bestM = Worst(p, h, edge, tpl, all);
                        int keep = p.variant;
                        for (int v = 0; v < p.it.variants.Length; v++)
                        {
                            if (p.it.variants[v] == null || v == keep) continue;
                            Quaternion q0 = p.q; Vector3 t0 = p.T;
                            p.variant = v;
                            p.q = Quaternion.FromToRotation(p.T, t0) * q0;   // aynı yön, aynı duruş
                            float m = Worst(p, h, edge, tpl, all);
                            if (m > bestM + 0.5f) { best = v; bestM = m; }
                            p.variant = keep; p.q = q0;
                        }
                        if (best != keep)
                        {
                            Vector3 t0 = p.T; Quaternion q0 = p.q;
                            p.variant = best;
                            p.q = Quaternion.FromToRotation(p.T, t0) * q0;
                            swaps++; changed = true;
                        }
                    }
                    if (!changed) break;
                }
                // Ölçek: varyantla çözülmeyen örtüşmede az küçültme (tam boy öncelikli).
                foreach (P p in h)
                {
                    float m = Worst(p, h, edge, tpl, all) + tpl.naturalOverlap;
                    if (m >= 0f) continue;
                    float span = Mathf.Max(1f, p.Fp.MaxSupport() * 2f);
                    p.k = Mathf.Max(tpl.minScale, Mathf.Min(p.k, 1f + m / span));
                }
            }
            float worst = float.PositiveInfinity, sumLat = 0f, kMin = 1f;
            foreach (P p in h) { worst = Mathf.Min(worst, Worst(p, h, edge, tpl, all)); sumLat += Lat(p.T); kMin = Mathf.Min(kMin, p.k); }
            minK = Mathf.Min(minK, kMin);
            report.worstMargin = Mathf.Min(report.worstMargin, worst);
            if (north) { report.upperCount = h.Count; report.upperLatitude = sumLat / h.Count; report.upperScale = kMin; }
            else { report.lowerCount = h.Count; report.lowerLatitude = sumLat / h.Count; report.lowerScale = kMin; }
        }
        foreach (P p in all) if (p.pole && !p.hostedFlag) { if (p.north) report.northGarnish++; else report.southGarnish++; }

        // 7) Pivot (küçültmede) ve katman oturması (öncelik sırasıyla)
        foreach (P p in all) if (!p.hostedFlag) p.pivot = Pivot(p.T, p.k, p.Fp.meanAngle, s);
        var order = all.FindAll(p => !p.hostedFlag);
        order.Sort((a, b) => { int c = a.priority.CompareTo(b.priority); return c != 0 ? c : string.CompareOrdinal(a.it.key, b.it.key); });
        // Noktalar kök başına bir kez hücrelenir (yerleşmiş hali ve lift = 1 hali); sonuç önceki hesapla birebir aynıdır.
        var placed = new List<P>();
        var finalCells = new Dictionary<P, ToppingR1Layout.SeatCells>();
        var pts = new List<Vector3>();
        ToppingR1Layout.SeatCells beltCells = beltPts.Count > 0 ? BeltCells(items, tpl, beltPts) : null;
        var support = new List<ToppingR1Layout.SeatCells>();
        foreach (P p in order)
        {
            support.Clear();
            int supportCount = 0;
            if (p.priority > 1 && beltPts.Count > 0 && Mathf.Abs(Lat(p.T)) - p.k * p.Fp.MaxSupport() < Mathf.Max(beltHi, -beltLo)) { support.Add(beltCells); supportCount += beltCells.Count; }
            foreach (P o in placed)
                if (o.priority < p.priority && Vector3.Angle(o.T, p.T) < p.k * p.Fp.MaxSupport() + o.k * o.Fp.MaxSupport())
                {
                    ToppingR1Layout.SeatCells oc = FinalCells(o, finalCells, pts);
                    support.Add(oc); supportCount += oc.Count;
                }
            if (supportCount > 0)
            {
                float l0 = p.lift; p.lift = 1f; ToppingR1Layout.SeatCells top = CellsAt(p, pts); p.lift = l0;
                p.lift = ToppingR1Layout.SeatLift(top, support, s, tpl.overlapSeatPercentile, tpl.maxOverlapLift);
            }
            placed.Add(p);
        }
        // Taşınan garnitürler: eşinin dönüşü × şablondaki göreli dönüş; eşinin üstüne oturur.
        foreach (P g in all)
        {
            if (!g.hostedFlag) continue;
            P h = g.host;
            g.q = h.q * g.rel;
            g.k = h.k;
            g.pivot = Pivot(g.T, g.k, g.Fp.meanAngle, s);
            support.Clear();
            support.Add(FinalCells(h, finalCells, pts));
            g.lift = 1f;
            g.lift = ToppingR1Layout.SeatLift(CellsAt(g, pts), support, s, s.seatPercentile, s.maxSeatLift);
            report.hosted++;
        }

        // 8) Pozlar
        foreach (P p in all)
        {
            ToppingR1Region region = p.hostedFlag ? ToppingR1Region.OnHost
                : p.pole ? (p.north ? ToppingR1Region.NorthGarnish : ToppingR1Region.SouthGarnish)
                : p.north ? ToppingR1Region.UpperShoulder : ToppingR1Region.LowerShoulder;
            poses[p.it.key] = new ToppingR1Pose { rotation = p.q, scale = p.k, pivot = p.pivot, lift = p.lift, region = region, partner = p.host?.it.key };
            variants[p.it.key] = p.variant;
        }
        report.variantSwaps = swaps;
        report.minScale = minK;
        return report;
    }

    // ------------------------------------------------------------------ yardımcılar

    static ToppingR1TemplateReference Best(ToppingR1Templates tpl, HashSet<string> keys, string mustContain)
    {
        ToppingR1TemplateReference best = null;
        float bestJ = -1f;
        foreach (ToppingR1TemplateReference r in tpl.references)
        {
            if (r == null || (mustContain != null && r.Find(mustContain) == null)) continue;
            int inter = 0;
            foreach (ToppingR1TemplatePlacement p in r.placements) if (p != null && keys.Contains(p.key)) inter++;
            int union = keys.Count + r.placements.Count - inter;
            float j = union > 0 ? inter / (float)union : 0f;
            if (j >= bestJ - 1e-6f) { if (j > bestJ + 1e-6f || best == null || r.placements.Count >= best.placements.Count) best = r; bestJ = Mathf.Max(bestJ, j); }
        }
        return best;
    }

    /// <summary>Garnitürün şablonda bir eşin hemen üstünde durup durmadığı (ve göreli dönüşü).</summary>
    static bool TryTemplateHost(P g, Dictionary<string, P> byKey, ToppingR1Templates tpl, out P host, out Quaternion rel)
    {
        host = null; rel = Quaternion.identity;
        if (g.it.restsOn == null) return false;
        foreach (string hk in g.it.restsOn)
        {
            if (!byKey.TryGetValue(hk, out P h) || h.it.layer == ToppingR1Layer.Garnish) continue;
            ToppingR1TemplateReference best = null;
            ToppingR1TemplatePlacement pg = g.r?.Find(g.it.key), ph = g.r?.Find(hk);
            if (pg != null && ph != null && Vector3.Angle(pg.rotation * g.Fp.axis, ph.rotation * Axis(h, ph.variant)) <= tpl.hostedGarnishAngle) best = g.r;
            if (best == null) continue;
            host = h;
            rel = Quaternion.Inverse(best.Find(hk).rotation) * best.Find(g.it.key).rotation;
            return true;
        }
        return false;
    }

    static Vector3 Axis(P h, int variant)
    {
        ToppingR1Footprint f = h.it.variants != null && variant < h.it.variants.Length && h.it.variants[variant] != null ? h.it.variants[variant] : h.Fp;
        return f.axis;
    }

    /// <summary>Halka: şablon sırası korunur, boylam aralıkları komşu yan uzanımlarıyla orantılı, faz şablona en yakın.</summary>
    static void Arrange(List<P> h, float lat)
    {
        int n = h.Count;
        var w = new float[n];
        float sum = 0f;
        for (int i = 0; i < n; i++) { w[i] = Mathf.Max(5f, h[i].k * Mathf.Max(h[i].Fp.Support(90f), h[i].Fp.Support(270f))); sum += w[i]; }
        var rel = new float[n];
        for (int i = 1; i < n; i++) rel[i] = rel[i - 1] + 360f * (w[i - 1] + w[i]) / (2f * sum);
        float phase;
        if (n == 1) phase = h[0].templateLon;
        else
        {
            Vector2 acc = Vector2.zero;
            for (int i = 0; i < n; i++) { float d = (h[i].templateLon - rel[i]) * Mathf.Deg2Rad; acc += new Vector2(Mathf.Cos(d), Mathf.Sin(d)); }
            phase = Mathf.Atan2(acc.y, acc.x) * Mathf.Rad2Deg;
        }
        for (int i = 0; i < n; i++)
        {
            P p = h[i];
            Vector3 t0 = p.T;
            float lon = phase + rel[i];
            Quaternion yaw = Quaternion.AngleAxis(Mathf.DeltaAngle(Lon(t0), lon), Vector3.up);
            Vector3 t1 = Dir(lat, lon);
            p.q = Quaternion.FromToRotation(yaw * t0, t1) * yaw * p.q;
            p.exact = false;
        }
    }

    /// <summary>Kompozisyonun en kötü payı (derece; negatif = örtüşme): halka komşuları, aynı yarımkürenin kutup garnitürü ve şerit.</summary>
    static float Worst(P p, List<P> h, float beltEdge, ToppingR1Templates tpl, List<P> all)
    {
        float worst = float.PositiveInfinity;
        int i = h.IndexOf(p), n = h.Count;
        if (n >= 2)
        {
            worst = Mathf.Min(worst, Pair(p, h[(i + 1) % n], tpl));
            if (n > 2) worst = Mathf.Min(worst, Pair(p, h[(i + n - 1) % n], tpl));
        }
        foreach (P o in all) if (o.pole && !o.hostedFlag && o.north == p.north) worst = Mathf.Min(worst, Pair(p, o, tpl));
        float lat = Mathf.Abs(Lat(p.T));
        Vector3 toEq = Vector3.ProjectOnPlane(p.north ? Vector3.down : Vector3.up, p.T);
        float sEq = p.k * p.Fp.Support(p.Fp.Azimuth(Quaternion.Inverse(p.q) * toEq));
        if (beltEdge > 0f) worst = Mathf.Min(worst, lat - sEq - beltEdge);
        return worst;
    }

    static float Pair(P a, P b, ToppingR1Templates tpl)
    {
        Vector3 ta = a.T, tb = b.T;
        float d = Vector3.Angle(ta, tb);
        float sa = a.k * a.Fp.Support(a.Fp.Azimuth(Quaternion.Inverse(a.q) * tb));
        float sb = b.k * b.Fp.Support(b.Fp.Azimuth(Quaternion.Inverse(b.q) * ta));
        float extra = (a.it.layer == ToppingR1Layer.Underlay || b.it.layer == ToppingR1Layer.Underlay) ? tpl.underlayExtraOverlap : 0f;
        return d - sa - sb + extra;
    }

    /// <summary>Yerleşmiş kökün (son lift'iyle) hücreleri; kök başına bir kez hesaplanır.</summary>
    static ToppingR1Layout.SeatCells FinalCells(P o, Dictionary<P, ToppingR1Layout.SeatCells> cache, List<Vector3> buf)
    {
        if (cache.TryGetValue(o, out ToppingR1Layout.SeatCells c)) return c;
        c = CellsAt(o, buf);
        cache[o] = c;
        return c;
    }

    // ------------------------------------------------------------------ hücre önbelleği
    // Toplamalar arasında köklerin çoğu aynı pozda kalır (şablon dönüşü, ölçek, pivot, lift). Aynı ayak izi ve bit düzeyinde
    // aynı poz aynı noktaları ve hücreleri verir; bu yüzden önbellekten dönen değer yeniden hesaplanan değerle birebir aynıdır.

    const int CellCacheLimit = 192;
    static readonly Dictionary<CellKey, ToppingR1Layout.SeatCells> cellCache = new Dictionary<CellKey, ToppingR1Layout.SeatCells>();

    readonly struct CellKey : System.IEquatable<CellKey>
    {
        readonly ToppingR1Footprint fp;
        readonly int qx, qy, qz, qw, k, px, py, pz, lift;

        public CellKey(ToppingR1Footprint fp, Quaternion q, float k, Vector3 pivot, float lift)
        {
            this.fp = fp;
            qx = Bits(q.x); qy = Bits(q.y); qz = Bits(q.z); qw = Bits(q.w);
            this.k = Bits(k); px = Bits(pivot.x); py = Bits(pivot.y); pz = Bits(pivot.z); this.lift = Bits(lift);
        }

        static int Bits(float f) => System.BitConverter.SingleToInt32Bits(f);

        public bool Equals(CellKey o) => ReferenceEquals(fp, o.fp) && qx == o.qx && qy == o.qy && qz == o.qz && qw == o.qw
            && k == o.k && px == o.px && py == o.py && pz == o.pz && lift == o.lift;
        public override bool Equals(object obj) => obj is CellKey o && Equals(o);
        public override int GetHashCode()
        {
            unchecked
            {
                int h = fp != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(fp) : 0;
                h = h * 31 + qx; h = h * 31 + qy; h = h * 31 + qz; h = h * 31 + qw;
                h = h * 31 + k; h = h * 31 + px; h = h * 31 + py; h = h * 31 + pz; h = h * 31 + lift;
                return h;
            }
        }
    }

    /// <summary>Kökün o anki pozundaki (p.lift dahil) noktalarının hücreleri; önbellekten ya da bir kez hesaplanarak.</summary>
    static ToppingR1Layout.SeatCells CellsAt(P p, List<Vector3> buf)
    {
        var key = new CellKey(p.Fp, p.q, p.k, p.pivot, p.lift);
        if (cellCache.TryGetValue(key, out ToppingR1Layout.SeatCells c)) return c;
        buf.Clear();
        AddPoints(p, buf);
        c = ToppingR1Layout.SeatCells.From(buf);
        if (cellCache.Count >= CellCacheLimit) cellCache.Clear();
        cellCache[key] = c;
        return c;
    }

    /// <summary>Şerit noktalarının hücreleri; şerit kökü ve dönüşü aynıysa önbellekten.</summary>
    static ToppingR1Layout.SeatCells BeltCells(List<ToppingR1Layout.Item> items, ToppingR1Templates tpl, List<Vector3> beltPts)
    {
        ToppingR1Footprint fp = null; Quaternion q = Quaternion.identity; int n = 0;
        foreach (ToppingR1Layout.Item it in items)
            if (it.layer == ToppingR1Layer.Ribbon) { fp = it.fp; q = Quaternion.AngleAxis(tpl.BeltYaw(it.key), Vector3.up); n++; }
        if (n != 1) return ToppingR1Layout.SeatCells.From(beltPts);   // birden çok şerit kökü olmaz; olursa önbelleksiz
        var key = new CellKey(fp, q, -1f, Vector3.zero, 1f);           // k = −1: kök noktalarından ayrı anahtar
        if (cellCache.TryGetValue(key, out ToppingR1Layout.SeatCells c)) return c;
        c = ToppingR1Layout.SeatCells.From(beltPts);
        if (cellCache.Count >= CellCacheLimit) cellCache.Clear();
        cellCache[key] = c;
        return c;
    }

    static void AddPoints(P p, List<Vector3> dst)
    {
        foreach (Vector3 v in p.Fp.points) dst.Add(p.lift * (p.pivot + p.k * (p.q * v)));
    }

    static float Lat(Vector3 t) => Mathf.Asin(Mathf.Clamp(t.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
    static float Lon(Vector3 t) => Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;

    static Vector3 Dir(float lat, float lon)
    {
        float la = lat * Mathf.Deg2Rad, lo = lon * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(la) * Mathf.Sin(lo), Mathf.Sin(la), Mathf.Cos(la) * Mathf.Cos(lo));
    }

    static Vector3 Pivot(Vector3 target, float k, float meanAngle, ToppingR1Set s)
    {
        if (k >= 0.9999f) return Vector3.zero;
        float sink = (1f - k) * (1f - Mathf.Cos(k * meanAngle * Mathf.Deg2Rad));
        return target * ((1f - k) + s.shrinkCenterLift * sink);
    }
}
