using System.Text;
using UnityEngine;

/// <summary>
/// Geçici test ekranı: hız, stamina, dash, kalp ve sipariş durumunu sol üstte yazar.
/// Gerçek HUD gelince silinir.
/// Temari objesine eklenir.
/// </summary>
[RequireComponent(typeof(TemariController))]
public class TemariDebugHUD : MonoBehaviour
{
    const float LineHeight = 25f;

    TemariController temari;
    TemariHealth health;   // yoksa kalp satırı gösterilmez
    GUIStyle style;
    readonly StringBuilder sb = new StringBuilder();

    void Awake()
    {
        temari = GetComponent<TemariController>();
        health = GetComponent<TemariHealth>();
    }

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = 20 };
            style.normal.textColor = Color.white;
        }

        sb.Length = 0;
        int lines = 0;

        sb.Append("Hiz: ").Append(temari.Speed.ToString("0.0")).Append(" m/s");
        if (temari.IsBoosting) sb.Append("  (BOOST)");
        if (temari.IsSlowed) sb.Append("  (YAVAS)");
        sb.Append('\n'); lines++;

        sb.Append("Stamina: ").Append((temari.Stamina01 * 100f).ToString("0")).Append("%\n"); lines++;

        sb.Append("Dash: ");
        if (temari.DashCooldown01 <= 0f) sb.Append("HAZIR");
        else sb.Append((temari.DashCooldown01 * 100f).ToString("0")).Append('%');
        sb.Append('\n'); lines++;

        sb.Append("Yerde: ").Append(temari.IsGrounded ? "evet" : "hayir").Append('\n'); lines++;

        if (health != null)
        {
            sb.Append("Kalp: ").Append(health.Hearts).Append(" / ").Append(health.MaxHearts);
            if (health.IsInvulnerable) sb.Append("  (korumali)");
            sb.Append('\n'); lines++;
        }

        OrderManager order = OrderManager.Instance;
        if (order != null && order.Recipe != null)
        {
            sb.Append("--- ").Append(order.Recipe.dishName).Append(" ---\n"); lines++;
            foreach (Recipe.Entry e in order.Recipe.ingredients)
            {
                if (e == null || e.ingredient == null) continue;
                sb.Append(e.ingredient.displayName).Append(": ")
                  .Append(order.Collected(e.ingredient)).Append(" / ").Append(order.Required(e.ingredient))
                  .Append('\n');
                lines++;
            }

            if (order.IsDelivered) sb.Append("ORDER SERVED!");
            else if (order.IsComplete) sb.Append("Tabaga git!");
            else sb.Append("Malzemeleri topla");
            lines++;
        }

        float height = lines * LineHeight + 15f;
        GUI.Box(new Rect(10, 10, 300, height), GUIContent.none);
        GUI.Label(new Rect(20, 15, 290, height), sb.ToString(), style);
    }
}
