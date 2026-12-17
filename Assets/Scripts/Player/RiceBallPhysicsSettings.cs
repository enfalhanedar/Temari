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

    // SE417 arenası: ağırlık hissi. Varsayılanlar (1 / 0) orijinal davranıştır; Level01'in asset'inde değişmez.
    // Yalnız havadayken uygulanır: yerdeki eğim momentumu, rampalar ve yuvarlanma etkilenmez.

    [Header("Havada yerçekimi (1 = orijinal)")]
    [Tooltip("Kendi zıplaması ve mochi fırlatmasında yükselirken yerçekimi çarpanı. Fırlatma hızı buna göre artar: tepe yüksekliği korunur, yükseliş kısalır.")]
    [Min(0.1f)] public float riseGravityScale = 1f;
    [Tooltip("Rampa, tümsek ya da savrulmayla (zıplamadan) yükselirken yerçekimi çarpanı. Fırlatma hızı değişmez; uçuş kısalır.")]
    [Min(0.1f)] public float freeRiseGravityScale = 1f;
    [Tooltip("Düşerken yerçekimi çarpanı. Büyüdükçe top daha ağır ve çabuk iner.")]
    [Min(0.1f)] public float fallGravityScale = 1f;
    [Tooltip("Zıplama tuşu yükselirken bırakılınca yerçekimi çarpanı (kısa dokunuş = alçak zıplama). Mochi fırlatmasına uygulanmaz. 1 = kapalı.")]
    [Min(0.1f)] public float jumpReleaseGravityScale = 1f;
    [Tooltip("En yüksek düşüş hızı (m/s). 0 = sınırsız.")]
    [Min(0f)] public float maxFallSpeed = 0f;

    // SE417 arenası: yumuşak zıplama yayı. Varsayılanlar (0) orijinal davranıştır: çarpanlar anında değişir.
    [Header("Yumuşak yay (0 = kapalı, orijinal)")]
    [Tooltip("Tepe bandı (m/s): dikey hız ±bu değerin içindeyken yükseliş ve düşüş çarpanları yumuşakça birbirine geçer; tepede ani 'aşağı çekilme' olmaz. Tepe yüksekliği korunur (fırlatma hızı bandı hesaba katar). 0 = kapalı.")]
    [Min(0f)] public float apexBlendSpeed = 0f;
    [Tooltip("Tepe bandının tam ortasındaki (dikey hız ≈ 0) yerçekimi çarpanı. Küçüldükçe tepede asılı kalma artar. 0 = yükseliş ve düşüş çarpanlarının ortası.")]
    [Min(0f)] public float apexGravityScale = 0f;
    [Tooltip("Düşüş başladıktan sonra çarpanın tepe değerinden (yoksa 1'den) fallGravityScale'e çıkma süresi (s). Yokuştan kopan top da birden aşağı çekilmez. 0 = anında.")]
    [Min(0f)] public float fallGravityRampTime = 0f;
    [Tooltip("Zıplama tuşu bırakılınca jumpReleaseGravityScale'e geçiş süresi (s). 0 = anında.")]
    [Min(0f)] public float jumpReleaseBlendTime = 0f;

    // SE417 arenası: arcade kontrol. Kapalıyken (varsayılan, Level01) aşağıdaki alanlar kullanılmaz.
    // Açıkken hız yönü doğrudan girdiye döndürülür (hız korunur), topun dönüşü yuvarlanmaya eşitlenir
    // (sürtünme yönlendirmeyle savaşmaz) ve havada ayrı ivme/dönüş hızı kullanılır.
    // Açıkken kullanılmayanlar: accelerationScale, accelerationFalloff, lateralGrip, reverseAccelBoost, TemariSettings.airControl.

    [Header("Arcade kontrol (SE417)")]
    [Tooltip("Açıkken arcade yönlendirme kullanılır. Kapalı = orijinal (Level01) kontrol.")]
    public bool arcadeControl = false;
    [Tooltip("Yerde, düşük hızda hız yönünün girdiye dönme hızı (derece/s).")]
    [Min(0f)] public float turnRateSlow = 720f;
    [Tooltip("Yerde, en yüksek hızda (maxSpeed) dönme hızı (derece/s). Arası hıza göre karışır.")]
    [Min(0f)] public float turnRateFast = 300f;
    [Tooltip("Dönüşte kaybedilen hız: her 90° dönüşte hızın bu oranı (0 = hiç kayıp yok).")]
    [Range(0f, 0.5f)] public float turnSpeedLoss = 0.08f;
    [Tooltip("Girdi hızla bu açıdan (derece) fazla ters ise dönmek yerine önce sert fren yapılır (S ile anında geri dönüş).")]
    [Range(90f, 180f)] public float reverseAngle = 135f;
    [Tooltip("Ters yöne basınca fren (m/s²).")]
    [Min(0f)] public float reverseBraking = 36f;
    [Tooltip("Havada, istenen yöndeki ivme (m/s²).")]
    [Min(0f)] public float airAcceleration = 18f;
    [Tooltip("Havada hız yönünün girdiye dönme hızı (derece/s).")]
    [Min(0f)] public float airTurnRate = 240f;
    [Tooltip("Savrulma (çubuk, mochi) sonrası koruma süresinde yönlendirme çarpanı.")]
    [Range(0f, 1f)] public float knockbackSteerScale = 0.35f;
    [Tooltip("Yerdeyken topun dönüşünün yuvarlanma dönüşüne eşitlenme oranı (her fizik adımında). 1 = sürtünme yönlendirmeye hiç karşı koymaz.")]
    [Range(0f, 1f)] public float spinSync = 1f;

    // SE417 arenası: yumuşak yönlendirme. Yalnız arcadeControl açıkken çalışır. Kapalıyken (varsayılan) arcade
    // kontrol olduğu gibi kalır. Açıkken: klavye girdisinin yönü ve büyüklüğü zamanla değişir (W'ye D eklenince
    // anında 45° atlamaz), yerdeki dönüş hızı yanal ivmeyle sınırlanır (hızlıyken geniş, yavaşken dar kavis)
    // ve hedef yöne yaklaşırken yumuşar; tuş bırakılınca fren kademeli gelir.

    [Header("Yumuşak yönlendirme (SE417, arcade)")]
    [Tooltip("Açıkken yumuşak yönlendirme kullanılır. Kapalı = önceki arcade davranışı.")]
    public bool smoothSteering = false;
    [Tooltip("Girdi yönünün yeni tuş yönüne dönme hızı (derece/s). Klavyede W→W+D geçişi 45°/bu değer sürer. Ters yöne basış (reverseAngle) anında geçer.")]
    [Min(1f)] public float inputTurnRate = 540f;
    [Tooltip("Tuşa basınca girdi büyüklüğünün 0'dan 1'e çıkma süresi (s).")]
    [Min(0f)] public float inputRiseTime = 0.06f;
    [Tooltip("Tuş bırakılınca girdi büyüklüğünün 1'den 0'a inme süresi (s). Fren bu süre içinde kademeli gelir.")]
    [Min(0f)] public float inputReleaseTime = 0.12f;
    [Tooltip("Yerde en yüksek yanal ivme (m/s²). Dönüş hızı en çok bu/hız olur: hızlıyken geniş kavis, yavaşken turnRate sınırı. 0 = yalnız turnRate.")]
    [Min(0f)] public float steerLateralAccel = 24f;
    [Tooltip("Havada en yüksek yanal ivme (m/s²); airTurnRate ile birlikte sınırlar. 0 = yalnız airTurnRate.")]
    [Min(0f)] public float airSteerLateralAccel = 30f;
    [Tooltip("Hedef yöne bu açıdan (derece) yakınken dönüş yumuşar; yön hedefe kilitlenmeden oturur. 0 = kapalı.")]
    [Min(0f)] public float steerEaseAngle = 20f;
    [Tooltip("Yumuşama sırasında dönüş hızının en düşük oranı (dönüşün bitmesini garanti eder).")]
    [Range(0.05f, 1f)] public float steerEaseMinRate = 0.25f;
}
