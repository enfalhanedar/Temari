using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "You are the dish": toplanan malzemeler pirinç topunun yüzeyinde belirir.
/// Bütün parçalar level başında, topun çocuğu olan "ToppingAnchor" altında GİZLİ olarak kurulur;
/// malzeme toplanınca yalnızca ilgili parça gösterilir. Yerleşim baştan sabit olduğu için
/// toplanma sırasından bağımsızdır. Parçalar topla birlikte döner, kendi dönüşleri yoktur.
/// - Tarifte dishPrefab varsa: o prefab kullanılır, parçalar ToppingPart ile eşleştirilir.
/// - Yoksa: renkli yer tutucular kullanılır, yerleri tarifteki sıraya göre belirlenir.
/// Parçalarda collider ve Rigidbody olmaz; topun fiziğini etkilemezler.
/// Temari objesine eklenir.
/// </summary>
public class TemariToppings : MonoBehaviour
{
    [Tooltip("Yer tutucu: ilk parçadan sonrakilerin tepeden ne kadar yana yatacağı (derece).")]
    [SerializeField] float ringTilt = 50f;
    [Tooltip("Yer tutucu parçanın boyutu (top çapına oranla).")]
    [SerializeField] Vector3 pieceScale = new Vector3(0.45f, 0.12f, 0.45f);
    [Tooltip("Tarifte dishPrefab varsa kapatılacak eski top görseli. Boşsa bu objedeki MeshRenderer kullanılır.")]
    [SerializeField] Renderer placeholderBallRenderer;

    /// <summary>
    /// İsteğe bağlı kanca (varsayılan true = orijinal davranış). Challenge'ın akıllı topping sistemi
    /// (ChallengeTemariToppings) parçaları kendisi yerleştirdiği için false yapar; o zaman toplama parçayı göstermez.
    /// </summary>
    public bool ShowOnCollect { get; set; } = true;

    Transform anchor;
    float radius = 0.5f;
    // Her malzeme için henüz gösterilmemiş parçalar.
    readonly Dictionary<Ingredient, Queue<GameObject>> hiddenParts = new Dictionary<Ingredient, Queue<GameObject>>();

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

        OrderManager order = OrderManager.Instance;
        if (order == null) return;

        if (order.Recipe != null)
        {
            if (order.Recipe.dishPrefab != null) BuildFromDishPrefab(order.Recipe);
            else BuildPlaceholders(order.Recipe);
        }
        order.IngredientCollected += ShowTopping;
    }

    void OnDestroy()
    {
        if (OrderManager.Instance != null)
            OrderManager.Instance.IngredientCollected -= ShowTopping;
    }

    // ------------------------------------------------------------------ kurulum

    /// <summary>Tam yemek modelini topa ekler; malzeme parçalarını gizler, pirinci görünür bırakır.</summary>
    void BuildFromDishPrefab(Recipe recipe)
    {
        GameObject dish = Instantiate(recipe.dishPrefab, anchor);
        dish.name = "Dish_" + recipe.dishName;
        dish.transform.localPosition = Vector3.zero;
        dish.transform.localRotation = Quaternion.identity;
        StripPhysics(dish);

        foreach (ToppingPart part in dish.GetComponentsInChildren<ToppingPart>(true))
        {
            if (part.Ingredient == null)
            {
                Debug.LogWarning("TemariToppings: '" + part.name + "' parçasının Ingredient alanı boş.", part);
                continue;
            }
            Register(part.Ingredient, part.gameObject);
        }

        foreach (Recipe.Entry e in recipe.ingredients)
        {
            if (e == null || e.ingredient == null) continue;
            int have = hiddenParts.TryGetValue(e.ingredient, out Queue<GameObject> q) ? q.Count : 0;
            if (have < recipe.Required(e.ingredient))
                Debug.LogWarning("TemariToppings: '" + recipe.dishPrefab.name + "' prefab'ında '" +
                                 e.ingredient.displayName + "' için yeterli ToppingPart yok.", this);
        }

        // Yalnızca eski görsel kapatılır; obje, Rigidbody ve SphereCollider olduğu gibi kalır.
        Renderer old = placeholderBallRenderer != null ? placeholderBallRenderer : GetComponent<MeshRenderer>();
        if (old != null) old.enabled = false;
    }

    /// <summary>Model yokken: tarifteki her parça için renkli bir yer tutucu kurar.</summary>
    void BuildPlaceholders(Recipe recipe)
    {
        int total = recipe.TotalCount;
        int slot = 0;

        // Yer, tarifteki sıraya göre verilir; toplanma sırası hiçbir şeyi değiştirmez.
        foreach (Recipe.Entry e in recipe.ingredients)
        {
            if (e == null || e.ingredient == null) continue;

            for (int i = 0; i < Mathf.Max(1, e.count); i++)
            {
                Vector3 direction = SlotDirection(slot, total);
                slot++;

                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                StripPhysics(piece);
                piece.name = "Topping_" + e.ingredient.displayName;
                piece.transform.SetParent(anchor, false);
                piece.transform.localScale = pieceScale * (radius * 2f);
                piece.transform.localPosition = direction * (radius + 0.03f);
                piece.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
                piece.GetComponent<Renderer>().material.color = e.ingredient.color;

                Register(e.ingredient, piece);
            }
        }
    }

    void Register(Ingredient ingredient, GameObject part)
    {
        if (!hiddenParts.TryGetValue(ingredient, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            hiddenParts[ingredient] = queue;
        }
        queue.Enqueue(part);
        part.SetActive(false);
    }

    // ------------------------------------------------------------------ toplama

    void ShowTopping(Ingredient ingredient)
    {
        if (!ShowOnCollect) return;
        if (hiddenParts.TryGetValue(ingredient, out Queue<GameObject> queue) && queue.Count > 0)
            queue.Dequeue().SetActive(true);
    }

    // ------------------------------------------------------------------ yardımcılar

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
    Vector3 SlotDirection(int index, int total)
    {
        if (index == 0) return Vector3.up;

        int ringCount = Mathf.Max(1, total - 1);
        float angle = (index - 1) * (360f / ringCount);

        return Quaternion.Euler(0f, angle, 0f) * (Quaternion.Euler(ringTilt, 0f, 0f) * Vector3.up);
    }
}
