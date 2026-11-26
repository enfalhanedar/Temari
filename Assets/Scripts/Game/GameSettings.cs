using System;
using UnityEngine;

/// <summary>
/// Oyuncu ayarları (GDD: yalnızca ses ve kamera hassasiyeti). PlayerPrefs'e kaydedilir, oyun açılınca uygulanır.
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

    /// <summary>Değişiklikleri diske yazar (menü kapanınca).</summary>
    public static void Save() => PlayerPrefs.Save();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Apply() => AudioListener.volume = Volume;
}
