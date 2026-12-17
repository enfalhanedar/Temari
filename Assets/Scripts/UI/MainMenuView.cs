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

    /// <summary>Menü kartı (ek ekranlar açılırken gizlemek için).</summary>
    public MenuPanel Panel => panel;
    /// <summary>Ayarlar ekranı (ek seçenekler kurmak için).</summary>
    public SettingsView Settings => settingsView;

    /// <summary>
    /// Play butonunun hemen altına aynı görünümde bir buton ekler (ör. Challenge Arena). Çağrılmazsa menü aynıdır.
    /// </summary>
    public InkButton AddButtonAfterPlay(string label, System.Action onClick)
    {
        InkButton b = Instantiate(play, play.transform.parent);
        b.name = label.Replace(" ", "") + "Button";
        b.transform.SetSiblingIndex(play.transform.GetSiblingIndex() + 1);
        b.Label.text = label;
        b.Button.onClick.RemoveAllListeners();
        b.Button.onClick.AddListener(() => onClick());
        return b;
    }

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
