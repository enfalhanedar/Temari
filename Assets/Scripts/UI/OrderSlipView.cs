using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Washi kâğıdından sipariş fişi: yemeğin adı ve tarifteki malzemeler (ikon, ad, toplanan/gereken).
/// Toplanan satıra mürekkep çentik konur; tarif tamamlanınca fişe kırmızı hanko mührü vurulur
/// (tabağın açıldığını söyler). Yalnızca OrderManager olaylarını dinler.
/// </summary>
public class OrderSlipView : MonoBehaviour
{
    [SerializeField] UiTheme theme;
    [SerializeField] TMP_Text dishName;
    [SerializeField] RectTransform rows;
    [SerializeField] OrderRowView rowTemplate;
    [SerializeField] RectTransform sealRoot;
    [SerializeField] CanvasGroup sealGroup;
    [Tooltip("Mührün kâğıt üzerindeki açısı (derece).")]
    [SerializeField] float sealAngle = -12f;

    readonly Dictionary<Ingredient, OrderRowView> rowByIngredient = new Dictionary<Ingredient, OrderRowView>();
    OrderManager order;

    void Start()
    {
        order = OrderManager.Instance;
        rowTemplate.gameObject.SetActive(false);
        sealRoot.gameObject.SetActive(false);
        if (order == null || order.Recipe == null) { gameObject.SetActive(false); return; }

        dishName.text = order.Recipe.dishName;
        foreach (Recipe.Entry e in order.Recipe.ingredients)
        {
            if (e == null || e.ingredient == null || rowByIngredient.ContainsKey(e.ingredient)) continue;
            OrderRowView row = Instantiate(rowTemplate, rows);
            row.gameObject.SetActive(true);
            row.Setup(theme, e.ingredient, order.Collected(e.ingredient), order.Required(e.ingredient));
            rowByIngredient[e.ingredient] = row;
        }
        order.IngredientCollected += OnCollected;
        order.OrderCompleted += OnCompleted;
        if (order.IsComplete) OnCompleted();
    }

    void OnDestroy()
    {
        if (order == null) return;
        order.IngredientCollected -= OnCollected;
        order.OrderCompleted -= OnCompleted;
    }

    void OnCollected(Ingredient ingredient)
    {
        if (!rowByIngredient.TryGetValue(ingredient, out OrderRowView row)) return;
        row.SetCount(order.Collected(ingredient), order.Required(ingredient));
        StartCoroutine(UiAnim.Punch(row.Icon, theme.punchScale, theme.punchSeconds));
    }

    void OnCompleted()
    {
        StartCoroutine(UiAnim.Stamp(sealRoot, sealGroup, theme.stampSeconds, sealAngle));
        StartCoroutine(UiAnim.Shake((RectTransform)transform, 5f, theme.stampSeconds * 1.5f));
    }
}
