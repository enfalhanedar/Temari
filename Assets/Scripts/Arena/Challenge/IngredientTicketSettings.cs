using UnityEngine;

/// <summary>
/// Challenge'da sol üstteki "topladıkların" fişi (Assets/Settings/Arena/IngredientTicket.asset). IngredientTicketView okur.
/// ChallengeSettings.ingredientTicket boşsa fiş yoktur ve öğreticinin hedef kartı eskisi gibi çalışır.
/// Ölçüler 1920×1080 arayüz birimidir.
/// </summary>
[CreateAssetMenu(fileName = "IngredientTicket", menuName = "Temari/SE417/Ingredient Ticket")]
public class IngredientTicketSettings : ScriptableObject
{
    [Header("Görünüm")]
    [Tooltip("Fiş kâğıdı (dikey dilimli: üstte başlık, altta yırtık kenar).")]
    public Sprite paper;
    public string title = "Your Sushi";
    [Tooltip("Tabak açılınca fişin altına yazılır.")]
    public string serveText = "Serve at the castle plate!";
    [Tooltip("Fişin sol üst köşesi (ekranın sol üstünden).")]
    public Vector2 position = new Vector2(36f, -28f);
    [Tooltip("Kâğıt görselinin eniyle aynı orandadır (632 px = 316).")]
    [Min(100f)] public float width = 316f;
    [Min(0f)] public float headerHeight = 48f;
    [Min(0f)] public float sidePadding = 20f;
    [Min(0f)] public float bottomPadding = 22f;

    [Header("Malzemeler")]
    [Min(1)] public int columns = 5;
    public Vector2 cellSize = new Vector2(52f, 62f);
    [Min(0f)] public float cellSpacing = 4f;
    [Min(8f)] public float iconSize = 44f;
    [Min(8f)] public float countFontSize = 17f;
    [Min(0f)] public float serveHeight = 34f;

    [Header("Animasyon (s)")]
    [Min(0.01f)] public float slideSeconds = 0.4f;
    [Min(0.01f)] public float growSeconds = 0.2f;
    [Min(0.01f)] public float stampSeconds = 0.28f;
    [Min(1f)] public float punchScale = 1.25f;
    [Min(0.01f)] public float punchSeconds = 0.22f;
}
