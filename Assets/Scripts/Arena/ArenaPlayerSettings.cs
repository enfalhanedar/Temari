using UnityEngine;

/// <summary>
/// SE417 arenasındaki Temari'nin boyut, görsel hizası ve kamera ayarları. Yalnız SE417_OpenArena'daki ArenaPlayer kullanır.
/// Hareket değerleri arenaya ait kopyalardadır: Assets/Settings/Arena/TemariSettings_Arena.asset ve
/// RiceBallPhysics_Arena.asset (sahnede TemariController'a atanır). Level01/Level02'nin asset'leri değişmez.
/// </summary>
[CreateAssetMenu(menuName = "Temari/SE417/Arena Player", fileName = "ArenaPlayer")]
public class ArenaPlayerSettings : ScriptableObject
{
    [Header("Boyut")]
    [Tooltip("Topun fizik yarıçapı (m). Temari objesinin ölçeği buna göre ayarlanır; collider, zemin kontrolü ve atalet ölçekle birlikte değişir. v5: 0.6.")]
    [Min(0.1f)] public float ballRadius = 0.73f;

    [Header("Görsel hiza")]
    [Tooltip("Yemek modelini (pirinç ve malzemeler) collider'a oturacak şekilde ölçekler. Kapalıysa model kendi boyutunda kalır.")]
    public bool fitDishToCollider = true;
    [Tooltip("Pirinç yüzeyinin ortalama yarıçapının collider yarıçapına oranı. 1 = yüzey collider'la aynı; taneler zemine hafifçe gömülür, yumuşak gövde yassılması teması gösterir.")]
    [Range(0.85f, 1.1f)] public float dishRadiusRatio = 1f;

    [Header("Kamera")]
    [Tooltip("Kameranın topa uzaklığı (m). v5: 7.2.")]
    [Min(1f)] public float cameraDistance = 8.6f;
    [Tooltip("Kameranın baktığı noktanın top merkezinden yüksekliği (m). v5: 1.2.")]
    public float cameraPivotHeight = 1.45f;
    [Tooltip("Dikey takip yumuşatması (s). Çift zıplama ve mochi sekişinde kamera sarsılmaz. -1 = kapalı (genel takiple aynı).")]
    public float cameraVerticalSmoothTime = 0.14f;
    [Tooltip("Dikey takipte kameranın topun gerisinde kalabileceği en fazla mesafe (m).")]
    [Min(0.1f)] public float cameraMaxVerticalLag = 1.6f;
    [Tooltip("Top düşerken dikey takip yumuşatması (s). Yükselişten kısa olunca düşen top ekranın altına kaymaz, iniş daha az ani hissettirir. -1 = yükselişle aynı.")]
    public float cameraFallSmoothTime = 0.1f;
    [Tooltip("Dikey gecikme sınırına sert kesilmek yerine yumuşakça yaklaş (kamera hızında ani kırılma olmaz).")]
    public bool cameraSoftVerticalLimit = true;
    [Tooltip("Top hızlandıkça kameranın ek uzaklığı (m). 0 = kapalı.")]
    [Min(0f)] public float cameraSpeedPullback = 1.4f;
    [Tooltip("Geri çekilmenin başladığı ve tamamlandığı yatay hızlar (m/s).")]
    public Vector2 cameraPullbackSpeedRange = new Vector2(9f, 20f);

    [Header("Kamera yörüngesi")]
    [Tooltip("Geniş dikey yörünge, zemin koruması ve yumuşak uzaklık dönüşü. Kapalıysa kamera orijinal yörüngeyi (5°–65°) kullanır.")]
    public bool cameraOrbitEnabled = true;
    [Tooltip("Yörünge sınırları, yukarı bakarken yaklaşma, engel ve zemin davranışı.")]
    public TemariCamera.OrbitOptions cameraOrbit = new TemariCamera.OrbitOptions();

    [Header("Oynanış efektleri")]
    [Tooltip("Geçici oynanış efektleri (GameplayEffectController). Boşsa efekt sistemi kapalıdır.")]
    public GameplayEffectSettings gameplayEffects;

    [Header("Görsel efektler")]
    [Tooltip("Pirinç saçılması, zehir kurukafaları, hasar kızarması ve toplama efekti (ArenaPlayerVfx). Boşsa hiçbiri yok.")]
    public ArenaPlayerVfxSettings playerVfx;

    [Header("Nehir boyaması")]
    [Tooltip("Sakura nehri pirinç tanelerini pembeye boyar (yalnız görsel). Boşsa boyama yok.")]
    public RiverStainSettings riverStain;
}
