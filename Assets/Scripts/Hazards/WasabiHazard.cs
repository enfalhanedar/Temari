using System;
using UnityEngine;

/// <summary>
/// Wasabi: dokunan Temari'den kalp götürür, savurur ve yavaşlatır.
/// Hasar sonrası kısa korumayı TemariHealth yönetir.
/// Collider'ı olan bir objeye eklenir (ör. Sphere); collider trigger OLMAMALI.
/// </summary>
[RequireComponent(typeof(Collider))]
public class WasabiHazard : MonoBehaviour
{
    [SerializeField] HazardSettings settings;
    [Tooltip("Model gelene kadar objenin rengi.")]
    [SerializeField] Color color = new Color(0.55f, 0.75f, 0.25f);
    [Tooltip("Açıksa obje yukarıdaki renge boyanır (yer tutucu için). Gerçek model kullanan wasabi'de kapatılır.")]
    [SerializeField] bool tintPlaceholder = true;

    /// <summary>Temari hasar aldığında çağrılır (ses ve efekt için).</summary>
    public event Action TemariHit;

    /// <summary>Geçerli ayarlar (Challenge Mode kopyalamak için okur).</summary>
    public HazardSettings Settings => settings;

    /// <summary>Ayarı çalışma anında değiştirir (Challenge Mode zorluğu; paylaşılan asset yerine bir kopya verilir). Çağrılmazsa Inspector değeri kullanılır.</summary>
    public void Configure(HazardSettings newSettings) { if (newSettings != null) settings = newSettings; }

    void Awake()
    {
        Renderer r = tintPlaceholder ? GetComponentInChildren<Renderer>() : null;
        if (r != null) r.material.color = color;
        if (settings == null) Debug.LogError("WasabiHazard: Settings alanı boş.", this);
    }

    void OnCollisionEnter(Collision collision) => TryHit(collision);
    void OnCollisionStay(Collision collision) => TryHit(collision);

    void TryHit(Collision collision)
    {
        if (settings == null) return;

        TemariHealth health = collision.collider.GetComponentInParent<TemariHealth>();
        // Koruma süresindeyse TakeDamage false döner; o zaman savurma da olmaz.
        if (health == null || !health.TakeDamage(settings.wasabiDamage)) return;

        TemariController controller = health.GetComponent<TemariController>();
        Vector3 away = health.transform.position - transform.position;
        away.y = 0f;
        away = away.sqrMagnitude < 0.0001f ? Vector3.forward : away.normalized;

        controller.Knockback(away * settings.wasabiKnockback + Vector3.up * settings.wasabiKnockbackUp);
        controller.ApplySlow(settings.wasabiSlowMultiplier, settings.wasabiSlowSeconds);
        TemariHit?.Invoke();
    }
}