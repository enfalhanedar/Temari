using UnityEngine;

/// <summary>
/// Sahnedeki toplanabilir malzeme. Temari dokununca tarife sayılır ve kaybolur.
/// Tarifte gerekmiyorsa yerinde kalır.
/// Collider'ı olan bir objeye eklenir (ör. Sphere); collider otomatik olarak trigger yapılır.
/// </summary>
[RequireComponent(typeof(Collider))]
public class IngredientPickup : MonoBehaviour
{
    [SerializeField] Ingredient ingredient;
    [SerializeField] float spinSpeed = 90f;
    [SerializeField] float bobHeight = 0.15f;
    [SerializeField] float bobSpeed = 2f;
    [Tooltip("Kapalıysa obje yerinde süzülmez; konumunu başka bir script yönetir (ör. FleeingShrimp).")]
    [SerializeField] bool bobInPlace = true;
    [Tooltip("Açıksa obje malzemenin rengine boyanır (yer tutucu için). Gerçek model kullanan pickup'ta kapatılır.")]
    [SerializeField] bool tintPlaceholder = true;

    Vector3 basePosition;

    /// <summary>Bu objenin temsil ettiği malzeme (renk ve işaret için).</summary>
    public Ingredient Ingredient => ingredient;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        basePosition = transform.position;

        // Model gelene kadar objeyi malzemenin rengine boya.
        if (tintPlaceholder && ingredient != null)
        {
            Renderer r = GetComponentInChildren<Renderer>();
            if (r != null) r.material.color = ingredient.color;
        }
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        if (bobInPlace) 
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<TemariController>() == null) return;
        if (OrderManager.Instance == null) return;

        if (OrderManager.Instance.TryCollect(ingredient))
            gameObject.SetActive(false);
    }
}
