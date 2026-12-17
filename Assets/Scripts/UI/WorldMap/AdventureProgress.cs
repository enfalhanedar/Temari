using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adventure bölüm ilerlemesi (PlayerPrefs, kalıcı). Bir level kazanılınca (GameManager.StateChanged → Won) o sahne
/// "bitti" olarak kaydedilir; harita kilitleri buradan okur. Yalnız olay dinler: GameManager, LevelList ve otomatik
/// level geçişi değişmez. Kayıt sahne adına göredir; haritada olmayan sahneler (ör. Challenge arenası) haritayı etkilemez.
/// </summary>
public static class AdventureProgress
{
    const string Prefix = "temari.adventure.cleared.";

    public static event Action Changed;

    public static bool IsCleared(string scene) => !string.IsNullOrEmpty(scene) && PlayerPrefs.GetInt(Prefix + scene, 0) == 1;

    public static void MarkCleared(string scene)
    {
        if (string.IsNullOrEmpty(scene) || IsCleared(scene)) return;
        PlayerPrefs.SetInt(Prefix + scene, 1);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Watch(SceneManager.GetActiveScene());     // oyun doğrudan bir level'den başlatıldıysa
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Watch(scene);

    static GameManager watched;

    static void Watch(Scene scene)
    {
        GameManager game = GameManager.Instance;
        if (game == null || game == watched || game.gameObject.scene != scene) return;
        watched = game;
        string name = scene.name;
        game.StateChanged += state => { if (state == GameState.Won) MarkCleared(name); };
    }
}
