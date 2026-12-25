using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Menü butonu: üzerine gelince ya da klavyeyle seçilince altına fırçayla mürekkep çizgisi çekilir ve yazı
/// vermilyona döner; basınca kısa bir vuruş. Fare ve klavye aynı seçimi paylaşır (üzerine gelmek seçer).
/// Oyun durmuşken de çalışır (ölçeksiz zaman).
/// </summary>
[RequireComponent(typeof(Button))]
public class InkButton : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] UiTheme theme;
    [SerializeField] TMP_Text label;
    [SerializeField] Image underline;

    [Header("Stil (isteğe bağlı; boşsa klasik mürekkep altı çizgisi)")]
    [Tooltip("Atanınca plaka, yazı ve ikon renkleri bu stilden gelir (Sakura Reverie).")]
    [SerializeField] UiButtonStyle style;
    [SerializeField] Image plate;
    [SerializeField] Image icon;
    [Tooltip("Seçilince belirginleşen süs (kordon fiyonku, yaprak).")]
    [SerializeField] Graphic accent;

    Button button;
    bool selected;

    public Button Button => button != null ? button : (button = GetComponent<Button>());
    public TMP_Text Label => label;
    /// <summary>İkon (stil kullanan butonlarda; yoksa null).</summary>
    public Image Icon => icon;

  
    void Awake()
   {
    Button.transition = Selectable.Transition.None;
    Button.onClick.AddListener(() =>
    {
        UiClickPlayer.PlayClick();
        if (isActiveAndEnabled) StartCoroutine(UiAnim.Punch(transform, 1.08f, 0.15f));
    });
    }
    

    void OnEnable()
    {
        selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        underline.fillAmount = selected ? 1f : 0f;
        Refresh();
    }

    void Update()
    {
        float speed = style != null ? style.speed : 6f;
        underline.fillAmount = Mathf.MoveTowards(underline.fillAmount, selected ? 1f : 0f, Time.unscaledDeltaTime * speed);
        Refresh();
    }

    void Refresh()
    {
        if (style == null)
        {
            label.color = Color.Lerp(theme.ink, theme.vermilion, underline.fillAmount);
            return;
        }
        float k = Mathf.SmoothStep(0f, 1f, underline.fillAmount);
        label.color = Color.Lerp(style.label, style.labelSelected, k);
        if (plate != null)
        {
            plate.color = Color.Lerp(style.plate, style.plateSelected, k);
            plate.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, style.selectedScale, k);
            plate.rectTransform.anchoredPosition = new Vector2(style.selectedNudge * k, 0f);
        }
        if (icon != null) icon.color = Color.Lerp(style.icon, style.iconSelected, k);
        if (accent != null)
        {
            Color c = accent.color;
            c.a = Mathf.Lerp(style.accentAlpha, 1f, k);
            accent.color = c;
        }
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        UiClickPlayer.PlayHover();
    }

    public void OnSelect(BaseEventData e) => selected = true;
    public void OnDeselect(BaseEventData e) => selected = false;
}
