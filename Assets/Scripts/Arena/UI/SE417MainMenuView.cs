using TMPro;
using UnityEngine;

/// <summary>
/// SE417 teslim menüsü (SE417_MainMenu sahnesi): Play, Difficulty, Settings, Quit. Temari ana menüsünün görsellerini ve
/// UI bileşenlerini (MenuPanel, InkButton, SettingsView) kullanır. Zorluk ChallengeDifficultySelection'a yazılır;
/// arena açılınca ChallengeManager okur. Kurulum: Temari > SE417 > Setup SE417 Main Menu (level owner).
/// </summary>
public class SE417MainMenuView : MonoBehaviour
{
    [SerializeField] UiTheme theme;
    [SerializeField] ChallengeSettings challenge;
    [SerializeField] string arenaScene = "SE417_OpenArena";

    [Header("Ana kart")]
    [SerializeField] MenuPanel panel;
    [SerializeField] InkButton play;
    [SerializeField] InkButton difficulty;
    [SerializeField] InkButton settings;
    [SerializeField] InkButton quit;
    [SerializeField] SettingsView settingsView;

    [Header("Zorluk ekranı")]
    [Tooltip("Sakura Reverie zorluk ekranı. Atanınca aşağıdaki eski zorluk paneli kullanılmaz.")]
    [SerializeField] DifficultyScreenView difficultyScreen;
    [SerializeField] string difficultyFooter = "Enter  Choose     ·     Esc  Back";
    [SerializeField] MenuPanel difficultyPanel;
    [SerializeField] InkButton[] difficultyButtons = new InkButton[4];
    [SerializeField] TMP_Text difficultyDescription;
    [SerializeField] InkButton difficultyBack;

    void Start()
    {
        // Arenadan dönülünce oyun durmuş ya da fare kilitli kalmış olabilir.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSettings.ApplyDisplay();

        play.Button.onClick.AddListener(Play);
        difficulty.Button.onClick.AddListener(OpenDifficulty);
        settings.Button.onClick.AddListener(OpenSettings);
        quit.Button.onClick.AddListener(Quit);
        if (difficultyBack != null) difficultyBack.Button.onClick.AddListener(CloseDifficulty);
        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            if (difficultyButtons[i] == null) continue;
            var d = (ChallengeDifficulty)i;
            difficultyButtons[i].Button.onClick.AddListener(() => Select(d));
        }
        SE417SettingsOptions.Install(settingsView);
        RefreshDifficulty();
        panel.Show();
    }

    void Update()
    {
        // Esc: açık alt ekrandan geri dön.
        if (!TemariInput.PausePressed) return;
        if (difficultyScreen != null && difficultyScreen.IsOpen) return;      // ekran Esc'i kendisi işler
        if (difficultyPanel != null && difficultyPanel.IsOpen) CloseDifficulty();
        else if (settingsView != null) settingsView.Close();
    }

    void Play()
    {
        // Menüden açılan oturum: free roam kapalı, pause/sonuç bu menüye döner.
        ChallengeLaunch.Begin(ChallengeDifficultySelection.Current, arenaScene);
    }

    void OpenSettings()
    {
        panel.Hide();
        settingsView.Open(panel.Show);
    }

    void OpenDifficulty()
    {
        if (difficultyScreen != null)
        {
            panel.Hide();
            // Seçim kaydedilir ve menüye dönülür; Play seçili gelir.
            difficultyScreen.Open(ChallengeDifficultySelection.Current,
                d => { Select(d); panel.SetFirstSelected(play.gameObject); difficultyScreen.Close(); },
                panel.Show, difficultyFooter);
            return;
        }
        if (difficultyPanel == null) return;
        panel.Hide();
        int current = (int)ChallengeDifficultySelection.Current;
        if (difficultyButtons[current] != null) difficultyPanel.SetFirstSelected(difficultyButtons[current].gameObject);
        RefreshDifficulty();
        difficultyPanel.Show();
    }

    void CloseDifficulty()
    {
        if (difficultyPanel == null || !difficultyPanel.IsOpen) return;
        difficultyPanel.Hide();
        panel.Show();
    }

    void Select(ChallengeDifficulty d)
    {
        ChallengeDifficultySelection.Current = d;
        RefreshDifficulty();
    }

    void RefreshDifficulty()
    {
        ChallengeDifficulty current = ChallengeDifficultySelection.Current;
        ChallengeDifficultyPreset p = challenge != null ? challenge.Get(current) : null;
        string name = p != null ? p.displayName : current.ToString();
        difficulty.Label.text = "Difficulty: " + name;
        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            if (difficultyButtons[i] == null) continue;
            ChallengeDifficultyPreset bp = challenge != null ? challenge.Get((ChallengeDifficulty)i) : null;
            string n = bp != null ? bp.displayName : ((ChallengeDifficulty)i).ToString();
            // InkButton rengi her karede kendisi belirler; seçili zorluk yazıyla işaretlenir.
            difficultyButtons[i].Label.text = i == (int)current ? $"·  {n}  ·" : n;
        }
        if (difficultyDescription != null && p != null)
        {
            string summary = $"{p.timeLimit:0} s  ·  {p.hearts} hearts  ·  goal {p.targetScore} points";
            difficultyDescription.text = string.IsNullOrEmpty(p.description) ? summary : p.description + "\n" + summary;
        }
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
