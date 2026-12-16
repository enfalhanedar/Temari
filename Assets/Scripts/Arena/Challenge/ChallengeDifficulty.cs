using UnityEngine;

/// <summary>Challenge Mode zorluk seviyeleri (Adventure Mode'dan yalıtılmıştır).</summary>
public enum ChallengeDifficulty { Easy, Normal, Hard, Impossible }

/// <summary>
/// Seçili zorluk. SE417 menüsü Set() ile yazar; arena açılınca ChallengeManager okur. Makinede saklanır.
/// </summary>
public static class ChallengeDifficultySelection
{
    const string Key = "Temari.SE417.Difficulty";

    public static ChallengeDifficulty Current
    {
        get => (ChallengeDifficulty)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)ChallengeDifficulty.Normal), 0, 3);
        set { PlayerPrefs.SetInt(Key, (int)value); PlayerPrefs.Save(); }
    }
}

/// <summary>
/// Bir zorluk preset'i: süre, kalp, hedefler, düşman ve skor çarpanları. Değerler geçicidir (denge çalışmasıyla ayarlanır).
/// Temel hareket yetenekleri tüm zorluklarda aynıdır; burada yer almaz.
/// </summary>
[System.Serializable]
public class ChallengeDifficultyPreset
{
    public ChallengeDifficulty difficulty;
    public string displayName = "Normal";
    [TextArea] public string description;

    [Header("Kurallar")]
    [Min(10f)] public float timeLimit = 240f;
    [Min(1)] public int hearts = 5;

    [Header("Hedefler")]
    [Tooltip("Tabağın açılması için gereken skor (skor hedefi). 0 = yok.")]
    [Min(0)] public int targetScore = 300;
    [Tooltip("Tabağın açılması için tarifin (sipariş fişi) tamamlanması gerekir mi (toplama hedefi)?")]
    public bool requireRecipe = true;

    [Header("Düşmanlar")]
    [Tooltip("Bu zorlukta en fazla kaç wasabi doğar (spawn noktaları sırasıyla). Noktanın kendi en düşük zorluğu da geçerlidir.")]
    [Min(0)] public int maxWasabi = 3;
    [Tooltip("Wasabi takip ve dolaşma hızı çarpanı.")]
    [Min(0.1f)] public float wasabiSpeed = 1f;
    [Tooltip("Wasabi görme mesafesi çarpanı.")]
    [Min(0.1f)] public float wasabiSight = 1f;
    [Tooltip("Wasabi'nin Temari'yi kaybettikten sonra arama süresi çarpanı.")]
    [Min(0.1f)] public float wasabiPersistence = 1f;

    [Header("Skor")]
    [Tooltip("Toplanabilirlerin puan çarpanı.")]
    [Min(0f)] public float scoreMultiplier = 1f;
    [Tooltip("Teslimde kalan her saniye için puan.")]
    [Min(0f)] public float timeBonusPerSecond = 1f;
    [Tooltip("Teslimde kalan her kalp için puan.")]
    [Min(0)] public int heartBonus = 20;
}
