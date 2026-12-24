using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// R1 kompozisyon yerleşimi (Aşama 6+): determinizm, sıra bağımsızlığı, Aşama 3 kimliği, şerit birleşimleri,
/// katman eşleri, saf dönüş (aynalama yok) ve komşu payı. Gerçek ToppingR1_Set ve R1 prefab'larını salt okur.
/// </summary>
public class ToppingR1LayoutTests
{
    const string SetPath = "Assets/Settings/Arena/ToppingR1_Set.asset";
    static readonly string[] Wraps = { "Nori", "Cucumber", "Narutomaki" };

    static readonly string[] S03 = { "Avocado", "Nori", "Shrimp" };
    static readonly string[] S06 = { "Avocado", "Nori", "Shrimp", "Salmon", "Maguro", "Cucumber" };
    static readonly string[] S09 = { "Avocado", "Nori", "Shrimp", "Salmon", "Maguro", "Cucumber", "Shiso", "Ikura", "Narutomaki" };
    static readonly string[] S12 = { "Avocado", "Nori", "Shrimp", "Salmon", "Maguro", "Cucumber", "Shiso", "Ikura", "Narutomaki", "Tamago", "Octopus", "Unagi" };
    static readonly string[] S15 = { "Avocado", "Nori", "Shrimp", "Salmon", "Maguro", "Cucumber", "Shiso", "Ikura", "Narutomaki", "Tamago", "Octopus", "Unagi", "Uni", "Otoro", "Kinpaku" };

    ToppingR1Set set;

    [SetUp]
    public void Load()
    {
        set = AssetDatabase.LoadAssetAtPath<ToppingR1Set>(SetPath);
        if (set == null) Assert.Ignore("ToppingR1_Set yok (R1 varlıkları bu makinede değil).");
    }

    /// <summary>ChallengeR1Toppings.Refresh ile aynı kök seçimi: şeritler tek varyant ya da birleşik kök, sıralı anahtarlar.</summary>
    List<ToppingR1Layout.Item> Items(IEnumerable<string> collected)
    {
        var desired = new Dictionary<string, GameObject>();
        var wraps = new List<string>();
        foreach (string k in collected)
        {
            ToppingR1Entry e = set.Find(k);
            Assert.NotNull(e, k);
            if (e.layer == ToppingR1Layer.Ribbon) { if (!wraps.Contains(k)) wraps.Add(k); continue; }
            desired[k] = e.variants[Mathf.Clamp(set.variantIndex, 0, e.variants.Length - 1)] ?? e.variants[0];
        }
        if (wraps.Count == 1)
        {
            ToppingR1Entry e = set.Find(wraps[0]);
            desired[wraps[0]] = e.variants[Mathf.Clamp(set.variantIndex, 0, e.variants.Length - 1)] ?? e.variants[0];
        }
        else if (wraps.Count > 1)
        {
            ToppingR1Join join = null;
            foreach (ToppingR1Join j in set.joins)
            {
                if (j == null || j.members.Length != wraps.Count) continue;
                bool all = true;
                foreach (string m in j.members) if (!wraps.Contains(m)) all = false;
                if (all) join = j;
            }
            Assert.NotNull(join, "birleşik kök: " + string.Join(",", wraps));
            Assert.NotNull(join.prefab, join.key);
            desired[join.key] = join.prefab;
        }
        var keys = new List<string>(desired.Keys);
        keys.Sort(System.StringComparer.Ordinal);
        var items = new List<ToppingR1Layout.Item>();
        foreach (string k in keys)
        {
            Assert.NotNull(desired[k], k);
            ToppingR1Entry e = set.Find(k);
            items.Add(new ToppingR1Layout.Item
            {
                key = k,
                layer = e != null ? e.layer : ToppingR1Layer.Ribbon,
                restsOn = e != null ? e.restsOn : null,
                fp = ChallengeR1Toppings.Footprint(desired[k], set.footprintPercentile),
            });
        }
        return items;
    }

    Dictionary<string, ToppingR1Pose> Solve(IEnumerable<string> collected, out ToppingR1Layout.Report report)
    {
        var poses = new Dictionary<string, ToppingR1Pose>();
        report = ToppingR1Layout.Solve(Items(collected), set, poses);
        return poses;
    }

    static void AssertSame(Dictionary<string, ToppingR1Pose> a, Dictionary<string, ToppingR1Pose> b)
    {
        Assert.AreEqual(a.Count, b.Count);
        foreach (var kv in a)
        {
            Assert.IsTrue(b.TryGetValue(kv.Key, out ToppingR1Pose o), kv.Key);
            Assert.AreEqual(kv.Value.rotation, o.rotation, kv.Key);
            Assert.AreEqual(kv.Value.scale, o.scale, kv.Key);
            Assert.AreEqual(kv.Value.lift, o.lift, kv.Key);
            Assert.AreEqual(kv.Value.pivot, o.pivot, kv.Key);
            Assert.AreEqual(kv.Value.region, o.region, kv.Key);
            Assert.AreEqual(kv.Value.partner, o.partner, kv.Key);
        }
    }

    static IEnumerable<string[]> Stages() { yield return S03; yield return S06; yield return S09; yield return S12; yield return S15; }

    [Test]
    public void Solve_IsDeterministic_AndIndependentOfCollectionOrder()
    {
        foreach (string[] stage in Stages())
        {
            var first = Solve(stage, out _);
            AssertSame(first, Solve(stage, out _));
            var rev = new List<string>(stage); rev.Reverse();
            AssertSame(first, Solve(rev, out _));
            var r = new System.Random(stage.Length);
            var shuffled = new List<string>(stage);
            for (int i = shuffled.Count - 1; i > 0; i--) { int j = r.Next(i + 1); string t = shuffled[i]; shuffled[i] = shuffled[j]; shuffled[j] = t; }
            shuffled.Add(stage[0]);   // tekrar toplanan malzeme kompozisyonu değiştirmez
            AssertSame(first, Solve(shuffled, out _));
        }
    }

    [Test]
    public void Stage3_KeepsAuthoredPose()
    {
        var poses = Solve(S03, out var report);
        foreach (var kv in poses)
        {
            Assert.Less(Quaternion.Angle(Quaternion.identity, kv.Value.rotation), 0.01f, kv.Key);
            Assert.AreEqual(1f, kv.Value.scale, 1e-5f, kv.Key);
            Assert.AreEqual(1f, kv.Value.lift, 1e-5f, kv.Key);
            Assert.Less(kv.Value.pivot.magnitude, 1e-5f, kv.Key);
        }
        Assert.AreEqual(ToppingR1Region.Stacked, poses["Shrimp"].region);
        Assert.AreEqual("Avocado", poses["Shrimp"].partner);
    }

    [Test]
    public void EveryWrapCombination_UsesOneRootAtTheEquator()
    {
        for (int mask = 1; mask < 8; mask++)
        {
            var keys = new List<string> { "Avocado", "Salmon" };
            int count = 0;
            for (int b = 0; b < 3; b++) if ((mask & (1 << b)) != 0) { keys.Add(Wraps[b]); count++; }
            var poses = Solve(keys, out _);
            int ribbons = 0;
            foreach (var kv in poses)
            {
                if (kv.Value.region != ToppingR1Region.Equator) continue;
                ribbons++;
                Assert.Less(Quaternion.Angle(Quaternion.identity, kv.Value.rotation), 0.01f, kv.Key);
                Assert.AreEqual(1f, kv.Value.scale, 1e-5f, kv.Key);
                if (count == 1) Assert.Contains(kv.Key, Wraps, "tek şerit kendi kökü");
                else StringAssert.StartsWith("EQ_", kv.Key);
            }
            Assert.AreEqual(1, ribbons, "maske " + mask);
            foreach (string w in Wraps) if (count > 1) Assert.IsFalse(poses.ContainsKey(w), w + " birleşik kökle birlikte ayrıca gösterilmez");
        }
    }

    [Test]
    public void Poses_ArePureRotations_WithinScaleLimits()
    {
        foreach (string[] stage in Stages())
        {
            var poses = Solve(stage, out var report);
            Assert.AreEqual(Items(stage).Count, poses.Count, "her kök bir poz alır");
            foreach (var kv in poses)
            {
                ToppingR1Pose p = kv.Value;
                Matrix4x4 m = Matrix4x4.TRS(p.pivot, p.rotation, Vector3.one * p.scale * p.lift);
                Assert.Greater(m.determinant, 0f, kv.Key + ": aynalama yok");
                Assert.AreEqual(1f, p.rotation.normalized.x * p.rotation.normalized.x + p.rotation.normalized.y * p.rotation.normalized.y +
                                    p.rotation.normalized.z * p.rotation.normalized.z + p.rotation.normalized.w * p.rotation.normalized.w, 1e-4f);
                Assert.That(p.scale, Is.InRange(set.minFitScale * set.minFitScale - 1e-4f, 1f + 1e-5f), kv.Key);
                Assert.That(p.lift, Is.InRange(1f, set.maxSeatLift + 1e-5f), kv.Key);
            }
            Assert.GreaterOrEqual(report.worstMargin, -1e-3f, string.Join(",", stage) + ": komşu payı");
            Assert.GreaterOrEqual(report.upperScale, set.minFitScale - 1e-5f);
            Assert.AreEqual(report.upperScale, report.lowerScale, 1e-5f, "iki yarımküre aynı ölçek");
        }
    }

    [Test]
    public void Layering_FollowsPartners()
    {
        var poses = Solve(S15, out var report);
        Assert.AreEqual(ToppingR1Region.Stacked, poses["Shrimp"].region);
        Assert.AreEqual("Avocado", poses["Shrimp"].partner);
        Assert.AreEqual(poses["Avocado"].rotation, poses["Shrimp"].rotation, "üstteki ana kompozisyon eşiyle aynı yerde");

        Assert.AreEqual(ToppingR1Region.Underlay, poses["Shiso"].region);
        Assert.AreEqual(set.Find("Shiso").restsOn[0], poses["Shiso"].partner, "shiso ilk mevcut eşinin altında");
        Assert.AreEqual(1f, poses["Shiso"].lift, 1e-5f);
        Assert.GreaterOrEqual(poses[poses["Shiso"].partner].lift, 1f);

        Assert.AreEqual(ToppingR1Region.OnHost, poses["Ikura"].region);
        Assert.AreEqual("Salmon", poses["Ikura"].partner);
        Assert.Greater(poses["Ikura"].lift, 1f, "garnitür eşinin üstüne kaldırılır");
        Assert.AreEqual(ToppingR1Region.OnHost, poses["Kinpaku"].region);
        Assert.AreEqual("Maguro", poses["Kinpaku"].partner);

        Assert.That(poses["Uni"].region, Is.EqualTo(ToppingR1Region.NorthGarnish).Or.EqualTo(ToppingR1Region.SouthGarnish), "eşsiz garnitür kutupta");
        Assert.AreEqual(1, report.northGarnish + report.southGarnish);

        // Hemisferler: ana kompozisyonlar omuz halkalarında.
        foreach (string k in new[] { "Avocado", "Salmon", "Maguro", "Tamago", "Octopus", "Unagi", "Otoro" })
            Assert.That(poses[k].region, Is.EqualTo(ToppingR1Region.UpperShoulder).Or.EqualTo(ToppingR1Region.LowerShoulder), k);
    }

    [Test]
    public void Garnish_WithoutPartner_GoesToPole()
    {
        var poses = Solve(new[] { "Avocado", "Ikura", "Kinpaku" }, out var report);
        Assert.That(poses["Ikura"].region, Is.EqualTo(ToppingR1Region.NorthGarnish).Or.EqualTo(ToppingR1Region.SouthGarnish));
        Assert.That(poses["Kinpaku"].region, Is.EqualTo(ToppingR1Region.NorthGarnish).Or.EqualTo(ToppingR1Region.SouthGarnish));
        Assert.AreEqual(2, report.northGarnish + report.southGarnish);
    }
}
