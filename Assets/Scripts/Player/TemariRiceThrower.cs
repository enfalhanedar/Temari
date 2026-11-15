using System;
using UnityEngine;

/// <summary>
/// Sol týk ile kameranýn baktýðý yöne pirinç atar (GDD: 3 s bekleme).
/// Temari objesine eklenir.
/// </summary>
[RequireComponent(typeof(TemariController))]
public class TemariRiceThrower : MonoBehaviour
{
    [SerializeField] TemariSettings settings;
    [Tooltip("Boþ býrakýlýrsa Main Camera kullanýlýr.")]
    [SerializeField] Transform cameraTransform;
    [Tooltip("Ýsteðe baðlý: pirinç modeli. Boþsa küçük beyaz bir küre kullanýlýr.")]
    [SerializeField] GameObject ricePrefab;

    /// <summary>0 = atýþ hazýr, 1 = az önce atýldý.</summary>
    public float Cooldown01 =>
        settings == null || settings.throwCooldown <= 0f ? 0f : Mathf.Clamp01(cooldownTimer / settings.throwCooldown);

    /// <summary>Pirinç atýldýðýnda çaðrýlýr (ses ve efekt için).</summary>
    public event Action RiceThrown;

    float cooldownTimer;

    void Awake()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (settings == null) Debug.LogError("TemariRiceThrower: Settings alaný boþ.", this);
    }

    void Update()
    {
        if (settings == null) return;
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (!TemariInput.ThrowPressed || cooldownTimer > 0f) return;
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

        Vector3 dir = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();

        GameObject rice;
        if (ricePrefab != null) rice = Instantiate(ricePrefab);
        else
        {
            rice = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rice.name = "Rice";
            rice.transform.localScale = Vector3.one * settings.riceSize;
        }
        rice.transform.position = transform.position;

        RiceProjectile projectile = rice.GetComponent<RiceProjectile>();
        if (projectile == null) projectile = rice.AddComponent<RiceProjectile>();
        projectile.Launch(dir * settings.throwSpeed, settings.throwLifetime,
                          settings.slowMultiplier, settings.slowSeconds, transform);

        cooldownTimer = settings.throwCooldown;
        RiceThrown?.Invoke();
    }
}