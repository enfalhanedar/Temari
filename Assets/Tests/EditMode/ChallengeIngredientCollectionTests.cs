using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>
    /// Challenge malzemeleri: OrderManager.OutsideRecipeFilter kancası (tariften bağımsız toplama) ve onaylı nadirlik/puan
    /// tablosu (ChallengeIngredientScores.asset). Kanca yalnız bellekte tarif/malzeme kullanır; asset testleri salt okur.
    /// </summary>
    public class ChallengeIngredientCollectionTests : TempSceneFixture
    {
        readonly List<Object> assets = new List<Object>();

        [TearDown]
        public void DestroyAssets()
        {
            foreach (Object o in assets) if (o != null) Object.DestroyImmediate(o);
            assets.Clear();
        }

        OrderManager Make(out Ingredient avocado, out Ingredient other, out Ingredient unlisted)
        {
            avocado = ScriptableObject.CreateInstance<Ingredient>();
            other = ScriptableObject.CreateInstance<Ingredient>();
            unlisted = ScriptableObject.CreateInstance<Ingredient>();
            var recipe = ScriptableObject.CreateInstance<Recipe>();
            assets.Add(avocado); assets.Add(other); assets.Add(unlisted); assets.Add(recipe);
            recipe.ingredients.Add(new Recipe.Entry { ingredient = avocado, count = 1 });
            var om = Node("ChallengeIngredientCollectionTests").AddComponent<OrderManager>();
            typeof(OrderManager).GetField("recipe", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(om, recipe);
            return om;
        }

        [Test]
        public void NoFilter_IngredientOutsideRecipe_Rejected_AsBefore()
        {
            OrderManager om = Make(out _, out Ingredient other, out _);
            om.AcceptRepeats = true;
            Assert.IsNull(om.OutsideRecipeFilter);
            Assert.IsFalse(om.TryCollect(other));
            Assert.AreEqual(0, om.Collected(other));
        }

        [Test]
        public void Filter_FirstCollectionCounts_RepeatsArePointsOnly()
        {
            OrderManager om = Make(out Ingredient avocado, out Ingredient other, out Ingredient unlisted);
            om.AcceptRepeats = true;
            om.OutsideRecipeFilter = i => i == other || i == avocado;
            var collected = new List<Ingredient>();
            var repeated = new List<Ingredient>();
            om.IngredientCollected += collected.Add;
            om.IngredientRepeated += repeated.Add;

            Assert.IsTrue(om.TryCollect(other), "ilk toplama");
            Assert.IsTrue(om.TryCollect(other), "tekrar");
            Assert.IsTrue(om.TryCollect(other), "tekrar");
            Assert.AreEqual(1, om.Collected(other));
            Assert.AreEqual(2, om.Repeats(other));
            CollectionAssert.AreEqual(new[] { other }, collected);
            CollectionAssert.AreEqual(new[] { other, other }, repeated);

            Assert.IsFalse(om.IsComplete, "tarif dışı malzeme tarifi tamamlamaz");
            Assert.IsFalse(om.RecipeCollected);
            Assert.IsFalse(om.TryCollect(unlisted), "filtreden geçmeyen malzeme alınmaz");

            // Tarif malzemesi eski yoldan: ilk toplama sayılır ve tarifi tamamlar, sonrakiler tekrar.
            Assert.IsTrue(om.TryCollect(avocado));
            Assert.IsTrue(om.IsComplete);
            Assert.IsTrue(om.TryCollect(avocado));
            Assert.AreEqual(1, om.Collected(avocado));
            Assert.AreEqual(1, om.Repeats(avocado));
        }

        [Test]
        public void Filter_AfterDelivery_NothingCollected()
        {
            OrderManager om = Make(out Ingredient avocado, out Ingredient other, out _);
            om.OutsideRecipeFilter = _ => true;
            Assert.IsTrue(om.TryCollect(avocado));
            Assert.IsTrue(om.TryDeliver());
            Assert.IsFalse(om.TryCollect(other));
        }

        // ------------------------------------------------------------------ onaylı tablo (2026-12-24)

        static readonly (string key, CollectibleRarity rarity, int score)[] Approved =
        {
            ("Avocado", CollectibleRarity.Common, 30), ("Nori", CollectibleRarity.Common, 30),
            ("Cucumber", CollectibleRarity.Common, 30), ("Tamago", CollectibleRarity.Common, 30),
            ("Shrimp", CollectibleRarity.Uncommon, 45), ("Salmon", CollectibleRarity.Uncommon, 45),
            ("Narutomaki", CollectibleRarity.Uncommon, 45), ("Octopus", CollectibleRarity.Uncommon, 45),
            ("Maguro", CollectibleRarity.Rare, 75), ("Unagi", CollectibleRarity.Rare, 75),
            ("Ikura", CollectibleRarity.Rare, 75), ("Shiso", CollectibleRarity.Rare, 75),
            ("Uni", CollectibleRarity.Epic, 120), ("Otoro", CollectibleRarity.Epic, 120),
            ("Kinpaku", CollectibleRarity.Legendary, 200),
        };

        [Test]
        public void ScoreTable_MatchesApprovedRaritiesAndScores()
        {
            var table = AssetDatabase.LoadAssetAtPath<ChallengeIngredientScores>("Assets/Settings/Arena/ChallengeIngredientScores.asset");
            var set = AssetDatabase.LoadAssetAtPath<ToppingR1Set>("Assets/Settings/Arena/ToppingR1_Set.asset");
            Assert.NotNull(table, "ChallengeIngredientScores.asset");
            if (set == null) Assert.Ignore("ToppingR1_Set yok (R1 varlıkları bu makinede değil).");
            Assert.AreEqual(Approved.Length, table.ingredients.Length);
            foreach (var a in Approved)
            {
                ToppingR1Entry e = set.Find(a.key);
                Assert.NotNull(e, a.key);
                Assert.NotNull(e.ingredient, a.key);
                Assert.IsTrue(table.TryGet(e.ingredient, out CollectibleRarity rarity, out int score), a.key + ": tabloda yok");
                Assert.AreEqual(a.rarity, rarity, a.key);
                Assert.AreEqual(a.score, score, a.key);
            }
        }

        [Test]
        public void ChallengeSettings_UseScoreTable_AndKeepLegacyValues()
        {
            var ch = AssetDatabase.LoadAssetAtPath<ChallengeSettings>("Assets/Settings/Arena/Challenge.asset");
            Assert.NotNull(ch);
            Assert.NotNull(ch.ingredientScores, "Challenge.asset › ingredientScores atanmamış");
            Assert.AreEqual(30, ch.ingredientScore, "eski ingredientScore değişmedi (tablo dışı malzemeler)");
            Assert.AreEqual(100, ch.fullSetBonus, "tam set bonusu değişmedi");
        }

        [Test]
        public void PopupDisplay_HasIconsRarityColorsAndTiming()
        {
            var table = AssetDatabase.LoadAssetAtPath<ChallengeIngredientScores>("Assets/Settings/Arena/ChallengeIngredientScores.asset");
            Assert.NotNull(table);
            Assert.AreEqual(1.5f, table.popupSeconds, 1e-4f, "bildirim 1,5 s");
            Assert.AreEqual(24f, table.iconSize, 1e-4f, "ikon ~24 px");
            var colors = new HashSet<Color>();
            foreach (ChallengeIngredientScores.RarityScore r in table.rarityScores)
            {
                Assert.AreEqual(1f, r.color.a, 1e-4f, r.rarity + ": renk saydam");
                Assert.IsTrue(colors.Add(r.color), r.rarity + ": renk başka nadirlikle aynı");
            }
            foreach (ChallengeIngredientScores.Entry e in table.ingredients)
            {
                Assert.NotNull(e.icon, e.ingredient != null ? e.ingredient.name : "?");
                Texture2D tex = e.icon.texture;
                Assert.AreEqual(128, tex.width, e.ingredient.name + ": ikon 128×128 değil");
                Assert.AreEqual(128, tex.height, e.ingredient.name);
                var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
                Assert.IsTrue(imp.alphaIsTransparency && imp.DoesSourceTextureHaveAlpha(), e.ingredient.name + ": saydam değil");
                Assert.IsTrue(table.TryGetDisplay(e.ingredient, out Sprite icon, out Color color));
                Assert.AreSame(e.icon, icon);
            }
        }

        [Test]
        public void DifficultyMultiplier_AppliesToRarityBase()
        {
            // Zorluk çarpanı ve yuvarlama ChallengeScoring.Ingredient'tadır; temel puan artık nadirlikten gelir.
            Assert.AreEqual(200, ChallengeScoring.Ingredient(200, 1f, 1f));
            Assert.AreEqual(Mathf.RoundToInt(45 * 1.5f), ChallengeScoring.Ingredient(45, 1.5f, 1f));
            Assert.AreEqual(Mathf.RoundToInt(75 * 0.8f * 2f), ChallengeScoring.Ingredient(75, 0.8f, 2f));
        }
    }
}
