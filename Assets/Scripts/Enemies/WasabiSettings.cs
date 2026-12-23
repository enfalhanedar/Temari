using UnityEngine;

/// <summary>
/// Wasabi'nin hareket, yapay zekâ ve görsel hareket ayarları.
/// Hasar ve savurma değerleri HazardSettings'tedir (WasabiHazard kullanır).
/// Oluşturmak için: Project'te sağ tık > Create > Temari > Wasabi Settings
/// </summary>
[CreateAssetMenu(fileName = "WasabiSettings", menuName = "Temari/Wasabi Settings")]
public class WasabiSettings : ScriptableObject
{
    [Header("Algılama")]
    [Tooltip("Temari bu mesafeye girer ve arada görüşü kapatan bir engel yoksa fark edilir (m). " +
             "Güverteler 8-12 m, meydan 24 m genişliğinde; 6 m normal hızda ~1 sn tepki payı bırakır.")]
    public float detectRadius = 6f;
    [Tooltip("Takip sırasında Temari bu mesafeden uzaklaşırsa gözden kaybedilir (m).")]
    public float loseRadius = 9f;
    [Tooltip("Temari bundan daha yukarıda ya da aşağıda bir kattaysa görmezden gelinir (m). " +
             "Görüş hattı da açık olmalıdır; görülen Temari'ye rampalardan dolaşarak ulaşılır.")]
    public float maxHeightDifference = 3.5f;
    [Tooltip("Görüş hattının çıktığı yükseklik (kök objeden, m).")]
    public float eyeHeight = 0.3f;
    [Tooltip("Görüşü kapatabilen katmanlar (duvarlar, platformlar).")]
    public LayerMask sightBlockers = ~0;
    [Tooltip("Fark ettikten sonra takibe başlamadan önceki duraksama (s).")]
    public float noticeSeconds = 0.4f;

    [Header("Takip ve unutma")]
    [Tooltip("Takip hızı (m/s). Temari'nin normal hızı 5'tir.")]
    public float chaseSpeed = 2.8f;
    [Tooltip("Gözden kaybedince son görülen yere doğru arama süresi (s). Sonra dolaşmaya döner. " +
             "Rampadan dolaşan rotalar uzun sürebildiği için birkaç saniye bırakılır.")]
    public float forgetSeconds = 5f;
    [Tooltip("Temari'ye çarptıktan sonra duraksama süresi (s). Üst üste vuruşu önler.")]
    public float recoverSeconds = 1.5f;

    [Header("Dolaşma")]
    [Tooltip("Dolaşma hızı (m/s).")]
    public float wanderSpeed = 1.2f;
    [Tooltip("Yön değiştirme aralığı (s). Her seferinde yönünü biraz çevirir; engelde hemen döner.")]
    public float wanderTurnInterval = 1.5f;
    [Tooltip("Başlangıç noktasından en fazla bu kadar uzaklaşır (m). 0 = sınır yok.")]
    public float roamRadius = 12f;

    [Header("Hareket ve zemin")]
    [Tooltip("Hızlanma (m/s²). Büyüdükçe yön değiştirmesi keskinleşir.")]
    public float acceleration = 10f;
    [Tooltip("Çıkabileceği en dik yüzey (derece). Daha dik yüzeyler duvar sayılır; yol bulma da bu eğimi kullanır.")]
    public float maxSlope = 45f;
    [Tooltip("Önündeki zemini ve duvarı ne kadar ileriden kontrol eder (m).")]
    public float edgeProbeDistance = 0.8f;
    [Tooltip("Bundan daha derin bir düşüşe yürümez (m). Platform kenarında durur.")]
    public float maxStepDown = 1.2f;
    [Tooltip("Bu süre boyunca ilerleyemezse takılmış sayılır ve yön değiştirir (s).")]
    public float stuckSeconds = 1.5f;
    [Tooltip("Kütle. Temari'ye göre ağır olursa top çarpınca az itilir (Temari = 1).")]
    public float mass = 4f;
    [Tooltip("Başlangıç noktasının bu kadar altına düşerse başlangıca geri döner (m).")]
    public float respawnDepth = 15f;

    [Header("Yol bulma (WasabiNavigator)")]
    [Tooltip("Yol ağında ajanın boyu (m). Altından geçebileceği en alçak tavan.")]
    public float navAgentHeight = 0.9f;
    [Tooltip("Yol ağında çıkabileceği en yüksek basamak (m).")]
    public float navStepHeight = 0.35f;
    [Tooltip("Yol ağına Unity Terrain'i de katar (açık arena). Kapalıyken eski davranış: yalnız collider'lar.")]
    public bool navIncludeTerrain;
    [Tooltip("İsteğe bağlı çevrimdışı yol ağı (NavMeshBake). Geçerliyse yüklemede ağ üretilmez; boşsa, eksikse ya da " +
             "sahne değiştiyse eski davranış: çalışma anında üretilir. Yalnız arena ayarlarında atanır.")]
    public NavMeshBake navBake;
    [Tooltip("Rotayı yeniden hesaplama aralığı (s).")]
    public float repathInterval = 0.4f;
    [Tooltip("Rotadaki bir dönüş noktasına bu kadar yaklaşınca sonrakine geçer (m).")]
    public float waypointReachDistance = 0.6f;

    [Header("Görsel hareket (WasabiAnimator)")]
    [Tooltip("Model eğimli zemine ne kadar yaslanır (0 = hep dik, 1 = yüzeye tam paralel).")]
    [Range(0f, 1f)] public float groundAlign = 0.85f;
    [Tooltip("Yürürken zıplama yüksekliği (m).")]
    public float hopHeight = 0.08f;
    [Tooltip("Saniyedeki zıplama sayısı (tam hızda).")]
    public float hopsPerSecond = 3f;
    [Tooltip("Yere inerken basıklık oranı (0.15 = %15).")]
    [Range(0f, 0.5f)] public float squash = 0.15f;
    [Tooltip("Tam hızda öne eğilme açısı (derece).")]
    public float leanDegrees = 10f;
    [Tooltip("Yüzünü dönme hızı (derece/s).")]
    public float turnDegreesPerSecond = 540f;
    [Tooltip("Model ters bakıyorsa 180 yap (derece).")]
    public float modelYawOffset;
}
