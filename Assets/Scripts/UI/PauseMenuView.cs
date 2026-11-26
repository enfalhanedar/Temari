using UnityEngine;

/// <summary>
/// Pause menüsü (Esc): Resume, Retry, Settings, Main Menu. Yalnızca GameManager.PauseChanged olayını dinler;
/// butonlar GameManager'ın eylemlerini çağırır. Ana menü sahnesi yoksa Main Menu butonu gizlenir.
/// </summary>
public class PauseMenuView : MonoBehaviour
{
    [SerializeField] MenuPanel panel;
    [SerializeField] InkButton resume;
    [SerializeField] InkButton retry;
    [SerializeField] InkButton settings;
    [SerializeField] InkButton mainMenu;
    [SerializeField] SettingsView settingsView;

    GameManager game;

    void Start()
    {
        game = GameManager.Instance;
        panel.Hide(true);
        if (game == null) return;
        resume.Button.onClick.AddListener(() => game.SetPaused(false));
        retry.Button.onClick.AddListener(() => game.ReloadLevel());
        mainMenu.Button.onClick.AddListener(() => game.LoadMainMenu());
        settings.Button.onClick.AddListener(OpenSettings);
        mainMenu.gameObject.SetActive(game.HasMainMenu);
        game.PauseChanged += OnPauseChanged;
    }

    void OnDestroy()
    {
        if (game != null) game.PauseChanged -= OnPauseChanged;
    }

    void OnPauseChanged(bool paused)
    {
        if (paused) panel.Show();
        else
        {
            if (settingsView != null) settingsView.Close();
            panel.Hide();
        }
    }

    void OpenSettings()
    {
        panel.Hide();
        settingsView.Open(() => { if (game != null && game.IsPaused) panel.Show(); });
    }
}
