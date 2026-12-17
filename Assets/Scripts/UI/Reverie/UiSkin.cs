using TMPro;
using UnityEngine;

/// <summary>
/// "Sakura Reverie" arayüz dili (sanat yönünün adı, oyunun alt başlığı değil): kraft ve washi kâğıdı, soluk krem,
/// yumuşak vermilyon, sakura pembesi, matcha yeşili ve sıcak kahve; organik kâğıt kenarları, kırmızı kordonlar,
/// hanko mühürleri ve seigaiha dalgaları. Menüler ve (onaydan sonra) HUD aynı asset'i kullanır; Adventure'a da hazırdır.
/// Görseller koddan üretilir (Temari > UI > Sakura Reverie > Build Menu Foundation); illüstrasyon gerektirenler
/// SE417_ARENA.md "UI redesign" içindeki varlık listesindedir.
/// </summary>
[CreateAssetMenu(fileName = "UiSkin", menuName = "Temari/UI Skin")]
public class UiSkin : ScriptableObject
{
    [Header("Palet")]
    public Color ink = new Color(0.29f, 0.2f, 0.15f);
    public Color inkSoft = new Color(0.29f, 0.2f, 0.15f, 0.62f);
    public Color cream = new Color(0.98f, 0.94f, 0.86f);
    public Color kraft = new Color(0.86f, 0.74f, 0.56f);
    public Color vermilion = new Color(0.72f, 0.25f, 0.19f);
    public Color sakura = new Color(0.9f, 0.6f, 0.66f);
    public Color matcha = new Color(0.55f, 0.64f, 0.4f);
    public Color gold = new Color(0.86f, 0.66f, 0.3f);

    [Header("Font")]
    [Tooltip("Başlıklar ve buton yazıları (Shippori Mincho).")]
    public TMP_FontAsset headingFont;
    [Tooltip("Rakamlar ve küçük yazılar (Zen Maru Gothic).")]
    public TMP_FontAsset bodyFont;

    [Header("Kâğıt ve süsler")]
    [Tooltip("Ana kart: organik kenarlı washi (sliced).")]
    public Sprite card;
    [Tooltip("Kartın üstüne döşenen ince lif dokusu (tiled).")]
    public Sprite paperGrain;
    [Tooltip("İstatistik kartı: çift çerçeveli iç kâğıt (sliced).")]
    public Sprite innerCard;
    [Tooltip("Buton plakası: beyaz tabanlı, renkle boyanır (sliced).")]
    public Sprite plaque;
    [Tooltip("Ana buton: vermilyon kurdele (sliced).")]
    public Sprite ribbon;
    [Tooltip("Seigaiha dalga deseni (tiled, beyaz).")]
    public Sprite wave;
    [Tooltip("Kırmızı kordon fiyonku.")]
    public Sprite cordBow;
    public Sprite brushStroke;
    public Sprite seal;
    public Sprite blossom;
    public Sprite blossomEmpty;

    [Header("İkonlar (beyaz glif, renkle boyanır; coin renkli)")]
    public Sprite iconPlay;
    public Sprite iconTorii;
    public Sprite iconGear;
    public Sprite iconDoor;
    public Sprite iconBack;
    public Sprite iconClock;
    public Sprite iconCoin;
    public Sprite iconFan;
    public Sprite iconHelp;
    public Sprite iconClose;
    public Sprite iconLock;
    public Sprite iconCheck;
    [Tooltip("Sipariş / malzeme adımı (geçici; illüstrasyon gelince değişir).")]
    public Sprite iconBowl;
    [Tooltip("Servis tabağı adımı (geçici).")]
    public Sprite iconPlate;
    [Tooltip("Harita yolu noktası.")]
    public Sprite mapDot;
    [Tooltip("Harita düğümü: beyaz disk ve halka (renkle boyanır).")]
    public Sprite mapNode;
    public Sprite mapRing;

    [Header("Buton stilleri")]
    public UiButtonStyle primary;
    public UiButtonStyle secondary;
    [Tooltip("Easy, Normal, Hard, Impossible.")]
    public UiButtonStyle[] difficulty = new UiButtonStyle[4];

    [Header("Animasyon")]
    [Tooltip("İstatistik kartının seçim değişince yeniden belirme süresi.")]
    [Min(0.01f)] public float statsFadeSeconds = 0.18f;
}
