using UnityEngine;

/// <summary>
/// Servis tabağı (GDD slayt 8 ve 10). Baştan görünür ama pasiftir;
/// tarif tamamlanınca renk değiştirip parlar ve ancak o zaman teslim kabul eder.
/// Collider'ı olan bir objeye eklenir (ör. yassı Cylinder); collider otomatik olarak trigger yapılır.
/// Gerçek modelde boyama kapatılır; aktifleşme activeEffect ile (ör. modelin parlama halkası) gösterilir.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ServingPlate : MonoBehaviour
{
    [SerializeField] Color inactiveColor = new Color(0.55f, 0.55f, 0.55f);
    [Tooltip("GDD paletindeki 'Lantern' turuncusu.")]
    [SerializeField] Color activeColor = new Color(0.914f, 0.510f, 0.184f);
    [Tooltip("İsteğe bağlı: tabak aktifleşince açılacak obje (ışık, parçacık efekti, modelin parlama halkası...).")]
    [SerializeField] GameObject activeEffect;
    [Tooltip("Açıksa tabak yukarıdaki renklere boyanır ve aktifken yanıp söner (yer tutucu için). Gerçek modelde kapatılır.")]
    [SerializeField] bool tintPlaceholder = true;

    Renderer plateRenderer;
    bool active;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        plateRenderer = tintPlaceholder ? GetComponentInChildren<Renderer>() : null;
        if (plateRenderer != null) plateRenderer.material.color = inactiveColor;
        if (activeEffect != null) activeEffect.SetActive(false);
    }

    void Start()
    {
        if (OrderManager.Instance != null)
            OrderManager.Instance.OrderCompleted += Activate;
    }

    void OnDestroy()
    {
        if (OrderManager.Instance != null)
            OrderManager.Instance.OrderCompleted -= Activate;
    }

    void Update()
    {
        // Aktifken hafifçe yanıp sönerek dikkat çek.
        if (!active || plateRenderer == null) return;
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
        plateRenderer.material.color = Color.Lerp(Color.white, activeColor, pulse);
    }

    void Activate()
    {
        active = true;
        if (activeEffect != null) activeEffect.SetActive(true);
    }

    void OnTriggerStay(Collider other)
    {
        if (!active) return;
        if (other.GetComponentInParent<TemariController>() == null) return;
        if (OrderManager.Instance == null) return;

        if (OrderManager.Instance.TryDeliver())
            Debug.Log("ORDER SERVED! (Kazanma ekrani 5. adimda gelecek.)");
    }
}
