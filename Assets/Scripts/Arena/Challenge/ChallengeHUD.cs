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
    TMP_Text scoreText, goalText, popupText, popupBack, difficultyText;
    UiSkin skin;
    RectTransform progressFill;
    CanvasGroup popupGroup;
    float popupTimer, popupDuration;
    Image popupIcon;
    LayoutElement popupIconLayout;
    RectTransform popupRow;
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
        BuildPopup(root, below);
        difficultyText.text = challenge.Preset.displayName.ToUpperInvariant();

        if (temari != null && temari.HasAerialAbilities)
        {
            BuildPips(root, "Air Jump", "[Space]", temari.MaxAirJumps, new Vector2(-90f, 34f), jumpPips);
            BuildPips(root, "Air Dash", "[Ctrl/RMB]", temari.MaxAirDashes, new Vector2(90f, 34f), dashPips);
        }

        // Ortada kısa duyuru (skor hedefi, tam set, tabak açıldı): washi kart üstünde mürekkep yazı (her zeminde okunur).
        RectTransform bannerCard = TutorialUi.Card(theme, "Banner", root, new Vector2(0.5f, 1f), new Vector2(0f, bannerTop),
                                                   new RectOffset(44, 44, 16, 20), 0f);
        bannerCard.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
        bannerRect = bannerCard;
        MovePaperBehind(bannerCard);
        bannerGroup = bannerCard.gameObject.AddComponent<CanvasGroup>();
        bannerGroup.alpha = 0f;
        bannerGroup.blocksRaycasts = false;
        bannerText = TutorialUi.Label("Text", bannerCard, "", 36f, theme.ink, theme.headingFont, FontStyles.Normal);
        bannerText.alignment = TextAlignmentOptions.Center;
        bannerText.lineSpacing = 4f;
        // Etkin efektler satırı.
        effectsText = Text(root, "Effects", new Vector2(1f, 1f), new Vector2(-36f, below - 36f), 20f, theme.bodyFont, theme.paper);
        effectsText.richText = true;

        // Skorla kazanılan Challenge'da tarif fişi eskidir (malzemeler tariften bağımsız): fiş gizlenir. Tarif isteyen preset'te kalır.
        if (!challenge.Preset.requireRecipe) HideOrderSlip();
        else HideSlipSeal();
        BuildPlateLabel(root);
        IngredientTicketView.Create(root, challenge);
        gameObject.AddComponent<ChallengePlateMarker>().Build(root, skin, theme, challenge);

        challenge.ScoreChanged += OnScoreChanged;
        challenge.GoalsMet += Refresh;
        challenge.GoalsMet += OnGoalsMet;
        challenge.ScoreGoalReached += OnScoreGoal;
        if (OrderManager.Instance != null) OrderManager.Instance.IngredientCollected += OnIngredient;
        Refresh();
    }

    void OnDestroy()
    {
        if (challenge != null)
        {
            challenge.ScoreChanged -= OnScoreChanged; challenge.GoalsMet -= Refresh;
            challenge.GoalsMet -= OnGoalsMet; challenge.ScoreGoalReached -= OnScoreGoal;
        }
        if (OrderManager.Instance != null) OrderManager.Instance.IngredientCollected -= OnIngredient;
    }

    void OnIngredient(Ingredient _) => Refresh();

    TMP_Text bannerText, effectsText;
    CanvasGroup bannerGroup;
    float bannerTimer;
    [SerializeField] float bannerSeconds = 2.2f;
    [Tooltip("Duyuru kartının üst kenarı (ekranın üst ortasından; süre halkasının altı).")]
    [SerializeField] float bannerTop = -186f;
    float bannerShownSeconds = 1f;
    [Tooltip("Kalıcı PLATE OPEN etiketinin üst kenarı (ekranın üst ortasından; süre halkasının hemen altı).")]
    [SerializeField] float plateLabelTop = -184f;
    [Tooltip("PLATE OPEN etiketinin yüksekliği (kırmızı Reverie kurdelesi).")]
    [SerializeField] float plateLabelHeight = 56f;
    [Tooltip("Etiket görünürken sonraki duyurular etiketin altına iner (etiketin alt kenarı ile duyurunun üst kenarı arası).")]
    [SerializeField] float plateLabelGap = 14f;
    [SerializeField] float plateLabelFadeSeconds = 0.35f;
    RectTransform bannerRect, plateLabel;
    CanvasGroup plateLabelGroup;

    void Banner(string text, float seconds = -1f)
    {
        bannerText.text = text;
        bannerShownSeconds = seconds > 0f ? seconds : bannerSeconds;
        bannerTimer = bannerShownSeconds;
    }

    /// <summary>Skorla kazanılan oturumda (requireRecipe kapalı) ortak sipariş fişi gizlenir (yalnız bu oturumda).</summary>
    void HideOrderSlip()
    {
        OrderSlipView slip = FindObjectOfType<OrderSlipView>(true);
        if (slip == null) return;
        GameObject go = slip.gameObject;
        // Önce bileşen kaldırılır (OnDestroy olay aboneliklerini bırakır; kapalı objede coroutine başlatılmaz), sonra fiş kapanır.
        // Hedef kartı fiş kapalıyken sol üste geçer (TutorialView). Sahne ve prefab değişmez; yalnız bu oturumda.
        Destroy(slip);
        go.SetActive(false);
    }

    /// <summary>
    /// Puan bildirimi: tek satır, sağ üstte skor kartının altında. Malzeme puanında solda küçük R1 ikonu, ad ve puan nadirlik
    /// renginde; diğer puanlarda (hazine, bonus) eskisi gibi yalnız yazı. Arka plan ya da panel yok.
    /// </summary>
    void BuildPopup(RectTransform root, float below)
    {
        popupRow = new GameObject("Popup", typeof(RectTransform)).GetComponent<RectTransform>();
        popupRow.SetParent(root, false);
        popupRow.anchorMin = popupRow.anchorMax = popupRow.pivot = new Vector2(1f, 1f);
        popupRow.anchoredPosition = new Vector2(-36f, below);
        popupRow.sizeDelta = new Vector2(0f, 28f * 1.6f);
        var row = popupRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleRight;
        row.spacing = 6f;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        popupRow.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        popupGroup = popupRow.gameObject.AddComponent<CanvasGroup>();
        popupGroup.alpha = 0f;
        popupGroup.blocksRaycasts = false;

        popupIcon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
        popupIcon.rectTransform.SetParent(popupRow, false);
        popupIcon.preserveAspect = true;
        popupIcon.raycastTarget = false;
        popupIconLayout = popupIcon.gameObject.AddComponent<LayoutElement>();
        popupIcon.gameObject.SetActive(false);

        popupText = Text(popupRow, "Text", new Vector2(1f, 1f), Vector2.zero, 28f, theme.headingFont, theme.sakura);
        // Panel yok: yazının arkasına mürekkep renginde kaydırılmış bir kopya (her zeminde okunur).
        popupBack = Text(popupRow, "TextShadow", new Vector2(1f, 1f), Vector2.zero, 28f, theme.headingFont, theme.ink);
        popupBack.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        popupBack.rectTransform.SetAsFirstSibling();
        popupBack.outlineWidth = 0.3f;
        var iconShadow = popupIcon.gameObject.AddComponent<Shadow>();
        iconShadow.effectColor = new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.85f);
        iconShadow.effectDistance = new Vector2(2f, -2f);
    }

    void ShowPopup(string text, Color color, Sprite icon, float iconSize, float seconds)
    {
        popupText.text = text;
        popupText.color = color;
        bool hasIcon = icon != null;
        popupIcon.gameObject.SetActive(hasIcon);
        if (hasIcon)
        {
            popupIcon.sprite = icon;
            popupIconLayout.preferredWidth = popupIconLayout.preferredHeight = iconSize;
            popupIconLayout.minWidth = popupIconLayout.minHeight = iconSize;
        }
        popupDuration = popupTimer = seconds;
        popupGroup.alpha = 1f;
        LayoutRebuilder.ForceRebuildLayoutImmediate(popupRow);
        RectTransform front = popupText.rectTransform, back = popupBack.rectTransform;
        popupBack.text = text;
        back.anchorMin = front.anchorMin; back.anchorMax = front.anchorMax; back.pivot = front.pivot;
        back.sizeDelta = front.sizeDelta; back.anchoredPosition = front.anchoredPosition + new Vector2(2f, -2.5f);
    }

    /// <summary>
    /// Duyuru kartı içeriğine sığsın: kâğıt Image'ı kartın kendisindeyken dilim kenarları (sprite border) düzen grubuyla
    /// yarışıp kartın en küçük boyunu büyütüyordu (kısa duyuruların altında boş kâğıt). Kâğıt ve gölgesi düzen dışı bir arka plan
    /// çocuğuna taşınır; görünüm aynı, boyu yalnız yazı ve kenar boşlukları belirler.
    /// </summary>
    static void MovePaperBehind(RectTransform card)
    {
        Image source = card.GetComponent<Image>();
        if (source == null) return;
        Image paper = new GameObject("Paper", typeof(RectTransform)).AddComponent<Image>();
        paper.rectTransform.SetParent(card, false);
        paper.rectTransform.SetAsFirstSibling();
        paper.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        paper.rectTransform.anchorMin = Vector2.zero; paper.rectTransform.anchorMax = Vector2.one;
        paper.rectTransform.offsetMin = paper.rectTransform.offsetMax = Vector2.zero;
        paper.sprite = source.sprite; paper.type = source.type; paper.color = source.color;
        paper.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier; paper.raycastTarget = false;
        Shadow oldShadow = card.GetComponent<Shadow>();
        if (oldShadow != null)
        {
            Shadow s = paper.gameObject.AddComponent<Shadow>();
            s.effectColor = oldShadow.effectColor; s.effectDistance = oldShadow.effectDistance;
            DestroyImmediate(oldShadow);
        }
        DestroyImmediate(source);
    }

    /// <summary>
    /// Challenge'da tabak açıldığını fiş değil, süre halkasının altındaki kalıcı etiket söyler. OrderSlipView mührünü
    /// yine "vurur" (kök açılır, ölçek/saydamlık oynar) ama görseli kapalı olduğundan fişte hiçbir şey görünmez.
    /// Prefab ve Adventure fişi değişmez.
    /// </summary>
    void HideSlipSeal()
    {
        OrderSlipView slip = FindObjectOfType<OrderSlipView>(true);
        Transform hanko = slip != null ? slip.transform.Find("Hanko") : null;
        if (hanko == null) return;
        foreach (Graphic g in hanko.GetComponentsInChildren<Graphic>(true)) g.enabled = false;
    }

    /// <summary>
    /// Süre halkasının hemen altında ortalı, yatay ve kompakt kırmızı durum etiketi (Reverie kurdelesi, krem yazı):
    /// tabak açıldı duyurusu söndükten sonra yumuşakça belirir ve kalır. Eğik değildir.
    /// </summary>
    void BuildPlateLabel(RectTransform root)
    {
        plateLabel = new GameObject("PlateOpenLabel", typeof(RectTransform)).GetComponent<RectTransform>();
        plateLabel.SetParent(root, false);
        plateLabel.anchorMin = plateLabel.anchorMax = plateLabel.pivot = new Vector2(0.5f, 1f);
        plateLabel.anchoredPosition = new Vector2(0f, plateLabelTop);
        plateLabelGroup = plateLabel.gameObject.AddComponent<CanvasGroup>();
        plateLabelGroup.blocksRaycasts = false;
        var row = plateLabel.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(50, 50, 0, 3); row.spacing = 10f; row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = row.childForceExpandHeight = false;
        var fit = plateLabel.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        plateLabel.sizeDelta = new Vector2(0f, plateLabelHeight);

        // Kurdele arka plandadır (düzen dışı): sprite kenarları etiketin boyunu ve enini zorlamaz.
        Image ribbon = new GameObject("Ribbon", typeof(RectTransform)).AddComponent<Image>();
        ribbon.rectTransform.SetParent(plateLabel, false);
        ribbon.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        ribbon.rectTransform.anchorMin = Vector2.zero; ribbon.rectTransform.anchorMax = Vector2.one;
        ribbon.rectTransform.offsetMin = ribbon.rectTransform.offsetMax = Vector2.zero;
        ribbon.raycastTarget = false;
        if (skin != null && skin.ribbon != null)
        {
            ribbon.sprite = skin.ribbon; ribbon.type = Image.Type.Sliced; ribbon.pixelsPerUnitMultiplier = 2f; ribbon.color = Color.white;
        }
        else ribbon.color = theme.vermilion;
        var shadow = ribbon.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.08f, 0.05f, 0.03f, 0.28f); shadow.effectDistance = new Vector2(2f, -3f);

        Color cream = skin != null ? skin.cream : theme.paper;
        TMP_FontAsset font = skin != null && skin.bodyFont != null ? skin.bodyFont : theme.bodyFont;
        TMP_Text text = TutorialUi.Label("Text", plateLabel, "PLATE OPEN", 18f, cream, font, FontStyles.Bold);
        text.alignment = TextAlignmentOptions.Center;
        text.characterSpacing = 12f;
        plateLabel.gameObject.SetActive(false);
    }

    void OnScoreGoal() { if (!challenge.RecipeGoalMet) Banner("Score goal reached!"); }

    /// <summary>
    /// Tabak açılınca geçici duyuru yok: kırmızı PLATE OPEN etiketi hemen, hafif bir belirmeyle süre halkasının altında
    /// gösterilir ve kalır. Hedef kartı yönlendirmeyi tutar. Etiket varken olası duyurular etiketin altına iner.
    /// </summary>
    void OnGoalsMet()
    {
        if (plateLabel == null || plateLabel.gameObject.activeSelf) return;
        plateLabel.gameObject.SetActive(true);
        StartCoroutine(FadeInLabel());
        if (bannerRect != null)
            bannerRect.anchoredPosition = new Vector2(bannerRect.anchoredPosition.x, plateLabelTop - plateLabelHeight - plateLabelGap);
    }

    System.Collections.IEnumerator FadeInLabel()
    {
        for (float t = 0f; t < plateLabelFadeSeconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / plateLabelFadeSeconds);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            plateLabelGroup.alpha = ease;
            plateLabel.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, ease);
            yield return null;
        }
        plateLabelGroup.alpha = 1f;
        plateLabel.localScale = Vector3.one;
    }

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
        ChallengeIngredientScores table = challenge.Settings != null ? challenge.Settings.ingredientScores : null;
        Ingredient ingredient = challenge.ScoringIngredient;
        if (ingredient != null && table != null && table.TryGetDisplay(ingredient, out Sprite icon, out Color color))
            ShowPopup($"{ingredient.displayName}  +{added}", color, icon, table.iconSize, table.popupSeconds);
        else
            ShowPopup($"+{added}  {label}", theme.sakura, null, 0f, popupSeconds);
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
        // Tabak açılınca tek duyuru ortadaki karttır; burada sayılar kalır.
        goalText.text = orderPart;
        goalText.color = theme.paper;
    }

    /// <summary>Sağ üstte skor kartı: zorluk, skor / hedef, ilerleme çubuğu. Kartın alt kenarını döndürür.</summary>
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


        MovePaperBehind(card);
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

    }

    void Update()
    {
        if (popupTimer > 0f)
        {
            popupTimer -= Time.unscaledDeltaTime;
            popupGroup.alpha = Mathf.Clamp01(popupTimer / (popupDuration * 0.35f));
        }
        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.unscaledDeltaTime;
            bannerGroup.alpha = Mathf.Clamp01(bannerTimer / (bannerShownSeconds * 0.3f));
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

    void BuildPips(RectTransform root, string label, string key, int count, Vector2 pos, List<Image> into)
    {
        TMP_Text t = Text(root, label, new Vector2(0.5f, 0f), pos + new Vector2(0f, 26f), 16f, theme.bodyFont, theme.paper);
        t.text = label.ToUpperInvariant() + "  " + key;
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
