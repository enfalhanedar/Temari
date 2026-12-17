using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Challenge oturumunun nereden açıldığı (çalışma anında, sahneler arasında yaşar; Retry'da korunur).
/// - Bir menüden açıldıysa (tam oyunun MainMenu'sü ya da SE417_MainMenu) free roam kapanır ve pause/sonuç ekranı
///   o menüye döner.
/// - Arena sahnesi editörde doğrudan açılırsa hiçbir şey değişmez: ArenaSessionSettings.freeRoam geçerlidir.
/// Her Play Mode / oyun başında sıfırlanır.
/// </summary>
public static class ChallengeLaunch
{
    /// <summary>Oturum bir menüden mi başlatıldı?</summary>
    public static bool FromMenu { get; private set; }
    /// <summary>Pause ve sonuç ekranının döneceği menü sahnesi (menüden açılmadıysa null).</summary>
    public static string ReturnMenuScene { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        FromMenu = false;
        ReturnMenuScene = null;
    }

    /// <summary>Zorluğu kaydeder ve arenayı açar; dönüş menüsü çağıran sahnedir.</summary>
    public static void Begin(ChallengeDifficulty difficulty, string arenaScene)
    {
        if (!SceneFader.CanLoad(arenaScene)) { Debug.LogWarning($"ChallengeLaunch: '{arenaScene}' yüklenemiyor (build'de yok)."); return; }
        if (SceneFader.IsLoading) return;
        ChallengeDifficultySelection.Current = difficulty;
        FromMenu = true;
        ReturnMenuScene = SceneManager.GetActiveScene().name;
        SceneFader.LoadAnywhere(arenaScene);
    }
}
