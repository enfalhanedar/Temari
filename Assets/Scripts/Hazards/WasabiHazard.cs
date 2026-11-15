using System;
using UnityEngine;

/// <summary>
/// Wasabi: dokunan Temari'den kalp götürür, savurur ve yavaþlatýr.
/// Hasar sonrasý kýsa korumayý TemariHealth yönetir.
/// Collider'ý olan bir objeye eklenir (ör. Sphere); collider trigger OLMAMALI.
/// </summary>
[RequireComponent(typeof(Collider))]
public class WasabiHazard : MonoBehaviour
{
    [SerializeField] HazardSettings settings;
    [Tooltip("Model gelene kadar objenin rengi.")]
    [SerializeField] Color color = new Color(0.55f, 0.75f, 0.25f);

    /// <summary>Temari hasar aldýðýnda çaðrýlýr (ses ve efekt için).</summary>
    public event Action TemariHit;

    void Awake()
    {
        Renderer r = GetComponentInChildren<Renderer>();
        if (r != null) r.material.color = color;
        if (settings == null) Debug.LogError("WasabiHazard: Settings alaný boþ.", this);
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