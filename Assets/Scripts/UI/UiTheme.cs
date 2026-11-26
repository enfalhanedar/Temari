using TMPro;
using UnityEngine;

/// <summary>
/// Arayüzün görsel dili tek yerde: renk paleti, font, kâğıt/mürekkep/mühür görselleri ve animasyon süreleri.
/// Sanat yönü: sıcak, sakin, Japon kâğıdı ve mürekkep; abartılı pastel ve plastik görünüm yok.
/// HUD, menüler ve oyun sonu ekranları bu asset'i kullanır. Temari > Setup HUD oluşturur ve görselleri üretir.
/// </summary>
[CreateAssetMenu(fileName = "UiTheme", menuName = "Temari/UI Theme")]
public class UiTheme : ScriptableObject
{
    [Header("Palet")]
    [Tooltip("Mürekkep: yazılar ve çizgiler.")]
    public Color ink = new Color(0.17f, 0.14f, 0.12f);
    [Tooltip("Soluk mürekkep: ikincil yazılar ve boş durumlar.")]
    public Color inkFaded = new Color(0.17f, 0.14f, 0.12f, 0.45f);
    [Tooltip("Washi kâğıdı.")]
    public Color paper = new Color(0.95f, 0.91f, 0.82f);
    [Tooltip("Sıcak ahşap.")]
    public Color wood = new Color(0.63f, 0.44f, 0.29f);
    [Tooltip("Sakura pembesi (kalpler).")]
    public Color sakura = new Color(0.85f, 0.55f, 0.6f);
    [Tooltip("Vermilyon: hanko mührü ve uyarılar.")]
    public Color vermilion = new Color(0.72f, 0.24f, 0.17f);
    [Tooltip("Yosun yeşili: tamamlanan satırlar, boost.")]
    public Color moss = new Color(0.43f, 0.5f, 0.29f);

    [Header("Font")]
    [Tooltip("Başlıklar (ORDER, yemeğin adı, mühür): Shippori Mincho. Boşsa TextMeshPro'nun varsayılan fontu.")]
    [UnityEngine.Serialization.FormerlySerializedAs("font")]
    public TMP_FontAsset headingFont;
    [Tooltip("Rakamlar ve küçük yazılar (süre, malzeme adları, sayılar): Zen Maru Gothic. Küçük boyutta okunaklı.")]
    public TMP_FontAsset bodyFont;
    [Tooltip("Yazıları hafifçe kalınlaştırır (0 = olduğu gibi). Açık zeminde ince çizgileri güçlendirir.")]
    [Range(0f, 0.3f)] public float textDilate = 0.08f;
    [Tooltip("Yazıların altındaki çok hafif mürekkep gölgesi (opaklık).")]
    [Range(0f, 1f)] public float textShadow = 0.3f;

    [Header("Görseller (Temari > Setup HUD üretir)")]
    public Sprite paperPanel;
    public Sprite seal;
    public Sprite petalFull;
    public Sprite petalEmpty;
    public Sprite badge;
    public Sprite brushStroke;
    public Sprite tick;
    public Sprite softCircle;

    [Header("Animasyon")]
    [Tooltip("Bir şey değişince öğenin kısa büyüyüp küçülme oranı.")]
    [Range(1f, 2f)] public float punchScale = 1.25f;
    [Min(0.01f)] public float punchSeconds = 0.25f;
    [Tooltip("Hanko mührünün vurulma süresi.")]
    [Min(0.01f)] public float stampSeconds = 0.3f;
    [Tooltip("Sürenin kırmızılaşıp nabız gibi attığı kalan süre (s).")]
    [Min(0f)] public float timerWarningSeconds = 10f;
}
