using UnityEngine;

/// <summary>
/// Ayarlar ekranının ek seçenekleri. Mevcut SettingsView'a (ses ve kamera hassasiyeti kaydırıcıları zaten orada)
/// Back butonunun kopyaları olarak eklenir; görsel stil aynıdır. Değerler PlayerPrefs ile kalıcıdır.
/// - Install: Invert Y, grafik kalitesi, çözünürlük, tam ekran + öğretici seçenekleri (SE417 menüsü ve arena).
/// - InstallTutorial: yalnız Tutorial On/Off ve Reset Tutorial (tam oyunun ana menüsü, ChallengeMenuEntry).
/// Adventure'ın kendi ekranları değişmez.
/// </summary>
public static class SE417SettingsOptions
{
    public static void Install(SettingsView view)
    {
        if (view == null || view.GetComponentInChildren<SE417SettingsMarker>(true) != null) return;
        view.gameObject.AddComponent<SE417SettingsMarker>();

        view.AddOption(() => "Invert Y: " + (GameSettings.InvertY ? "On" : "Off"),
                       () => GameSettings.InvertY = !GameSettings.InvertY);
        view.AddOption(() => "Graphics: " + QualitySettings.names[GameSettings.QualityLevel],
                       () => GameSettings.QualityLevel = (GameSettings.QualityLevel + 1) % QualitySettings.names.Length);
        view.AddOption(() => { Vector2Int r = GameSettings.Resolution; return $"Resolution: {r.x} x {r.y}"; }, NextResolution);
        view.AddOption(() => "Fullscreen: " + (GameSettings.Fullscreen ? "On" : "Off"),
                       () => GameSettings.Fullscreen = !GameSettings.Fullscreen);
        InstallTutorial(view);
    }

    public static void InstallTutorial(SettingsView view)
    {
        if (view == null || view.GetComponentInChildren<TutorialSettingsMarker>(true) != null) return;
        view.gameObject.AddComponent<TutorialSettingsMarker>();
        view.AddOption(() => "Tutorial: " + (TutorialProgress.Enabled ? "On" : "Off"),
                       () => TutorialProgress.Enabled = !TutorialProgress.Enabled);
        // Sıfırlanınca bu ekranda "Tutorial Reset" yazar; bir sonraki sahnede yeniden "Reset Tutorial" olur.
        bool done = false;
        view.AddOption(() => done ? "Tutorial Reset" : "Reset Tutorial",
                       () => { TutorialProgress.ResetAll(); done = true; });
    }

    static void NextResolution()
    {
        Vector2Int[] all = GameSettings.AvailableResolutions();
        Vector2Int current = GameSettings.Resolution;
        int index = System.Array.IndexOf(all, current);
        GameSettings.Resolution = all[(index + 1) % all.Length];
    }
}

/// <summary>Seçeneklerin bir kez eklendiğini işaretler.</summary>
public class SE417SettingsMarker : MonoBehaviour { }

/// <summary>Öğretici seçeneklerinin bir kez eklendiğini işaretler.</summary>
public class TutorialSettingsMarker : MonoBehaviour { }
