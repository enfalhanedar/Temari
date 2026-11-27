using UnityEngine;

/// <summary>
/// Hafif ritimli rüzgâr: WindZone'un gücünü düzensiz esintilerle artırıp azaltır, yönünü hafifçe salındırır.
/// Yapraklar (parçacık sistemlerinin External Forces modülü) bu rüzgârla sürüklenir.
/// WindZone ile aynı objeye eklenir (Temari > Setup Leaves). Oyun duraklatılınca rüzgâr ve yapraklar da durur.
/// </summary>
[RequireComponent(typeof(WindZone))]
public class WindGusts : MonoBehaviour
{
    [SerializeField] LeafSettings settings;

    WindZone zone;
    Quaternion baseRotation;
    float seed;

    void Awake()
    {
        zone = GetComponent<WindZone>();
        seed = Random.value * 100f;
        Vector3 dir = settings != null ? settings.windDirection : Vector3.right;
        dir.y = 0f;
        baseRotation = Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.right);
        transform.rotation = baseRotation;
    }

    void Update()
    {
        if (settings == null) return;
        float t = Time.time / settings.gustPeriod + seed;
        // İki katmanlı gürültü: uzun dalgalar ve üstünde kısa, ani esintiler.
        float gust = Mathf.Clamp01(Mathf.PerlinNoise(t, 0.3f) * 1.4f - 0.35f);
        gust = gust * gust * (3f - 2f * gust);
        float flicker = Mathf.PerlinNoise(t * 4f, 7.7f) * 0.25f;
        zone.windMain = settings.windBase + settings.gustStrength * (gust + flicker * gust);
        zone.windTurbulence = 0.2f + gust * 0.6f;
        float wander = (Mathf.PerlinNoise(t * 0.5f, 3.1f) - 0.5f) * 2f * settings.directionWander;
        transform.rotation = baseRotation * Quaternion.Euler(0f, wander, 0f);
    }
}
