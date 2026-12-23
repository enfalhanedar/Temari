using UnityEngine;

/// <summary>
/// SE417 arenası: Sakura nehrinin pirinç tanelerini pembeye boyaması (yalnız görsel). TemariRiverStain okur.
/// Level01'in soya kaplamasıyla aynı yolu kullanır (tane başına köşe rengi + Temari/RiceSoyCoat shader'ı),
/// ama ayarları ayrıdır; SoySauceSettings ve Level01 değişmez.
/// </summary>
[CreateAssetMenu(menuName = "Temari/Arena/River Stain Settings", fileName = "RiverStain_Arena")]
public class RiverStainSettings : ScriptableObject
{
    [Tooltip("Kapalıysa nehir boyaması hiç kurulmaz.")]
    public bool stainEnabled = true;
    [Tooltip("Boyalı taneler bu shader'la çizilir (Temari/RiceSoyCoat). İlk temasta atanır.")]
    public Shader coatingShader;

    [Header("Renk")]
    [Tooltip("Nehir boyasının rengi (yumuşak sakura pembesi).")]
    public Color tint = new Color(0.96f, 0.62f, 0.72f);
    [Tooltip("Tam boyanmış tanede rengin ne kadar nehir rengine döndüğü.")]
    [Range(0f, 1f)] public float intensity = 0.55f;
    [Tooltip("Kurumuş boyalı tanenin parlaklığı (smoothness).")]
    [Range(0f, 1f)] public float stainGloss = 0.3f;

    [Header("Islaklık")]
    [Tooltip("Islak tanenin parlaklığı (smoothness).")]
    [Range(0f, 1f)] public float wetGloss = 0.7f;
    [Tooltip("Islak tanenin koyulaşması (az tutulur: su berrak).")]
    [Range(0f, 1f)] public float wetDarken = 0.12f;
    [Tooltip("Islak parlaklık, tanenin solma süresinin bu oranında söner (renk daha uzun kalır).")]
    [Range(0.1f, 1f)] public float wetFadeFraction = 0.4f;

    [Header("Boyanma ve solma")]
    [Tooltip("Tane suya her girdiğinde boyanın bu oranı eklenir (kalan beyaz kısma göre).")]
    [Range(0f, 1f)] public float stainPerDip = 0.3f;
    [Tooltip("Tane suyun içinde kaldıkça saniyede eklenen boya oranı.")]
    [Min(0f)] public float stainPerSecond = 0.5f;
    [Tooltip("Solma süresi (s): tane sudan çıktıktan bu kadar sonra boya ve ıslaklık tamamen geçer. Yeniden giriş tazeler.")]
    [Min(0.1f)] public float fadeSeconds = 15f;
    [Tooltip("Taneler arası zaman farkı (0..0.8): her tane bu oranda rastgele bir gecikmeyle solmaya başlar.")]
    [Range(0f, 0.8f)] public float fadeVariation = 0.4f;

    [Header("Su teması")]
    [Tooltip("Tanenin en alt noktası su yüzeyinin bu kadar altına (m) inince boyanır.")]
    [Min(0f)] public float contactDepth = 0.02f;
    [Tooltip("Renkler saniyede en fazla bu kadar güncellenir.")]
    [Min(1f)] public float updateHz = 20f;
    [Tooltip("Su yüzeyi doluluk ızgarasının hücre boyu (m). Nehir testi suyun sınır kutusuna değil, su mesh'inin kapladığı " +
             "hücrelere ve hücredeki yüzey yüksekliğine bakar. Mesh okunamıyorsa sınır kutusu kullanılır.")]
    [Min(0.25f)] public float waterGridCell = 1f;
}
