using UnityEngine;

/// <summary>
/// SE417 ayarlar ekranının ek seçenekleri: Invert Y, grafik kalitesi, çözünürlük ve tam ekran. Mevcut SettingsView'a
/// (ses ve kamera hassasiyeti kaydırıcıları zaten orada) Back butonunun kopyaları olarak eklenir; görsel stil aynıdır.
/// Değerler GameSettings'te PlayerPrefs ile kalıcıdır. Yalnız SE417 ana menüsü ve arena kurar; Adventure ekranı değişmez.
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
        view.AddOption(() => "Tutorial: " + (TutorialProgress.Enabled ? "On" : "Off"),
                       () => TutorialProgress.Enabled = !TutorialProgress.Enabled);
        view.AddOption(() => tutorialReset ? "Tutorial Reset" : "Reset Tutorial",
                       () => { TutorialProgress.ResetAll(); tutorialReset = true; });
    }

    static bool tutorialReset;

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
