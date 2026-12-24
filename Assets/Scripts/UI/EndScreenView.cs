using TMPro;
using UnityEngine;

/// <summary>
/// Hazır, kazanma ve kaybetme ekranları. Yalnızca GameManager.StateChanged olayını dinler.
/// - Ready: yemeğin adı ve Start.
/// - Won: "Order Served!", vermilyon "SERVED" mührü, kalan süre ve kalp; sonuca göre sıradaki sipariş
///   (geri sayımla), "yakında" ya da demo sonu.
/// - Lost: süre mi kalpler mi bitti; Try Again.
/// Ana menü sahnesi yoksa Main Menu butonu gizlenir.
/// </summary>
public class EndScreenView : MonoBehaviour
{
    [SerializeField] UiTheme theme;
    [SerializeField] MenuPanel panel;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text subtitle;
    [SerializeField] TMP_Text stats;
    [SerializeField] RectTransform sealRoot;
    [SerializeField] CanvasGroup sealGroup;
    [SerializeField] InkButton primary;
    [SerializeField] InkButton mainMenu;

    GameManager game;
    System.Action primaryAction;

    void Start()
    {
        game = GameManager.Instance;
        panel.Hide(true);
        sealRoot.gameObject.SetActive(false);
        if (game == null) return;
        primary.Button.onClick.AddListener(() => primaryAction?.Invoke());
        mainMenu.Button.onClick.AddListener(() => game.LoadMainMenu());
        game.StateChanged += OnStateChanged;
        StartCoroutine(ShowReadyIfWaiting());
    }

    /// <summary>
    /// GameManager durumunu kendi Start'ında belirler; bu Start ondan önce çalışabilir. Bir kare beklenir:
    /// oyun hâlâ Ready'deyse (Enter bekleyen level) hazır ekranı gösterilir, yoksa olay zaten gelmiştir.
    /// </summary>
    System.Collections.IEnumerator ShowReadyIfWaiting()
    {
        yield return null;
        if (game != null && game.State == GameState.Ready && !panel.IsOpen) OnStateChanged(GameState.Ready);
    }

    void OnDestroy()
    {
        if (game != null) game.StateChanged -= OnStateChanged;
    }

    void Update()
    {
        // Sıradaki sipariş geri sayımı (GameManager kendisi yükler; burası yalnızca gösterir).
        if (panel.IsOpen && game != null && game.State == GameState.Won && game.Outcome == LevelOutcome.NextLevel)
            subtitle.text = $"Next order in {Mathf.CeilToInt(game.NextLevelCountdown)}…";
    }

    /// <summary>
    /// İsteğe bağlı metin sağlayıcı (Challenge Mode sonuç ekranı). Atanmışsa başlık, alt yazı ve istatistikleri o verir;
    /// düğmeler ve akış aynıdır. Boşsa davranış orijinaldir.
    /// </summary>
    public interface ITextProvider
    {
        bool Describe(GameState state, out string title, out string subtitle, out string stats);
    }

    public static ITextProvider TextProvider { get; set; }

    /// <summary>İsteğe bağlı mühür animasyonu (Challenge: daha sakin vuruş). Boşsa UiAnim.Stamp.</summary>
    public static System.Func<RectTransform, CanvasGroup, System.Collections.IEnumerator> StampAnimation { get; set; }
    /// <summary>Mühür kökü (isteğe bağlı yerleşim ayarı için).</summary>
    public RectTransform Seal => sealRoot;
    /// <summary>Sonuç kartı (ek ekranlar açılırken gizlemek için).</summary>
    public MenuPanel Panel => panel;

    readonly System.Collections.Generic.List<InkButton> resultButtons = new System.Collections.Generic.List<InkButton>();

    /// <summary>
    /// Main Menu butonunun üstüne aynı görünümde bir buton ekler; yalnız sonuç ekranında (Won/Lost) görünür
    /// (ör. Challenge "Change Difficulty"). Çağrılmazsa ekran aynıdır.
    /// </summary>
    public InkButton AddResultButton(string label, System.Action onClick)
    {
        InkButton b = Instantiate(mainMenu, mainMenu.transform.parent);
        b.name = label.Replace(" ", "") + "Button";
        b.transform.SetSiblingIndex(mainMenu.transform.GetSiblingIndex());
        b.Button.onClick.RemoveAllListeners();
        b.Button.onClick.AddListener(() => onClick());
        b.Label.text = label;
        GameManager g = GameManager.Instance;
        b.gameObject.SetActive(g != null && (g.State == GameState.Won || g.State == GameState.Lost));
        resultButtons.Add(b);
        return b;
    }

    System.Collections.IEnumerator StampRoutine() =>
        StampAnimation != null ? StampAnimation(sealRoot, sealGroup) : UiAnim.Stamp(sealRoot, sealGroup, theme.stampSeconds, -10f);

    void OnStateChanged(GameState state)
    {
        mainMenu.gameObject.SetActive(game.HasMainMenu && state != GameState.Ready);
        foreach (InkButton b in resultButtons)
            if (b != null) b.gameObject.SetActive(state == GameState.Won || state == GameState.Lost);
        sealRoot.gameObject.SetActive(false);
        stats.gameObject.SetActive(state == GameState.Won);
        if (TextProvider != null && state != GameState.Playing &&
            TextProvider.Describe(state, out string t, out string sub, out string st))
        {
            title.text = t;
            subtitle.text = sub;
            stats.gameObject.SetActive(!string.IsNullOrEmpty(st));
            stats.text = st;
            if (state == GameState.Ready) Primary("Start", game.StartLevel);
            else Primary(state == GameState.Won ? "Play Again" : "Try Again", game.ReloadLevel);
            if (state == GameState.Won) StartCoroutine(StampRoutine());
            panel.SetFirstSelected(primary.gameObject);
            panel.Show();
            return;
        }
        switch (state)
        {
            case GameState.Ready:
                OrderManager order = OrderManager.Instance;
                title.text = order != null && order.Recipe != null ? order.Recipe.dishName : "Ready";
                subtitle.text = "Collect the ingredients and serve before time runs out.";
                Primary("Start", game.StartLevel);
                break;
            case GameState.Won:
                title.text = "Order Served!";
                stats.text = $"Time left  {FormatTime(game.TimeLeft)}     Hearts  {Hearts()}";
                if (game.Outcome == LevelOutcome.NextLevel) { subtitle.text = ""; Primary("Next Order", game.LoadNextLevel); }
                else if (game.Outcome == LevelOutcome.NextLevelNotReady) { subtitle.text = "More orders are coming soon."; Primary("Play Again", game.ReloadLevel); }
                else { subtitle.text = "That's the whole demo. Thank you for playing!"; Primary("Play from Start", game.LoadFirstLevel); }
                StartCoroutine(StampRoutine());
                break;
            case GameState.Lost:
                bool timeUp = game.TimeLeft <= 0f;
                title.text = timeUp ? "Time's Up!" : "Out of Hearts";
                subtitle.text = timeUp ? "The customer couldn't wait any longer." : "Temari needs a little rest.";
                Primary("Try Again", game.ReloadLevel);
                break;
            default:
                panel.Hide();
                return;
        }
        panel.SetFirstSelected(primary.gameObject);
        panel.Show();
    }

    void Primary(string label, System.Action action)
    {
        primary.Label.text = label;
        primaryAction = action;
    }

    string Hearts()
    {
        TemariHealth health = FindObjectOfType<TemariHealth>();
        return health != null ? $"{health.Hearts}/{health.MaxHearts}" : "-";
    }

    static string FormatTime(float seconds)
    {
        int s = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        return $"{s / 60}:{s % 60:00}";
    }
}
