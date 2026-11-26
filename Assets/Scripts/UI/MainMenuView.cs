using UnityEngine;

/// <summary>
/// Ana menü: Play (Level List'teki ilk level), Settings (oyun içindeki ayarlar ekranının aynısı), Quit.
/// Menü kartı açılışta belirir; ayarlar açılınca gizlenir, kapanınca geri gelir. Fare serbesttir.
/// MainMenu sahnesindeki menü canvas'ına eklenir (Temari > Setup Main Menu).
/// </summary>
public class MainMenuView : MonoBehaviour
{
    [SerializeField] MenuPanel panel;
    [SerializeField] InkButton play;
    [SerializeField] InkButton settings;
    [SerializeField] InkButton quit;
    [SerializeField] SettingsView settingsView;
    [SerializeField] LevelList levelList;

    void Start()
    {
        // Level'den dönülünce oyun durmuş ya da fare kilitli kalmış olabilir.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        play.Button.onClick.AddListener(Play);
        settings.Button.onClick.AddListener(OpenSettings);
        quit.Button.onClick.AddListener(Quit);
        panel.Show();
    }

    void Play()
    {
        string first = levelList != null ? levelList.First : null;
        if (string.IsNullOrEmpty(first) || !Application.CanStreamedLevelBeLoaded(first))
        {
            Debug.LogWarning("MainMenuView: Level List'teki ilk level Build Settings'te yok.", this);
            return;
        }
        SceneFader.Load(first);
    }

    void OpenSettings()
    {
        panel.Hide();
        settingsView.Open(panel.Show);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
