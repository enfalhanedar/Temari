using UnityEngine;

/// <summary>Akıllı küresel topping sisteminde bir kompozisyonun katmanı ve birincil bölgesi.</summary>
public enum ToppingCategory
{
    /// <summary>Yüzey topping'i: üst enlem bandı, dolunca alt enlem bandı.</summary>
    Surface,
    /// <summary>Sargı: ekvator şeritleri.</summary>
    Wrap,
    /// <summary>Garnitür: eşi görünürse onun üstü, yoksa kuzey kutbu, dolunca güney kutbu.</summary>
    Garnish,
}

/// <summary>
/// SE417 Challenge: bir malzemenin Temari üstündeki tek, sanatçı yapımı kompozisyonu (SE417_ARENA.md "Smart spherical
/// topping system"). Yalnız ChallengeTemariToppings okur; Adventure etkilenmez. Puan bu asset'te değil, mevcut skor
/// ayarlarındadır (ChallengeSettings.ingredientScore). Nadirlik yalnız yerleşim önceliğidir.
/// Oluşturmak için: Create > Temari > SE417 > Topping Definition, sonra ToppingLayoutSettings.catalogue'a eklenir.
/// </summary>
[CreateAssetMenu(fileName = "Topping", menuName = "Temari/SE417/Topping Definition")]
public class ToppingDefinition : ScriptableObject
{
    [Tooltip("Bu kompozisyonu açan malzeme (IngredientPickup → OrderManager).")]
    public Ingredient ingredient;
    public ToppingCategory category = ToppingCategory.Surface;
    [Tooltip("Yerleşim önceliği: bölgeler doluyken yüksek nadirlik kazanır. Puanı değiştirmez.")]
    public CollectibleRarity rarity = CollectibleRarity.Common;
    [Tooltip("Aynı nadirlikte büyük olan önce yerleşir; eşitse katalog sırası.")]
    public int priority;

    [Header("Kompozisyon")]
    [Tooltip("İsteğe bağlı: sanatçı yapımı kompozisyon prefab'ı (origin pirinç topunun merkezinde, kuzey kutbunda ya da " +
             "ekvatorda yazılmış). Boşsa tarifin dishPrefab'ındaki bu malzemenin ToppingPart'ı kullanılır.")]
    public GameObject compositionPrefab;
    [Tooltip("Garnitür: bu yüzey topping'i görünürse garnitür onun üstüne oturur.")]
    public ToppingDefinition pairedSurface;
    [Tooltip("Hedefte uzun eksen enleme teğet hizalanır; buna eklenen dönüş (derece).")]
    public float twistDegrees;
}
