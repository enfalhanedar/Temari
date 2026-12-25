using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Challenge sonuç ekranının görsel özeti (yalnız arena; ChallengeResults ekler, Adventure sonuç ekranı değişmez).
/// Ortak sonuç kartının (EndScreenView) alt yazısının altına çalışma anında kurulur ve yalnız Won/Lost'ta görünür:
/// - Büyük son skor (sayarak yükselir) ve küçük kişisel en iyi satırı; yeni rekorda altın "NEW RECORD" mührü.
/// - Hedef çubuğu (skor / hedef).
/// - İkonlu puan dökümü: hazineler, malzemeler, (tam set), süre, kalpler.
/// - Toplama sayaçları (ikon, sayı ve ince çubuk).
/// Skor ve rekor değerleri ChallengeManager'dan okunur; hesap değişmez (ChallengeScoring). Mevcut Reverie skin
/// sprite'ları kullanılır. "ShowcaseSlot" ileride tamamlanan suşinin gösterileceği yer için ayrılmıştır (şimdilik kapalı).
/// </summary>
public class ChallengeResultsPanel : MonoBehaviour
{
    // Yerleşim ve zamanlama (yalnız görsel).
    const float CardWidth = 660f;
    const float DimAlpha = 0.45f;
    const float CountSeconds = 1.15f;
    const float CountDelay = 0.3f;
    const float ChipWidth = 106f;   // döküm kalemleri kartın iç genişliğine sığar
    const float BarWidth = 440f;
    const float CardSpacing = 6f;
    const int CardBottomPadding = 32;
    const float ButtonRowHeight = 50f;

    ChallengeManager challenge;
    UiSkin skin;
    GameManager game;
    RectTransform card, root;
    ResultPhotoStamp photo;

    TMP_Text scoreText, scoreCaption, bestText, goalLeft, goalRight;
    RectTransform barFill;
    Image barFillImage;
    RectTransform chipRow, counterRow;
    RectTransform recordSeal;
    CanvasGroup recordGroup;
    Coroutine running;

    public void Bind(ChallengeManager manager, EndScreenView end)
    {
        challenge = manager;
        skin = manager != null ? manager.ResultSkin : null;
        game = GameManager.Instance;
        card = end != null && end.Seal != null ? end.Seal.parent as RectTransform : null;
        if (skin == null || card == null || game == null) { enabled = false; return; }
        Build();
        root.gameObject.SetActive(false);
        game.StateChanged += OnStateChanged;
    }

    void OnDestroy()
    {
        if (game != null) game.StateChanged -= OnStateChanged;
    }

    void OnStateChanged(GameState state)
    {
        bool show = state == GameState.Won || state == GameState.Lost;
        root.gameObject.SetActive(show);
        if (running != null) { StopCoroutine(running); running = null; }
        // ChallengeManager.Describe (EndScreenView) teslim bonusunu ve rekoru aynı olayda işler; bir kare sonra okunur.
        if (show) running = StartCoroutine(Present(state == GameState.Won));
    }

    // ------------------------------------------------------------------ gösterim

    IEnumerator Present(bool won)
    {
        Fill(won, 0);
        yield return null;
        Fill(won, 0);
        if (photo != null && photo.Capture(FindTemari(), challenge.Preset.displayName.ToUpperInvariant())) StartCoroutine(photo.Reveal());
        for (float t = 0f; t < CountDelay; t += Time.unscaledDeltaTime) yield return null;
        int target = challenge.Score;
        for (float t = 0f; t < CountSeconds; t += Time.unscaledDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / CountSeconds), 3f);
            ShowScore(Mathf.RoundToInt(target * k));
            yield return null;
        }
        ShowScore(target);
        if (won && challenge.IsNewRecord) yield return StampRecord();
        running = null;
    }

    void Fill(bool won, int shownScore)
    {
        ChallengeDifficultyPreset p = challenge.Preset;
        scoreCaption.text = won ? "FINAL SCORE" : "SCORE";
        bestText.text = BestLine(won);
        bestText.gameObject.SetActive(bestText.text.Length > 0);
        goalLeft.text = "GOAL";
        recordSeal.gameObject.SetActive(false);

        Clear(chipRow);
        if (challenge.TreasurePoints > 0) Chip(skin.iconCoin, skin.gold, challenge.TreasurePoints, "Kin-Temari");
        Chip(skin.iconBowl, skin.vermilion, challenge.IngredientPoints, "Ingredients");
        if (won)
        {
            Chip(skin.iconClock, skin.ink, challenge.DeliveryTimePoints, "Time");
            Chip(skin.blossom, skin.sakura, challenge.DeliveryHeartPoints, "Hearts");
        }

        Clear(counterRow);
        // Tarif sayacı yalnız tarif isteyen preset'te (skorla kazanılan Challenge'da malzemeler tariften bağımsızdır).
        if (!won && challenge.Preset.requireRecipe) Counter(skin.iconBowl, skin.vermilion, "Order", challenge.IngredientsCollected, challenge.IngredientsTotal);
        Counter(skin.iconFan, skin.matcha, "Ingredient types", challenge.IngredientTypesCollected, challenge.IngredientTypesTotal);
        Counter(skin.iconBowl, skin.vermilion, "Ingredients", challenge.IngredientPickupsCollected, 0);
        if (challenge.CollectiblesTotal > 0) Counter(skin.iconCoin, skin.gold, "Kin-Temari", challenge.CollectiblesFound, challenge.CollectiblesTotal);

        ShowScore(shownScore);
    }

    /// <summary>
    /// Skor sayacı tüm skoru (teslim bonusu dahil) sayar; hedef çubuğu ise servis öncesi skoru gösterir: hedef, tabağı
    /// açan skordur, teslim bonusu ona sayılmaz. Çubuk sayaçla birlikte dolar ve servis öncesi skorda durur.
    /// </summary>
    void ShowScore(int shown)
    {
        int goal = challenge.Preset.targetScore;
        int preService = challenge.Score - challenge.DeliveryBonus;
        scoreText.text = shown.ToString();
        int progress = Mathf.Min(shown, preService);
        float frac = goal > 0 ? Mathf.Clamp01(progress / (float)goal) : 1f;
        barFill.anchorMax = new Vector2(frac, 1f);
        bool met = goal <= 0 || progress >= goal;
        barFillImage.color = met ? skin.matcha : skin.vermilion;
        goalRight.text = met ? $"{progress} / {goal} pts  reached" : $"{progress} / {goal} pts";
        goalRight.color = met ? skin.matcha : skin.inkSoft;
    }

    string BestLine(bool won)
    {
        string name = challenge.Preset.displayName;
        if (won && challenge.IsNewRecord)
            return challenge.HasPersonalBest ? $"Previous best  {challenge.PersonalBest}" : $"First clear on {name}";
        if (challenge.HasPersonalBest) return $"Best on {name}  {challenge.PersonalBest}";
        return won ? "" : $"No {name} clear yet";
    }

    IEnumerator StampRecord()
    {
        recordSeal.gameObject.SetActive(true);
        const float seconds = 0.34f, angle = -12f;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / seconds);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            recordSeal.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, ease);
            recordSeal.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(angle - 8f, angle, ease));
            recordGroup.alpha = Mathf.Clamp01(k * 3f);
            yield return null;
        }
        recordSeal.localScale = Vector3.one;
        recordSeal.localRotation = Quaternion.Euler(0f, 0f, angle);
        recordGroup.alpha = 1f;
    }

    // ------------------------------------------------------------------ yapı

    static Transform FindTemari()
    {
        var temari = FindObjectOfType<TemariController>();
        return temari != null ? temari.transform : null;
    }

    void Build()
    {
        // Daha ferah kart (yalnız Challenge; Adventure sonuç kartı aynı prefab'dan ama bu bileşen orada yok).
        card.sizeDelta = new Vector2(CardWidth, card.sizeDelta.y);
        // Kart prefab'daki gibi ortada durur; süslenmiş Temari, yanındaki pul fotoğrafında görünür (ResultPhotoStamp).
        if (card.parent != null && card.parent.TryGetComponent(out Image dim)) dim.color = new Color(dim.color.r, dim.color.g, dim.color.b, DimAlpha);
        // Kart yüksekliği ~%10 daha kısa: yalnız boşluklar (kart aralığı, alt boşluk, buton satır yüksekliği); yazı ve ikon boyutu aynı.
        if (card.TryGetComponent(out VerticalLayoutGroup cardLayout))
        {
            cardLayout.spacing = CardSpacing;
            cardLayout.padding.bottom = CardBottomPadding;
        }
        foreach (Transform child in card)
            if (child.GetComponent<Button>() != null && child.TryGetComponent(out LayoutElement le) && le.preferredHeight > ButtonRowHeight)
                le.preferredHeight = le.minHeight = ButtonRowHeight;

        root = ReverieUi.Rect("ChallengeSummary", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ReverieUi.Column(root.gameObject, new RectOffset(0, 0, 2, 0), 8f, TextAnchor.UpperCenter);
        Transform subtitle = card.Find("Subtitle");
        root.SetSiblingIndex(subtitle != null ? subtitle.GetSiblingIndex() + 1 : 2);
        photo = ResultPhotoStamp.Create(challenge.Settings.resultPhoto, skin, card);

        // İleride tamamlanan suşi burada gösterilecek (yer ayrıldı; kapalıyken yer kaplamaz).
        RectTransform showcase = ReverieUi.Rect("ShowcaseSlot", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ReverieUi.Size(showcase, 220f, 150f);
        showcase.gameObject.SetActive(false);

        // Skor.
        scoreCaption = ReverieUi.Label(skin, "ScoreCaption", root, "FINAL SCORE", 15f, skin.vermilion, false, TextAlignmentOptions.Center);
        scoreCaption.fontStyle = FontStyles.Bold;
        scoreCaption.characterSpacing = 9f;
        RectTransform scoreHolder = ReverieUi.Rect("ScoreHolder", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ReverieUi.Size(scoreHolder, 320f, 92f);
        scoreText = ReverieUi.Label(skin, "Score", scoreHolder, "0", 92f, skin.ink, true, TextAlignmentOptions.Center);
        ReverieUi.Stretch(scoreText.rectTransform);

        // Altın rekor mührü: skorun sağında, eğik.
        recordSeal = ReverieUi.Rect("RecordSeal", scoreHolder, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(66f, 4f), new Vector2(112f, 112f));
        recordGroup = recordSeal.gameObject.AddComponent<CanvasGroup>();
        Image sealRing = ReverieUi.Img("Seal", recordSeal, skin.seal, skin.gold);
        ReverieUi.Stretch(sealRing.rectTransform);
        TMP_Text sealText = ReverieUi.Label(skin, "Text", recordSeal, "NEW\nRECORD", 17f, skin.gold, false, TextAlignmentOptions.Center);
        sealText.fontStyle = FontStyles.Bold;
        sealText.characterSpacing = 4f;
        sealText.lineSpacing = -6f;
        ReverieUi.Stretch(sealText.rectTransform, 16f);
        recordSeal.gameObject.SetActive(false);

        bestText = ReverieUi.Label(skin, "Best", root, "", 18f, skin.inkSoft, false, TextAlignmentOptions.Center);

        // Hedef çubuğu.
        RectTransform goal = ReverieUi.Rect("Goal", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ReverieUi.Column(goal.gameObject, new RectOffset(0, 0, 4, 0), 5f, TextAnchor.UpperCenter);
        RectTransform goalLabels = ReverieUi.Rect("Labels", goal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ReverieUi.Size(goalLabels, BarWidth, 20f);
        goalLeft = ReverieUi.Label(skin, "Left", goalLabels, "GOAL", 13f, skin.inkSoft, false, TextAlignmentOptions.MidlineLeft);
        goalLeft.fontStyle = FontStyles.Bold; goalLeft.characterSpacing = 8f;
        ReverieUi.Stretch(goalLeft.rectTransform);
        goalRight = ReverieUi.Label(skin, "Right", goalLabels, "", 15f, skin.inkSoft, false, TextAlignmentOptions.MidlineRight);
        goalRight.fontStyle = FontStyles.Bold;
        ReverieUi.Stretch(goalRight.rectTransform);
        Bar(goal, BarWidth, 14f, out barFillImage);
        barFill = barFillImage.rectTransform;

        ReverieUi.Swoosh(skin, root, 300f, 10f, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.28f));

        // İkonlu puan dökümü ve toplama sayaçları.
        chipRow = ReverieUi.Row("Breakdown", root, 7f, TextAnchor.MiddleCenter);
        counterRow = ReverieUi.Row("Collection", root, 30f, TextAnchor.MiddleCenter);
        counterRow.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 2, 2);
    }

    /// <summary>İnce, yuvarlak uçlu çubuk (plaka sprite'ı küçültülmüş kenarla). Dolgu anchorMax.x ile ayarlanır.</summary>
    Image Bar(Transform parent, float width, float height, out Image fill)
    {
        Image track = ReverieUi.Img("Track", parent, skin.plaque, new Color(skin.kraft.r, skin.kraft.g, skin.kraft.b, 0.55f), Image.Type.Sliced);
        track.pixelsPerUnitMultiplier = 6f;
        ReverieUi.Size(track, width, height);
        fill = ReverieUi.Img("Fill", track.transform, skin.plaque, skin.matcha, Image.Type.Sliced);
        fill.pixelsPerUnitMultiplier = 6f;
        RectTransform fr = fill.rectTransform;
        fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(1f, 1f); fr.pivot = new Vector2(0f, 0.5f);
        fr.offsetMin = Vector2.zero; fr.offsetMax = Vector2.zero;
        return track;
    }

    void Chip(Sprite icon, Color tint, int points, string caption)
    {
        RectTransform chip = ReverieUi.Rect(caption, chipRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image plate = chip.gameObject.AddComponent<Image>();
        plate.sprite = skin.innerCard != null ? skin.innerCard : skin.plaque;
        plate.type = Image.Type.Sliced; plate.pixelsPerUnitMultiplier = 2.4f; plate.raycastTarget = false;
        plate.color = new Color(1f, 1f, 1f, 0.9f);
        ReverieUi.Column(chip.gameObject, new RectOffset(4, 4, 8, 9), 2f, TextAnchor.UpperCenter);
        ReverieUi.Size(chip, ChipWidth);
        bool zero = points == 0;
        Image ic = ReverieUi.Img("Icon", chip, icon, zero ? new Color(tint.r, tint.g, tint.b, 0.35f) : tint);
        ReverieUi.Size(ic, 34f, 34f);
        TMP_Text value = ReverieUi.Label(skin, "Value", chip, "+" + points, 25f, zero ? skin.inkSoft : skin.ink, true, TextAlignmentOptions.Center);
        TMP_Text cap = ReverieUi.Label(skin, "Caption", chip, caption.ToUpperInvariant(), 11.5f, skin.inkSoft, false, TextAlignmentOptions.Center);
        cap.fontStyle = FontStyles.Bold; cap.characterSpacing = 6f;
    }

    void Counter(Sprite icon, Color tint, string caption, int have, int total)
    {
        RectTransform col = ReverieUi.Rect(caption, counterRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ReverieUi.Column(col.gameObject, new RectOffset(0, 0, 0, 0), 4f, TextAnchor.UpperCenter);
        RectTransform line = ReverieUi.Row("Line", col, 7f, TextAnchor.MiddleCenter);
        Image ic = ReverieUi.Img("Icon", line, icon, tint);
        ReverieUi.Size(ic, 22f, 22f);
        TMP_Text count = ReverieUi.Label(skin, "Count", line, total > 0
            ? $"{have}<size=70%><color=#{ColorUtility.ToHtmlStringRGBA(skin.inkSoft)}> / {total}</color></size>"
            : have.ToString(), 21f, skin.ink, true);
        Bar(col, 112f, 5f, out Image fill);
        fill.color = total > 0 ? tint : Color.clear;
        fill.rectTransform.anchorMax = new Vector2(total > 0 ? Mathf.Clamp01(have / (float)total) : 0f, 1f);
        TMP_Text cap = ReverieUi.Label(skin, "Caption", col, caption.ToUpperInvariant(), 11.5f, skin.inkSoft, false, TextAlignmentOptions.Center);
        cap.fontStyle = FontStyles.Bold; cap.characterSpacing = 6f;
    }

    static void Clear(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            GameObject c = t.GetChild(i).gameObject;
            c.SetActive(false);
            Destroy(c);
        }
    }
}
