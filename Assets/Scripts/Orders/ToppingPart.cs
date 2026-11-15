using UnityEngine;

/// <summary>
/// Tam yemek prefab'ındaki (Recipe.dishPrefab) bir malzeme parçasını işaretler.
/// Level başında gizlenir; ait olduğu malzeme toplanınca TemariToppings tarafından gösterilir.
/// Parçanın yeri prefab'daki yeridir; kod konum hesaplamaz.
/// Aynı malzemeden birden fazla gerekiyorsa prefab'a o malzemeden birden fazla parça konur.
/// </summary>
public class ToppingPart : MonoBehaviour
{
    [SerializeField] Ingredient ingredient;

    public Ingredient Ingredient => ingredient;
}
