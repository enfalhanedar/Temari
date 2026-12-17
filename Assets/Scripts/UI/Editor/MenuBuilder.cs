using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static HudBuilder;

/// <summary>
/// Oyun içi menüleri (GameMenus.prefab) koddan kurar: pause, ayarlar ve hazır/kazanma/kaybetme ekranı.
/// Görsel dil HUD ile aynı: washi kâğıdı kart, Mincho başlıklar, Zen Maru gövde yazıları, mürekkep altı çizili
/// butonlar, vermilyon mühür. Temari > Setup HUD çağırır.
/// </summary>
static class MenuBuilder
{
    public static GameObject Build(UiTheme t, string path)
    {
        theme = t;
        var root = new GameObject("GameMenus", typeof(RectTransform));
        try
        {
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;                                 // HUD'un üstünde
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            SettingsView settings = BuildSettings(root.transform);
            BuildPause(root.transform, settings);
            BuildResult(root.transform);
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ------------------------------------------------------------------ ekranlar

    static void BuildPause(Transform root, SettingsView settings)
    {
        MenuPanel panel = Panel("Pause", root, out RectTransform card);
        Text("Title", card, "Paused", 52, theme.ink, FontStyles.Normal, TextAlignmentOptions.Center);
        Divider(card);
        InkButton resume = Button(card, "Resume");
        InkButton retry = Button(card, "Retry");
        InkButton settingsButton = Button(card, "Settings");
        InkButton mainMenu = Button(card, "Main Menu");
        Assign(panel, ("firstSelected", resume.gameObject));
        Assign(root.gameObject.AddComponent<PauseMenuView>(), ("panel", panel), ("resume", resume), ("retry", retry),
               ("settings", settingsButton), ("mainMenu", mainMenu), ("settingsView", settings));
    }

    internal static SettingsView BuildSettings(Transform root)
    {
        MenuPanel panel = Panel("Settings", root, out RectTransform card);
        Text("Title", card, "Settings", 52, theme.ink, FontStyles.Normal, TextAlignmentOptions.Center);
        Divider(card);
        Slider volume = SliderRow(card, "Volume", out TMP_Text volumeValue);
        Slider sensitivity = SliderRow(card, "Camera Sensitivity", out TMP_Text sensitivityValue);
        InkButton back = Button(card, "Back");
        Assign(panel, ("firstSelected", volume.gameObject));
        var view = root.gameObject.AddComponent<SettingsView>();
        Assign(view, ("panel", panel), ("volume", volume), ("volumeValue", volumeValue), ("sensitivity", sensitivity),
               ("sensitivityValue", sensitivityValue), ("back", back));
        return view;
    }

    static void BuildResult(Transform root)
    {
        MenuPanel panel = Panel("Result", root, out RectTransform card);
        TMP_Text title = Text("Title", card, "Order Served!", 54, theme.ink, FontStyles.Normal, TextAlignmentOptions.Center);
        TMP_Text subtitle = Text("Subtitle", card, "", 24, theme.inkFaded, FontStyles.Normal, TextAlignmentOptions.Center, body: true);
        subtitle.enableWordWrapping = true;
        subtitle.gameObject.AddComponent<LayoutElement>().preferredWidth = 480f;
        TMP_Text stats = Text("Stats", card, "", 26, theme.ink, FontStyles.Normal, TextAlignmentOptions.Center, body: true);
        Divider(card);
        InkButton primary = Button(card, "Continue");
        InkButton mainMenu = Button(card, "Main Menu");

        // "SERVED" mührü: kartın sağ üst köşesine, kâğıdın kenarından taşarak vurulur.
        RectTransform seal = Rect("Hanko", card, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-10f, -18f), new Vector2(150f, 150f));
        seal.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        CanvasGroup sealGroup = seal.gameObject.AddComponent<CanvasGroup>();
        Image sealImage = seal.gameObject.AddComponent<Image>(); sealImage.sprite = theme.seal; sealImage.color = theme.vermilion;
        TMP_Text sealText = Text("Text", seal, "SERVED", 30, theme.vermilion, FontStyles.Bold, TextAlignmentOptions.Center);
        sealText.enableAutoSizing = true; sealText.fontSizeMin = 14f; sealText.fontSizeMax = 30f;   // çerçeveden taşmaz
        Stretch(sealText.rectTransform, 26f);

        Assign(root.gameObject.AddComponent<EndScreenView>(), ("theme", theme), ("panel", panel), ("title", title),
               ("subtitle", subtitle), ("stats", stats), ("sealRoot", seal), ("sealGroup", sealGroup),
               ("primary", primary), ("mainMenu", mainMenu));
    }

    // ------------------------------------------------------------------ parçalar

    /// <summary>Tam ekran, hafif mürekkep karartmalı panel ve ortasında washi kâğıdı kart.</summary>
    internal static MenuPanel Panel(string name, Transform root, out RectTransform card)
    {
        RectTransform panel = Rect(name, root, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(panel, 0f);
        panel.gameObject.AddComponent<CanvasGroup>();
        Image dim = panel.gameObject.AddComponent<Image>();
        dim.color = new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.55f);      // arkadaki oyuna tıklanmasın

        card = Rect("Card", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(580f, 0f));
        Image paper = card.gameObject.AddComponent<Image>(); paper.sprite = theme.paperPanel; paper.type = Image.Type.Sliced;
        var shadow = card.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.08f, 0.05f, 0.03f, 0.35f); shadow.effectDistance = new Vector2(6f, -8f);
        var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(48, 48, 40, 44); layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false;
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var menu = panel.gameObject.AddComponent<MenuPanel>();
        Assign(menu, ("content", card));

        // Prefab'a kapalı kaydedilir: editörde sahnenin üstünde karartmalı paneller görünmesin.
        // MenuPanel.Show ilk açılışta kendini kurar (Init), bu yüzden Awake'in çalışmaması sorun değil.
        panel.GetComponent<CanvasGroup>().alpha = 0f;
        panel.gameObject.SetActive(false);
        return menu;
    }

    internal static void Divider(Transform card)
    {
        RectTransform divider = Rect("Divider", card, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Image line = divider.gameObject.AddComponent<Image>(); line.sprite = theme.brushStroke;
        line.color = new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.5f);
        divider.gameObject.AddComponent<LayoutElement>().preferredHeight = 12f;
    }

    /// <summary>Mürekkep altı çizili buton: üzerine gelince çizgi fırçayla çekilir.</summary>
    internal static InkButton Button(Transform card, string label)
    {
        RectTransform rt = Rect(label.Replace(" ", "") + "Button", card, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 58f;
        Image hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f);   // tıklama alanı
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = hit;

        TMP_Text text = Text("Label", rt, label, 32, theme.ink, FontStyles.Normal, TextAlignmentOptions.Center);
        Stretch(text.rectTransform, 0f);
        RectTransform lineRect = Rect("Underline", rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(240f, 12f));
        Image underline = lineRect.gameObject.AddComponent<Image>(); underline.sprite = theme.brushStroke;
        underline.color = new Color(theme.vermilion.r, theme.vermilion.g, theme.vermilion.b, 0.85f);
        underline.type = Image.Type.Filled; underline.fillMethod = Image.FillMethod.Horizontal;
        underline.fillOrigin = (int)Image.OriginHorizontal.Left; underline.fillAmount = 0f; underline.raycastTarget = false;

        var ink = rt.gameObject.AddComponent<InkButton>();
        Assign(ink, ("theme", theme), ("label", text), ("underline", underline));
        return ink;
    }

    /// <summary>Ad, fırça darbesi kaydırıcı (sakura tutamaçlı) ve değer.</summary>
    static Slider SliderRow(Transform card, string label, out TMP_Text value)
    {
        RectTransform row = Rect(label.Replace(" ", "") + "Row", card, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 16f; layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = false;
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;

        TMP_Text name = Text("Label", row, label, 24, theme.ink, FontStyles.Normal, TextAlignmentOptions.Left, body: true);
        name.gameObject.AddComponent<LayoutElement>().preferredWidth = 210f;

        RectTransform sliderRect = Rect("Slider", row, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        var sliderSize = sliderRect.gameObject.AddComponent<LayoutElement>(); sliderSize.preferredWidth = 190f; sliderSize.preferredHeight = 40f;
        RectTransform back = Rect("Background", sliderRect, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        back.anchorMin = new Vector2(0f, 0.25f); back.anchorMax = new Vector2(1f, 0.75f); back.offsetMin = back.offsetMax = Vector2.zero;
        Image backImage = back.gameObject.AddComponent<Image>(); backImage.sprite = theme.brushStroke;
        backImage.color = new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.25f);
        RectTransform fillArea = Rect("Fill Area", sliderRect, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        fillArea.anchorMin = new Vector2(0f, 0.25f); fillArea.anchorMax = new Vector2(1f, 0.75f); fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
        RectTransform fill = Rect("Fill", fillArea, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(fill, 0f);
        Image fillImage = fill.gameObject.AddComponent<Image>(); fillImage.sprite = theme.brushStroke; fillImage.color = theme.moss;
        RectTransform handleArea = Rect("Handle Slide Area", sliderRect, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(handleArea, 0f); handleArea.offsetMin = new Vector2(12f, 0f); handleArea.offsetMax = new Vector2(-12f, 0f);
        RectTransform handle = Rect("Handle", handleArea, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 0f));
        handle.anchorMin = new Vector2(0f, 0f); handle.anchorMax = new Vector2(0f, 1f);
        Image handleImage = handle.gameObject.AddComponent<Image>(); handleImage.sprite = theme.petalFull; handleImage.preserveAspect = true;

        var slider = sliderRect.gameObject.AddComponent<Slider>();
        slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        var colors = slider.colors; colors.highlightedColor = new Color(1f, 0.92f, 0.92f); colors.selectedColor = colors.highlightedColor; slider.colors = colors;

        value = Text("Value", row, "100%", 22, theme.inkFaded, FontStyles.Bold, TextAlignmentOptions.Right, body: true);
        value.gameObject.AddComponent<LayoutElement>().preferredWidth = 64f;
        return slider;
    }
}
