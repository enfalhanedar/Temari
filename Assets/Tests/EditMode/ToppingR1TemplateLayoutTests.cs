using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Astra şablon yerleşimi (ToppingR1TemplateLayout): referans setlerin birebir yeniden üretimi, sıra bağımsızlığı,
/// determinizm ve rastgele setlerde geçerli pozlar. Gerçek ToppingR1_Set, şablon asset'i ve R1 prefab'larını salt okur.
/// </summary>
public class ToppingR1TemplateLayoutTests
{
    const string SetPath = "Assets/Settings/Arena/ToppingR1_Set.asset";

    static readonly string[] All =
    {
        "Avocado", "Cucumber", "Ikura", "Kinpaku", "Maguro", "Narutomaki", "Nori", "Octopus",
        "Otoro", "Salmon", "Shiso", "Shrimp", "Tamago", "Unagi", "Uni",
    };

    ToppingR1Set set;

    [SetUp]
    public void Load()
    {
        set = AssetDatabase.LoadAssetAtPath<ToppingR1Set>(SetPath);
        if (set == null) Assert.Ignore("ToppingR1_Set yok (R1 varlıkları bu makinede değil).");
        if (set.templates == null) Assert.Ignore("ToppingR1_Set.templates atanmamış.");
    }

    /// <summary>ChallengeR1Toppings.Refresh (şablon yolu) ile aynı kökler: tüm varyant ayak izleri, şerit birleşimi ve üyeleri.</summary>
    List<ToppingR1Layout.Item> Items(IEnumerable<string> collected)
    {
        var items = new List<ToppingR1Layout.Item>();
        var wraps = new List<string>();
        foreach (string k in collected)
        {
            ToppingR1Entry e = set.Find(k);
            Assert.NotNull(e, k);
            if (e.layer == ToppingR1Layer.Ribbon) { if (!wraps.Contains(k)) wraps.Add(k); continue; }
            var it = new ToppingR1Layout.Item { key = k, layer = e.layer, restsOn = e.restsOn, members = new[] { k } };
            it.variants = new ToppingR1Footprint[e.variants.Length];
            for (int i = 0; i < e.variants.Length; i++) it.variants[i] = ChallengeR1Toppings.Footprint(e.variants[i], set.footprintPercentile);
            it.fp = it.variants[0];
            items.Add(it);
        }
        if (wraps.Count == 1)
            items.Add(new ToppingR1Layout.Item { key = wraps[0], layer = ToppingR1Layer.Ribbon, members = new[] { wraps[0] },
                fp = ChallengeR1Toppings.Footprint(set.Find(wraps[0]).variants[0], set.footprintPercentile) });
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
            items.Add(new ToppingR1Layout.Item { key = join.key, layer = ToppingR1Layer.Ribbon, members = join.members,
                fp = ChallengeR1Toppings.Footprint(join.prefab, set.footprintPercentile) });
        }
        items.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
        return items;
    }

    Dictionary<string, ToppingR1Pose> Solve(List<ToppingR1Layout.Item> items, out Dictionary<string, int> variants, out ToppingR1Layout.Report report)
    {
        var poses = new Dictionary<string, ToppingR1Pose>();
        variants = new Dictionary<string, int>();
        report = ToppingR1TemplateLayout.Solve(items, set.templates, set, poses, variants);
        return poses;
    }

    static string[] Keys(ToppingR1TemplateReference r)
    {
        var k = new List<string>();
        foreach (var p in r.placements) k.Add(p.key);
        return k.ToArray();
    }

    [Test]
    public void ReferenceSets_ReproduceAstraRotationsAndVariants()
    {
        foreach (ToppingR1TemplateReference r in set.templates.references)
        {
            var poses = Solve(Items(Keys(r)), out var variants, out var report);
            StringAssert.Contains(r.name, report.template, r.name);
            foreach (ToppingR1TemplatePlacement p in r.placements)
            {
                if (set.Find(p.key).layer == ToppingR1Layer.Ribbon) continue;   // şerit birleşik kök olarak gelir
                Assert.IsTrue(poses.ContainsKey(p.key), r.name + " " + p.key);
                Assert.Less(Quaternion.Angle(poses[p.key].rotation, p.rotation), 0.05f, r.name + " " + p.key + " dönüş");
                Assert.AreEqual(p.variant, variants[p.key], r.name + " " + p.key + " varyant");
                Assert.AreEqual(1f, poses[p.key].scale, 1e-4f, r.name + " " + p.key + " ölçek");
            }
        }
    }

    [Test]
    public void ItemOrder_DoesNotChangeResult()
    {
        var a = Items(All);
        var b = new List<ToppingR1Layout.Item>(a);
        b.Reverse();
        var pa = Solve(a, out var va, out _);
        var pb = Solve(b, out var vb, out _);
        Assert.AreEqual(pa.Count, pb.Count);
        foreach (var kv in pa)
        {
            Assert.Less(Quaternion.Angle(kv.Value.rotation, pb[kv.Key].rotation), 1e-3f, kv.Key);
            Assert.AreEqual(kv.Value.scale, pb[kv.Key].scale, 1e-5f, kv.Key);
            Assert.AreEqual(kv.Value.lift, pb[kv.Key].lift, 1e-5f, kv.Key);
            Assert.AreEqual(va[kv.Key], vb[kv.Key], kv.Key);
        }
    }

    [Test]
    public void ArbitrarySets_GiveValidDeterministicPoses()
    {
        var rng = new System.Random(417);
        for (int trial = 0; trial < 60; trial++)
        {
            var pick = new List<string>();
            int n = 1 + rng.Next(All.Length);
            var pool = new List<string>(All);
            for (int i = 0; i < n; i++) { int j = rng.Next(pool.Count); pick.Add(pool[j]); pool.RemoveAt(j); }
            var items = Items(pick);
            var p1 = Solve(items, out var v1, out var rep);
            var p2 = Solve(Items(pick), out var v2, out _);
            string tag = string.Join(",", pick);
            Assert.AreEqual(items.Count, p1.Count, tag);
            foreach (var it in items)
            {
                Assert.IsTrue(p1.TryGetValue(it.key, out ToppingR1Pose p), tag + " " + it.key);
                Vector4 q = new Vector4(p.rotation.x, p.rotation.y, p.rotation.z, p.rotation.w);
                Assert.IsFalse(float.IsNaN(q.x + q.y + q.z + q.w + p.scale + p.lift), tag + " " + it.key + " NaN");
                Assert.AreEqual(1f, q.magnitude, 1e-3f, tag + " " + it.key + " birim dönüş");
                Assert.GreaterOrEqual(p.scale, set.templates.minScale - 1e-4f, tag + " " + it.key + " ölçek");
                Assert.LessOrEqual(p.scale, 1f + 1e-4f, tag + " " + it.key + " ölçek");
                Assert.GreaterOrEqual(p.lift, 1f - 1e-4f, tag + " " + it.key + " kaldırma");
                if (it.variants != null)
                {
                    Assert.IsTrue(v1.ContainsKey(it.key), tag + " " + it.key + " varyant");
                    Assert.That(v1[it.key], Is.InRange(0, it.variants.Length - 1), tag + " " + it.key);
                    Assert.AreEqual(v1[it.key], v2[it.key], tag + " " + it.key + " determinizm");
                }
                Assert.Less(Quaternion.Angle(p.rotation, p2[it.key].rotation), 1e-4f, tag + " " + it.key + " determinizm");
            }
        }
    }
}
