using UnityEngine;

/// <summary>
/// Wasabi ve dönen çubuklarýn ayarlarý.
/// Oluþturmak için: Project'te sað týk > Create > Temari > Hazard Settings
/// </summary>
[CreateAssetMenu(fileName = "HazardSettings", menuName = "Temari/Hazard Settings")]
public class HazardSettings : ScriptableObject
{
    [Header("Wasabi")]
    [Tooltip("Temasta giden kalp. GDD: 1")]
    public int wasabiDamage = 1;
    [Tooltip("Yatay savurma hýzý (m/s).")]
    public float wasabiKnockback = 6f;
    [Tooltip("Yukarý savurma hýzý (m/s).")]
    public float wasabiKnockbackUp = 3f;
    [Tooltip("Temastan sonraki hýz çarpaný. GDD: 0.5")]
    [Range(0f, 1f)] public float wasabiSlowMultiplier = 0.5f;
    [Tooltip("Yavaþlama süresi (s). GDD: 2")]
    public float wasabiSlowSeconds = 2f;

    [Header("Dönen çubuklar")]
    [Tooltip("Dönüþ hýzý (derece/s). Eksi deðer ters yöne döndürür.")]
    public float chopstickSpinSpeed = 90f;
    [Tooltip("Yatay savurma hýzý (m/s).")]
    public float chopstickKnockback = 9f;
    [Tooltip("Yukarý savurma hýzý (m/s).")]
    public float chopstickKnockbackUp = 4f;
}