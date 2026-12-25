using System;
using UnityEngine;

/// <summary>
/// Oyuncu ayarları (GDD: ses, kamera hassasiyeti ve grafik kalitesi). PlayerPrefs'e kaydedilir, oyun açılınca uygulanır.
/// - Volume: bütün seslerin ana düzeyi (AudioListener.volume).
/// - CameraSensitivity: TemariCamera'daki hassasiyetin çarpanı (1 = varsayılan).
/// </summary>
public static class GameSettings
{
    const string VolumeKey = "temari.volume";
    const string SensitivityKey = "temari.cameraSensitivity";

    /// <summary>Kamera hassasiyeti çarpanının sınırları (ayarlar menüsündeki kaydırıcı).</summary>
    public const float MinSensitivity = 0.25f, MaxSensitivity = 2.5f;

    /// <summary>Bir ayar değişince çağrılır.</summary>
    public static event Action Changed;

    /// <summary>
    /// Grafik kademesi değişmeden hemen önce ve hemen sonra (QualitySettings.SetQualityLevel'in iki yanında) çağrılır.
    /// Kademe ayarını sahne için geçici değiştiren bileşenler (SceneShadowRange) önce eski kademenin değerlerini geri
    /// yükler, sonra yeni kademede yeniden uygular. Dinleyen yoksa davranış aynıdır.
    /// </summary>
    public static event Action QualityLevelChanging, QualityLevelChanged;

    static void SetQuality(int level)
    {
        QualityLevelChanging?.Invoke();
        QualitySettings.SetQualityLevel(level, true);
        ApplyFrameRate();   // kademe vSyncCount'u kendi değeriyle yazar; oyuncunun VSync seçimi kademeden bağımsızdır
        QualityLevelChanged?.Invoke();
    }

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 1f);
        set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); Apply(); Changed?.Invoke(); }
    }

    public static float CameraSensitivity
    {
        get => PlayerPrefs.GetFloat(SensitivityKey, 1f);
        set { PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, MinSensitivity, MaxSensitivity)); Changed?.Invoke(); }
    }

    // ---- SE417 ayarları (Invert Y, çözünürlük, tam ekran yalnız SE417 menüsünde; grafik kalitesi Adventure ve Challenge'da ortak) ----
    const string InvertYKey = "temari.invertY";
    const string QualityKey = "temari.quality";
    const string ResolutionKey = "temari.resolution";      // "1920x1080"
    const string FullscreenKey = "temari.fullscreen";

    /// <summary>Fare Y eksenini ters çevir. Yalnız ConfigureOrbit ile honorInvertY açık kamera uygular (SE417 arenası).</summary>
    public static bool InvertY
    {
        get => PlayerPrefs.GetInt(InvertYKey, 0) != 0;
        set { PlayerPrefs.SetInt(InvertYKey, value ? 1 : 0); Changed?.Invoke(); }
    }

    /// <summary>Grafik kalitesi (QualitySettings seviyesi). Adventure ve Challenge aynı kaydı paylaşır. Kayıt yoksa projenin varsayılanı.</summary>
    public static int QualityLevel
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);
        set
        {
            value = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
            PlayerPrefs.SetInt(QualityKey, value);
            SetQuality(value);
            Changed?.Invoke();
        }
    }

    const string VSyncKey = "temari.vsync";              // 1 açık, 0 kapalı (kare hızı sınırsız)

    /// <summary>Oyuncu VSync için bir seçim yaptı mı? Yapmadıysa kademenin kendi vSyncCount'u geçerlidir (eski davranış).</summary>
    public static bool HasVSyncChoice => PlayerPrefs.HasKey(VSyncKey);

    /// <summary>
    /// VSync, grafik kalitesinden bağımsız. Kapalıyken kare hızı sınırsızdır (vSyncCount 0, targetFrameRate -1).
    /// Seçim yokken geçerli kademenin değerini gösterir ve hiçbir şey yazmaz. Editörde kaydedilir ama uygulanmaz:
    /// editörde QualitySettings'e yazmak proje ayarını değiştirir (Game görünümünün kendi VSync düğmesi geçerlidir).
    /// </summary>
    public static bool VSync
    {
        get => HasVSyncChoice ? PlayerPrefs.GetInt(VSyncKey, 1) != 0 : QualitySettings.vSyncCount > 0;
        set { PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0); ApplyFrameRate(); Changed?.Invoke(); }
    }

    /// <summary>VSync seçiminin karşılığı: (vSyncCount, targetFrameRate). Kapalı = sınırsız.</summary>
    public static (int vSyncCount, int targetFrameRate) FrameRateFor(bool vSync) => vSync ? (1, -1) : (0, -1);

    static void ApplyFrameRate()
    {
        if (!HasVSyncChoice) return;
#if !UNITY_EDITOR
        var (count, target) = FrameRateFor(VSync);
        QualitySettings.vSyncCount = count;
        Application.targetFrameRate = target;
#endif
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
        set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); ApplyScreen(); Changed?.Invoke(); }
    }

    /// <summary>Seçili çözünürlük (piksel). Kayıt yoksa geçerli ekran boyutu.</summary>
    public static Vector2Int Resolution
    {
        get
        {
            string s = PlayerPrefs.GetString(ResolutionKey, "");
            int x = s.IndexOf('x');
            if (x > 0 && int.TryParse(s.Substring(0, x), out int w) && int.TryParse(s.Substring(x + 1), out int h) && w > 0 && h > 0)
                return new Vector2Int(w, h);
            return new Vector2Int(Screen.width, Screen.height);
        }
        set { PlayerPrefs.SetString(ResolutionKey, $"{value.x}x{value.y}"); ApplyScreen(); Changed?.Invoke(); }
    }

    /// <summary>Ekranın desteklediği benzersiz çözünürlükler (küçükten büyüğe; editörde yalnız geçerli boyut).</summary>
    public static Vector2Int[] AvailableResolutions()
    {
        var list = new System.Collections.Generic.List<Vector2Int>();
        foreach (UnityEngine.Resolution r in Screen.resolutions)
        {
            var v = new Vector2Int(r.width, r.height);
            if (!list.Contains(v)) list.Add(v);
        }
        if (list.Count == 0) list.Add(new Vector2Int(Screen.width, Screen.height));
        return list.ToArray();
    }

    /// <summary>Kayıtlı grafik ve ekran ayarlarını uygular. Yalnız SE417 menüsü ve arenası çağırır (grafik kalitesi açılışta ApplySavedQuality ile de uygulanır).</summary>
    public static void ApplyDisplay()
    {
        if (PlayerPrefs.HasKey(QualityKey)) SetQuality(QualityLevel);
        if (PlayerPrefs.HasKey(ResolutionKey) || PlayerPrefs.HasKey(FullscreenKey)) ApplyScreen();
    }

    static void ApplyScreen()
    {
#if !UNITY_EDITOR
        Vector2Int r = Resolution;
        Screen.SetResolution(r.x, r.y, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
#endif
    }

    /// <summary>Değişiklikleri diske yazar (menü kapanınca).</summary>
    public static void Save() => PlayerPrefs.Save();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Apply() => AudioListener.volume = Volume;

    /// <summary>
    /// Oyun açılırken kayıtlı grafik kalitesini (temari.quality) ilk sahne yüklenmeden uygular; böylece Adventure da
    /// aynı kaydı kullanır. Kayıt yoksa hiçbir şey yapılmaz ve yazılmaz (otomatik seçim yok). Editörde çalışmaz:
    /// editörün Quality seçimi proje ayarıdır, Play Mode onu değiştirmemelidir.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplySavedQuality()
    {
#if !UNITY_EDITOR
        if (PlayerPrefs.HasKey(QualityKey) && QualityLevel != QualitySettings.GetQualityLevel()) SetQuality(QualityLevel);
        else ApplyFrameRate();
#endif
    }
}
