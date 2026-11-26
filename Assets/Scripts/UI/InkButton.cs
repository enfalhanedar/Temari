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

    Button button;
    bool selected;

    public Button Button => button != null ? button : (button = GetComponent<Button>());
    public TMP_Text Label => label;

    void Awake()
    {
        Button.transition = Selectable.Transition.None;
        Button.onClick.AddListener(() => { if (isActiveAndEnabled) StartCoroutine(UiAnim.Punch(transform, 1.08f, 0.15f)); });
    }

    void OnEnable()
    {
        selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        underline.fillAmount = selected ? 1f : 0f;
        Refresh();
    }

    void Update()
    {
        underline.fillAmount = Mathf.MoveTowards(underline.fillAmount, selected ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        Refresh();
    }

    void Refresh()
    {
        label.color = Color.Lerp(theme.ink, theme.vermilion, underline.fillAmount);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData e) => selected = true;
    public void OnDeselect(BaseEventData e) => selected = false;
}
