using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Challenge Mode kuralları (Assets/Settings/Arena/Challenge.asset): dört zorluk preset'i ve skor ayarları.
/// Yalnız SE417 arenası okur; Adventure Mode'u etkilemez. Değerler geçicidir.
/// </summary>
[CreateAssetMenu(fileName = "Challenge", menuName = "Temari/SE417/Challenge Settings")]
public class ChallengeSettings : ScriptableObject
{
    public List<ChallengeDifficultyPreset> presets = new List<ChallengeDifficultyPreset>();

    [Header("Skor")]
    [Tooltip("Tarife sayılan her malzeme için puan.")]
    [Min(0)] public int ingredientScore = 30;
    [Tooltip("Malzeme nadirliği ve temel puanı (Settings/Arena/ChallengeIngredientScores.asset). Atanmışsa listedeki malzemeler " +
             "tariften bağımsız toplanır: ilk toplama puan ve topping, tekrarlar yalnız puan verir; temel puan nadirlikten gelir, " +
             "zorluk çarpanı aynen uygulanır. Boşsa eski kural: yalnız tarif malzemeleri, ingredientScore.")]
    public ChallengeIngredientScores ingredientScores;

    [Header("Ses ve VFX")]
    [Tooltip("Challenge'a özel ses/VFX bağlantıları (ArtKit/Feedback/ChallengeFeedback.asset). Boşsa Challenge sesleri yok.")]
    public ChallengeFeedbackSettings feedback;

    [Header("Öğretici")]
    [Tooltip("Öğretici içeriği (Settings/Arena/Tutorial_Challenge.asset). Boşsa öğretici, hedef kartı ve pause › Controls yok.")]
    public TutorialContent tutorial;

    [Header("Sonuç ekranı")]
    [Tooltip("Sonuç ekranındaki Change Difficulty için zorluk ekranı (Prefabs/Arena/UI/DifficultyScreen.prefab). Boşsa buton yok.")]
    public DifficultyScreenView difficultyScreen;
    [Tooltip("Sonuç kartının yanındaki pul fotoğrafı. Boşsa fotoğraf yok.")]
    public ResultPhotoSettings resultPhoto;

    [Header("HUD")]
    [Tooltip("Sol üstte toplanan malzemelerin fişi (Settings/Arena/IngredientTicket.asset). Hedef kartının yerini alır. Boşsa fiş yok.")]
    public IngredientTicketSettings ingredientTicket;

    [Header("Topping'ler (deneysel)")]
    [Tooltip("Akıllı küresel topping sistemi (Settings/Arena/ToppingLayout_Arena.asset). Atanmışsa malzemeler Temari'de bölgesel " +
             "kompozisyonlarla görünür ve tekrar toplanan malzeme de ingredientScore kadar puan verir. Boşsa eski yemek modeli davranışı.")]
    public ToppingLayoutSettings toppingLayout;

    [Header("Test")]
    [Tooltip("Editörde zorluğu buradan zorla (menü yokken test için). None = seçili zorluk (ChallengeDifficultySelection).")]
    public bool overrideDifficultyInEditor;
    public ChallengeDifficulty editorDifficulty = ChallengeDifficulty.Normal;

    public ChallengeDifficultyPreset Get(ChallengeDifficulty d)
    {
        foreach (ChallengeDifficultyPreset p in presets) if (p != null && p.difficulty == d) return p;
        return presets.Count > 0 ? presets[0] : new ChallengeDifficultyPreset();
    }

    /// <summary>Kurulum aracı: geçici başlangıç değerleri.</summary>
    public void ResetToDefaults()
    {
        presets = new List<ChallengeDifficultyPreset>
        {
            new ChallengeDifficultyPreset { difficulty = ChallengeDifficulty.Easy, displayName = "Easy",
                description = "Plenty of time. Five slow, short-sighted wasabi guard the garden.",
                timeLimit = 300f, hearts = 6, targetScore = 600, requireRecipe = false,
                maxWasabi = 5, wasabiSpeed = 0.85f, wasabiSight = 0.8f, wasabiPersistence = 0.7f,
                wasabiScale = 1.5f, wasabiNoticeDelay = 1.5f, wasabiKnockback = 0.8f, wasabiSlowDuration = 0.75f,
                invulnerableSeconds = 1.5f, poisonMagnitude = 0.6f,
                scoreMultiplier = 1f, timeBonusPerSecond = 0.5f, heartBonus = 10 },
            new ChallengeDifficultyPreset { difficulty = ChallengeDifficulty.Normal, displayName = "Normal",
                description = "The intended challenge. Eight wasabi watch the routes.",
                timeLimit = 240f, hearts = 5, targetScore = 1000, requireRecipe = false,
                maxWasabi = 8, wasabiSpeed = 1f, wasabiSight = 1f, wasabiPersistence = 1f,
                wasabiScale = 1.5f, wasabiNoticeDelay = 1f, wasabiKnockback = 1f, wasabiSlowDuration = 1f,
                invulnerableSeconds = 1f, poisonMagnitude = 1f,
                scoreMultiplier = 1f, timeBonusPerSecond = 1f, heartBonus = 20 },
            new ChallengeDifficultyPreset { difficulty = ChallengeDifficulty.Hard, displayName = "Hard",
                description = "Less time. Twelve wasabi, and hunters join the chase.",
                timeLimit = 200f, hearts = 4, targetScore = 1400, requireRecipe = false,
                maxWasabi = 12, wasabiSpeed = 1.2f, wasabiSight = 1.2f, wasabiPersistence = 1.3f,
                wasabiScale = 1.5f, wasabiNoticeDelay = 0.75f, wasabiKnockback = 1.15f, wasabiSlowDuration = 1.25f,
                invulnerableSeconds = 1f, poisonMagnitude = 1.3f,
                scoreMultiplier = 1.2f, timeBonusPerSecond = 1.5f, heartBonus = 30 },
            new ChallengeDifficultyPreset { difficulty = ChallengeDifficulty.Impossible, displayName = "Impossible",
                description = "Every route, every second: eighteen wasabi, five hunters.",
                timeLimit = 160f, hearts = 3, targetScore = 1800, requireRecipe = false,
                maxWasabi = 18, wasabiSpeed = 1.35f, wasabiSight = 1.4f, wasabiPersistence = 1.6f,
                wasabiScale = 1.5f, wasabiNoticeDelay = 0.5f, wasabiKnockback = 1.3f, wasabiSlowDuration = 1.5f,
                invulnerableSeconds = 1.5f, poisonMagnitude = 1.6f,
                scoreMultiplier = 1.5f, timeBonusPerSecond = 2f, heartBonus = 50 },
        };
    }
}
