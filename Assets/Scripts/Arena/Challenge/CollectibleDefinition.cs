using UnityEngine;

public enum CollectibleRarity { Common, Uncommon, Rare, Legendary }

/// <summary>
/// Bir toplanabilir türü (Challenge Mode): değer, nadirlik ve görünüm. Yeni tür için:
/// Create > Temari > SE417 > Collectible Definition, sonra sahnedeki ChallengeCollectible'lara bağlanır.
/// Model boşsa yer tutucu şekil kullanılır (CLAUDE.md "Yer tutucular").
/// </summary>
[CreateAssetMenu(fileName = "Collectible", menuName = "Temari/SE417/Collectible Definition")]
public class CollectibleDefinition : ScriptableObject
{
    public string displayName = "Collectible";
    public CollectibleRarity rarity = CollectibleRarity.Common;
    [Tooltip("Temel puan (zorluk preset'inin skor çarpanıyla çarpılır).")]
    [Min(0)] public int score = 10;
    [Tooltip("Bu türden ilk toplamada ek puan (çeşitlilik bonusu).")]
    [Min(0)] public int firstFindBonus = 0;
    [Tooltip("Sonuç ekranında 'nadir ödül' olarak sayılır.")]
    public bool countsAsRareReward;

    [Header("Efekt (isteğe bağlı)")]
    [Tooltip("Toplanınca topa uygulanan oynanış efekti (özel malzemeler, güçlendirmeler). Boş = efekt yok.")]
    public GameplayEffectDefinition grantedEffect;

    [Header("Ses ve VFX (isteğe bağlı)")]
    [Tooltip("Bu türe özel toplama sesi/efekti. Boşsa ChallengeFeedbackSettings'teki genel toplama cue'su çalar.")]
    public FeedbackCue collectCue = new FeedbackCue();

    [Header("Görünüm")]
    [Tooltip("İsteğe bağlı model. Boşsa aşağıdaki yer tutucu şekil ve renk kullanılır.")]
    public GameObject modelPrefab;
    public PlaceholderShape placeholderShape = PlaceholderShape.Sphere;
    public Color color = Color.white;
    [Tooltip("Görsel ve toplama alanının boyutu (m).")]
    [Min(0.1f)] public float size = 0.7f;
    [Tooltip("Uzaktan fark edilsin diye küçük nokta ışık (yalnız nadir türlerde açın; çok sayıda ışık performansı düşürür).")]
    public bool glow;
    [Min(0f)] public float glowRange = 4f;
    [Min(0f)] public float glowIntensity = 1.5f;

    [Header("Hareket")]
    public float spinSpeed = 90f;
    public float bobHeight = 0.15f;
    public float bobSpeed = 2f;

    public enum PlaceholderShape { Sphere, Disc, Capsule, Cube }
}
