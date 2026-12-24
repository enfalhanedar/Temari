using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>
    /// Challenge topping yerleşim çözücüsü (ToppingLayoutSolver; saf veri). Sonuç yalnız toplanan kümeye bağlıdır:
    /// toplama sırası, kopyalar ve tekrarlar sonucu değiştirmez. Yalnız bellekte ToppingDefinition kullanır.
    /// </summary>
    public class ToppingLayoutSolverTests
    {
        readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        ToppingDefinition Def(string name, ToppingCategory cat, CollectibleRarity rarity, int priority = 0, ToppingDefinition host = null)
        {
            var d = ScriptableObject.CreateInstance<ToppingDefinition>();
            d.name = name; d.category = cat; d.rarity = rarity; d.priority = priority; d.pairedSurface = host;
            created.Add(d);
            return d;
        }

        static string Key(Dictionary<ToppingDefinition, ToppingPlacement> r, IList<ToppingDefinition> catalogue)
        {
            var parts = new List<string>();
            foreach (ToppingDefinition d in catalogue)
                if (r.TryGetValue(d, out ToppingPlacement p)) parts.Add(d.name + "=" + p);
            return string.Join(";", parts);
        }

        static IEnumerable<List<T>> Permutations<T>(List<T> items)
        {
            if (items.Count <= 1) { yield return new List<T>(items); yield break; }
            for (int i = 0; i < items.Count; i++)
            {
                var rest = new List<T>(items);
                T head = rest[i];
                rest.RemoveAt(i);
                foreach (List<T> p in Permutations(rest)) { p.Insert(0, head); yield return p; }
            }
        }

        [Test]
        public void PrototypeTrio_AllSixOrders_SamePlacement()
        {
            ToppingDefinition avocado = Def("Avocado", ToppingCategory.Surface, CollectibleRarity.Common);
            ToppingDefinition nori = Def("Nori", ToppingCategory.Wrap, CollectibleRarity.Common);
            ToppingDefinition shrimp = Def("Shrimp", ToppingCategory.Surface, CollectibleRarity.Uncommon);
            var catalogue = new List<ToppingDefinition> { avocado, nori, shrimp };
            var result = new Dictionary<ToppingDefinition, ToppingPlacement>();
            string expected = null;
            int orders = 0;
            foreach (List<ToppingDefinition> order in Permutations(catalogue))
            {
                ToppingLayoutSolver.Solve(catalogue, order, ToppingCapacities.Default, result);
                string k = Key(result, catalogue);
                if (expected == null) expected = k;
                Assert.AreEqual(expected, k);
                orders++;
            }
            Assert.AreEqual(6, orders);
            Assert.AreEqual(ToppingRegion.UpperBand, result[avocado].region);
            Assert.AreEqual(ToppingRegion.UpperBand, result[shrimp].region);
            Assert.AreEqual(ToppingRegion.Equator, result[nori].region);
        }

        [Test]
        public void DuplicatesInCollectedSet_DoNotChangeResult()
        {
            ToppingDefinition a = Def("A", ToppingCategory.Surface, CollectibleRarity.Common);
            ToppingDefinition b = Def("B", ToppingCategory.Surface, CollectibleRarity.Rare);
            var catalogue = new List<ToppingDefinition> { a, b };
            var r1 = new Dictionary<ToppingDefinition, ToppingPlacement>();
            var r2 = new Dictionary<ToppingDefinition, ToppingPlacement>();
            ToppingLayoutSolver.Solve(catalogue, new[] { a, b }, ToppingCapacities.Default, r1);
            ToppingLayoutSolver.Solve(catalogue, new[] { b, a, a, b, a }, ToppingCapacities.Default, r2);
            Assert.AreEqual(Key(r1, catalogue), Key(r2, catalogue));
            Assert.AreEqual(2, r2.Count);
        }

        [Test]
        public void Overflow_GoesToOppositeBand_ThenRarityWins()
        {
            ToppingDefinition common = Def("Common", ToppingCategory.Surface, CollectibleRarity.Common);
            ToppingDefinition uncommon = Def("Uncommon", ToppingCategory.Surface, CollectibleRarity.Uncommon);
            ToppingDefinition rare = Def("Rare", ToppingCategory.Surface, CollectibleRarity.Rare);
            var catalogue = new List<ToppingDefinition> { common, uncommon, rare };
            var cap = new ToppingCapacities { upperBand = 1, lowerBand = 1 };
            var r = new Dictionary<ToppingDefinition, ToppingPlacement>();
            ToppingLayoutSolver.Solve(catalogue, catalogue, cap, r);
            Assert.AreEqual(ToppingRegion.UpperBand, r[rare].region);
            Assert.AreEqual(ToppingRegion.LowerBand, r[uncommon].region);
            Assert.AreEqual(ToppingRegion.Hidden, r[common].region, "bölgeler doluyken düşük nadirlik gizlenir");
            Assert.AreEqual(3, r.Count, "gizlenen de kayıtta kalır");
        }

        [Test]
        public void Garnish_SitsOnVisibleHost_ElseNorthPole()
        {
            ToppingDefinition salmon = Def("Salmon", ToppingCategory.Surface, CollectibleRarity.Uncommon);
            ToppingDefinition ikura = Def("Ikura", ToppingCategory.Garnish, CollectibleRarity.Rare, 0, salmon);
            var catalogue = new List<ToppingDefinition> { salmon, ikura };
            var r = new Dictionary<ToppingDefinition, ToppingPlacement>();
            ToppingLayoutSolver.Solve(catalogue, catalogue, ToppingCapacities.Default, r);
            Assert.AreEqual(ToppingRegion.OnHost, r[ikura].region);
            Assert.AreSame(salmon, r[ikura].host);
            ToppingLayoutSolver.Solve(catalogue, new[] { ikura }, ToppingCapacities.Default, r);
            Assert.AreEqual(ToppingRegion.NorthPole, r[ikura].region);
        }

        [Test]
        public void Rarity_SerializedValuesUnchanged_EpicAppended()
        {
            Assert.AreEqual(0, (int)CollectibleRarity.Common);
            Assert.AreEqual(1, (int)CollectibleRarity.Uncommon);
            Assert.AreEqual(2, (int)CollectibleRarity.Rare);
            Assert.AreEqual(3, (int)CollectibleRarity.Legendary, "Kin-Temari asset'i 3 olarak kayıtlı");
            Assert.AreEqual(4, (int)CollectibleRarity.Epic);
            Assert.Less(CollectibleRarity.Rare.Rank(), CollectibleRarity.Epic.Rank());
            Assert.Less(CollectibleRarity.Epic.Rank(), CollectibleRarity.Legendary.Rank());
        }

        [Test]
        public void Rarity_LegendaryBeatsEpic_EpicBeatsRare()
        {
            ToppingDefinition rare = Def("Rare", ToppingCategory.Surface, CollectibleRarity.Rare);
            ToppingDefinition epic = Def("Epic", ToppingCategory.Surface, CollectibleRarity.Epic);
            ToppingDefinition legendary = Def("Legendary", ToppingCategory.Surface, CollectibleRarity.Legendary);
            var catalogue = new List<ToppingDefinition> { rare, epic, legendary };
            var r = new Dictionary<ToppingDefinition, ToppingPlacement>();
            ToppingLayoutSolver.Solve(catalogue, catalogue, new ToppingCapacities { upperBand = 1, lowerBand = 1 }, r);
            Assert.AreEqual(ToppingRegion.UpperBand, r[legendary].region);
            Assert.AreEqual(ToppingRegion.LowerBand, r[epic].region);
            Assert.AreEqual(ToppingRegion.Hidden, r[rare].region);
        }

        [Test]
        public void TwentyRandomOrders_OverMixedCatalogue_SamePlacement()
        {
            var catalogue = new List<ToppingDefinition>();
            CollectibleRarity[] rarities = { CollectibleRarity.Common, CollectibleRarity.Uncommon, CollectibleRarity.Rare, CollectibleRarity.Legendary };
            for (int i = 0; i < 9; i++) catalogue.Add(Def("S" + i, ToppingCategory.Surface, rarities[i % 4], i % 3));
            for (int i = 0; i < 3; i++) catalogue.Add(Def("W" + i, ToppingCategory.Wrap, rarities[i % 4]));
            for (int i = 0; i < 5; i++) catalogue.Add(Def("G" + i, ToppingCategory.Garnish, rarities[(i + 1) % 4], 0, i < 2 ? catalogue[i] : null));
            var result = new Dictionary<ToppingDefinition, ToppingPlacement>();
            ToppingLayoutSolver.Solve(catalogue, catalogue, ToppingCapacities.Default, result);
            string expected = Key(result, catalogue);
            var rng = new System.Random(4711);
            for (int n = 0; n < 20; n++)
            {
                var order = new List<ToppingDefinition>(catalogue);
                for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
                ToppingLayoutSolver.Solve(catalogue, order, ToppingCapacities.Default, result);
                Assert.AreEqual(expected, Key(result, catalogue), "sıra " + n);
            }
        }
    }
}
