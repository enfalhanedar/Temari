using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Tam oyunun ana menüsüne (MainMenu sahnesi) Challenge girişi ekler; MainMenuView ve prefab'ı değişmez.
/// - Play'in altına "Challenge Arena" butonu: zorluk ekranını açar (Easy, Normal, Hard, Impossible, Back).
/// - Zorluk seçilince arena açılır (ChallengeLaunch: free roam kapalı, pause/sonuç bu menüye döner).
/// - Ayarlar ekranına Tutorial On/Off ve Reset Tutorial.
/// Zorluk ekranı menü kartının çalışma anındaki kopyasıdır; görünüm aynıdır (görsel yenileme ayrıca yapılacak).
/// Arena sahnesi bu build'de yoksa (yalnız Adventure build'i) hiçbir şey eklenmez.
/// MainMenu canvas'ında MainMenuView ile aynı objede durur.
/// </summary>
public class ChallengeMenuEntry : MonoBehaviour
{
    [SerializeField] MainMenuView menu;
    [SerializeField] ChallengeSettings challenge;
    [SerializeField] string arenaScene = "SE417_OpenArena";
    [SerializeField] string buttonLabel = "Challenge Arena";
    [Tooltip("Sakura Reverie zorluk ekranı. Boşsa menü kartının kopyasından basit bir ekran kurulur.")]
    [SerializeField] DifficultyScreenView screenPrefab;
    [Tooltip("Challenge Arena butonunun ikonu (stil kullanan menülerde).")]
    [SerializeField] Sprite buttonIcon;
    [SerializeField] string footerText = "Enter  Start     ·     Esc  Back";

    DifficultyScreenView screen;
    MenuPanel difficultyPanel;
    TMP_Text description;
    readonly InkButton[] buttons = new InkButton[4];

    void Start()
    {
        if (menu == null) menu = GetComponent<MainMenuView>();
        if (menu == null || !SceneFader.CanLoad(arenaScene)) return;
        SE417SettingsOptions.InstallTutorial(menu.Settings);
        if (screenPrefab != null)
        {
            screen = Instantiate(screenPrefab, menu.transform);
            screen.name = "ChallengeDifficulty";
            screen.transform.SetAsLastSibling();
        }
        else BuildDifficultyPanel();
        InkButton button = menu.AddButtonAfterPlay(buttonLabel, OpenDifficulty);
        if (buttonIcon != null && button.Icon != null) button.Icon.sprite = buttonIcon;
    }

    void BuildDifficultyPanel()
    {
        GameObject source = menu.Panel.gameObject;
        bool wasActive = source.activeSelf;
        source.SetActive(false);                                   // kopya kapalı doğsun
        GameObject clone = Instantiate(source, source.transform.parent);
        source.SetActive(wasActive);
        clone.name = "ChallengeDifficulty";
        // Menü bileşenleri kartın üstündeyse kopyada çalışmasın.
        foreach (MainMenuView v in clone.GetComponentsInChildren<MainMenuView>(true)) DestroyImmediate(v);
        foreach (ChallengeMenuEntry e in clone.GetComponentsInChildren<ChallengeMenuEntry>(true)) DestroyImmediate(e);
        difficultyPanel = clone.GetComponent<MenuPanel>();

        Transform card = clone.GetComponentInChildren<VerticalLayoutGroup>(true).transform;
        InkButton[] existing = card.GetComponentsInChildren<InkButton>(true);
        InkButton template = existing[0];
        // Kartın ilk iki metni: başlık ve altındaki küçük satır (tagline). Tagline zorluk özetini gösterir.
        TMP_Text title = null;
        foreach (TMP_Text t in card.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.GetComponentInParent<InkButton>() != null) continue;
            if (title == null) title = t;
            else { description = t; break; }
        }
        if (title != null)
        {
            title.text = buttonLabel;
            float size = title.fontSize;
            title.enableAutoSizing = true;                         // uzun başlık kartın içine sığsın
            title.fontSizeMax = size;
            title.fontSizeMin = size * 0.4f;
            title.enableWordWrapping = false;
        }
        if (description != null)
        {
            description.text = "";
            description.enableWordWrapping = true;
        }
        for (int i = 1; i < existing.Length; i++) { existing[i].gameObject.SetActive(false); Destroy(existing[i].gameObject); }

        int index = template.transform.GetSiblingIndex();
        for (int i = 0; i < buttons.Length; i++)
        {
            var d = (ChallengeDifficulty)i;
            InkButton b = i == 0 ? template : Instantiate(template, card);
            b.transform.SetSiblingIndex(index + i);
            b.name = d + "Button";
            b.Label.text = Preset(d) != null ? Preset(d).displayName : d.ToString();
            b.Button.onClick.RemoveAllListeners();
            b.Button.onClick.AddListener(() => ChallengeLaunch.Begin(d, arenaScene));
            buttons[i] = b;
        }

        InkButton back = Instantiate(template, card);
        back.transform.SetSiblingIndex(card.childCount - 1);
        back.name = "BackButton";
        back.Label.text = "Back";
        back.Button.onClick.RemoveAllListeners();
        back.Button.onClick.AddListener(CloseDifficulty);
    }

    ChallengeDifficultyPreset Preset(ChallengeDifficulty d) => challenge != null ? challenge.Get(d) : null;

    void OpenDifficulty()
    {
        menu.Panel.Hide();
        if (screen != null)
        {
            screen.Open(ChallengeDifficultySelection.Current, d => ChallengeLaunch.Begin(d, arenaScene), menu.Panel.Show, footerText);
            return;
        }
        InkButton current = buttons[(int)ChallengeDifficultySelection.Current];
        if (current != null) difficultyPanel.SetFirstSelected(current.gameObject);
        difficultyPanel.Show();
    }

    void CloseDifficulty()
    {
        if (difficultyPanel == null || !difficultyPanel.IsOpen) return;
        difficultyPanel.Hide();
        menu.Panel.Show();
    }

    void Update()
    {
        if (difficultyPanel == null || !difficultyPanel.IsOpen) return;
        if (TemariInput.PausePressed) { CloseDifficulty(); return; }
        if (description == null) return;
        // Fare üzerindeki ya da klavyeyle seçili zorluğun özeti.
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null || buttons[i].gameObject != selected) continue;
            ChallengeDifficultyPreset p = Preset((ChallengeDifficulty)i);
            if (p == null) return;
            description.text = $"{p.timeLimit:0} s  ·  {p.hearts} hearts  ·  goal {p.targetScore}";
            return;
        }
    }
}
