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

    // Faz 1 (LEVEL01_ROADMAP): hareket hissi. Hepsi yalnız bu asset atanmış topta (Level01) geçerli;
    // TemariSettings (Level02 ile ortak) değişmez. Orijinal davranış için parantezdeki değerler.

    [Header("Hızlanma")]
    [Tooltip("Yerdeki hızlanma ve boost hızlanmasının çarpanı (havadaki kontrol değişmez). Orijinal: 1.")]
    [Range(0.2f, 1f)] public float accelerationScale = 1f;
    [Tooltip("Hız sınıra yaklaştıkça hızlanmanın azalma oranı (0 = sabit, 0.6 = sınırda %40'a iner). Kalkış canlı, son hız yumuşak gelir. Orijinal: 0.")]
    [Range(0f, 0.9f)] public float accelerationFalloff = 0f;

    [Header("Dash çıkışı")]
    [Tooltip("Dash bitince dash hızının korunan oranı; fazlası aşağıdaki frenle yumuşakça normal hıza iner. Orijinal: 0 (anında normal hıza kesilir).")]
    [Range(0f, 1f)] public float dashExitSpeedKeep = 0f;
    [Tooltip("Dash'ten kalan fazla hızın yarı-ömrüne yakın sönme süresi (s); hız üstel olarak normal sınıra iner, yerde ve havada.")]
    [Min(0.02f)] public float dashExitDecayTime = 0.15f;

    [Header("Havada momentum")]
    [Tooltip("Boost havada hız sınırını yükseltmesin (havada en çok normal hıza itilir). Orijinal: açık.")]
    public bool boostInAir = true;
    [Tooltip("Zıplarken bu yatay hızın (m/s) üstündeki kısım aşağıdaki oranla korunur. 0 = kapalı (orijinal).")]
    [Min(0f)] public float jumpSpeedSoftCap = 0f;
    [Tooltip("Zıplarken yumuşak sınırın üstündeki yatay hızın korunan oranı (1 = hepsi, orijinal).")]
    [Range(0f, 1f)] public float jumpOverSpeedKeep = 1f;
    [Tooltip("Zıpladıktan sonra havada, normal hız sınırının üstündeki yatay hızın sönme hızı (m/s²). Yokuştan kendiliğinden kopan topa uygulanmaz. Orijinal: 0.")]
    [Min(0f)] public float airOverSpeedDrag = 0f;
}
