using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Challenge'da sol üstteki sipariş fişi: toplanan malzemeler ikon ve adetle (x2) görünür, eksikler gösterilmez
/// (Challenge'da zorunlu tarif yoktur). İlk malzemeyle yukarıdan iner, çeşit arttıkça uzar; tabak açılınca altına
/// teslim yazısı gelir. Yalnız OrderManager ve ChallengeManager olaylarını dinler. ChallengeHUD kurar.
/// </summary>
public class IngredientTicketView : MonoBehaviour
{
    class Cell
    {
        public RectTransform root;
        public CanvasGroup group;
        public TMP_Text count;
        public int amount;
        public Coroutine animation;
    }

    readonly Dictionary<Ingredient, Cell> cells = new Dictionary<Ingredient, Cell>();
    IngredientTicketSettings settings;
    ChallengeManager challenge;
    OrderManager order;
    UiSkin skin;
    RectTransform ticket, grid;
    TMP_Text serve;
    float height, slide;
    bool shown;

    /// <summary>Fiş bu oturumda hedef kartının yerini alıyor mu (ayar atanmış ve tarif zorunlu değil)?</summary>
    public static bool Replaces(ChallengeManager challenge) =>
        challenge != null && challenge.Settings != null && challenge.Settings.ingredientTicket != null
        && challenge.ResultSkin != null && challenge.Preset != null && !challenge.Preset.requireRecipe;

    public static void Create(RectTransform hud, ChallengeManager challenge)
    {
        if (!Replaces(challenge)) return;
        IngredientTicketSettings s = challenge.Settings.ingredientTicket;
        var topLeft = new Vector2(0f, 1f);
        RectTransform rt = ReverieUi.Rect("IngredientTicket", hud, topLeft, topLeft, s.position, new Vector2(s.width, s.headerHeight));
        rt.gameObject.AddComponent<IngredientTicketView>().Build(rt, s, challenge);
    }

    void Build(RectTransform rt, IngredientTicketSettings s, ChallengeManager manager)
    {
        ticket = rt; settings = s; challenge = manager; skin = manager.ResultSkin; order = OrderManager.Instance;

        Image paper = ReverieUi.Img("Paper", rt, s.paper, Color.white, Image.Type.Sliced);
        if (s.paper != null) paper.pixelsPerUnitMultiplier = s.paper.rect.width / s.width;
        ReverieUi.Stretch(paper.rectTransform);
        var shadow = paper.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.12f, 0.07f, 0.05f, 0.3f);
        shadow.effectDistance = new Vector2(3f, -4f);

        TMP_Text title = ReverieUi.Label(skin, "Title", rt, s.title.ToUpperInvariant(), 15f, skin.vermilion, false, TextAlignmentOptions.Center);
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 8f;
        Strip(title.rectTransform, 1f, 0f, 40f);

        var topCenter = new Vector2(0.5f, 1f);
        grid = ReverieUi.Rect("Ingredients", rt, topCenter, topCenter, new Vector2(0f, -s.headerHeight), new Vector2(s.width - 2f * s.sidePadding, 0f));
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = s.cellSize;
        layout.spacing = Vector2.one * s.cellSpacing;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = s.columns;

        serve = ReverieUi.Label(skin, "Serve", rt, s.serveText, 18f, skin.vermilion, false, TextAlignmentOptions.Center);
        serve.fontStyle = FontStyles.Bold;
        Strip(serve.rectTransform, 0f, s.bottomPadding - 4f, s.serveHeight);
        serve.gameObject.SetActive(false);

        height = TargetHeight();
        Place();
        if (order != null)
        {
            order.IngredientCollected += OnIngredient;
            order.IngredientRepeated += OnIngredient;
        }
        challenge.GoalsMet += OnGoalsMet;
    }

    /// <summary>Üst (1) ya da alt (0) kenara yaslı, fiş eninde yazı şeridi.</summary>
    static void Strip(RectTransform rt, float edge, float offset, float h)
    {
        rt.anchorMin = new Vector2(0f, edge); rt.anchorMax = new Vector2(1f, edge); rt.pivot = new Vector2(0.5f, edge);
        rt.anchoredPosition = new Vector2(0f, offset);
        rt.sizeDelta = new Vector2(0f, h);
    }

    void OnDestroy()
    {
        if (order != null)
        {
            order.IngredientCollected -= OnIngredient;
            order.IngredientRepeated -= OnIngredient;
        }
        if (challenge != null) challenge.GoalsMet -= OnGoalsMet;
    }

    void OnIngredient(Ingredient ingredient)
    {
        if (ingredient == null) return;
        shown = true;
        bool isNew = !cells.TryGetValue(ingredient, out Cell cell);
        if (isNew) cells[ingredient] = cell = AddCell(ingredient);
        cell.amount++;
        cell.count.text = "x" + cell.amount;
        if (cell.animation != null) StopCoroutine(cell.animation);
        cell.animation = StartCoroutine(isNew ? StampIn(cell) : Bump(cell));
    }

    void OnGoalsMet()
    {
        if (serve.gameObject.activeSelf) return;
        shown = true;
        serve.gameObject.SetActive(true);
        StartCoroutine(UiAnim.Punch(serve.transform, 1.08f, 0.35f));
    }

    Cell AddCell(Ingredient ingredient)
    {
        RectTransform slot = new GameObject(ingredient.name, typeof(RectTransform)).GetComponent<RectTransform>();
        slot.SetParent(grid, false);
        // Hücreyi ızgara yerleştirir; animasyon içteki kökte oynar.
        RectTransform root = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(slot, false);
        ReverieUi.Stretch(root);
        var cell = new Cell { root = root, group = root.gameObject.AddComponent<CanvasGroup>() };

        ChallengeIngredientScores table = challenge.Settings.ingredientScores;
        Sprite sprite = null;
        if (table != null) table.TryGetDisplay(ingredient, out sprite, out _);
        if (sprite == null) sprite = ingredient.icon;
        // İkonu olmayan malzeme kendi renginde bir daire olur.
        Image icon = ReverieUi.Img("Icon", root, sprite != null ? sprite : skin.mapDot, sprite != null ? Color.white : ingredient.color);
        var top = new Vector2(0.5f, 1f);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = top;
        icon.rectTransform.anchoredPosition = Vector2.zero;
        icon.rectTransform.sizeDelta = Vector2.one * settings.iconSize;

        cell.count = ReverieUi.Label(skin, "Count", root, "", settings.countFontSize, skin.ink, false, TextAlignmentOptions.Center);
        cell.count.fontStyle = FontStyles.Bold;
        Strip(cell.count.rectTransform, 0f, 0f, settings.cellSize.y - settings.iconSize + 2f);
        return cell;
    }

    IEnumerator StampIn(Cell cell)
    {
        cell.group.alpha = 0f;
        while (slide < 1f) yield return null;                       // önce kâğıt insin
        yield return UiAnim.Stamp(cell.root, cell.group, settings.stampSeconds, 0f);
        cell.animation = null;
    }

    IEnumerator Bump(Cell cell)
    {
        cell.group.alpha = 1f;
        cell.root.localRotation = Quaternion.identity;
        yield return UiAnim.Punch(cell.root, settings.punchScale, settings.punchSeconds);
        cell.animation = null;
    }

    float TargetHeight()
    {
        int rows = (cells.Count + settings.columns - 1) / settings.columns;
        float h = settings.headerHeight + settings.bottomPadding + rows * settings.cellSize.y + Mathf.Max(0, rows - 1) * settings.cellSpacing;
        return serve.gameObject.activeSelf ? h + settings.serveHeight : h;
    }

    void Update()
    {
        if (!shown) return;
        float target = TargetHeight();
        if (slide >= 1f && Mathf.Approximately(height, target)) return;
        slide = Mathf.MoveTowards(slide, 1f, Time.unscaledDeltaTime / settings.slideSeconds);
        height = slide < 1f ? target : Mathf.MoveTowards(height, target, settings.cellSize.y * Time.unscaledDeltaTime / settings.growSeconds);
        Place();
    }

    void Place()
    {
        ticket.sizeDelta = new Vector2(settings.width, height);
        float ease = 1f - Mathf.Pow(1f - slide, 3f);
        // Gizliyken fiş ekranın üstünde bekler (gölge payıyla).
        ticket.anchoredPosition = new Vector2(settings.position.x, Mathf.Lerp(height + 12f, settings.position.y, ease));
    }
}
