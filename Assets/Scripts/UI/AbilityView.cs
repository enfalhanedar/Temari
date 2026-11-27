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
