using UnityEngine;

/// <summary>
/// Temari'nin "yoğun, yumuşak, hafif yapışkan pirinç topu" fizik ayarları.
/// TemariController'daki Rice Ball Physics alanına atanınca devreye girer; alan boşsa ya da
/// "enabled" kapalıysa top orijinal (TemariSettings + sahnedeki Rigidbody/collider) ayarlarıyla davranır.
/// Oluşturmak için: Project penceresinde sağ tık > Create > Temari > Rice Ball Physics
/// </summary>
[CreateAssetMenu(fileName = "RiceBallPhysics", menuName = "Temari/Rice Ball Physics")]
public class RiceBallPhysicsSettings : ScriptableObject
{
    [Tooltip("Kapalıysa orijinal fizik ayarları kullanılır (yedek davranış).")]
    public bool enabled = true;

    [Header("Kütle ve dönüş")]
    [Tooltip("Kütle (kg). Orijinal: 1. Yoğun pirinç hissi; çarpışmalarda daha az savrulur.")]
    public float mass = 1.2f;
    [Tooltip("Eylemsizlik çarpanı (dolu küre = 1). Büyüdükçe dönüş daha ağır başlar ve durur.")]
    public float inertiaScale = 1.1f;
    [Tooltip("Açısal sönüm. Orijinal: 0.05. Büyüdükçe dönüş (ve dolaylı olarak yuvarlanma) daha çabuk söner.")]
    public float angularDrag = 0.15f;

    [Header("Sürtünme")]
    [Tooltip("Topun fizik materyali (isteğe bağlı). Boşsa collider'ın mevcut materyali kalır.")]
    public PhysicMaterial material;
    [Tooltip("Düz zeminde hıza karşı sürekli yuvarlanma direnci (m/s²). Eğim arttıkça söner; yokuş aşağı momentumu yemez.")]
    public float rollingResistance = 0.35f;

    [Header("Zemine tutunma")]
    [Tooltip("Yerdeyken topu yüzeye doğru bastıran ek ivme (m/s²). Tümsek ve tepelerde kopmayı azaltır. Zıplama, mochi, savrulma ve buharda uygulanmaz.")]
    public float adhesion = 6f;
    [Tooltip("Top yüzeyden bu hızdan (m/s) hızlı uzaklaşıyorsa tutunma bırakılır.")]
    public float adhesionReleaseSpeed = 2.5f;
    [Tooltip("Tutunma yalnız bu eğimden (derece) düz yüzeylerde uygulanır. Basamak ve kenar köşelerinde uygulanmaz; yoksa top köşeye bastırılıp yukarı fırlar.")]
    public float adhesionMaxSlope = 40f;
    [Tooltip("İnişten sonraki bu süre (s) boyunca yüzeyden geri sekme hızı söndürülür.")]
    public float landingAbsorbTime = 0.1f;
    [Tooltip("İnişte geri sekme hızının ne kadarı söndürülür (0..1).")]
    [Range(0f, 1f)] public float landingAbsorb = 0.7f;

    [Header("Yön kontrolü")]
    [Tooltip("Tuş basılıyken istenen yöne dik kayma hızını söndüren ivme (m/s²). Dönüşleri keskinleştirir. Hız sınırının üstünde uygulanmaz.")]
    public float lateralGrip = 6f;
    [Tooltip("Ters yöne basınca hızlanmaya eklenen pay (0.5 = %50 daha hızlı döner).")]
    public float reverseAccelBoost = 0.5f;
}
