using UnityEngine;

/// <summary>
/// Ana menünün arka planı: kamera haritanın çevresinde yavaşça döner, hafifçe süzülür ve hep merkeze bakar.
/// Değerler Inspector'dan ayarlanır (yalnızca menü sahnesine aittir).
/// </summary>
public class MenuCameraOrbit : MonoBehaviour
{
    [Tooltip("Bakılan ve etrafında dönülen nokta.")]
    public Vector3 center = new Vector3(2f, 3f, -4f);
    [Min(1f)] public float radius = 42f;
    [Tooltip("Kameranın merkezden yüksekliği. Düşük tutulursa ufuk, gökyüzü ve dağlar da görünür.")]
    public float height = 8f;
    [Tooltip("Dönüş hızı (derece/s). Sakin bir arka plan için düşük tutulur.")]
    public float degreesPerSecond = 3f;
    [Tooltip("Yukarı-aşağı süzülme miktarı (m) ve süresi (s).")]
    public float bobHeight = 1.2f;
    [Min(1f)] public float bobSeconds = 14f;
    [Tooltip("Başlangıç açısı (derece).")]
    public float startAngle = 210f;

    float angle;

    void Start() => angle = startAngle;

    void LateUpdate()
    {
        angle += degreesPerSecond * Time.unscaledDeltaTime;
        float rad = angle * Mathf.Deg2Rad;
        float bob = Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / bobSeconds) * bobHeight;
        Vector3 offset = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * radius + Vector3.up * (height + bob);
        transform.position = center + offset;
        transform.LookAt(center);
    }
}
