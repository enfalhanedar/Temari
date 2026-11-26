using UnityEngine;

/// <summary>
/// Bir malzeme türü (nori, avokado, karides...).
/// Oluşturmak için: Project'te sağ tık > Create > Temari > Ingredient
/// </summary>
[CreateAssetMenu(fileName = "Ingredient", menuName = "Temari/Ingredient")]
public class Ingredient : ScriptableObject
{
    [Tooltip("HUD'da ve sipariş fişinde görünen ad.")]
    public string displayName = "Ingredient";
    [Tooltip("Model gelene kadar sahnedeki ve topun üstündeki yer tutucu parçanın rengi.")]
    public Color color = Color.white;
    [Tooltip("Sipariş fişindeki ikon. Temari > Setup HUD malzemenin modelinden üretir; boşsa renkli daire görünür.")]
    public Sprite icon;
    // Topun üstündeki model burada tutulmaz: yerleşim yemeğe aittir (Recipe.dishPrefab + ToppingPart).
}
