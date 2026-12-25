using UnityEngine;

/// <summary>
/// Ayarlar ekranının ek seçenekleri. Mevcut SettingsView'a (ses ve kamera hassasiyeti kaydırıcıları zaten orada)
/// Back butonunun kopyaları olarak eklenir; görsel stil aynıdır. Değerler PlayerPrefs ile kalıcıdır.
/// - Install: Advanced Camera (açılır; içinde Invert Y), grafik kalitesi, çözünürlük, tam ekran + öğretici seçenekleri (SE417 menüsü ve arena).
/// - InstallTutorial: yalnız Tutorial On/Off. İlerleme sıfırlama yerine oyunda Yardım vardır (HUD ? ve F1);
///   TutorialProgress.ResetAll kodda kalır (tam oyunun ana menüsü, ChallengeMenuEntry).
/// Grafik seçeneği ortaktır (SettingsView.InstallGraphicsOption); Adventure ayarlarında da aynısı vardır.
/// </summary>
public static class SE417SettingsOptions
{
    public static void Install(SettingsView view)
    {
        if (view == null || view.GetComponentInChildren<SE417SettingsMarker>(true) != null) return;
        view.gameObject.AddComponent<SE417SettingsMarker>();

        // Gelişmiş kamera: kapalı başlar; açılınca altında Invert Y (varsayılan Off) görünür. Menü sade kalır.
        InkButton invert = null;
        view.AddOption(() => "Advanced Camera  " + (invert != null && invert.gameObject.activeSelf ? "-" : "+"),
                       () => invert.gameObject.SetActive(!invert.gameObject.activeSelf));
        invert = view.AddOption(() => "Invert Y: " + (GameSettings.InvertY ? "On" : "Off"),
                                () => GameSettings.InvertY = !GameSettings.InvertY);
        invert.gameObject.SetActive(false);
        view.InstallGraphicsOption();   // ortak seçenek (Adventure ile aynı), aynı sırada
        view.AddOption(() => "VSync: " + (GameSettings.VSync ? "On" : "Off (Uncapped)"),
                       () => GameSettings.VSync = !GameSettings.VSync);   // kaliteden bağımsız; Off = sınırsız kare hızı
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
