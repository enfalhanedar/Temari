using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Öğretici arayüzü (çalışma anında kurulur; HUD ile aynı washi dili, UiTheme renk/font/görselleri):
/// - Hedef kartı: sol üstte, sipariş fişinin hemen altında; kalıcı hedef.
/// - İpucu kartı: sol altta, geçici; tuş kapakları, sakura yaprağı, tamamlanınca mürekkep onay işareti.
/// - Giriş kartı: ilk girişte ortada (oyun dururken).
/// Ekranın ortası boş kalır. HUD ile menüler arasında kendi Canvas'ında çizilir.
/// </summary>
public class TutorialView : MonoBehaviour
{
    UiTheme theme;
    TutorialContent content;
    RectTransform root;

    RectTransform objectiveCard;
    TMP_Text objectiveHeader, objectiveText;
    CanvasGroup objectiveGroup;
    string objectiveShown;
    RectTransform orderSlip;

    RectTransform hintCard, hintRows;
    TMP_Text hintTitle;
    CanvasGroup hintGroup;
    Image hintTick;
    float hintAlpha, hintTarget, hintVisibleMul = 1f;

    RectTransform introPanel, introRows;
    TMP_Text introTitle, introBody;
    CanvasGroup introGroup;
    float introTarget;

    /// <summary>Öğretici canvas'ının kökü (Yardım paneli de buraya kurulur).</summary>
    public RectTransform Root => root;


    public void Build(UiTheme t, TutorialContent c)
    {
        theme = t;
        content = c;
        var canvasGo = new GameObject("TutorialCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15;                                  // HUD (10) üstünde, menüler (20) altında
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root = (RectTransform)canvasGo.transform;

        BuildObjective();
        BuildHint();
        BuildIntro();
        GameObject slip = GameObject.Find("OrderSlip");
        if (slip != null) orderSlip = slip.transform as RectTransform;
    }

    // ------------------------------------------------------------------ hedef

    void BuildObjective()
    {
        objectiveCard = Card("Objective", root, new Vector2(0f, 1f), new Vector2(36f, -32f), new RectOffset(26, 26, 14, 16), 2f);
        objectiveCard.gameObject.AddComponent<LayoutElement>().preferredWidth = content.objectiveWidth;
        objectiveCard.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        objectiveCard.sizeDelta = new Vector2(content.objectiveWidth, 0f);
        objectiveGroup = objectiveCard.gameObject.AddComponent<CanvasGroup>();
        objectiveGroup.alpha = 0f;

        RectTransform head = Row("Header", objectiveCard, 8f);
        Petal(head, 18f);
        objectiveHeader = Label("Title", head, "", 15f, theme.vermilion, theme.bodyFont, FontStyles.Bold);
        objectiveHeader.characterSpacing = 8f;
        objectiveText = Label("Text", objectiveCard, "", 21f, theme.ink, theme.bodyFont, FontStyles.Normal);
        objectiveText.enableWordWrapping = true;
    }

    public void SetObjective(string header, string text)
    {
        bool show = header != null && !string.IsNullOrEmpty(text);
        objectiveGroup.alpha = Mathf.MoveTowards(objectiveGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime / content.fadeSeconds);
        if (!show) return;
        if (objectiveHeader.text != header.ToUpperInvariant()) objectiveHeader.text = header.ToUpperInvariant();
        if (objectiveShown != text)
        {
            bool changed = objectiveShown != null;
            objectiveShown = text;
            objectiveText.text = text;
            if (changed && isActiveAndEnabled) StartCoroutine(UiAnim.Punch(objectiveCard, 1.04f, 0.25f));
        }
    }

    void LateUpdate()
    {
        // Sipariş fişinin altına hizala (fişin yüksekliği tarife göre değişir).
        if (orderSlip == null || !orderSlip.gameObject.activeInHierarchy) { objectiveCard.anchoredPosition = new Vector2(36f, -32f); return; }
        var corners = new Vector3[4];
        orderSlip.GetWorldCorners(corners);                       // overlay canvas: dünya = ekran pikseli
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, corners[0], null, out Vector2 local))
        {
            Vector2 topLeft = local + new Vector2(root.rect.width * 0.5f, -root.rect.height * 0.5f);
            objectiveCard.anchoredPosition = new Vector2(topLeft.x, topLeft.y - 12f);
        }
    }

    // ------------------------------------------------------------------ ipucu

    void BuildHint()
    {
        hintCard = Card("Hint", root, Vector2.zero, content.hintPosition, new RectOffset(26, 30, 14, 18), 6f);
        hintGroup = hintCard.gameObject.AddComponent<CanvasGroup>();
        hintGroup.alpha = 0f;

        RectTransform head = Row("Header", hintCard, 8f);
        Petal(head, 20f);
        hintTitle = Label("Title", head, "", 15f, theme.vermilion, theme.bodyFont, FontStyles.Bold);
        hintTitle.characterSpacing = 8f;

        hintRows = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
        hintRows.SetParent(hintCard, false);
        var v = hintRows.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 6f; v.childAlignment = TextAnchor.UpperLeft;
        v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = v.childForceExpandHeight = false;

        // Onay işareti: tamamlanınca kartın sağ üst köşesine mühür gibi basılır.
        var tick = new GameObject("Tick", typeof(RectTransform)).AddComponent<Image>();
        tick.rectTransform.SetParent(hintCard, false);
        tick.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        tick.rectTransform.anchorMin = tick.rectTransform.anchorMax = new Vector2(1f, 1f);
        tick.rectTransform.sizeDelta = new Vector2(44f, 44f);
        tick.rectTransform.anchoredPosition = new Vector2(-8f, -8f);
        tick.sprite = theme.tick; tick.color = theme.moss; tick.preserveAspect = true; tick.raycastTarget = false;
        tick.enabled = false;
        hintTick = tick;
    }

    public void ShowHint(string title, string text)
    {
        hintTitle.text = string.IsNullOrEmpty(title) ? "TIP" : title.ToUpperInvariant();
        Clear(hintRows);
        foreach (string line in text.Replace("\\n", "\n").Split('\n')) KeyLine(hintRows, line, 23f, theme.ink, TextAnchor.MiddleLeft);
        hintTick.enabled = false;
        hintTarget = 1f;
        hintAlpha = 0f;
    }

    public void CompleteHint()
    {
        hintTick.enabled = true;
        if (isActiveAndEnabled) StartCoroutine(UiAnim.Punch(hintTick.transform, 1.35f, 0.25f));
    }

    public void HideHint() => hintTarget = 0f;

    public void SetHintVisible(bool visible) => hintVisibleMul = visible ? 1f : 0f;

    void Update()
    {
        float step = Time.unscaledDeltaTime / content.fadeSeconds;
        hintAlpha = Mathf.MoveTowards(hintAlpha, hintTarget, step);
        hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, hintAlpha * hintVisibleMul, step);
        // Soldan hafif kayarak gelir.
        float ease = 1f - (1f - hintAlpha) * (1f - hintAlpha);
        hintCard.anchoredPosition = content.hintPosition + new Vector2((ease - 1f) * 28f, 0f);

        introGroup.alpha = Mathf.MoveTowards(introGroup.alpha, introTarget, step);
        if (introTarget == 0f && introGroup.alpha == 0f && introPanel.gameObject.activeSelf) introPanel.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ giriş

    void BuildIntro()
    {
        introPanel = new GameObject("Intro", typeof(RectTransform)).GetComponent<RectTransform>();
        introPanel.SetParent(root, false);
        introPanel.anchorMin = Vector2.zero; introPanel.anchorMax = Vector2.one; introPanel.offsetMin = introPanel.offsetMax = Vector2.zero;
        var dim = introPanel.gameObject.AddComponent<Image>();
        dim.color = new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.35f);
        dim.raycastTarget = false;
        introGroup = introPanel.gameObject.AddComponent<CanvasGroup>();
        introGroup.alpha = 0f;

        RectTransform card = Card("Card", introPanel, new Vector2(0.5f, 0.5f), Vector2.zero, new RectOffset(56, 56, 44, 40), 12f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.gameObject.AddComponent<LayoutElement>().preferredWidth = content.introWidth;
        card.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        card.sizeDelta = new Vector2(content.introWidth, 0f);
        card.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

        RectTransform head = Row("Header", card, 10f);
        head.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        Petal(head, 26f);
        introTitle = Label("Title", head, "", 46f, theme.ink, theme.headingFont, FontStyles.Normal);
        Petal(head, 26f);

        var divider = new GameObject("Divider", typeof(RectTransform)).AddComponent<Image>();
        divider.rectTransform.SetParent(card, false);
        divider.sprite = theme.brushStroke; divider.color = new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.5f);
        divider.raycastTarget = false;
        divider.gameObject.AddComponent<LayoutElement>().preferredHeight = 12f;

        introBody = Label("Body", card, "", 24f, theme.ink, theme.bodyFont, FontStyles.Normal);
        introBody.enableWordWrapping = true;
        introBody.alignment = TextAlignmentOptions.Center;
        introBody.lineSpacing = 8f;

        if (content.skin != null && content.introSteps != null && content.introSteps.Count > 0) BuildIntroSteps(card, content.skin);
        if (content.introShowsControls && content.controls != null && content.controls.Count > 0) BuildIntroControls(card);

        introRows = new GameObject("Prompt", typeof(RectTransform)).GetComponent<RectTransform>();
        introRows.SetParent(card, false);
        var v = introRows.gameObject.AddComponent<VerticalLayoutGroup>();
        v.childAlignment = TextAnchor.MiddleCenter; v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = false; v.childForceExpandHeight = false;
        v.padding = new RectOffset(0, 0, 10, 0);
        introPanel.gameObject.SetActive(false);
    }

    /// <summary>
    /// Sakura Reverie giriş adımları: numaralı disk ikonlar (ör. Topla → Sipariş → Servis), aralarında noktalı yol.
    /// İkonlar geçicidir; illüstrasyon gelince TutorialContent.introSteps içinde değiştirilir.
    /// </summary>
    void BuildIntroSteps(RectTransform card, UiSkin skin)
    {
        // Kart köşesinde hanko.
        if (skin.seal != null)
        {
            Image hanko = ReverieUi.Img("Hanko", card, skin.seal, skin.vermilion);
            ReverieUi.Ignore(hanko);
            RectTransform hr = hanko.rectTransform;
            hr.anchorMin = hr.anchorMax = new Vector2(1f, 1f); hr.pivot = new Vector2(0.5f, 0.5f);
            hr.anchoredPosition = new Vector2(-62f, -58f); hr.sizeDelta = new Vector2(84f, 84f);
            hr.localRotation = Quaternion.Euler(0f, 0f, -8f);
            TMP_Text kanji = ReverieUi.Label(skin, "Text", hr, "手毬", 28f, skin.vermilion, true, TextAlignmentOptions.Center);
            kanji.fontStyle = FontStyles.Bold;
            kanji.enableAutoSizing = true; kanji.fontSizeMin = 10f; kanji.fontSizeMax = 28f;
            ReverieUi.Stretch(kanji.rectTransform, 15f);
        }

        RectTransform row = ReverieUi.Row("Steps", card, 0f, TextAnchor.UpperCenter);
        ReverieUi.Size(row, content.introWidth - 112f, 210f);
        float colWidth = (content.introWidth - 112f) / content.introSteps.Count;
        for (int i = 0; i < content.introSteps.Count; i++)
        {
            TutorialIntroStep s = content.introSteps[i];
            RectTransform col = new GameObject("Step " + (i + 1), typeof(RectTransform)).GetComponent<RectTransform>();
            col.SetParent(row, false);
            ReverieUi.Column(col.gameObject, new RectOffset(10, 10, 6, 0), 6f, TextAnchor.UpperCenter);
            ReverieUi.Size(col, colWidth);

            RectTransform discHolder = new GameObject("Disc", typeof(RectTransform)).GetComponent<RectTransform>();
            discHolder.SetParent(col, false);
            ReverieUi.Size(discHolder, 96f, 96f);
            Image disc = ReverieUi.Img("Disc", discHolder, skin.mapNode, skin.cream);
            ReverieUi.Stretch(disc.rectTransform);
            Image ring = ReverieUi.Img("Ring", discHolder, skin.mapRing, skin.vermilion);
            ReverieUi.Stretch(ring.rectTransform, -4f);
            if (s.icon != null)
            {
                Image ic = ReverieUi.Img("Icon", discHolder, s.icon, s.icon == skin.iconCoin ? Color.white : skin.vermilion);   // koin renkli
                ReverieUi.Stretch(ic.rectTransform, 24f);
            }
            Image badge = ReverieUi.Img("Number", discHolder, skin.mapNode, skin.vermilion);
            RectTransform br = badge.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0f, 1f); br.anchoredPosition = new Vector2(10f, -10f); br.sizeDelta = new Vector2(34f, 34f);
            TMP_Text n = ReverieUi.Label(skin, "Text", br, (i + 1).ToString(), 18f, skin.cream, false, TextAlignmentOptions.Center);
            n.fontStyle = FontStyles.Bold;
            ReverieUi.Stretch(n.rectTransform);

            TMP_Text t = ReverieUi.Label(skin, "Title", col, s.title, 26f, skin.ink, true, TextAlignmentOptions.Center);
            ReverieUi.Size(t, colWidth - 20f, 34f);
            TMP_Text body = ReverieUi.Label(skin, "Text", col, s.text.Replace("\\n", "\n"), 17f, skin.inkSoft, false, TextAlignmentOptions.Top);
            body.enableWordWrapping = true;
            ReverieUi.Size(body, colWidth - 20f);

            if (i < content.introSteps.Count - 1)
            {
                // Adımlar arası noktalı yol (yerleşimden bağımsız, iki diskin arasında).
                for (int k = 0; k < 4; k++)
                {
                    Image dot = ReverieUi.Img("Dot", col, skin.mapDot, new Color(skin.vermilion.r, skin.vermilion.g, skin.vermilion.b, 0.6f));
                    ReverieUi.Ignore(dot);
                    RectTransform dr = dot.rectTransform;
                    dr.anchorMin = dr.anchorMax = new Vector2(1f, 1f); dr.pivot = new Vector2(0.5f, 0.5f);
                    dr.anchoredPosition = new Vector2(-30f + k * 20f, -54f); dr.sizeDelta = new Vector2(9f, 9f);
                }
            }
        }
    }

    /// <summary>
    /// Giriş kartında kısa kontroller listesi (TutorialContent.introShowsControls): iki sütun, her satırda sağa yaslı
    /// tuş kapakları ve eylem. Satırlar pause › Controls ile aynı veriden (content.controls) gelir.
    /// </summary>
    void BuildIntroControls(RectTransform card)
    {
        RectTransform grid = TutorialUi.Row("Controls", card, 36f, TextAnchor.UpperCenter);
        int perColumn = (content.controls.Count + 1) / 2;
        for (int col = 0; col * perColumn < content.controls.Count; col++)
        {
            RectTransform column = new GameObject("Column " + (col + 1), typeof(RectTransform)).GetComponent<RectTransform>();
            column.SetParent(grid, false);
            var v = column.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 6f; v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = v.childForceExpandHeight = false;
            for (int i = col * perColumn; i < Mathf.Min(content.controls.Count, (col + 1) * perColumn); i++)
            {
                TutorialControl c = content.controls[i];
                RectTransform row = TutorialUi.Row("Control " + c.action, column, 14f, TextAnchor.MiddleLeft);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
                RectTransform keys = TutorialUi.Row("Keys", row, 6f, TextAnchor.MiddleRight);
                keys.gameObject.AddComponent<LayoutElement>().preferredWidth = 170f;
                TutorialUi.KeyLine(theme, keys, c.keys, 19f, theme.inkFaded, TextAnchor.MiddleRight);
                TutorialUi.Label("Action", row, c.action, 21f, theme.ink, theme.bodyFont, FontStyles.Normal);
            }
        }
    }

    public void ShowIntro(string title, string body, string prompt)
    {
        introTitle.text = title;
        introBody.text = body.Replace("\\n", "\n");
        Clear(introRows);
        // Başlama talimatı okunur olmalı: soluk mürekkep (inkFaded ~%45) kâğıt üstünde zayıf kalıyordu.
        KeyLine(introRows, prompt, 22f, new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.86f), TextAnchor.MiddleCenter);
        introPanel.gameObject.SetActive(true);
        introTarget = 1f;
    }

    public void HideIntro() => introTarget = 0f;

    // ------------------------------------------------------------------ parçalar (pause › Controls da kullanır)

    RectTransform Card(string name, RectTransform parent, Vector2 anchor, Vector2 pos, RectOffset padding, float spacing)
        => TutorialUi.Card(theme, name, parent, anchor, pos, padding, spacing);

    RectTransform Row(string name, RectTransform parent, float spacing) => TutorialUi.Row(name, parent, spacing, TextAnchor.MiddleLeft);

    TMP_Text Label(string name, RectTransform parent, string text, float size, Color color, TMP_FontAsset font, FontStyles style)
        => TutorialUi.Label(name, parent, text, size, color, font, style);

    void Petal(RectTransform parent, float size) => TutorialUi.Petal(theme, parent, size);

    void KeyLine(RectTransform parent, string line, float size, Color color, TextAnchor align)
        => TutorialUi.KeyLine(theme, parent, line, size, color, align);

    static void Clear(RectTransform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            GameObject c = t.GetChild(i).gameObject;
            c.SetActive(false);
            Destroy(c);
        }
    }
}

/// <summary>Öğretici UI parçaları: washi kart, satır, etiket, sakura yaprağı ve [Tuş] kapaklı metin satırı.</summary>
public static class TutorialUi
{
    static readonly Regex KeyToken = new Regex(@"\[([^\]]+)\]");
    static Sprite keycap;
    static UiTheme keycapTheme;

    public static RectTransform Card(UiTheme theme, string name, RectTransform parent, Vector2 anchor, Vector2 pos, RectOffset padding, float spacing)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        var paper = rt.gameObject.AddComponent<Image>();
        paper.sprite = theme.paperPanel; paper.type = Image.Type.Sliced; paper.raycastTarget = false;
        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.08f, 0.05f, 0.03f, 0.3f); shadow.effectDistance = new Vector2(4f, -6f);
        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = padding; v.spacing = spacing; v.childAlignment = TextAnchor.UpperLeft;
        v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = v.childForceExpandHeight = false;
        var fit = rt.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return rt;
    }

    public static RectTransform Row(string name, RectTransform parent, float spacing, TextAnchor align)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing; h.childAlignment = align;
        h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
        return rt;
    }

    public static TMP_Text Label(string name, RectTransform parent, string text, float size, Color color, TMP_FontAsset font, FontStyles style)
    {
        var t = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(parent, false);
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = style;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        return t;
    }

    public static void Petal(UiTheme theme, RectTransform parent, float size)
    {
        var img = new GameObject("Petal", typeof(RectTransform)).AddComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.sprite = theme.petalFull; img.color = theme.sakura; img.preserveAspect = true; img.raycastTarget = false;
        var le = img.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = le.preferredHeight = size;
    }

    /// <summary>"Hold [Shift]  Boost" → metin ve tuş kapakları yan yana.</summary>
    public static RectTransform KeyLine(UiTheme theme, RectTransform parent, string line, float size, Color color, TextAnchor align)
    {
        RectTransform row = Row("Line", parent, 7f, align);
        int last = 0;
        foreach (Match m in KeyToken.Matches(line))
        {
            if (m.Index > last) Text(theme, row, line.Substring(last, m.Index - last), size, color);
            Keycap(theme, row, m.Groups[1].Value, size);
            last = m.Index + m.Length;
        }
        if (last < line.Length) Text(theme, row, line.Substring(last), size, color);
        return row;
    }

    static void Text(UiTheme theme, RectTransform row, string s, float size, Color color)
    {
        s = s.Trim();
        if (s.Length == 0) return;
        Label("Text", row, s, size, color, theme.bodyFont, FontStyles.Normal);
    }

    public static void Keycap(UiTheme theme, RectTransform row, string key, float size)
    {
        var cap = new GameObject("Key " + key, typeof(RectTransform)).AddComponent<Image>();
        cap.rectTransform.SetParent(row, false);
        cap.sprite = KeycapSprite(theme); cap.type = Image.Type.Sliced; cap.raycastTarget = false;
        var h = cap.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(11, 11, 3, 7);                 // alt kenar kalın: tuşun derinliği
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
        var le = cap.gameObject.AddComponent<LayoutElement>();
        le.minWidth = size * 1.6f; le.minHeight = size * 1.6f;
        TMP_Text label = Label("Label", cap.rectTransform, key, size * 0.78f, theme.ink, theme.bodyFont, FontStyles.Bold);
        label.alignment = TextAlignmentOptions.Center;
    }

    /// <summary>Yuvarlak köşeli tuş kapağı: mürekkep kenar, kâğıt yüz, altta derinlik. Tema başına bir kez üretilir.</summary>
    static Sprite KeycapSprite(UiTheme theme)
    {
        if (keycap != null && keycapTheme == theme) return keycap;
        const int S = 64, R = 14, B = 3, Depth = 6;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "TutorialKeycap" };
        Color ink = theme.ink, face = Color.Lerp(theme.paper, Color.white, 0.55f), side = Color.Lerp(theme.paper, theme.wood, 0.35f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float outer = RoundRect(x, y, 0, 0, S, S, R);
                float sideMask = RoundRect(x, y, B, B, S - B, S - B, R - B);
                float faceMask = RoundRect(x, y, B, B + Depth, S - B, S - B, R - B);
                Color c = Color.Lerp(Color.Lerp(ink, side, sideMask), face, faceMask);
                c.a = outer * 0.95f;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        keycap = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                               new Vector4(R + 2, R + Depth + 2, R + 2, R + 2));
        keycapTheme = theme;
        return keycap;
    }

    /// <summary>Kenarları yumuşatılmış yuvarlak dikdörtgen maskesi (piksel merkezinde).</summary>
    static float RoundRect(int px, int py, float x0, float y0, float x1, float y1, float r)
    {
        float x = px + 0.5f, y = py + 0.5f;
        float cx = Mathf.Clamp(x, x0 + r, x1 - r), cy = Mathf.Clamp(y, y0 + r, y1 - r);
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) - r;
        if (x < x0 || x > x1 || y < y0 || y > y1) return 0f;
        return Mathf.Clamp01(0.5f - d);
    }
}
