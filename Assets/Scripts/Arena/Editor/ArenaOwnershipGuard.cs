using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SE417 sahiplik koruması. Bu makinede rol "Art" ise seviye sahibinin dosyaları kaydedilmez:
/// SE417_OpenArena.unity, arenanın TerrainData'sı ve arenanın bake çıktısı (Assets/Scenes/SE417_OpenArena/).
/// Rol seçilmemişse ya da "Level" ise hiçbir şey engellenmez. Rol: Temari > SE417 > Role.
/// </summary>
public class ArenaOwnershipGuard : AssetModificationProcessor
{
    static string[] OnWillSaveAssets(string[] paths)
    {
        if (ArenaArtTools.Role != "Art") return paths;
        string[] blocked = paths.Where(ArenaArtTools.IsLevelOwnerFile).ToArray();
        if (blocked.Length == 0) return paths;
        Debug.LogWarning("SE417: not saved (owned by the level owner): " + string.Join(", ", blocked) +
                         ". Art changes go in Assets/Art/Arena/ArtKit and are previewed in SE417_ArtSandbox.");
        return paths.Except(blocked).ToArray();
    }
}
