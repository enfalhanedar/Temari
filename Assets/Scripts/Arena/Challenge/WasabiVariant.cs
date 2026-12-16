using UnityEngine;

/// <summary>
/// Bir Wasabi davranış varyantı (Challenge Mode, oynanış tanımı; seviye sahibinin). Davranış WasabiSettings'ten gelir;
/// model onaylı wasabi prefab'ıdır. Görünüm burada değil: sanat tarafının WasabiVisualProfile asset'lerinde
/// (Assets/Art/Arena/ArtKit/Wasabi) ve Arena_Art prefab'ındaki ArenaWasabiVisuals listesindedir.
/// </summary>
[CreateAssetMenu(fileName = "WasabiVariant", menuName = "Temari/SE417/Wasabi Variant")]
public class WasabiVariant : ScriptableObject
{
    public string displayName = "Wanderer";
    [TextArea] public string description;
    [Tooltip("Davranış değerleri (algılama, takip, dolaşma). Zorluk çarpanları çalışma anında bir kopyaya uygulanır.")]
    public WasabiSettings settings;
}
