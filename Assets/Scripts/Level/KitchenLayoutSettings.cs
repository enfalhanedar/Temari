using UnityEngine;

/// <summary>
/// Level 1 mutfağının yerleşim ve ölçek ayarları. Temari > Kitchen > Build Level bunları uygular.
/// Ölçek standardı: 1 m = Temari çapı (gerçekte ~7 cm). Bkz. Blender/scripts/README_scale.md.
/// Oluşturmak için: Build Level ilk çalıştırmada Assets/Settings/KitchenLayoutSettings.asset üretir
/// ya da Project'te sağ tık > Create > Temari > Kitchen Layout Settings.
/// </summary>
[CreateAssetMenu(fileName = "KitchenLayoutSettings", menuName = "Temari/Kitchen Layout Settings")]
public class KitchenLayoutSettings : ScriptableObject
{
    [Header("Oyuncu (yalnızca bu sahnede; Temari prefab'ı ve Level 2 değişmez)")]
    [Tooltip("Temari'nin bu sahnedeki ölçeği. Collider, zemin kontrolü ve kir/pirinç efektleri ölçeği transform'dan okur.")]
    [Min(0.5f)] public float playerScale = 1.2f;
    [Tooltip("Kamera uzaklığı (m). Top büyüyünce aynı kadraj için uzaklık da büyür (Level 2: 6).")]
    [Min(1f)] public float cameraDistance = 7.2f;
    [Tooltip("Kameranın baktığı noktanın topun merkezinden yüksekliği (m).")]
    [Min(0f)] public float cameraPivotHeight = 1.2f;

    [Header("Toplanabilir malzemeler ve tabak")]
    [Tooltip("Malzeme prefab'larının ölçeği. 1.15 ile malzemeler topun ~2/3'ü: okunur ama topu ezmez.")]
    [Min(0.1f)] public float pickupScale = 1.15f;
    [Tooltip("Servis tabağının ölçeği.")]
    [Min(0.1f)] public float plateScale = 1.5f;
    [Tooltip("Malzemelerin zeminden yüksekliği (m), alt yüzeyden ölçülür.")]
    [Min(0f)] public float pickupHover = 0.4f;

    [Header("Düşme")]
    [Tooltip("Bu yüksekliğin altına inen top düşmüş sayılır (TemariHealth.fallY). Engawa 7 m, mutfak zemini 0 m.")]
    public float fallY = 5f;

    [Header("Checkpoint'ler (Blender: SPAWN_Checkpoint_NN)")]
    [Tooltip("Top bu yarıçapa (m) girince checkpoint etkinleşir; düşünce buraya döner.")]
    [Min(0.5f)] public float checkpointRadius = 2f;
    [Tooltip("Etkinleşme alanının checkpoint noktasının altına ve üstüne uzanan yarı yüksekliği (m).")]
    [Min(0.5f)] public float checkpointHalfHeight = 1.5f;
}
