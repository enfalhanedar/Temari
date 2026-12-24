using UnityEngine;

/// <summary>
/// Challenge kişisel rekorları: her zorluk için ayrı en iyi skor (PlayerPrefs, yalnız bu makine). Liderlik tablosu değildir.
/// - Yalnız temizlenen (servis edilen) oturum rekor olabilir (2026-12-24 kararı).
/// - Saklanan değer oturumun toplam skorudur. İleride topping puanları skora eklense de format aynı kalır; skor
///   kuralları değişip eski rekorlar karşılaştırılamaz olursa sürüm (Version) artırılır, eski kayıtlar silinmez.
/// prefix yalnız testler içindir (gerçek anahtarlara dokunmamak için).
/// </summary>
public static class ChallengeRecords
{
    public const int Version = 1;
    public const string DefaultPrefix = "temari.challenge.best";

    public static string Key(ChallengeDifficulty difficulty, string prefix = DefaultPrefix) => $"{prefix}.v{Version}.{difficulty}";

    /// <summary>Kayıtlı en iyi skor; kayıt yoksa false.</summary>
    public static bool TryGetBest(ChallengeDifficulty difficulty, out int best, string prefix = DefaultPrefix)
    {
        string key = Key(difficulty, prefix);
        best = PlayerPrefs.GetInt(key, 0);
        return PlayerPrefs.HasKey(key);
    }

    /// <summary>
    /// Temizlenen bir oturumun skorunu bildirir. Önceki rekordan büyükse (ya da ilk kayıtsa) kaydeder ve true döner.
    /// Eşit skor yeni rekor sayılmaz.
    /// </summary>
    public static bool SubmitCleared(ChallengeDifficulty difficulty, int score, out int previousBest, string prefix = DefaultPrefix)
    {
        bool had = TryGetBest(difficulty, out previousBest, prefix);
        if (had && score <= previousBest) return false;
        PlayerPrefs.SetInt(Key(difficulty, prefix), Mathf.Max(0, score));
        PlayerPrefs.Save();
        return true;
    }
}
