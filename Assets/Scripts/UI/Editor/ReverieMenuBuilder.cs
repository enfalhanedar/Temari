using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static HudBuilder;

/// <summary>
/// Sakura Reverie menü yapı taşları (editör): skin ve buton stilleri, ana menü kartı, buton ve satırlar.
/// Hem tam oyunun MainMenu.prefab'ı hem SE417 menüsü ve zorluk ekranı bunlarla kurulur
/// (Temari > UI > Sakura Reverie > Build Menu Foundation, ReverieMenusSetup).
/// Skin ve stil asset'leri yoksa oluşturulur; varsa değerleri korunur, yalnız üretilen görsellerin referansları yenilenir.
/// </summary>
static class ReverieMenuBuilder
{
    public const string SettingsFolder = "Assets/Settings/Ui/Reverie";
    public const string SkinPath = SettingsFolder + "/SakuraReverie.asset";
    const string ThemePath = "Assets/Settings/UiTheme.asset";

    internal static UiSkin skin;

    // ------------------------------------------------------------------ skin ve stiller

    public static UiSkin EnsureSkin()
    {
        ReverieArt.GenerateAll();
        HudSetupTool.EnsureFolder(SettingsFolder);
        var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
        HudBuilder.theme = theme;

        skin = AssetDatabase.LoadAssetAtPath<UiSkin>(SkinPath);
        if (skin == null)
        {
            skin = ScriptableObject.CreateInstance<UiSkin>();
            AssetDatabase.CreateAsset(skin, SkinPath);
        }
        if (theme != null)
        {
            if (skin.headingFont == null) skin.headingFont = theme.headingFont;
            if (skin.bodyFont == null) skin.bodyFont = theme.bodyFont;
            skin.brushStroke = theme.brushStroke;
            skin.seal = theme.seal;
            skin.blossom = theme.petalFull;
            skin.blossomEmpty = theme.petalEmpty;
        }
        skin.card = ReverieArt.Card; skin.paperGrain = ReverieArt.Grain; skin.innerCard = ReverieArt.InnerCard;
        skin.plaque = ReverieArt.Plaque; skin.ribbon = ReverieArt.Ribbon; skin.wave = ReverieArt.Wave; skin.cordBow = ReverieArt.CordBow;
        skin.iconPlay = ReverieArt.Play; skin.iconTorii = ReverieArt.Torii; skin.iconGear = ReverieArt.Gear; skin.iconDoor = ReverieArt.Door;
        skin.iconBack = ReverieArt.Back; skin.iconClock = ReverieArt.Clock; skin.iconCoin = ReverieArt.Coin; skin.iconFan = ReverieArt.Fan;
        skin.iconHelp = ReverieArt.Help; skin.iconClose = ReverieArt.Close; skin.iconLock = ReverieArt.Lock; skin.iconCheck = ReverieArt.Check;
        skin.iconBowl = ReverieArt.Bowl; skin.iconPlate = ReverieArt.Plate; skin.mapDot = ReverieArt.MapPath;
        skin.mapNode = ReverieArt.Disc; skin.mapRing = ReverieArt.Ring;

        Color ink = skin.ink, verm = skin.vermilion;
        Color creamText = new Color(0.995f, 0.95f, 0.87f);
        skin.primary = Style("Button_Primary", s =>
        {
            s.plate = new Color(0.94f, 0.94f, 0.94f); s.plateSelected = Color.white;
            s.label = creamText; s.labelSelected = Color.white; s.icon = creamText; s.iconSelected = Color.white;
            s.accentAlpha = 1f; s.selectedScale = 1.04f; s.selectedNudge = 6f;
        });
        skin.secondary = Style("Button_Secondary", s =>
        {
            s.plate = new Color(0.975f, 0.935f, 0.85f); s.plateSelected = new Color(1f, 0.97f, 0.92f);
            s.label = ink; s.labelSelected = verm; s.icon = ink; s.iconSelected = verm;
            s.accentAlpha = 0f; s.selectedScale = 1.03f; s.selectedNudge = 8f;
        });
        string[] names = { "Easy", "Normal", "Hard", "Impossible" };
        Color[] plates =
        {
            new Color(0.84f, 0.88f, 0.72f),    // matcha
            new Color(0.97f, 0.87f, 0.84f),    // sakura krem
            new Color(0.93f, 0.81f, 0.66f),    // kraft
            new Color(0.86f, 0.79f, 0.86f),    // soluk erik
        };
        if (skin.difficulty == null || skin.difficulty.Length != 4) skin.difficulty = new UiButtonStyle[4];
        for (int i = 0; i < 4; i++)
        {
            Color p = plates[i];
            skin.difficulty[i] = Style("Button_" + names[i], s =>
            {
                s.plate = p; s.plateSelected = Color.Lerp(p, Color.white, 0.35f);
                s.label = ink; s.labelSelected = verm; s.icon = Color.white; s.iconSelected = Color.white;
                s.accentAlpha = 0f; s.selectedScale = 1.035f; s.selectedNudge = 10f;
            });
        }
        EditorUtility.SetDirty(skin);
        AssetDatabase.SaveAssets();
        return skin;
    }

    /// <summary>Stil asset'i yoksa varsayılanlarla oluşturur; varsa olduğu gibi döner (elle ayar korunur).</summary>
    static UiButtonStyle Style(string name, System.Action<UiButtonStyle> defaults)
    {
        string path = $"{SettingsFolder}/{name}.asset";
        var s = AssetDatabase.LoadAssetAtPath<UiButtonStyle>(path);
        if (s != null) return s;
        s = ScriptableObject.CreateInstance<UiButtonStyle>();
        defaults(s);
        AssetDatabase.CreateAsset(s, path);
        return s;
    }

    // ------------------------------------------------------------------ parçalar

    internal static TMP_Text Label(string name, Transform parent, string text, float size, Color color, bool heading, TextAlignmentOptions align)
    {
        RectTransform rt = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = heading ? skin.headingFont : skin.bodyFont;
        if (font != null) tmp.font = font;
        tmp.text = text; tmp.fontSize = size; tmp.color = color; tmp.alignment = align;
        tmp.enableWordWrapping = false; tmp.raycastTarget = false;
        return tmp;
    }

    internal static Image Img(string name, Transform parent, Sprite sprite, Color color, Image.Type type = Image.Type.Simple)
    {
        RectTransform rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.color = color; img.type = type; img.raycastTarget = false;
        if (type == Image.Type.Simple) img.preserveAspect = true;
        return img;
    }

    static void Ignore(Component c) => c.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

    internal static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size, float angle = 0f)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>Washi kart: sliced kâğıt, üstünde lif dokusu ve altta seigaiha bandı.</summary>
    internal static RectTransform Paper(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform card = Rect(name, parent, anchor, new Vector2(anchor.x == 0f ? 0f : 0.5f, 0.5f), position, size);
        var img = card.gameObject.AddComponent<Image>();
        img.sprite = skin.card; img.type = Image.Type.Sliced; img.raycastTarget = true;

        Image grain = Img("Grain", card, skin.paperGrain, new Color(1f, 1f, 1f, 0.85f), Image.Type.Tiled);
        Stretch(grain.rectTransform, 24f);
        Ignore(grain);

        Image wave = Img("Seigaiha", card, skin.wave, new Color(skin.kraft.r * 0.8f, skin.kraft.g * 0.75f, skin.kraft.b * 0.7f, 0.32f), Image.Type.Tiled);
        RectTransform wr = wave.rectTransform;
        wr.anchorMin = new Vector2(0f, 0f); wr.anchorMax = new Vector2(1f, 0f); wr.pivot = new Vector2(0.5f, 0f);
        wr.offsetMin = new Vector2(30f, 28f); wr.offsetMax = new Vector2(-30f, 28f + 86f);
        wave.pixelsPerUnitMultiplier = 1.6f;
        Ignore(wave);
        return card;
    }

    internal static void Hanko(Transform card, Vector2 position, float size)
    {
        Image seal = Img("Hanko", card, skin.seal, skin.vermilion);
        Place(seal.rectTransform, new Vector2(1f, 1f), position, new Vector2(size, size), -8f);
        Ignore(seal);
        TMP_Text text = Label("Text", seal.transform, "手毬", size * 0.34f, skin.vermilion, true, TextAlignmentOptions.Center);
        text.fontStyle = FontStyles.Bold;
        text.enableAutoSizing = true; text.fontSizeMin = 12f; text.fontSizeMax = size * 0.34f;
        Stretch(text.rectTransform, size * 0.18f);
    }

    /// <summary>Kartın köşesine üç sakura çiçeği.</summary>
    internal static void Blossoms(Transform card, Vector2 anchor, Vector2 origin, float sign)
    {
        (Vector2 pos, float size, float angle, float alpha)[] flowers =
        {
            (new Vector2(0f, 0f), 66f, 12f, 1f),
            (new Vector2(52f, 14f), 42f, -24f, 0.95f),
            (new Vector2(22f, -48f), 34f, 40f, 0.9f),
        };
        RectTransform group = Rect("Blossoms", card, anchor, new Vector2(0.5f, 0.5f), origin, Vector2.zero);
        Ignore(group);
        foreach (var f in flowers)
        {
            Image img = Img("Blossom", group, skin.blossom, new Color(1f, 1f, 1f, f.alpha));
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(f.pos.x * sign, f.pos.y), new Vector2(f.size, f.size), f.angle);
        }
    }

    /// <summary>Fırça çizgisi (ortalanmış, sabit genişlik) bir layout satırında.</summary>
    internal static void Swoosh(Transform parent, float width, float height, Color color, float rowHeight)
    {
        RectTransform row = Rect("Swoosh", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = rowHeight;
        Image line = Img("Stroke", row, skin.brushStroke, color);
        line.preserveAspect = false;
        Place(line.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
    }

    internal static void Space(Transform parent, float height)
    {
        RectTransform rt = Rect("Space", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        rt.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
    }

    /// <summary>
    /// Stil kullanan InkButton: görünmez tıklama alanı + plaka (sliced) + ikon + yazı (+ isteğe bağlı süs).
    /// Plaka, sprite'ın gölge payı kadar butondan taşar; görünen gövde buton boyundadır.
    /// </summary>
    internal static InkButton Button(Transform parent, string label, UiButtonStyle style, Sprite icon, float height,
                                     float labelSize, bool ribbon = false, Sprite accent = null, Vector2? accentSize = null)
    {
        RectTransform rt = Rect(label.Replace(" ", "").Replace(":", "") + "Button", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        var le = rt.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = height; le.minHeight = height;
        Image hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = hit;

        Image plate = Img("Plate", rt, ribbon ? skin.ribbon : skin.plaque, style.plate, Image.Type.Sliced);
        Vector2 pad = ribbon ? new Vector2(14f, 24f) : new Vector2(10f, 12f);
        RectTransform pr = plate.rectTransform;
        pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one;
        pr.offsetMin = -pad; pr.offsetMax = pad;

        Image iconImg = null;
        if (icon != null)
        {
            iconImg = Img("Icon", pr, icon, style.icon);
            float s = height * 0.56f;
            Place(iconImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(pad.x + (ribbon ? 58f : 46f), 0f), new Vector2(s, s));
        }
        TMP_Text text = Label("Label", pr, label, labelSize, style.label, true, TextAlignmentOptions.MidlineLeft);
        RectTransform tr = text.rectTransform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        float left = pad.x + (icon != null ? (ribbon ? 104f : 88f) : 36f);
        tr.offsetMin = new Vector2(left, pad.y); tr.offsetMax = new Vector2(-pad.x - 30f, -pad.y);

        Graphic accentImg = null;
        if (accent != null)
        {
            Vector2 size = accentSize ?? new Vector2(36f, 36f);
            Image a = Img("Accent", pr, accent, new Color(1f, 1f, 1f, style.accentAlpha));
            Place(a.rectTransform, new Vector2(1f, 0.5f), new Vector2(-pad.x - size.x * 0.5f + (ribbon ? 22f : -8f), ribbon ? -6f : 0f), size, ribbon ? 8f : 0f);
            accentImg = a;
        }

        // InkButton'ın seçim animasyonunu süren altı çizgi: stil kullanan butonlarda görünmez.
        Image underline = Img("Underline", rt, skin.brushStroke, new Color(1f, 1f, 1f, 0f), Image.Type.Filled);
        underline.fillMethod = Image.FillMethod.Horizontal; underline.fillAmount = 0f;
        Place(underline.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(10f, 4f));

        var ink = rt.gameObject.AddComponent<InkButton>();
        Assign(ink, ("theme", HudBuilder.theme), ("label", text), ("underline", underline), ("style", style),
               ("plate", plate), ("icon", iconImg), ("accent", accentImg));
        return ink;
    }

    /// <summary>
    /// Ana menü kartı (sol tarafta): başlık, vermilyon fırça çizgisi, alt satır ve dikey buton listesi.
    /// Butonlar çağıran tarafından karta eklenir.
    /// </summary>
    internal static RectTransform MainCard(Transform holder, string tagline)
    {
        RectTransform card = Paper("Card", holder, new Vector2(0f, 0.5f), new Vector2(120f, 0f), new Vector2(600f, 0f));
        var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(72, 72, 56, 96); layout.spacing = 14f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false;
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_Text title = Label("Title", card, "Temari", 132f, skin.ink, true, TextAlignmentOptions.Center);
        title.characterSpacing = 2f;
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 150f;
        Swoosh(card, 300f, 18f, new Color(skin.vermilion.r, skin.vermilion.g, skin.vermilion.b, 0.85f), 16f);
        TMP_Text tag = Label("Tagline", card, tagline, 24f, skin.inkSoft, false, TextAlignmentOptions.Center);
        tag.characterSpacing = 6f;
        tag.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
        Space(card, 10f);

        Hanko(card, new Vector2(-34f, -34f), 120f);
        Blossoms(card, new Vector2(0f, 1f), new Vector2(26f, -18f), 1f);
        return card;
    }

    internal static InkButton PrimaryButton(Transform card, string label) =>
        Button(card, label, skin.primary, skin.iconPlay, 78f, 40f, ribbon: true, accent: skin.cordBow, accentSize: new Vector2(104f, 78f));

    internal static InkButton SecondaryButton(Transform card, string label, Sprite icon, float height = 72f, float size = 32f) =>
        Button(card, label, skin.secondary, icon, height, size, accent: skin.blossom, accentSize: new Vector2(34f, 34f));

    // ------------------------------------------------------------------ yardımcılar

    internal static void AssignArray(Object component, string field, IList<Object> values)
    {
        var so = new SerializedObject(component);
        SerializedProperty p = so.FindProperty(field);
        p.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void AssignString(Object component, string field, string value)
    {
        var so = new SerializedObject(component);
        so.FindProperty(field).stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
