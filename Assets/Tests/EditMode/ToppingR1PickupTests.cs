using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// R1 malzeme eşlemesi ve toplanabilir prefab'ları: her girdinin benzersiz Ingredient'ı, prefab yapısı (mevcut kabarcık
/// sistemiyle aynı: trigger collider + IngredientPickup + PickupBeacon, Visual altında M_Bubble ve model), modelin R1 A
/// varyantının değiştirilmemiş örneği olması ve modelde collider/Rigidbody bulunmaması. Asset'leri salt okur.
/// </summary>
public class ToppingR1PickupTests
{
    const string SetPath = "Assets/Settings/Arena/ToppingR1_Set.asset";
    ToppingR1Set set;

    [SetUp]
    public void Load()
    {
        set = AssetDatabase.LoadAssetAtPath<ToppingR1Set>(SetPath);
        if (set == null) Assert.Ignore("ToppingR1_Set yok (R1 varlıkları bu makinede değil).");
    }

    [Test]
    public void EveryEntry_HasUniqueIngredient_AndFindMapsBack()
    {
        var seen = new HashSet<Ingredient>();
        foreach (ToppingR1Entry e in set.entries)
        {
            Assert.NotNull(e.ingredient, e.key + ": Ingredient yok");
            Assert.IsTrue(seen.Add(e.ingredient), e.key + ": Ingredient başka bir girdiyle ortak");
            Assert.AreSame(e, set.Find(e.ingredient), e.key + ": Find(ingredient) başka girdi döndürdü");
            Assert.IsFalse(string.IsNullOrEmpty(e.ingredient.displayName), e.key + ": displayName boş");
        }
        Assert.AreEqual(15, seen.Count);
    }

    [Test]
    public void EveryEntry_HasBubblePickupPrefab()
    {
        Material bubble = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Blender/M_Bubble.mat");
        Assert.NotNull(bubble, "M_Bubble");
        foreach (ToppingR1Entry e in set.entries)
        {
            string path = ArenaToppingR1Pickups.PrefabPath(e.key);
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.NotNull(p, path);

            var col = p.GetComponent<SphereCollider>();
            Assert.NotNull(col, e.key + ": kökte SphereCollider yok");
            Assert.IsTrue(col.isTrigger, e.key + ": collider trigger değil");
            Assert.AreEqual(1, p.GetComponentsInChildren<Collider>(true).Length, e.key + ": kök dışında collider var");
            Assert.AreEqual(0, p.GetComponentsInChildren<Rigidbody>(true).Length, e.key + ": Rigidbody var");
            var pickup = p.GetComponent<IngredientPickup>();
            Assert.NotNull(pickup, e.key + ": IngredientPickup yok");
            Assert.AreSame(e.ingredient, pickup.Ingredient, e.key + ": pickup başka malzemeye bağlı");
            Assert.NotNull(p.GetComponent<PickupBeacon>(), e.key + ": PickupBeacon yok");

            Transform b = p.transform.Find("Visual/Bubble");
            Assert.NotNull(b, e.key + ": Visual/Bubble yok");
            Assert.AreSame(bubble, b.GetComponent<MeshRenderer>().sharedMaterial, e.key + ": kabarcık M_Bubble değil");

            Transform model = p.transform.Find("Visual/Model");
            Assert.NotNull(model, e.key + ": Visual/Model yok");
            Assert.AreEqual(1, model.childCount, e.key);
            GameObject inst = model.GetChild(0).gameObject;
            Assert.AreSame(e.variants[0], PrefabUtility.GetCorrespondingObjectFromSource(inst), e.key + ": model R1 A varyantının örneği değil");
            // Geometri ve materyal R1'deki gibi: mesh ve materyal referansları kaynakla aynı.
            MeshFilter[] a = inst.GetComponentsInChildren<MeshFilter>(true), src = e.variants[0].GetComponentsInChildren<MeshFilter>(true);
            Assert.AreEqual(src.Length, a.Length, e.key);
            for (int i = 0; i < a.Length; i++)
            {
                Assert.AreSame(src[i].sharedMesh, a[i].sharedMesh, e.key + ": mesh değişmiş");
                CollectionAssert.AreEqual(src[i].GetComponent<Renderer>().sharedMaterials, a[i].GetComponent<Renderer>().sharedMaterials, e.key + ": materyal değişmiş");
            }
        }
    }
}
