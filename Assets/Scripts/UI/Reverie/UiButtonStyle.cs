using UnityEngine;

/// <summary>
/// Bir buton türünün görünümü (Sakura Reverie): plaka, yazı ve ikon renkleri, seçilince büyüme ve kayma.
/// InkButton'a atanınca klasik mürekkep altı çizgisinin yerine bu stil kullanılır; atanmazsa buton değişmez.
/// Asset'ler: Assets/Settings/UI/Reverie (Temari > UI > Sakura Reverie > Build Menu Foundation üretir).
/// </summary>
[CreateAssetMenu(fileName = "ButtonStyle", menuName = "Temari/UI Button Style")]
public class UiButtonStyle : ScriptableObject
{
    [Header("Plaka (sprite rengini çarpar)")]
    public Color plate = Color.white;
    public Color plateSelected = Color.white;

    [Header("Yazı")]
    public Color label = new Color(0.29f, 0.2f, 0.15f);
    public Color labelSelected = new Color(0.7f, 0.24f, 0.18f);

    [Header("İkon (renkli ikonlarda beyaz bırakılır)")]
    public Color icon = new Color(0.29f, 0.2f, 0.15f);
    public Color iconSelected = new Color(0.7f, 0.24f, 0.18f);

    [Header("Seçim tepkisi")]
    [Tooltip("Süs (kordon fiyonku, yaprak) seçili değilken saydamlığı; seçilince 1.")]
    [Range(0f, 1f)] public float accentAlpha = 0f;
    [Tooltip("Seçilince plakanın büyüme oranı.")]
    [Range(1f, 1.2f)] public float selectedScale = 1.03f;
    [Tooltip("Seçilince plakanın sağa kayması (px).")]
    public float selectedNudge = 8f;
    [Tooltip("Seçim geçişinin hızı (1/s).")]
    [Min(0.5f)] public float speed = 7f;
}
