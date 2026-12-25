using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Boost (fırça darbesi gibi bir çubuk), dash (dolan küçük daire) ve pirinç topağı göstergeleri. Boost doluyken
/// çubuk yavaşça kaybolur; kullanılınca belirir. Pirinç: her hak için bir topak; dolu topak krem, dolmakta olanın
/// içi daire biçiminde dolar. TemariController ve TemariRiceThrower'ın değerlerini okur.
/// </summary>
public class AbilityView : MonoBehaviour
{
    [SerializeField] UiTheme theme;
    [SerializeField] Image staminaFill;
    [SerializeField] CanvasGroup staminaGroup;
    [SerializeField] Image dashFill;
    [SerializeField] Image dashBackground;
    [Tooltip("Bir pirinç topağının şablonu (arka plan); altındaki Fill doluluğu gösterir. Hak sayısı kadar kopyalanır.")]
    [SerializeField] Image ricePipTemplate;

    TemariController temari;
    TemariRiceThrower thrower;
    float dashReadyLastFrame = 1f;
    readonly List<Image> riceFills = new List<Image>();
    readonly List<Image> riceBacks = new List<Image>();

    void Start()
    {
        temari = FindObjectOfType<TemariController>();
        if (temari == null) { gameObject.SetActive(false); return; }
        thrower = temari.GetComponent<TemariRiceThrower>();
        BuildRicePips();
        BuildLabels();
    }

    [Header("Etiketler (göstergelerin solunda: ad ve tuş kapağı)")]
    [SerializeField] string dashLabel = "DASH  [Ctrl]";
    [SerializeField] string riceLabel = "RICE  [LMB]";
    [SerializeField] float labelSize = 15f;
    [SerializeField] float labelGap = 10f;

    /// <summary>
    /// Dash halkası ve pirinç topaklarının soluna küçük etiket (ör. "DASH [Ctrl]"). Göstergelerin yeri ve boyutu değişmez.
    /// Yazı kâğıt rengi ve mürekkep konturludur (Challenge'daki AIR JUMP etiketleri gibi); tuş kapağı öğretici kapağıdır.
    /// </summary>
    void BuildLabels()
    {
        if (theme == null) return;
        if (dashBackground != null && !string.IsNullOrEmpty(dashLabel))
            // Arenada (hava yetenekleri) dash sağ tıkla da yapılır; Adventure etiketi aynı kalır.
            Label("DashLabel", (RectTransform)dashBackground.transform, (RectTransform)dashBackground.transform,
                  temari.HasAerialAbilities ? dashLabel + " / [RMB]" : dashLabel);
        if (riceBacks.Count > 0 && !string.IsNullOrEmpty(riceLabel))
        {
            var right = (RectTransform)riceBacks[0].transform;
            var left = (RectTransform)riceBacks[riceBacks.Count - 1].transform;
            Label("RiceLabel", left, right, riceLabel);
        }
    }

    /// <summary>Etiketi leftmost'un sol kenarına, iki göstergenin dikey ortasına sağa yaslı yerleştirir.</summary>
    void Label(string name, RectTransform leftmost, RectTransform reference, string text)
    {
        var holder = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(leftmost.parent, false);
        holder.anchorMin = leftmost.anchorMin; holder.anchorMax = leftmost.anchorMax;
        holder.pivot = new Vector2(1f, 0.5f);
        Vector2 size = leftmost.rect.size;
        float leftEdge = leftmost.anchoredPosition.x - leftmost.pivot.x * size.x;
        float centerY = reference.anchoredPosition.y + (0.5f - reference.pivot.y) * reference.rect.height;
        holder.anchoredPosition = new Vector2(leftEdge - labelGap, centerY);
        var fit = holder.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var h = holder.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleRight;
        h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;

        RectTransform line = TutorialUi.KeyLine(theme, holder, text, labelSize, theme.paper, TextAnchor.MiddleRight);
        foreach (TMPro.TMP_Text t in line.GetComponentsInChildren<TMPro.TMP_Text>(true))
        {
            if (t.transform.parent != line) continue;          // tuş kapağındaki yazı mürekkep renginde kalır
            t.fontStyle = TMPro.FontStyles.Bold;
            t.characterSpacing = 4f;
            t.outlineWidth = 0.18f;
            t.outlineColor = theme.ink;
        }
    }

    void OnDestroy()
    {
        if (thrower != null) thrower.ChargeRestored -= OnChargeRestored;
    }

    void BuildRicePips()
    {
        if (ricePipTemplate == null) return;
        int count = thrower != null ? thrower.MaxCharges : 0;
        ricePipTemplate.gameObject.SetActive(false);
        if (count <= 0) return;

        var rt = (RectTransform)ricePipTemplate.transform;
        float spacing = rt.sizeDelta.x + 8f;
        for (int i = 0; i < count; i++)
        {
            Image back = Instantiate(ricePipTemplate, rt.parent);
            back.name = "RicePip" + i;
            back.gameObject.SetActive(true);
            // İlk hak en sağda; diğerleri sola doğru dizilir.
            ((RectTransform)back.transform).anchoredPosition = rt.anchoredPosition - new Vector2(spacing * i, 0f);
            riceBacks.Add(back);
            riceFills.Add(back.transform.Find("Fill").GetComponent<Image>());
        }
        thrower.ChargeRestored += OnChargeRestored;
    }

    void OnChargeRestored()
    {
        int index = thrower.Charges - 1;
        if (index >= 0 && index < riceBacks.Count)
            StartCoroutine(UiAnim.Punch(riceBacks[index].transform, theme.punchScale, theme.punchSeconds));
    }

    void Update()
    {
        float stamina = temari.Stamina01;
        staminaFill.fillAmount = stamina;
        staminaFill.color = Color.Lerp(theme.vermilion, theme.moss, Mathf.InverseLerp(0.1f, 0.5f, stamina));
        float targetAlpha = stamina < 0.999f || temari.IsBoosting ? 1f : 0f;
        staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 2f);

        float ready = 1f - temari.DashCooldown01;
        dashFill.fillAmount = ready;
        dashFill.color = ready >= 1f ? theme.moss : theme.inkFaded;
        if (ready >= 1f && dashReadyLastFrame < 1f)                       // dash yeniden hazır
            StartCoroutine(UiAnim.Punch(dashBackground.transform, theme.punchScale, theme.punchSeconds));
        dashReadyLastFrame = ready;

        if (thrower == null) return;
        int charges = thrower.Charges;
        for (int i = 0; i < riceFills.Count; i++)
        {
            bool full = i < charges;
            riceFills[i].fillAmount = full ? 1f : i == charges ? thrower.Recharge01 : 0f;
            riceFills[i].color = full ? theme.paper : theme.inkFaded;
        }
    }
}
