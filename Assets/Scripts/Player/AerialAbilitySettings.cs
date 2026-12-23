using UnityEngine;

/// <summary>
/// Havada yetenekler: çift zıplama ve hava dash'i (Challenge Mode; Assets/Settings/Arena/AerialAbilities_Arena.asset).
/// TemariController'ın "Aerial Abilities" alanına atanınca devreye girer. Alan boşsa ya da enabled kapalıysa
/// davranış orijinaldir (Level01, Level02 ve Adventure Mode bu asset'i kullanmaz).
/// Haklar yalnız yere inince (ve isteğe bağlı mochi sekişinde) yenilenir: havada sınırsız hareket yoktur.
/// </summary>
[CreateAssetMenu(fileName = "AerialAbilities", menuName = "Temari/Aerial Abilities")]
public class AerialAbilitySettings : ScriptableObject
{
    public bool enabled = true;

    [Header("Çift zıplama")]
    [Tooltip("Havada yapılabilecek ek zıplama sayısı. 0 = kapalı.")]
    [Range(0, 3)] public int airJumps = 1;
    [Tooltip("Havada zıplamanın tepe yüksekliği (m, zıpladığı noktadan). Yer zıplaması TemariSettings.jumpHeight.")]
    [Min(0f)] public float airJumpHeight = 1.6f;
    [Tooltip("Zeminden ayrıldıktan sonra havada zıplamanın açılacağı süre (s); hızlı çift basışta iki hak birden gitmesin.")]
    [Min(0f)] public float airJumpMinDelay = 0.1f;
    [Tooltip("Düşerken zemin bu mesafeden (m) yakınsa tuş yer zıplaması için saklanır (havada zıplama harcanmaz).")]
    [Min(0f)] public float groundJumpBufferDistance = 0.6f;
    [Tooltip("Havada zıplarken yatay hızın girdi yönüne çevrilme oranı (0 = yön değişmez, 1 = tamamen girdiye). Hız büyüklüğü korunur.")]
    [Range(0f, 1f)] public float airJumpRedirect = 0.6f;
    [Tooltip("Durağana yakın havada zıplamada girdi yönüne verilen en düşük yatay hız (m/s).")]
    [Min(0f)] public float airJumpMinHorizontalSpeed = 3f;

    [Header("Hava dash'i")]
    [Tooltip("Havada yapılabilecek dash sayısı. 0 = havada dash yok.")]
    [Range(0, 3)] public int airDashes = 1;
    [Tooltip("Hava dash'inin mesafesi (m).")]
    [Min(0.1f)] public float airDashDistance = 4f;
    [Tooltip("Hava dash'inin süresi (s).")]
    [Min(0.02f)] public float airDashDuration = 0.16f;
    [Tooltip("Dash boyunca dikey hız (m/s). 0 = yükseklik sabit kalır; eksi değer hafif alçalır.")]
    public float airDashVerticalSpeed = 0f;
    [Tooltip("Dash bitince dash hızının korunan oranı; fazlası pirinç topu ayarındaki dashExitDecayTime ile söner.")]
    [Range(0f, 1f)] public float airDashExitKeep = 0.55f;
    [Tooltip("İki hava dash'i arasındaki en kısa süre (s). Yer dash'inin bekleme süresi ayrı ve değişmez.")]
    [Min(0f)] public float airDashCooldown = 0.3f;

    [Header("Hava dash'i çıkışı (0 = önceki davranış)")]
    [Tooltip("Dash bitince fazla hızın normal hava sınırına sönme süresi (s, üstel). 0 = pirinç topu ayarındaki dashExitDecayTime.")]
    [Min(0f)] public float airDashExitDecayTime = 0f;
    [Tooltip("Sönme bu süre (s) içinde 0'dan tam güce kademeli başlar; dash bitişinde hız kırılması olmaz. 0 = hemen.")]
    [Min(0f)] public float airDashExitDecayRamp = 0f;
    [Tooltip("Dash çıkışında fazla hız varken havadaki yönlendirme çarpanı; hız sınıra indikçe 1'e döner. 1 = önceki.")]
    [Range(0f, 1f)] public float airDashExitSteerScale = 1f;
    [Tooltip("Dash bitince yerçekimi bu süre (s) içinde 0'dan normale çıkar (yükseklik sabit dash'ten yumuşak düşüş). 0 = hemen.")]
    [Min(0f)] public float airDashGravityBlendTime = 0f;

    [Header("Yenilenme")]
    [Tooltip("Mochi'den sekince havada haklar yenilensin (mochi zinciri).")]
    public bool resetOnMochiBounce = true;
    [Tooltip("Mochi fırlatmasından sonra en az bu süre (s) ve top havada zıplama hızından hızlı yükseldiği sürece basılan " +
             "zıplama yok sayılır: temasla aynı anda basılan tuş çift zıplamayı harcamaz ve tepe yüksekliğini düşürmez. " +
             "Yükseliş yavaşlayınca çift zıplama normal çalışır. 0 = önceki davranış (koruma yok).")]
    [Min(0f)] public float mochiJumpGrace = 0.15f;

    [Header("Sınırlar (hız birikmesine karşı)")]
    [Tooltip("Havadayken (dash dışında) yatay hızın üst sınırı (m/s). 0 = sınırsız.")]
    [Min(0f)] public float maxAirHorizontalSpeed = 24f;
    [Tooltip("Yükselme hızının üst sınırı (m/s). 0 = sınırsız.")]
    [Min(0f)] public float maxRiseSpeed = 20f;
}
