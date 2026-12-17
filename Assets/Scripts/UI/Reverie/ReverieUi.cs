using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sakura Reverie parçalarının çalışma anı sürümü (Yardım paneli, dünya haritası düğümleri, oyun içi yeniden stil).
/// Editördeki ReverieMenuBuilder ile aynı görünüm: washi kart, lif dokusu, seigaiha bandı, etiket, ikon ve küçük butonlar.
/// </summary>
public static class ReverieUi
{
    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    public static TMP_Text Label(UiSkin skin, string name, Transform parent, string text, float size, Color color, bool heading,
                                 TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
    {
        var t = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(parent, false);
        TMP_FontAsset font = heading ? skin.headingFont : skin.bodyFont;
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.enableWordWrapping = false; t.raycastTarget = false;
        return t;
    }

    public static Image Img(string name, Transform parent, Sprite sprite, Color color, Image.Type type = Image.Type.Simple)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.sprite = sprite; img.color = color; img.type = type; img.raycastTarget = false;
        if (type == Image.Type.Simple) img.preserveAspect = true;
        return img;
    }

    public static LayoutElement Size(Component c, float w = -1f, float h = -1f, float flexW = -1f)
    {
        LayoutElement le = c.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        if (w >= 0f) { le.preferredWidth = w; le.minWidth = w; }
        if (h >= 0f) { le.preferredHeight = h; le.minHeight = h; }
        if (flexW >= 0f) le.flexibleWidth = flexW;
        return le;
    }

    public static void Ignore(Component c)
    {
        LayoutElement le = c.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
    }

    /// <summary>Washi kart dekoru (sliced kâğıt + lif + isteğe bağlı seigaiha bandı) verilen nesneye eklenir.</summary>
    public static Image Paper(UiSkin skin, RectTransform rt, bool wave, bool raycast = false)
    {
        var img = rt.GetComponent<Image>();
        if (img == null) img = rt.gameObject.AddComponent<Image>();
        img.sprite = skin.card; img.type = Image.Type.Sliced; img.color = Color.white; img.raycastTarget = raycast;
        if (skin.paperGrain != null)
        {
            Image grain = Img("Grain", rt, skin.paperGrain, new Color(1f, 1f, 1f, 0.55f), Image.Type.Tiled);
            Ignore(grain);
            Stretch(grain.rectTransform, 24f);
            grain.transform.SetAsFirstSibling();
        }
        if (wave && skin.wave != null)
        {
            Image w = Img("Seigaiha", rt, skin.wave, new Color(skin.kraft.r, skin.kraft.g, skin.kraft.b, 0.3f), Image.Type.Tiled);
            w.pixelsPerUnitMultiplier = 1.6f;
            Ignore(w);
            RectTransform wr = w.rectTransform;
            wr.anchorMin = new Vector2(0f, 0f); wr.anchorMax = new Vector2(1f, 0f); wr.pivot = new Vector2(0.5f, 0f);
            wr.offsetMin = new Vector2(26f, 22f); wr.offsetMax = new Vector2(-26f, 64f);
            w.transform.SetSiblingIndex(1);
        }
        return img;
    }

    public static VerticalLayoutGroup Column(GameObject go, RectOffset padding, float spacing, TextAnchor align = TextAnchor.UpperLeft)
    {
        var v = go.AddComponent<VerticalLayoutGroup>();
        v.padding = padding; v.spacing = spacing; v.childAlignment = align;
        v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = v.childForceExpandHeight = false;
        return v;
    }

    public static HorizontalLayoutGroup RowLayout(GameObject go, float spacing, TextAnchor align = TextAnchor.MiddleLeft)
    {
        var h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing; h.childAlignment = align;
        h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
        return h;
    }

    public static RectTransform Row(string name, Transform parent, float spacing, TextAnchor align = TextAnchor.MiddleLeft)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        RowLayout(rt.gameObject, spacing, align);
        return rt;
    }

    /// <summary>Fırça çizgisi ayraç.</summary>
    public static Image Swoosh(UiSkin skin, Transform parent, float width, float height, Color color)
    {
        Image s = Img("Swoosh", parent, skin.brushStroke, color);
        s.preserveAspect = false;
        Size(s, width, height);
        return s;
    }

    /// <summary>Küçük vermilyon bölüm başlığı (ör. "CONTROLS").</summary>
    public static TMP_Text SectionTitle(UiSkin skin, Transform parent, string text, float size = 14f)
    {
        TMP_Text t = Label(skin, "Section", parent, text.ToUpperInvariant(), size, skin.vermilion, false);
        t.fontStyle = FontStyles.Bold;
        t.characterSpacing = 7f;
        return t;
    }

    /// <summary>
    /// Yazılı buton: sliced plaka (ör. vermilyon kurdele ya da kâğıt plaka), isteğe bağlı ikon ve etiket.
    /// Fare üstüne gelince seçilir (klavye ile aynı görünüm).
    /// </summary>
    public static Button TextButton(UiSkin skin, string name, Transform parent, string text, Sprite plate, Color plateColor,
                                    Color labelColor, Vector2 size, Sprite icon = null, float fontSize = 26f)
    {
        RectTransform rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = plate; img.type = Image.Type.Sliced; img.color = plateColor;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.94f, 0.94f, 0.94f); cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.85f, 0.82f, 0.78f); cb.disabledColor = new Color(0.8f, 0.78f, 0.75f, 0.6f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        RectTransform row = Row("Content", rt, 12f, TextAnchor.MiddleCenter);
        Stretch(row);
        if (icon != null) Size(Img("Icon", row, icon, labelColor), fontSize, fontSize);
        TMP_Text label = Label(skin, "Label", row, text, fontSize, labelColor, true, TextAlignmentOptions.Center);
        SelectOnHover(b);
        return b;
    }

    /// <summary>Fare üstüne gelince EventSystem seçimini bu butona taşır.</summary>
    public static void SelectOnHover(Selectable s)
    {
        var trigger = s.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        var entry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ =>
        {
            if (s.IsInteractable() && UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(s.gameObject);
        });
        trigger.triggers.Add(entry);
    }

    /// <summary>
    /// Kare kâğıt plakalı ikon butonu (ör. Yardım "?", kapat "×"). Klavye gezintisi kapalı: Space/Enter onu tetiklemez.
    /// </summary>
    public static Button IconButton(UiSkin skin, string name, Transform parent, Sprite icon, float size, Color plate, Color iconColor)
    {
        RectTransform rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        var hit = rt.gameObject.AddComponent<Image>();
        hit.sprite = skin.plaque; hit.type = Image.Type.Sliced; hit.color = plate;
        hit.pixelsPerUnitMultiplier = 2.4f;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = hit;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1f, 0.96f, 0.9f); cb.pressedColor = new Color(0.92f, 0.86f, 0.78f);
        cb.selectedColor = Color.white; cb.fadeDuration = 0.08f;
        b.colors = cb;
        Image ic = Img("Icon", rt, icon, iconColor);
        Stretch(ic.rectTransform, size * 0.22f);
        return b;
    }
}
