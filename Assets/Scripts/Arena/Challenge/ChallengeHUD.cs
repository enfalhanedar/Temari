using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Challenge Mode HUD (geçici, M3 tarzı nihai HUD gelene kadar): skor ve hedef, hedef durumu, puan bildirimi ve
/// havada yetenek göstergeleri. Mevcut HUD Canvas'ının altına çalışma anında kurulur; UiTheme renk ve fontlarını kullanır.
/// Yalnız ChallengeManager ve TemariController olaylarını dinler.
/// </summary>
public class ChallengeHUD : MonoBehaviour
{
    [SerializeField] UiTheme theme;
    public UiTheme Theme => theme;
    /// <summary>Çalışma anında kurulan HUD kökü (sonuç ekranında gizlenir).</summary>
    public RectTransform Root { get; private set; }
    [Tooltip("Boşsa sahnedeki ilk Screen Space Canvas kullanılır.")]
    [SerializeField] Canvas canvas;
    [SerializeField] float popupSeconds = 1.4f;

    ChallengeManager challenge;
    TemariController temari;
    TMP_Text scoreText, goalText, popupText, difficultyText;
    UiSkin skin;
    RectTransform progressFill;
    CanvasGroup popupGroup;
    float popupTimer;
    readonly List<Image> jumpPips = new List<Image>();
    readonly List<Image> dashPips = new List<Image>();

    void Start()
    {
        challenge = ChallengeManager.Instance;
        temari = FindObjectOfType<TemariController>();
        if (challenge == null || theme == null) { enabled = false; return; }
        // Canvas atanmamışsa en alttaki ekran canvas'ı (en düşük sortingOrder: oyun HUD'u) seçilir. FindObjectsOfType sırası
        // garanti değildir; ilk bulunanı almak HUD'u menü canvas'ına (pause/sonuç panellerinin üstüne) kurabiliyordu.
        // Sahne geçiş perdesi (SceneFader, DontDestroyOnLoad) saydamlaştığı için hiç seçilmez (ChallengeResults ve
        // ChallengeTutorial da perdeyi dışlar).
        if (canvas == null)
            foreach (Canvas c in FindObjectsOfType<Canvas>())
                if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace && c.GetComponent<SceneFader>() == null
                    && (canvas == null || c.sortingOrder < canvas.sortingOrder))
                    canvas = c;
        if (canvas == null) { enabled = false; return; }

        var root = new GameObject("ChallengeHUD", typeof(RectTransform)).GetComponent<RectTransform>();
        Root = root;
        root.SetParent(canvas.transform, false);
        Stretch(root);

        // Sakura Reverie skin'i varsa skor, ilerleme ve hazine durumu tek washi kartta; yoksa eski serbest metinler.
        skin = challenge.Settings != null && challenge.Settings.tutorial != null ? challenge.Settings.tutorial.skin : null;
        float below;
        if (skin != null) below = BuildScoreCard(root);
        else
        {
            scoreText = Text(root, "Score", new Vector2(1f, 1f), new Vector2(-36f, -118f), 44f, theme.headingFont, theme.paper);
            goalText = Text(root, "Goal", new Vector2(1f, 1f), new Vector2(-36f, -176f), 22f, theme.bodyFont, theme.paper);
            difficultyText = Text(root, "Difficulty", new Vector2(1f, 1f), new Vector2(-36f, -96f), 16f, theme.bodyFont, theme.sakura);
            below = -212f;
        }
        popupText = Text(root, "Popup", new Vector2(1f, 1f), new Vector2(-36f, below), 24f, theme.headingFont, theme.sakura);
        popupGroup = popupText.gameObject.AddComponent<CanvasGroup>();
        popupGroup.alpha = 0f;
        difficultyText.text = challenge.Preset.displayName.ToUpperInvariant();

        if (temari != null && temari.HasAerialAbilities)
        {
            BuildPips(root, "Air Jump", temari.MaxAirJumps, new Vector2(-90f, 34f), jumpPips);
            BuildPips(root, "Air Dash", temari.MaxAirDashes, new Vector2(90f, 34f), dashPips);
        }

        // Ortada kısa duyuru (skor hedefi, tam set, tabak açıldı) ve etkin efektler satırı.
        bannerText = Text(root, "Banner", new Vector2(0.5f, 1f), new Vector2(0f, -150f), 40f, theme.headingFont, theme.sakura);
        bannerGroup = bannerText.gameObject.AddComponent<CanvasGroup>();
        bannerGroup.alpha = 0f;
        effectsText = Text(root, "Effects", new Vector2(1f, 1f), new Vector2(-36f, below - 36f), 20f, theme.bodyFont, theme.paper);
        effectsText.richText = true;

        if (!challenge.Preset.requireRecipe) RelabelOrderSlip();

        challenge.ScoreChanged += OnScoreChanged;
        challenge.GoalsMet += Refresh;
        challenge.GoalsMet += OnGoalsMet;
        challenge.ScoreGoalReached += OnScoreGoal;
        challenge.FullSetCompleted += OnFullSet;
        if (OrderManager.Instance != null) OrderManager.Instance.IngredientCollected += OnIngredient;
        Refresh();
    }

    void OnDestroy()
    {
        if (challenge != null)
        {
            challenge.ScoreChanged -= OnScoreChanged; challenge.GoalsMet -= Refresh;
            challenge.GoalsMet -= OnGoalsMet; challenge.ScoreGoalReached -= OnScoreGoal; challenge.FullSetCompleted -= OnFullSet;
        }
        if (OrderManager.Instance != null) OrderManager.Instance.IngredientCollected -= OnIngredient;
    }

    void OnIngredient(Ingredient _) => Refresh();

    TMP_Text bannerText, effectsText;
    CanvasGroup bannerGroup;
    float bannerTimer;
    [SerializeField] float bannerSeconds = 2.2f;

    void Banner(string text)
    {
        bannerText.text = text;
        bannerTimer = bannerSeconds;
    }

    /// <summary>
    /// Skor yetince kazanılan oturumda (requireRecipe kapalı) ortak sipariş fişi zorunlu görünmesin:
    /// başlık "BONUS" olur, tabak açılınca vurulan mühür "PLATE OPEN" der. Fişin kendisi ve OrderSlipView değişmez.
    /// </summary>
    void RelabelOrderSlip()
    {
        OrderSlipView slip = FindObjectOfType<OrderSlipView>(true);
        if (slip == null) return;
        Transform title = slip.transform.Find("Title");
        if (title != null && title.TryGetComponent(out TMP_Text t)) t.text = "BONUS";
        Transform seal = slip.transform.Find("Hanko/Text");
        if (seal != null && seal.TryGetComponent(out TMP_Text s)) s.text = "PLATE\nOPEN";
    }

    void OnScoreGoal() { if (!challenge.RecipeGoalMet) Banner("Score goal reached!"); }
    void OnFullSet() => Banner("Full set!");
    void OnGoalsMet() => Banner("The castle plate is open!");

    void UpdateEffects()
    {
        GameplayEffectController fx = GameplayEffectController.Player;
        if (fx == null || fx.Active.Count == 0) { if (!string.IsNullOrEmpty(effectsText.text)) effectsText.text = ""; return; }
        var sb = new System.Text.StringBuilder();
        foreach (ActiveGameplayEffect e in fx.Active)
        {
            if (!e.Definition.showInHud) continue;
            if (sb.Length > 0) sb.Append("   ");
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(e.Definition.hudColor)).Append('>').Append(e.Definition.displayName);
            if (e.Stacks > 1) sb.Append(" x").Append(e.Stacks);
            if (e.IsTimed) sb.Append(' ').Append(Mathf.CeilToInt(e.TimeLeft)).Append('s');
            sb.Append("</color>");
        }
        effectsText.text = sb.ToString();
    }

    void OnScoreChanged(int score, int added, string label)
    {
        popupText.text = $"+{added}  {label}";
        popupTimer = popupSeconds;
        Refresh();
    }

    void Refresh()
    {
        ChallengeDifficultyPreset p = challenge.Preset;
        if (skin != null) { RefreshCard(p); return; }
        scoreText.text = p.targetScore > 0 ? $"{challenge.Score} <size=60%>/ {p.targetScore}</size>" : challenge.Score.ToString();
        scoreText.color = challenge.ScoreGoalMet ? theme.moss : theme.paper;

        OrderManager order = OrderManager.Instance;
        string orderPart = "";
        if (p.requireRecipe && order != null && order.Recipe != null)
        {
            int have = 0;
            foreach (Recipe.Entry e in order.Recipe.ingredients)
                if (e != null && e.ingredient != null) have += Mathf.Min(order.Collected(e.ingredient), e.count);
            orderPart = $"Order {have}/{order.Recipe.TotalCount}   ";
        }
        goalText.text = order != null && order.IsComplete
            ? "Serve it on the castle plate!"
            : $"{orderPart}Treasures {challenge.CollectiblesFound}/{challenge.CollectiblesTotal}   Rare {challenge.RareFound}/{challenge.RareTotal}";
        goalText.color = order != null && order.IsComplete ? theme.moss : theme.paper;
    }

    /// <summary>Sağ üstte skor kartı: zorluk, skor / hedef, ilerleme çubuğu, hazineler. Kartın alt kenarını döndürür.</summary>
    float BuildScoreCard(RectTransform root)
    {
        const float top = -92f, width = 300f;
        RectTransform card = ReverieUi.Rect("ScoreCard", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, top), new Vector2(width, 0f));
        ReverieUi.Paper(skin, card, false).pixelsPerUnitMultiplier = 2.2f;
        ReverieUi.Column(card.gameObject, new RectOffset(24, 24, 14, 18), 2f, TextAnchor.UpperRight);
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        float inner = width - 48f;

        difficultyText = ReverieUi.Label(skin, "Difficulty", card, challenge.Preset.displayName.ToUpperInvariant(), 13f, skin.vermilion, false, TextAlignmentOptions.MidlineRight);
        difficultyText.fontStyle = FontStyles.Bold;
        difficultyText.characterSpacing = 8f;
        scoreText = ReverieUi.Label(skin, "Score", card, "", 42f, skin.ink, true, TextAlignmentOptions.MidlineRight);
        ReverieUi.Size(scoreText, inner, 46f);

        RectTransform bar = new GameObject("Progress", typeof(RectTransform)).GetComponent<RectTransform>();
        bar.SetParent(card, false);
        ReverieUi.Size(bar, inner, 7f);
        Image track = bar.gameObject.AddComponent<Image>();
        track.color = new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.14f);
        track.raycastTarget = false;
        Image fill = ReverieUi.Img("Fill", bar, null, skin.sakura);
        progressFill = fill.rectTransform;
        progressFill.anchorMin = Vector2.zero; progressFill.anchorMax = new Vector2(0f, 1f);
        progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;

        RectTransform gap = new GameObject("Gap", typeof(RectTransform)).GetComponent<RectTransform>();
        gap.SetParent(card, false);
        ReverieUi.Size(gap, -1f, 4f);
        goalText = ReverieUi.Label(skin, "Status", card, "", 17f, skin.ink, false, TextAlignmentOptions.MidlineRight);
        ReverieUi.Size(goalText, inner, 22f);

        LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        return top - card.rect.height - 10f;
    }

    void RefreshCard(ChallengeDifficultyPreset p)
    {
        bool met = challenge.ScoreGoalMet;
        Color soft = new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.7f);
        scoreText.text = p.targetScore > 0
            ? $"{challenge.Score}<size=55%><color=#{ColorUtility.ToHtmlStringRGBA(soft)}>  / {p.targetScore}</color></size>"
            : challenge.Score.ToString();
        scoreText.color = skin.ink;
        float k = p.targetScore > 0 ? Mathf.Clamp01((float)challenge.Score / p.targetScore) : 1f;
        progressFill.anchorMax = new Vector2(k, 1f);
        progressFill.GetComponent<Image>().color = met ? skin.matcha : skin.sakura;

        // Sipariş sayısı fişte durur; burada yalnız hazineler ya da teslim çağrısı.
        OrderManager order = OrderManager.Instance;
        bool ready = order != null && order.IsComplete;
        goalText.text = ready ? (p.requireRecipe ? "Plate open: serve the order!" : "Plate open: roll onto it to serve!") : $"Treasures {challenge.CollectiblesFound}/{challenge.CollectiblesTotal}   ·   Rare {challenge.RareFound}/{challenge.RareTotal}";
        goalText.color = ready ? skin.vermilion : new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.88f);
        goalText.fontStyle = ready ? FontStyles.Bold : FontStyles.Normal;
    }

    void Update()
    {
        if (popupTimer > 0f)
        {
            popupTimer -= Time.unscaledDeltaTime;
            popupGroup.alpha = Mathf.Clamp01(popupTimer / (popupSeconds * 0.35f));
        }
        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.unscaledDeltaTime;
            bannerGroup.alpha = Mathf.Clamp01(bannerTimer / (bannerSeconds * 0.3f));
        }
        UpdateEffects();
        if (temari == null) return;
        SetPips(jumpPips, temari.AirJumpsLeft);
        SetPips(dashPips, temari.AirDashesLeft);
    }

    void SetPips(List<Image> pips, int left)
    {
        for (int i = 0; i < pips.Count; i++) pips[i].color = i < left ? theme.paper : theme.inkFaded;
    }

    void BuildPips(RectTransform root, string label, int count, Vector2 pos, List<Image> into)
    {
        TMP_Text t = Text(root, label, new Vector2(0.5f, 0f), pos + new Vector2(0f, 26f), 16f, theme.bodyFont, theme.paper);
        t.text = label.ToUpperInvariant();
        for (int i = 0; i < count; i++)
        {
            var img = new GameObject(label + " Pip" + i, typeof(RectTransform)).AddComponent<Image>();
            var rt = img.rectTransform;
            rt.SetParent(root, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(20f, 20f);
            rt.anchoredPosition = pos + new Vector2((i - (count - 1) * 0.5f) * 28f, 0f);
            img.sprite = theme.softCircle;
            img.raycastTarget = false;
            into.Add(img);
        }
    }

    TMP_Text Text(RectTransform parent, string name, Vector2 anchor, Vector2 pos, float size, TMP_FontAsset font, Color color)
    {
        var t = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(parent, false);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = anchor;
        t.rectTransform.pivot = anchor;
        t.rectTransform.sizeDelta = new Vector2(900f, size * 1.6f);
        t.rectTransform.anchoredPosition = pos;
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = anchor.x > 0.9f ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        // Açık arka planlarda okunurluk için mürekkep rengi kontur.
        t.outlineWidth = 0.18f;
        t.outlineColor = theme.ink;
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
