using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>
    /// OrderManager.AcceptRepeats kancası (Challenge topping'leri). Varsayılan kapalıyken Adventure davranışı aynıdır:
    /// fazla malzeme sayılmaz ve false döner. Yalnız bellekte tarif/malzeme kullanır; sahne ya da asset yazmaz.
    /// </summary>
    public class OrderManagerRepeatTests : TempSceneFixture
    {
        readonly List<Object> assets = new List<Object>();

        [TearDown]
        public void DestroyAssets()
        {
            foreach (Object o in assets) if (o != null) Object.DestroyImmediate(o);
            assets.Clear();
        }

        OrderManager Make(out Ingredient avocado, out Ingredient nori, out Ingredient other)
        {
            avocado = ScriptableObject.CreateInstance<Ingredient>();
            nori = ScriptableObject.CreateInstance<Ingredient>();
            other = ScriptableObject.CreateInstance<Ingredient>();
            var recipe = ScriptableObject.CreateInstance<Recipe>();
            assets.Add(avocado); assets.Add(nori); assets.Add(other); assets.Add(recipe);
            recipe.ingredients.Add(new Recipe.Entry { ingredient = avocado, count = 1 });
            recipe.ingredients.Add(new Recipe.Entry { ingredient = nori, count = 2 });
            var om = Node("OrderManagerRepeatTests").AddComponent<OrderManager>();
            typeof(OrderManager).GetField("recipe", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(om, recipe);
            return om;
        }

        [Test]
        public void Default_RepeatIsRejected_AsBefore()
        {
            OrderManager om = Make(out Ingredient avocado, out _, out _);
            int repeated = 0;
            om.IngredientRepeated += _ => repeated++;
            Assert.IsFalse(om.AcceptRepeats);
            Assert.IsTrue(om.TryCollect(avocado));
            Assert.IsFalse(om.TryCollect(avocado), "varsayılan: fazla malzeme alınmaz");
            Assert.AreEqual(1, om.Collected(avocado));
            Assert.AreEqual(0, om.Repeats(avocado));
            Assert.AreEqual(0, repeated);
        }

        [Test]
        public void AcceptRepeats_TakesRepeat_WithoutChangingCount()
        {
            OrderManager om = Make(out Ingredient avocado, out Ingredient nori, out _);
            om.AcceptRepeats = true;
            int collected = 0, repeated = 0;
            om.IngredientCollected += _ => collected++;
            om.IngredientRepeated += _ => repeated++;
            Assert.IsTrue(om.TryCollect(avocado));
            Assert.IsTrue(om.TryCollect(avocado));
            Assert.IsTrue(om.TryCollect(avocado));
            Assert.AreEqual(1, om.Collected(avocado));
            Assert.AreEqual(2, om.Repeats(avocado));
            Assert.AreEqual(1, collected);
            Assert.AreEqual(2, repeated);
            // Henüz yetmeyen malzeme normal sayılır, tekrar sayılmaz.
            Assert.IsTrue(om.TryCollect(nori));
            Assert.AreEqual(1, om.Collected(nori));
            Assert.AreEqual(0, om.Repeats(nori));
        }

        [Test]
        public void AcceptRepeats_IngredientNotInRecipe_StillRejected()
        {
            OrderManager om = Make(out _, out _, out Ingredient other);
            om.AcceptRepeats = true;
            Assert.IsFalse(om.TryCollect(other));
            Assert.AreEqual(0, om.Repeats(other));
        }
    }
}
