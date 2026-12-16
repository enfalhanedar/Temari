using UnityEngine;

/// <summary>
/// SE417 arenası ile Blender arasındaki düzenleme akışının ayarları (Assets/Settings/Arena/ArenaBlenderSync.asset).
/// Akış: Temari > SE417 > Blender > Export Arena To Blender → Blender'da düzenle → Blender'da "SE417_Export_To_Unity"
/// script'i → Temari > SE417 > Blender > Check / Apply Blender Edits.
/// generatorsLocked açıkken Generate Arena Greybox ve Build Arena Perimeter çalışmaz; elle (Blender'da) yapılan
/// düzenlemeler bu araçlarla ezilemez.
/// </summary>
[CreateAssetMenu(fileName = "ArenaBlenderSync", menuName = "Temari/SE417/Arena Blender Sync")]
public class ArenaBlenderSyncSettings : ScriptableObject
{
    [Tooltip("Açıkken greybox ve çevre üreticileri çalışmaz (Blender düzenlemeleri korunur). İlk dışa aktarmada açılır.")]
    public bool generatorsLocked = true;

    [Tooltip("Unity → Blender çıktısı (proje klasörüne göre). Assets dışında olduğu için Unity bunları içe almaz.")]
    public string unityExportFolder = "../Blender/SE417_Arena/unity_export";
    [Tooltip("Blender → Unity çıktısı (Blender'daki SE417_Export_To_Unity script'i buraya yazar).")]
    public string blenderExportFolder = "../Blender/SE417_Arena/blender_export";

    [Tooltip("Blender'dan gelen mesh'ler ve materyaller.")]
    public string editedAssetFolder = "Assets/Art/Arena/BlenderEdits";
    [Tooltip("Blender'da yeni eklenen objelerin konduğu sahne kökü (üretici gruplarının dışında).")]
    public string newObjectsRoot = "Arena_BlenderEdits";

    [Tooltip("Bu farkın (m) altındaki konum değişiklikleri yok sayılır.")]
    [Min(0f)] public float positionTolerance = 0.001f;
    [Tooltip("Bu farkın (m) altındaki terrain yükseklik değişiklikleri yok sayılır.")]
    [Min(0f)] public float heightTolerance = 0.002f;

    // Son dışa/içe aktarma zamanı ve kaynak .blend yolu makineye özeldir: bu paylaşılan asset'te değil, git'e girmeyen
    // UserSettings/Temari_SE417_BlenderSync.json dosyasında tutulur (ArenaBlenderBridge.LocalState).
}
