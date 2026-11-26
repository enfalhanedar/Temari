using UnityEngine;

/// <summary>
/// Toplanabilir malzemelerin uzaktan fark edilmesini sağlayan işaretin ayarları (PickupBeacon).
/// Renk her malzemenin kendi Ingredient.color değerinden gelir.
/// </summary>
[CreateAssetMenu(menuName = "Temari/Pickup Settings", fileName = "PickupSettings")]
public class PickupSettings : ScriptableObject
{
    [Header("Model")]
    [Tooltip("Modelin ve toplama alanının büyütme çarpanı (1 = olduğu gibi).")]
    [Min(0.1f)] public float modelScale = 1.5f;

    [Header("Yer halkası")]
    [Tooltip("Malzemenin altındaki parlak halkanın yarıçapı (m).")]
    [Min(0.05f)] public float ringRadius = 1.1f;
    [Min(0.01f)] public float ringWidth = 0.3f;
    [Range(0f, 1f)] public float ringAlpha = 0.7f;
    [Tooltip("Halkanın büyüyüp küçülme sıklığı (atım/s).")]
    [Min(0f)] public float pulseSpeed = 1.2f;
    [Tooltip("Atımda halkanın büyüme oranı (0.15 = %15).")]
    [Range(0f, 1f)] public float pulseAmount = 0.15f;

    [Header("Nokta ışık")]
    [Min(0f)] public float lightIntensity = 2f;
    [Min(0f)] public float lightRange = 4f;

    [Header("Zemin")]
    [Tooltip("Halkanın oturacağı zemin bu mesafeye kadar aşağıda aranır (m).")]
    [Min(0.1f)] public float groundProbeDistance = 6f;
}
