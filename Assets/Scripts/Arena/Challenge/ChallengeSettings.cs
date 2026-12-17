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
    [Tooltip("Her toplanabilir türünden en az bir tane toplanınca (tam set) ek puan.")]
    [Min(0)] public int fullSetBonus = 100;

    [Header("Ses ve VFX")]
    [Tooltip("Challenge'a özel ses/VFX bağlantıları (ArtKit/Feedback/ChallengeFeedback.asset). Boşsa Challenge sesleri yok.")]
    public ChallengeFeedbackSettings feedback;

    [Header("Öğretici")]
    [Tooltip("Öğretici içeriği (Settings/Arena/Tutorial_Challenge.asset). Boşsa öğretici, hedef kartı ve pause › Controls yok.")]
    public TutorialContent tutorial;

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
                description = "Plenty of time, slow and short-sighted wasabi.",
                timeLimit = 300f, hearts = 6, targetScore = 150, requireRecipe = true,
                maxWasabi = 2, wasabiSpeed = 0.8f, wasabiSight = 0.8f, wasabiPersistence = 0.7f,
                scoreMultiplier = 1f, timeBonusPerSecond = 0.5f, heartBonus = 10 },
            new ChallengeDifficultyPreset { difficulty = ChallengeDifficulty.Normal, displayName = "Normal",
                description = "The intended challenge.",
                timeLimit = 240f, hearts = 5, targetScore = 300, requireRecipe = true,
                maxWasabi = 4, wasabiSpeed = 1f, wasabiSight = 1f, wasabiPersistence = 1f,
                scoreMultiplier = 1f, timeBonusPerSecond = 1f, heartBonus = 20 },
            new ChallengeDifficultyPreset { difficulty = ChallengeDifficulty.Hard, displayName = "Hard",
                description = "Less time, hunters join the chase.",
                timeLimit = 200f, hearts = 4, targetScore = 500, requireRecipe = true,
                maxWasabi = 6, wasabiSpeed = 1.15f, wasabiSight = 1.2f, wasabiPersistence = 1.3f,
                scoreMultiplier = 1.2f, timeBonusPerSecond = 1.5f, heartBonus = 30 },
            new ChallengeDifficultyPreset { difficulty = ChallengeDifficulty.Impossible, displayName = "Impossible",
                description = "Every route, every second, every wasabi.",
                timeLimit = 160f, hearts = 3, targetScore = 750, requireRecipe = true,
                maxWasabi = 8, wasabiSpeed = 1.3f, wasabiSight = 1.4f, wasabiPersistence = 1.6f,
                scoreMultiplier = 1.5f, timeBonusPerSecond = 2f, heartBonus = 50 },
        };
    }
}
