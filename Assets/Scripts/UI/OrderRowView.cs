using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Sipariş fişinde bir malzeme satırı: ikon, ad, sayı ve tamamlanınca mürekkep çentik.</summary>
public class OrderRowView : MonoBehaviour
{
    [SerializeField] Image icon;
    [SerializeField] TMP_Text label;
    [SerializeField] TMP_Text count;
    [SerializeField] Image tick;

    UiTheme theme;

    public Transform Icon => icon.transform;

    public void Setup(UiTheme theme, Ingredient ingredient, int collected, int required)
    {
        this.theme = theme;
        label.text = ingredient.displayName;
        if (ingredient.icon != null)
        {
            icon.sprite = ingredient.icon;
            icon.color = Color.white;
        }
        else
        {
            icon.sprite = theme.softCircle;                 // ikon yoksa malzemenin renginde daire
            icon.color = ingredient.color;
        }
        SetCount(collected, required);
    }

    public void SetCount(int collected, int required)
    {
        bool done = collected >= required;
        count.text = $"{collected}/{required}";
        count.color = done ? theme.moss : theme.inkFaded;
        label.color = done ? theme.inkFaded : theme.ink;
        tick.enabled = done;                                 // yeri korunur, satır kaymaz
    }
}
