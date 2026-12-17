using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Yardım: HUD'daki küçük "?" butonu (ya da F1) sağ üstte kompakt bir panel açar. Panel modal değildir:
/// oyun, süre, hareket ve fareyle bakış sürer; Time.timeScale'e ve öğretici ilerlemesine dokunulmaz.
/// İçerik öğretici verisinden gelir: genel hedef, kontroller (pause › Controls ile aynı liste) ve seçili ipuçları.
/// Fare oyun sırasında kilitli olduğundan butona Sol Alt basılıyken tıklanır (TemariCamera.AllowCursorHold);
/// F1 her zaman çalışır. Kapatma: F1, × ya da "?" butonu.
/// </summary>
public class HelpPanel : MonoBehaviour
{
    public bool IsOpen { get; private set; }
    public event Action<bool> Toggled;

    TutorialContent content;
    UiSkin skin;
    UiTheme theme;
    Func<string, string> fill;
    Func<string> objective;
    Func<string, bool> met;
    readonly System.Collections.Generic.List<(TutorialRequirement req, Image check, TMP_Text text)> reqRows =
        new System.Collections.Generic.List<(TutorialRequirement, Image, TMP_Text)>();
    TMP_Text noteText;

    RectTransform panel, buttonRoot;
    CanvasGroup panelGroup, buttonGroup;
    Image buttonPlate, buttonIcon;
    TMP_Text goalText;
    float alpha, refresh;
    bool visible = true;

    public void Build(RectTransform root, TutorialContent c, UiTheme t, UiSkin s, Func<string, string> fillTokens, Func<string> liveObjective,
                      Func<string, bool> requirementMet = null)
    {
        content = c; theme = t; skin = s; fill = fillTokens; objective = liveObjective; met = requirementMet;
        Canvas canvas = root.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
        BuildButton(root);
        BuildPanel(root);
    }

    /// <summary>Gizlenmesi gereken anlarda (giriş kartı, pause, sonuç ekranı) buton ve panel görünmez; açık/kapalı durumu korunur.</summary>
    public void SetVisible(bool value) => visible = value;

    public void Toggle() => SetOpen(!IsOpen);

    public void SetOpen(bool open)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        if (open) RefreshGoal();
        // Butona tıklanınca seçili kalmasın: Space/Enter oyunda zıplama ve onay olarak kalır.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        buttonPlate.color = open ? skin.vermilion : skin.cream;
        buttonIcon.color = open ? skin.cream : skin.vermilion;
        Toggled?.Invoke(open);
    }

    void Update()
    {
        float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, content.fadeSeconds);
        float target = IsOpen && visible ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, target, step);
        panelGroup.alpha = alpha;
        panelGroup.blocksRaycasts = alpha > 0.5f;
        float ease = 1f - (1f - alpha) * (1f - alpha);
        panel.anchoredPosition = content.helpPosition + new Vector2((1f - ease) * 24f, 0f);
        if (alpha <= 0f && panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
        else if (alpha > 0f && !panel.gameObject.activeSelf) panel.gameObject.SetActive(true);

        buttonGroup.alpha = Mathf.MoveTowards(buttonGroup.alpha, visible ? 1f : 0f, step);
        buttonGroup.blocksRaycasts = buttonGroup.interactable = visible;

        if (IsOpen && (refresh -= Time.unscaledDeltaTime) <= 0f) { refresh = 0.5f; RefreshGoal(); }
    }

    void RefreshGoal()
    {
        foreach (var r in reqRows)
        {
            bool ok = met != null && met(r.req.key);
            r.text.text = Fill(r.req.text);
            r.text.color = ok ? new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.75f) : skin.ink;
            r.check.sprite = ok ? skin.iconCheck : skin.blossomEmpty != null ? skin.blossomEmpty : skin.blossom;
            r.check.color = ok ? skin.matcha : skin.vermilion;
        }
        if (noteText != null) noteText.text = Fill(content.helpServeNote);
        if (goalText == null) return;
        string g = !string.IsNullOrEmpty(content.helpGoal) ? content.helpGoal : objective?.Invoke();
        if (g != null && fill != null) g = fill(g);
        goalText.text = string.IsNullOrEmpty(g) ? "" : g.Replace("\\n", "\n");
    }

    string Fill(string s) => string.IsNullOrEmpty(s) ? "" : (fill != null ? fill(s) : s).Replace("\\n", "\n");

    // ------------------------------------------------------------------ yapı

    void BuildButton(RectTransform root)
    {
        float size = 54f;
        Vector2 pos = content.helpPosition + new Vector2(-size * 0.5f, 18f + size * 0.5f);
        buttonRoot = ReverieUi.Rect("HelpButton", root, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
        buttonGroup = buttonRoot.gameObject.AddComponent<CanvasGroup>();
        Button b = ReverieUi.IconButton(skin, "Button", buttonRoot, skin.iconHelp, size, skin.cream, skin.vermilion);
        ReverieUi.Stretch((RectTransform)b.transform);
        buttonPlate = b.GetComponent<Image>();
        buttonIcon = b.transform.Find("Icon").GetComponent<Image>();
        b.onClick.AddListener(Toggle);

        // Kısayol: butonun solunda küçük tuş kapağı.
        RectTransform keys = ReverieUi.Rect("Shortcut", buttonRoot, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(60f, 30f));
        ReverieUi.RowLayout(keys.gameObject, 4f, TextAnchor.MiddleRight);
        TutorialUi.KeyLine(theme, keys, "[F1]", 14f, skin.cream, TextAnchor.MiddleRight);
    }

    void BuildPanel(RectTransform root)
    {
        float w = content.helpWidth;
        panel = ReverieUi.Rect("Help", root, new Vector2(1f, 1f), new Vector2(1f, 1f), content.helpPosition, new Vector2(w, 0f));
        ReverieUi.Paper(skin, panel, wave: false);
        ReverieUi.Column(panel.gameObject, new RectOffset(30, 30, 22, 24), 6f);
        panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
        panelGroup.alpha = 0f;
        float inner = w - 60f;

        // Başlık: ? mühür, "Help", kapat.
        RectTransform head = ReverieUi.Row("Header", panel, 12f);
        ReverieUi.Size(ReverieUi.Img("Icon", head, skin.iconHelp, skin.vermilion), 24f, 24f);
        ReverieUi.Size(ReverieUi.Label(skin, "Title", head, content.helpTitle, 28f, skin.ink, true), -1f, 36f, 1f);
        Button close = ReverieUi.IconButton(skin, "Close", head, skin.iconClose, 34f, skin.cream, skin.ink);
        ReverieUi.Size(close, 34f, 34f);
        close.onClick.AddListener(() => SetOpen(false));
        ReverieUi.Swoosh(skin, panel, inner, 8f, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.3f));

        // Üstte tam genişlikte teslim koşulları (canlı); yoksa genel hedef metni.
        bool reqs = content.helpRequirements != null && content.helpRequirements.Count > 0;
        if (reqs)
        {
            ReverieUi.SectionTitle(skin, panel, content.helpServeTitle, 13f);
            foreach (TutorialRequirement r in content.helpRequirements)
            {
                RectTransform row = ReverieUi.Row("Req " + r.key, panel, 10f);
                ReverieUi.Size(row, inner, 26f);
                Image check = ReverieUi.Img("Check", row, skin.iconCheck, skin.matcha);
                ReverieUi.Size(check, 18f, 18f);
                TMP_Text text = ReverieUi.Label(skin, "Text", row, "", 17f, skin.ink, false);
                ReverieUi.Size(text, -1f, -1f, 1f);
                reqRows.Add((r, check, text));
            }
            if (!string.IsNullOrEmpty(content.helpServeNote))
            {
                noteText = ReverieUi.Label(skin, "Note", panel, "", 15f, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.85f), false, TextAlignmentOptions.TopLeft);
                noteText.enableWordWrapping = true;
                ReverieUi.Size(noteText, inner);
            }
        }
        else
        {
            ReverieUi.SectionTitle(skin, panel, "Goal", 13f);
            goalText = ReverieUi.Label(skin, "Goal", panel, "", 16f, skin.ink, false, TextAlignmentOptions.TopLeft);
            goalText.enableWordWrapping = true;
            ReverieUi.Size(goalText, inner);
        }
        Gap(panel, 4f);

        // Altta iki sütun: kontroller ve ipuçları.
        RectTransform body = ReverieUi.Row("Body", panel, 22f, TextAnchor.UpperLeft);
        float col = (inner - 22f) * 0.5f;
        RectTransform left = Column("Left", body, col);
        RectTransform right = Column("Right", body, col);

        ReverieUi.SectionTitle(skin, left, content.controlsTitle, 13f);
        foreach (TutorialControl c in content.controls)
        {
            RectTransform row = ReverieUi.Row("Control " + c.action, left, 8f);
            ReverieUi.Size(row, col, 24f);
            RectTransform keys = ReverieUi.Row("Keys", row, 4f, TextAnchor.MiddleLeft);
            ReverieUi.Size(keys, col * 0.48f);
            TutorialUi.KeyLine(theme, keys, c.keys, 13f, skin.ink, TextAnchor.MiddleLeft);
            ReverieUi.Size(ReverieUi.Label(skin, "Action", row, c.action, 15f, skin.ink, false), -1f, -1f, 1f);
        }

        bool anyTip = false;
        if (content.helpHints != null)
            foreach (string id in content.helpHints)
            {
                TutorialHint h = content.Find(id);
                if (h == null) continue;
                if (!anyTip) { ReverieUi.SectionTitle(skin, right, "Good to know", 13f); anyTip = true; }
                RectTransform tip = new GameObject("Tip " + id, typeof(RectTransform)).GetComponent<RectTransform>();
                tip.SetParent(right, false);
                ReverieUi.Column(tip.gameObject, new RectOffset(0, 0, 0, 4), 1f);
                RectTransform tHead = ReverieUi.Row("Head", tip, 6f);
                ReverieUi.Size(ReverieUi.Img("Petal", tHead, skin.blossom, skin.sakura), 13f, 13f);
                TMP_Text title = ReverieUi.Label(skin, "Title", tHead, h.title, 16f, skin.ink, true);
                title.fontStyle = FontStyles.Bold;
                foreach (string line in h.text.Replace("\\n", "\n").Split('\n'))
                    TutorialUi.KeyLine(theme, tip, line, 14f, skin.ink, TextAnchor.MiddleLeft);
            }

        panel.gameObject.SetActive(false);
    }

    static RectTransform Column(string name, Transform parent, float width)
    {
        RectTransform rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        ReverieUi.Column(rt.gameObject, new RectOffset(0, 0, 0, 0), 6f);
        ReverieUi.Size(rt, width);
        return rt;
    }

    static void Gap(Transform parent, float h)
    {
        RectTransform g = new GameObject("Gap", typeof(RectTransform)).GetComponent<RectTransform>();
        g.SetParent(parent, false);
        ReverieUi.Size(g, -1f, h);
    }
}
