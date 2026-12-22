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
    [Tooltip("Tabağın açılması için tarifin (sipariş fişi) tamamlanması gerekir mi (toplama hedefi)? " +
             "Kapalı (2026-12-22 tasarım kararı): yalnız skor hedefi tabağı açar; malzemeler isteğe bağlı puan kaynağıdır.")]
    public bool requireRecipe = false;

    [Header("Düşmanlar")]
    [Tooltip("Bu zorlukta en fazla kaç wasabi doğar (spawn noktaları sırasıyla). Noktanın kendi en düşük zorluğu da geçerlidir.")]
    [Min(0)] public int maxWasabi = 3;
    [Tooltip("Wasabi takip ve dolaşma hızı çarpanı.")]
    [Min(0.1f)] public float wasabiSpeed = 1f;
    [Tooltip("Wasabi görme mesafesi çarpanı.")]
    [Min(0.1f)] public float wasabiSight = 1f;
    [Tooltip("Wasabi'nin Temari'yi kaybettikten sonra arama süresi çarpanı.")]
    [Min(0.1f)] public float wasabiPersistence = 1f;
    [Tooltip("Wasabi fiziksel ölçeği: prefab'ın orijinal ölçeğine göre (birikmez). Collider, görsel, animasyon, göz yüksekliği " +
             "ve yol ağı boyu birlikte ölçeklenir. 1 = orijinal.")]
    [Min(0.1f)] public float wasabiScale = 1f;
    [Tooltip("Wasabi'nin Temari'yi fark etme gecikmesi çarpanı (WasabiSettings.noticeSeconds). Küçük = daha çabuk fark eder.")]
    [Min(0.05f)] public float wasabiNoticeDelay = 1f;

    [Header("Wasabi teması (hasar her zorlukta 1 kalp)")]
    [Tooltip("Savrulma çarpanı (HazardSettings.wasabiKnockback ve wasabiKnockbackUp; paylaşılan asset değişmez, kopyaya uygulanır).")]
    [Min(0f)] public float wasabiKnockback = 1f;
    [Tooltip("Temasla gelen yavaşlama süresi çarpanı (HazardSettings.wasabiSlowSeconds, 2 s).")]
    [Min(0f)] public float wasabiSlowDuration = 1f;

    [Header("Oyuncu ve çevre")]
    [Tooltip("Hasardan sonra koruma süresi (s). -1 = sahnedeki TemariHealth değeri.")]
    public float invulnerableSeconds = -1f;
    [Tooltip("Dokukinoko zehrinin büyüklüğü (efekt değiştiricilerinin çarpanı). -1 = ArenaInteractiveProps / efekt tanımı. " +
             "Yığılmaz (Refresh) ve kalp götürmez; bu yalnız şiddeti değiştirir.")]
    public float poisonMagnitude = -1f;

    [Header("Skor")]
    [Tooltip("Toplanabilirlerin puan çarpanı.")]
    [Min(0f)] public float scoreMultiplier = 1f;
    [Tooltip("Teslimde kalan her saniye için puan.")]
    [Min(0f)] public float timeBonusPerSecond = 1f;
    [Tooltip("Teslimde kalan her kalp için puan.")]
    [Min(0)] public int heartBonus = 20;
}
