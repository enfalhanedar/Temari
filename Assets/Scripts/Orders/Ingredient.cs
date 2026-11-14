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
    [Tooltip("Model gelene kadar sahnedeki ve topun üstündeki parçanın rengi.")]
    public Color color = Color.white;
    [Tooltip("İsteğe bağlı: topun üstünde belirecek model. Boşsa renkli basit bir parça kullanılır.")]
    public GameObject toppingPrefab;
}
