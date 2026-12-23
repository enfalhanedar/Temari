using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Adventure dünya haritası (Sakura Reverie, çalışma anında kurulur). Tam oyunun ana menüsünde Play bunu açar
/// (MainMenuView.worldMap atanmışsa). Bölümler AdventureMap'ten gelir: yolla bağlı düğümler, açık / bitmiş / kilitli
/// durumları, sağda seçili bölümün kartı ve Play/Replay, altta Back (Esc de geri döner).
/// Harita illüstrasyonu gelene kadar kâğıt ve seigaiha ile geçici bir harita çizilir.
/// </summary>
public class WorldMapView : MonoBehaviour
{
    class Node
    {
        public AdventureChapter chapter;
        public Button button;
        public RectTransform rect;
        public Image disc, ring, icon, badge, badgeIcon;
        public TMP_Text label, title;
        public bool unlocked, cleared;
    }

    AdventureMap map;
    UiSkin skin;
    Action onBack;
    CanvasGroup group;
    RectTransform mapArea, pathRoot;
    readonly List<Node> nodes = new List<Node>();
    int selected = -1;
    float alpha;
    bool open;

    TMP_Text dLabel, dTitle, dSubtitle, dDescription, dStatus;
    Image dIcon, dSeal;
    Button play, back;
    TMP_Text playLabel;

    public bool IsOpen => open;

    /// <summary>Haritayı verilen canvas'ın altına kurar (kapalı başlar).</summary>
    public static WorldMapView Create(Transform canvasRoot, AdventureMap map, UiSkin skin)
    {
        RectTransform root = ReverieUi.Rect("WorldMap", canvasRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ReverieUi.Stretch(root);
        var view = root.gameObject.AddComponent<WorldMapView>();
        view.map = map;
        view.skin = skin;
        view.Build(root);
        root.gameObject.SetActive(false);
        return view;
    }

    public void Open(Action onBackPressed)
    {
        onBack = onBackPressed;
        open = true;
        gameObject.SetActive(true);
        Refresh();
        int start = 0;
        for (int i = 0; i < nodes.Count; i++)
            if (nodes[i].unlocked && !nodes[i].cleared) { start = i; break; }
            else if (nodes[i].unlocked) start = i;
        Select(start);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(nodes.Count > 0 ? nodes[start].button.gameObject : back.gameObject);
    }

    public void Close()
    {
        if (!open) return;
        open = false;
        Action callback = onBack;
        onBack = null;
        callback?.Invoke();
    }

    void Update()
    {
        alpha = Mathf.MoveTowards(alpha, open ? 1f : 0f, Time.unscaledDeltaTime / map.fadeSeconds);
        group.alpha = alpha;
        group.blocksRaycasts = group.interactable = open;
        transform.localScale = Vector3.one * Mathf.Lerp(0.985f, 1f, alpha);
        if (!open && alpha <= 0f) { gameObject.SetActive(false); return; }
        if (!open) return;

        if (TemariInput.PausePressed) { Close(); return; }
        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        for (int i = 0; i < nodes.Count; i++)
            if (nodes[i].button.gameObject == current && i != selected) Select(i);

        // Açık ama bitmemiş bölümün halkası yavaşça nefes alır; seçili düğüm biraz büyür.
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * map.pulseSpeed * Mathf.PI * 2f);
        for (int i = 0; i < nodes.Count; i++)
        {
            Node n = nodes[i];
            float target = i == selected ? 1.08f : 1f;
            n.rect.localScale = Vector3.one * Mathf.Lerp(n.rect.localScale.x, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
            if (n.unlocked && !n.cleared)
            {
                n.ring.rectTransform.localScale = Vector3.one * (1.04f + 0.06f * pulse);
                Color c = skin.vermilion; c.a = 0.55f + 0.45f * pulse;
                n.ring.color = c;
            }
        }
    }

    // ------------------------------------------------------------------ durum

    void Refresh()
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            Node n = nodes[i];
            n.unlocked = map.IsUnlocked(i);
            n.cleared = AdventureProgress.IsCleared(n.chapter.scene);
            Color muted = new Color(0.84f, 0.8f, 0.74f);
            n.disc.color = n.unlocked ? skin.cream : muted;
            n.ring.rectTransform.localScale = Vector3.one;
            n.ring.color = n.cleared ? new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.55f)
                         : n.unlocked ? skin.vermilion : new Color(skin.kraft.r, skin.kraft.g, skin.kraft.b, 0.8f);
            n.icon.color = n.unlocked ? (n.cleared ? skin.ink : skin.vermilion) : new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.28f);
            n.title.color = n.unlocked ? skin.ink : skin.inkSoft;
            n.label.color = n.unlocked ? skin.vermilion : skin.inkSoft;
            n.badge.gameObject.SetActive(n.cleared || !n.unlocked);
            n.badge.color = n.cleared ? skin.vermilion : new Color(0.55f, 0.5f, 0.45f);
            n.badgeIcon.sprite = n.cleared ? skin.iconCheck : skin.iconLock;
        }
        BuildPath();
    }

    void Select(int index)
    {
        if (index < 0 || index >= nodes.Count) return;
        selected = index;
        Node n = nodes[index];
        AdventureChapter c = n.chapter;
        dLabel.text = c.chapterLabel.ToUpperInvariant();
        dTitle.text = c.title;
        dSubtitle.text = c.subtitle;
        dDescription.text = c.description;
        dIcon.sprite = c.icon != null ? c.icon : skin.iconBowl;
        dIcon.color = n.unlocked ? skin.vermilion : new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.3f);
        dSeal.gameObject.SetActive(n.cleared);
        if (n.cleared) dStatus.text = "Cleared  ·  Replay anytime";
        else if (n.unlocked) dStatus.text = "Ready to play";
        else dStatus.text = $"Locked  ·  Clear {map.RequirementTitle(index)} to unlock";
        dStatus.color = n.unlocked ? (n.cleared ? skin.matcha : skin.vermilion) : skin.inkSoft;
        play.interactable = n.unlocked;
        playLabel.text = !n.unlocked ? "Locked" : n.cleared ? "Replay" : "Play";
    }

    void PlaySelected()
    {
        if (selected < 0 || !nodes[selected].unlocked) return;
        string scene = nodes[selected].chapter.scene;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogWarning($"WorldMapView: '{scene}' Build Settings'te yok.", this);
            return;
        }
        group.interactable = false;
        SceneFader.Load(scene);
    }

    // ------------------------------------------------------------------ yapı

    void Build(RectTransform root)
    {
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        Image dim = gameObject.AddComponent<Image>();
        dim.color = new Color(0.12f, 0.08f, 0.06f, 0.34f);

        RectTransform sheet = ReverieUi.Rect("Sheet", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1560f, 880f));
        ReverieUi.Paper(skin, sheet, wave: false, raycast: true);

        // Başlık.
        TMP_Text title = ReverieUi.Label(skin, "Title", sheet, map.title, 58f, skin.ink, true);
        Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -54f), new Vector2(700f, 70f));
        TMP_Text sub = ReverieUi.Label(skin, "Subtitle", sheet, map.subtitle, 20f, skin.inkSoft, false);
        Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -122f), new Vector2(700f, 30f));
        Image swoosh = ReverieUi.Img("Swoosh", sheet, skin.brushStroke, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.3f));
        swoosh.preserveAspect = false;
        Place(swoosh.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -152f), new Vector2(380f, 10f));
        if (skin.seal != null)
        {
            // Ana menüdeki hanko ile aynı: vermilyon mühür çerçevesi ve 手毬.
            Image hanko = ReverieUi.Img("Hanko", sheet, skin.seal, skin.vermilion);
            Place(hanko.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-82f, -78f), new Vector2(104f, 104f));
            hanko.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            TMP_Text kanji = ReverieUi.Label(skin, "Text", hanko.transform, "手毬", 35f, skin.vermilion, true, TextAlignmentOptions.Center);
            kanji.fontStyle = FontStyles.Bold;
            kanji.enableAutoSizing = true; kanji.fontSizeMin = 12f; kanji.fontSizeMax = 35f;
            ReverieUi.Stretch(kanji.rectTransform, 19f);
        }

        BuildMap(sheet);
        BuildDetail(sheet);

        back = ReverieUi.TextButton(skin, "Back", sheet, "Back", skin.plaque, new Color(0.975f, 0.935f, 0.85f), skin.ink,
                                    new Vector2(220f, 64f), skin.iconBack, 24f);
        Place((RectTransform)back.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f, 44f), new Vector2(220f, 64f));
        back.onClick.AddListener(Close);
    }

    void BuildMap(RectTransform sheet)
    {
        // Harita alanı: illüstrasyon varsa o, yoksa kraft tonlu iç kâğıt + deniz (seigaiha) + dağınık çiçekler.
        mapArea = ReverieUi.Rect("Map", sheet, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -182f), new Vector2(940f, 576f));
        Image parchment = mapArea.gameObject.AddComponent<Image>();
        parchment.sprite = skin.innerCard; parchment.type = Image.Type.Sliced;
        parchment.color = new Color(0.96f, 0.9f, 0.8f);
        if (map.backdrop != null)
        {
            Image art = ReverieUi.Img("Illustration", mapArea, map.backdrop, Color.white);
            art.preserveAspect = false;
            ReverieUi.Stretch(art.rectTransform, 14f);
        }
        else
        {
            if (skin.wave != null)
            {
                Image sea = ReverieUi.Img("Sea", mapArea, skin.wave, new Color(0.45f, 0.58f, 0.62f, 0.28f), Image.Type.Tiled);
                sea.pixelsPerUnitMultiplier = 1.3f;
                RectTransform sr = sea.rectTransform;
                sr.anchorMin = new Vector2(0f, 0f); sr.anchorMax = new Vector2(1f, 0f); sr.pivot = new Vector2(0.5f, 0f);
                sr.offsetMin = new Vector2(16f, 16f); sr.offsetMax = new Vector2(-16f, 96f);
            }
            Vector2[] petals = { new Vector2(0.08f, 0.86f), new Vector2(0.15f, 0.78f), new Vector2(0.9f, 0.88f), new Vector2(0.84f, 0.3f), new Vector2(0.48f, 0.9f), new Vector2(0.56f, 0.24f) };
            for (int i = 0; i < petals.Length; i++)
            {
                Image p = ReverieUi.Img("Blossom", mapArea, skin.blossom, new Color(skin.sakura.r, skin.sakura.g, skin.sakura.b, 0.45f));
                float s = 26f + 10f * (i % 3);
                Place(p.rectTransform, petals[i], new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s));
                p.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 37f);
            }
        }
        pathRoot = ReverieUi.Rect("Path", mapArea, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        ReverieUi.Stretch(pathRoot);

        for (int i = 0; i < map.chapters.Count; i++) nodes.Add(BuildNode(map.chapters[i]));
        BuildLegend();
    }

    Node BuildNode(AdventureChapter c)
    {
        var n = new Node { chapter = c };
        n.rect = ReverieUi.Rect("Chapter " + c.scene, mapArea, c.mapPosition, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132f, 132f));
        n.disc = n.rect.gameObject.AddComponent<Image>();
        n.disc.sprite = skin.mapNode;
        n.button = n.rect.gameObject.AddComponent<Button>();
        n.button.targetGraphic = n.disc;
        ColorBlock cb = n.button.colors;
        cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.9f, 0.86f, 0.8f);
        n.button.colors = cb;
        // Düğümlerde "üstüne gelince seç" yok: seçim bölüm kartını değiştirir. Fare Play'e giderken başka bir düğümün
        // üstünden geçince kart o bölüme geçiyordu (açıksa yanlış bölüm yükleniyor, kilitliyse Play "Locked" olup
        // tıklanmıyordu). Fare tıklayarak, klavye ok tuşlarıyla seçer (Update EventSystem seçimini izler).
        n.button.onClick.AddListener(() =>
        {
            int i = nodes.IndexOf(n);
            Select(i);
            if (n.unlocked && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(play.gameObject);
        });

        n.ring = ReverieUi.Img("Ring", n.rect, skin.mapRing, skin.vermilion);
        ReverieUi.Stretch(n.ring.rectTransform, -8f);
        n.icon = ReverieUi.Img("Icon", n.rect, c.icon != null ? c.icon : skin.iconBowl, skin.vermilion);
        ReverieUi.Stretch(n.icon.rectTransform, 32f);

        n.badge = ReverieUi.Img("Badge", n.rect, skin.mapNode, skin.vermilion);
        Place(n.badge.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-14f, -14f), new Vector2(46f, 46f));
        n.badgeIcon = ReverieUi.Img("Glyph", n.badge.rectTransform, skin.iconCheck, skin.cream);
        ReverieUi.Stretch(n.badgeIcon.rectTransform, 10f);

        n.label = ReverieUi.Label(skin, "Label", n.rect, c.chapterLabel.ToUpperInvariant(), 13f, skin.vermilion, false, TextAlignmentOptions.Center);
        n.label.fontStyle = FontStyles.Bold;
        n.label.characterSpacing = 6f;
        Place(n.label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(300f, 20f));
        n.title = ReverieUi.Label(skin, "Title", n.rect, c.title, 26f, skin.ink, true, TextAlignmentOptions.Center);
        Place(n.title.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(320f, 36f));
        return n;
    }

    /// <summary>Bölümler arası noktalı yol (hafif kavisli); bitmiş bölümden çıkan yol vermilyon.</summary>
    void BuildPath()
    {
        for (int i = pathRoot.childCount - 1; i >= 0; i--) Destroy(pathRoot.GetChild(i).gameObject);
        Vector2 size = mapArea.rect.size;
        for (int i = 1; i < nodes.Count; i++)
        {
            Vector2 a = Vector2.Scale(nodes[i - 1].chapter.mapPosition, size);
            Vector2 b = Vector2.Scale(nodes[i].chapter.mapPosition, size);
            Vector2 mid = (a + b) * 0.5f + Vector2.Perpendicular((b - a).normalized) * (i % 2 == 0 ? -1f : 1f) * Vector2.Distance(a, b) * 0.18f;
            float length = Vector2.Distance(a, mid) + Vector2.Distance(mid, b);
            int count = Mathf.Max(2, Mathf.RoundToInt(length / map.pathDotSpacing));
            bool lit = nodes[i - 1].cleared;
            Color color = lit ? new Color(skin.vermilion.r, skin.vermilion.g, skin.vermilion.b, 0.85f)
                              : new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.3f);
            for (int k = 0; k <= count; k++)
            {
                float t = k / (float)count;
                Vector2 p = (1f - t) * (1f - t) * a + 2f * (1f - t) * t * mid + t * t * b;
                if (Vector2.Distance(p, a) < 82f || Vector2.Distance(p, b) < 82f) continue;   // düğümlerin altında kalmasın
                Image dot = ReverieUi.Img("Dot", pathRoot, skin.mapDot, color);
                Place(dot.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), p, new Vector2(12f, 12f));
            }
        }
    }

    void BuildLegend()
    {
        RectTransform legend = ReverieUi.Row("Legend", mapArea, 22f, TextAnchor.MiddleRight);
        Place(legend, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -22f), new Vector2(520f, 30f));
        Key(legend, skin.mapRing, skin.vermilion, null, "Available");
        Key(legend, skin.mapNode, skin.vermilion, skin.iconCheck, "Cleared");
        Key(legend, skin.mapNode, new Color(0.55f, 0.5f, 0.45f), skin.iconLock, "Locked");
    }

    void Key(RectTransform parent, Sprite disc, Color color, Sprite glyph, string text)
    {
        RectTransform row = ReverieUi.Row(text, parent, 8f);
        Image d = ReverieUi.Img("Disc", row, disc, color);
        ReverieUi.Size(d, 22f, 22f);
        if (glyph != null)
        {
            Image g = ReverieUi.Img("Glyph", d.rectTransform, glyph, skin.cream);
            ReverieUi.Stretch(g.rectTransform, 5f);
        }
        ReverieUi.Label(skin, "Text", row, text, 15f, skin.inkSoft, false);
    }

    void BuildDetail(RectTransform sheet)
    {
        RectTransform card = ReverieUi.Rect("Chapter", sheet, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-84f, -182f), new Vector2(440f, 576f));
        Image bg = card.gameObject.AddComponent<Image>();
        bg.sprite = skin.innerCard; bg.type = Image.Type.Sliced; bg.color = Color.white;

        dIcon = ReverieUi.Img("Icon", card, skin.iconBowl, skin.vermilion);
        Place(dIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -44f), new Vector2(64f, 64f));
        dSeal = ReverieUi.Img("Cleared", card, skin.mapNode, skin.vermilion);
        Place(dSeal.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-64f, -76f), new Vector2(64f, 64f));
        dSeal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -10f);
        Image check = ReverieUi.Img("Glyph", dSeal.rectTransform, skin.iconCheck, skin.cream);
        ReverieUi.Stretch(check.rectTransform, 14f);

        dLabel = ReverieUi.Label(skin, "Label", card, "", 14f, skin.vermilion, false);
        dLabel.fontStyle = FontStyles.Bold; dLabel.characterSpacing = 7f;
        Place(dLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -128f), new Vector2(360f, 22f));
        dTitle = ReverieUi.Label(skin, "Title", card, "", 38f, skin.ink, true);
        dTitle.enableWordWrapping = true;
        Place(dTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -154f), new Vector2(360f, 52f));
        dSubtitle = ReverieUi.Label(skin, "Subtitle", card, "", 18f, skin.inkSoft, false, TextAlignmentOptions.TopLeft);
        dSubtitle.enableWordWrapping = true;
        Place(dSubtitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -212f), new Vector2(356f, 28f));
        Image line = ReverieUi.Img("Swoosh", card, skin.brushStroke, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.25f));
        line.preserveAspect = false;
        Place(line.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -248f), new Vector2(300f, 8f));
        dDescription = ReverieUi.Label(skin, "Description", card, "", 19f, skin.ink, false, TextAlignmentOptions.TopLeft);
        dDescription.enableWordWrapping = true;
        dDescription.lineSpacing = 6f;
        Place(dDescription.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -270f), new Vector2(356f, 150f));
        dStatus = ReverieUi.Label(skin, "Status", card, "", 16f, skin.vermilion, false);
        dStatus.fontStyle = FontStyles.Bold;
        dStatus.enableWordWrapping = true;
        Place(dStatus.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(44f, 122f), new Vector2(356f, 44f));

        play = ReverieUi.TextButton(skin, "Play", card, "Play", skin.ribbon, Color.white, skin.cream, new Vector2(352f, 78f), skin.iconPlay, 30f);
        Place((RectTransform)play.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(352f, 78f));
        playLabel = play.transform.Find("Content/Label").GetComponent<TMP_Text>();
        play.onClick.AddListener(PlaySelected);
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}
