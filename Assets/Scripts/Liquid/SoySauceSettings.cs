using UnityEngine;

/// <summary>Soya sosu kasesinin ayarları: yüzey mesh'i, dalga simülasyonu ve topun yüzeyi itmesi (yalnızca görsel).</summary>
[CreateAssetMenu(fileName = "SoySauceSettings", menuName = "Temari/Soy Sauce Settings")]
public class SoySauceSettings : ScriptableObject
{
    [Header("Yüzey mesh'i")]
    [Tooltip("Disk mesh'inin halka sayısı (merkezden kenara).")]
    [Range(8, 64)] public int rings = 40;
    [Tooltip("Dış halkadaki köşe sayısı.")]
    [Range(16, 256)] public int segments = 96;

    [Tooltip("Sıvı yüzeyi, sıvı objesinin orijinal yüksekliğinden bu kadar (m) yukarıda durur. Kase kenarının altında kalmalı.")]
    public float surfaceRaise = 0.05f;

    [Header("Görsel batma (fizik değişmez)")]
    [Tooltip("Top kasedeyken pirinç topu görselinin sosa gömülme derinliği (m).")]
    public float immersionDepth = 0.07f;
    [Tooltip("Görselin altı sıvı yüzeyinden en çok bu kadar (m) yukarıdayken tam batma uygulanır (kase collider'ı üstünde yuvarlanırken).")]
    public float catchHeight = 0.22f;
    [Tooltip("Top zıplarken batma, catchHeight'tan sonra bu yükseklik (m) boyunca sıfıra iner.")]
    public float releaseHeight = 0.3f;
    [Tooltip("Görselin en fazla aşağı kayma miktarı (m).")]
    public float maxSink = 0.32f;
    [Tooltip("Girişte görselin batma süresi (s).")]
    public float entryTime = 0.18f;
    [Tooltip("Çıkışta görselin orijinal yerine dönme süresi (s).")]
    public float exitTime = 0.12f;
    [Tooltip("Görsel top ile kasenin iç yüzeyi (taban, duvar, kenar) arasında kalan en az boşluk (m).")]
    public float bowlClearance = 0.012f;
    [Tooltip("Topta TemariSoftBody yoksa kullanılacak görsel yarıçap (m).")]
    public float visualRadiusFallback = 0.48f;

    [Header("Dalga simülasyonu")]
    [Tooltip("Yükseklik ızgarasının çözünürlüğü (kare).")]
    [Range(16, 128)] public int gridSize = 64;
    [Tooltip("Dalga hızı (m/s). Sığ sıvıda ≈ √(g·derinlik).")]
    public float waveSpeed = 0.85f;
    [Tooltip("Sönüm (1/s). Soya sosu sudan koyu; yüksek sönüm jöle gibi salınmayı önler.")]
    public float damping = 3.2f;
    [Tooltip("Komşu hücrelere yumuşatma (0..1); kısa, keskin dalgacıkları alır.")]
    [Range(0f, 0.5f)] public float smoothing = 0.12f;
    [Tooltip("Yüzey gerilimi (0..1): kısa dalga boylu hareketi hızla söndürür, geniş dalgaları korur.")]
    [Range(0f, 0.9f)] public float surfaceTension = 0.35f;
    [Tooltip("Topun ittiği hacim yüzeye bu kadar yumuşatma geçişiyle (3x3) dağıtılır: dalgalar geniş ve tutarlı olur.")]
    [Range(0, 6)] public int sourceBlur = 3;
    [Tooltip("Simülasyon adımı (s).")]
    public float stepSeconds = 1f / 90f;
    [Tooltip("Yüzeyin en fazla yükselip alçalabileceği miktar (m).")]
    public float maxHeight = 0.045f;
    [Tooltip("Kenardan bu oran içeride dalga sıfırlanır: dalgalar kasenin içinde kalır.")]
    [Range(0.8f, 1f)] public float edgeRadius = 0.96f;

    [Header("Top etkileşimi")]
    [Tooltip("Topun sıvıda kapladığı hacmin değişimi yüzeye bu oranda aktarılır (önde kabarma, arkada iz).")]
    public float displaceStrength = 0.55f;
    [Tooltip("Topun çevresinde yüzeyin hafif çökmesi (m, tam batmada).")]
    public float contactDip = 0.006f;
    [Tooltip("Top bu yükseklikten (m) daha uzaktaysa simülasyon yalnız söner, sonra uyur.")]
    public float wakeDistance = 2f;
    [Tooltip("Dalga enerjisi bunun altına inince simülasyon uyur.")]
    public float sleepThreshold = 0.0002f;

    [Header("Damlacıklar (sıçrama ve damlama)")]
    [Tooltip("Damlacık materyali (GPU instancing açık olmalı).")]
    public Material dropletMaterial;
    [Tooltip("Aynı anda en fazla damlacık.")]
    public int maxDroplets = 160;
    [Tooltip("Sosa geri düşen damlacığın yüzeyde açtığı çukur (m).")]
    public float dropletRipple = 0.0025f;
    [Tooltip("Zemine düşen damlacık yassılıp bu süre (s) kalır, sonra küçülerek kaybolur.")]
    public float dropletRestSeconds = 1.2f;

    [Header("Sıçrama")]
    [Tooltip("Görsel topun yatay hızı bunun (m/s) altındayken sıçrama olmaz.")]
    public float splashMinSpeed = 1.2f;
    [Tooltip("Eşiği aşan her 1 m/s için saniyedeki damlacık sayısı (tam batmada).")]
    public float splashRate = 14f;
    [Tooltip("Saniyede en fazla sıçrama damlacığı.")]
    public float splashMaxPerSecond = 70f;
    [Tooltip("Sosa girişte, batma hızı ve yatay hıza göre (1 m/s başına) bir defalık damlacık sayısı.")]
    public float entryBurstPerSpeed = 5f;
    [Tooltip("Sıçrama damlacığının yukarı hızı: yatay hızın bu oranı.")]
    public float splashUp = 0.32f;
    [Tooltip("Sıçrama damlacığının ileri hızı: yatay hızın bu oranı.")]
    public float splashForward = 0.45f;
    [Tooltip("Rastgele hız (m/s).")]
    public float splashSpread = 0.35f;
    [Tooltip("Sıçrama damlacığı çapı (m): en az / en çok.")]
    public Vector2 splashSize = new Vector2(0.010f, 0.024f);

    [Header("Pirinç kaplaması")]
    [Tooltip("Kaplanan pirinç taneleri bu shader'la çizilir (Temari/RiceSoyCoat). Tanelerin ilk temasında atanır.")]
    public Shader coatingShader;
    [Tooltip("Tane sosa her girdiğinde boyanın bu oranı eklenir (kalan beyaz kısma göre).")]
    [Range(0f, 1f)] public float stainPerDip = 0.45f;
    [Tooltip("Tane sosun içinde kaldıkça saniyede eklenen boya oranı.")]
    public float stainPerSecond = 0.6f;
    [Tooltip("Kaplamanın süresi (s): tane sostan çıktıktan bu kadar sonra boya ve ıslaklık tamamen geçer, pirinç ilk haline döner.")]
    public float coatingSeconds = 10f;
    [Tooltip("Taneler arası zaman farkı (0..0.8): her tane bu oranda rastgele bir gecikmeyle solmaya başlar; hepsi süre içinde biter.")]
    [Range(0f, 0.8f)] public float coatingFadeVariation = 0.4f;
    [Tooltip("Islak parlaklık, tanenin solma süresinin bu oranında söner (boya daha uzun kalır).")]
    [Range(0.1f, 1f)] public float wetFadeFraction = 0.55f;
    [Tooltip("Kaplama renkleri saniyede en fazla bu kadar güncellenir.")]
    public float coatUpdateHz = 20f;
    [Tooltip("Soya boyasının rengi.")]
    public Color stainColor = new Color(0.45f, 0.22f, 0.08f);
    [Tooltip("Tam boyanmış tanede rengin ne kadar sos rengine döndüğü.")]
    [Range(0f, 1f)] public float stainStrength = 0.9f;
    [Tooltip("Islak tanenin koyulaşması.")]
    [Range(0f, 1f)] public float wetDarken = 0.4f;
    [Tooltip("Islak tanenin parlaklığı (smoothness).")]
    [Range(0f, 1f)] public float wetGloss = 0.75f;
    [Tooltip("Kurumuş boyalı tanenin parlaklığı (smoothness).")]
    [Range(0f, 1f)] public float stainGloss = 0.28f;

    [Header("Damlama")]
    [Tooltip("Kaseden çıktıktan sonra, ıslak tanelerden saniyede düşen damla sayısı (en ıslak halde).")]
    public float dripRate = 5f;
    [Tooltip("Damlama bu sürede (s, üstel) azalır.")]
    public float dripSeconds = 2.5f;
    [Tooltip("Damla çapı (m): en az / en çok.")]
    public Vector2 dripSize = new Vector2(0.012f, 0.02f);
}
