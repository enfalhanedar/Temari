using UnityEngine;

/// <summary>
/// "You are the dish": toplanan malzemeler pirinç topunun yüzeyine yapışır.
/// Malzemeler, topun çocuğu olan "ToppingAnchor" objesine eklenir; top yuvarlandıkça
/// onunla birlikte döner ve zaman zaman topun altına geçer (bilinçli tasarım).
/// Parçaların collider'ı ve Rigidbody'si olmaz; topun fiziğini etkilemezler.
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
        Vector3 s = transform.lossyScale;

        // Topun çocuğu: konumu ve dönüşü kendiliğinden takip eder.
        anchor = new GameObject("ToppingAnchor").transform;
        anchor.SetParent(transform, false);
        // Topun ölçeğini geri al; parçalar dünya biriminde (metre) yerleştirilir.
        anchor.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

        SphereCollider col = GetComponent<SphereCollider>();
        if (col != null) radius = col.radius * Mathf.Max(s.x, s.y, s.z);

        if (OrderManager.Instance != null)
            OrderManager.Instance.IngredientCollected += AddTopping;
    }

    void OnDestroy()
    {
        if (OrderManager.Instance != null)
            OrderManager.Instance.IngredientCollected -= AddTopping;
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
            piece.transform.SetParent(anchor, false);
            piece.transform.localScale = pieceScale * (radius * 2f);
            piece.GetComponent<Renderer>().material.color = ingredient.color;
        }

        StripPhysics(piece);

        piece.name = "Topping_" + ingredient.displayName;
        piece.transform.localPosition = direction * (radius + 0.03f);
        piece.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
    }

    /// <summary>
    /// Parça yalnızca görseldir: üzerindeki collider ve Rigidbody'ler kaldırılır.
    /// Aksi halde topun çocuğu olan collider'lar topun çarpışma şekline eklenir.
    /// </summary>
    static void StripPhysics(GameObject piece)
    {
        foreach (Rigidbody body in piece.GetComponentsInChildren<Rigidbody>(true))
            Destroy(body);
        foreach (Collider col in piece.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;   // Destroy kare sonunda çalışır; o ana kadar da etkisiz olsun.
            Destroy(col);
        }
    }

    /// <summary>
    /// Topun kendi eksenlerine göre yön: ilk parça topun "tepesine",
    /// sonrakiler onun etrafındaki halkaya dizilir.
    /// </summary>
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
