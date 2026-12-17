using UnityEngine;

/// <summary>
/// Öğretici ilerlemesi ve açık/kapalı tercihi (PlayerPrefs). Sıfırlama bir nesil sayacını artırır;
/// böylece eski kayıtların hepsi tek adımda geçersiz olur.
/// </summary>
public static class TutorialProgress
{
    const string EnabledKey = "temari.tutorial.enabled";
    const string GenerationKey = "temari.tutorial.generation";

    public static event System.Action Changed;

    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(EnabledKey, 1) == 1;
        set { PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
    }

    static string Key(string profile, string id) => $"temari.tutorial.{PlayerPrefs.GetInt(GenerationKey, 0)}.{profile}.{id}";

    public static bool IsDone(string profile, string id) => PlayerPrefs.GetInt(Key(profile, id), 0) == 1;

    public static void MarkDone(string profile, string id)
    {
        PlayerPrefs.SetInt(Key(profile, id), 1);
        PlayerPrefs.Save();
    }

    /// <summary>Tüm levellerin öğretici kayıtlarını siler (giriş kartı ve ipuçları yeniden gösterilir).</summary>
    public static void ResetAll()
    {
        PlayerPrefs.SetInt(GenerationKey, PlayerPrefs.GetInt(GenerationKey, 0) + 1);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
