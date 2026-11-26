using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Boost (fırça darbesi gibi bir çubuk) ve dash (dolan küçük daire) göstergeleri. Boost doluyken çubuk
/// yavaşça kaybolur; kullanılınca belirir. TemariController'ın değerlerini okur.
/// </summary>
public class AbilityView : MonoBehaviour
{
    [SerializeField] UiTheme theme;
    [SerializeField] Image staminaFill;
    [SerializeField] CanvasGroup staminaGroup;
    [SerializeField] Image dashFill;
    [SerializeField] Image dashBackground;

    TemariController temari;
    float dashReadyLastFrame = 1f;

    void Start()
    {
        temari = FindObjectOfType<TemariController>();
        if (temari == null) gameObject.SetActive(false);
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
    }
}
