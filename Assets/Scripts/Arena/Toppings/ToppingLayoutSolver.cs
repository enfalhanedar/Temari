using System.Collections.Generic;

/// <summary>Bir kompozisyonun bölgesi.</summary>
public enum ToppingRegion { Hidden, NorthPole, UpperBand, Equator, LowerBand, SouthPole, OnHost }

/// <summary>Çözücü çıktısı: bölge, bölge içi yuva ve o bölgedeki toplam kompozisyon (garnitürde ev sahibi).</summary>
public struct ToppingPlacement
{
    public ToppingRegion region;
    public int slot;
    public int count;
    public ToppingDefinition host;

    public bool Visible => region != ToppingRegion.Hidden;

    public bool SameAs(ToppingPlacement o) => region == o.region && slot == o.slot && count == o.count && host == o.host;

    public override string ToString() =>
        region == ToppingRegion.OnHost ? "OnHost(" + (host != null ? host.name : "?") + ")"
        : region == ToppingRegion.Hidden ? "Hidden" : region + " " + (slot + 1) + "/" + count;
}

/// <summary>
/// Akıllı küresel topping yerleşimi (saf veri; sahneye dokunmaz). Sonuç yalnız toplanan kümeye bağlıdır, sıraya bağlı değildir:
/// 1) Kompozisyonlar nadirlik (büyük önce), öncelik (büyük önce) ve katalog sırasına göre dizilir.
/// 2) Yüzey: üst bant dolana kadar üst bant, sonra alt bant, ikisi de doluysa gizli (yüksek nadirlik kazanır).
///    Sargı: ekvator şeritleri. Garnitür: eşi görünür ve boşsa onun üstü; yoksa kuzey kutbu, sonra güney kutbu.
/// 3) Bölge içi yuvalar katalog sırasıyla verilir (görsel olarak kararlı).
/// Aynalama ve kopya yoktur: her kompozisyon en fazla bir kez görünür. Puan ve kayıt bu sınıfın konusu değildir.
/// </summary>
public static class ToppingLayoutSolver
{
    static readonly ToppingRegion[] Regions =
        { ToppingRegion.NorthPole, ToppingRegion.UpperBand, ToppingRegion.Equator, ToppingRegion.LowerBand, ToppingRegion.SouthPole, ToppingRegion.OnHost };

    sealed class RankComparer : IComparer<ToppingDefinition>
    {
        public IList<ToppingDefinition> catalogue;
        public int Compare(ToppingDefinition a, ToppingDefinition b)
        {
            int c = b.rarity.Rank().CompareTo(a.rarity.Rank());
            if (c != 0) return c;
            c = b.priority.CompareTo(a.priority);
            return c != 0 ? c : CatalogueOrder.Compare(catalogue, a, b);
        }
    }

    sealed class CatalogueOrder : IComparer<ToppingDefinition>
    {
        public IList<ToppingDefinition> catalogue;
        public int Compare(ToppingDefinition a, ToppingDefinition b) => Compare(catalogue, a, b);

        public static int Compare(IList<ToppingDefinition> catalogue, ToppingDefinition a, ToppingDefinition b)
        {
            int ia = catalogue != null ? catalogue.IndexOf(a) : -1, ib = catalogue != null ? catalogue.IndexOf(b) : -1;
            if (ia < 0) ia = int.MaxValue;
            if (ib < 0) ib = int.MaxValue;
            int c = ia.CompareTo(ib);
            return c != 0 ? c : string.CompareOrdinal(a.name, b.name);
        }
    }

    static readonly RankComparer rank = new RankComparer();
    static readonly CatalogueOrder order = new CatalogueOrder();
    static readonly List<ToppingDefinition> sorted = new List<ToppingDefinition>();
    static readonly List<ToppingDefinition> members = new List<ToppingDefinition>();
    static readonly HashSet<ToppingDefinition> usedHosts = new HashSet<ToppingDefinition>();

    /// <summary>Toplanan kümeyi yerleştirir; sonuç her toplanan kompozisyon için bir kayıt içerir (gizliler dahil).</summary>
    public static void Solve(IList<ToppingDefinition> catalogue, IEnumerable<ToppingDefinition> collected, ToppingCapacities cap,
                             Dictionary<ToppingDefinition, ToppingPlacement> result)
    {
        result.Clear();
        sorted.Clear();
        foreach (ToppingDefinition d in collected) if (d != null && !sorted.Contains(d)) sorted.Add(d);
        rank.catalogue = catalogue;
        sorted.Sort(rank);

        int north = 0, upper = 0, equator = 0, lower = 0, south = 0;
        // Önce yüzey ve sargılar: garnitürün ev sahibi görünür mü, buna bağlı.
        foreach (ToppingDefinition d in sorted)
        {
            ToppingRegion r = ToppingRegion.Hidden;
            if (d.category == ToppingCategory.Surface)
            {
                if (upper < cap.upperBand) { r = ToppingRegion.UpperBand; upper++; }
                else if (lower < cap.lowerBand) { r = ToppingRegion.LowerBand; lower++; }
            }
            else if (d.category == ToppingCategory.Wrap)
            {
                if (equator < cap.equator) { r = ToppingRegion.Equator; equator++; }
            }
            else continue;
            result[d] = new ToppingPlacement { region = r };
        }
        usedHosts.Clear();
        foreach (ToppingDefinition d in sorted)
        {
            if (d.category != ToppingCategory.Garnish) continue;
            ToppingDefinition host = d.pairedSurface;
            ToppingRegion r = ToppingRegion.Hidden;
            if (host != null && !usedHosts.Contains(host) && result.TryGetValue(host, out ToppingPlacement hp) &&
                (hp.region == ToppingRegion.UpperBand || hp.region == ToppingRegion.LowerBand))
            {
                usedHosts.Add(host);
                result[d] = new ToppingPlacement { region = ToppingRegion.OnHost, host = host };
                continue;
            }
            if (north < cap.northPole) { r = ToppingRegion.NorthPole; north++; }
            else if (south < cap.southPole) { r = ToppingRegion.SouthPole; south++; }
            result[d] = new ToppingPlacement { region = r };
        }

        // Bölge içi yuvalar katalog sırasıyla.
        order.catalogue = catalogue;
        foreach (ToppingRegion region in Regions)
        {
            members.Clear();
            foreach (KeyValuePair<ToppingDefinition, ToppingPlacement> kv in result)
                if (kv.Value.region == region) members.Add(kv.Key);
            if (members.Count == 0) continue;
            members.Sort(order);
            for (int i = 0; i < members.Count; i++)
            {
                ToppingPlacement p = result[members[i]];
                p.slot = i;
                p.count = members.Count;
                result[members[i]] = p;
            }
        }
        sorted.Clear();
        members.Clear();
    }
}
