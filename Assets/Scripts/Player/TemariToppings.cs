using UnityEngine;

/// <summary>
/// "You are the dish": toplanan malzemeler pirinç topunun üstünde belirir.
/// Top fizikle yuvarlandığı için malzemeler topun çocuğu DEĞİL; topu takip eden
/// ama dönmeyen ayrı bir "anchor" objesine eklenir. Böylece hep üstte kalırlar.
/// Temari objesine eklenir.
/// </summary>
public class TemariToppings : MonoBehaviour
{
    [Tooltip("İlk parçadan sonrakilerin tepeden ne kadar yana yatacağı (derece).")]
    [SerializeField] float ringTilt = 50f;
    [Tooltip("Basit parçanın boyutu (top çapına oranla).")]
    [SerializeField] Vector3 pieceScale = new Vector3(0.45f, 0.12f, 0.45f);

    Transform anchor;
    float radius = 0.5f;
    int placed;

    void Start()
    {
        anchor = new GameObject("ToppingAnchor").transform;

        SphereCollider col = GetComponent<SphereCollider>();
        if (col != null)
        {
            Vector3 s = transform.lossyScale;
            radius = col.radius * Mathf.Max(s.x, s.y, s.z);
        }

        if (OrderManager.Instance != null)
            OrderManager.Instance.IngredientCollected += AddTopping;
    }

    void OnDestroy()
    {
        if (OrderManager.Instance != null)
            OrderManager.Instance.IngredientCollected -= AddTopping;
        if (anchor != null) Destroy(anchor.gameObject);
    }

    void LateUpdate()
    {
        // Sadece konumu takip et; dönüşü kopyalama.
        if (anchor != null) anchor.position = transform.position;
    }

    void AddTopping(Ingredient ingredient)
    {
        Vector3 direction = SlotDirection(placed);
        placed++;

        GameObject piece;
        if (ingredient.toppingPrefab != null)
        {
            piece = Instantiate(ingredient.toppingPrefab, anchor);
        }
        else
        {
            piece = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(piece.GetComponent<Collider>());
            piece.transform.SetParent(anchor, false);
            piece.transform.localScale = pieceScale * (radius * 2f);
            piece.GetComponent<Renderer>().material.color = ingredient.color;
        }

        piece.name = "Topping_" + ingredient.displayName;
        piece.transform.localPosition = direction * (radius + 0.03f);
        piece.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
    }

    /// <summary>İlk parça tam tepeye, sonrakiler tepenin etrafındaki halkaya dizilir.</summary>
    Vector3 SlotDirection(int index)
    {
        if (index == 0) return Vector3.up;

        int total = OrderManager.Instance != null && OrderManager.Instance.Recipe != null
            ? OrderManager.Instance.Recipe.TotalCount
            : 4;
        int ringCount = Mathf.Max(1, total - 1);
        float angle = (index - 1) * (360f / ringCount);

        return Quaternion.Euler(0f, angle, 0f) * (Quaternion.Euler(ringTilt, 0f, 0f) * Vector3.up);
    }
}
