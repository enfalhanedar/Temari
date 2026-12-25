using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Arena bitki örtüsünün uzak LOD seviyelerinde gölge düşürmeyi kapatır (ArenaFoliageShadowSettings). Yakın LOD'lar,
/// LOD0 ile paylaşılan renderer'lar, materyal, geometri ve shader değişmez. Yalnız açık sahnedeki renderer'ların
/// shadowCastingMode alanı yazılır (Undo'lu); sahne kullanıcı tarafından ya da araç sonunda kaydedilir.
/// Sınır yeniden kurulursa ya da Apply Blender Edits yeni bitki getirirse yeniden çalıştırılır.
/// </summary>
public static class ArenaFoliageShadowTool
{
    const string SettingsPath = "Assets/Settings/Arena/ArenaFoliageShadows.asset";

    [MenuItem("Temari/SE417/Rendering/Apply Distant Foliage Shadows")]
    static void Apply() => Run(apply: true);

    [MenuItem("Temari/SE417/Rendering/Validate Distant Foliage Shadows")]
    static void Validate() => Run(apply: false);

    static void Run(bool apply)
    {
        var settings = AssetDatabase.LoadAssetAtPath<ArenaFoliageShadowSettings>(SettingsPath);
        if (settings == null) { Debug.LogError("ArenaFoliageShadows: ayar bulunamadı: " + SettingsPath); return; }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "SE417_OpenArena") { Debug.LogError("ArenaFoliageShadows: yalnız SE417_OpenArena açıkken çalışır."); return; }
        if (EditorApplication.isPlaying) { Debug.LogError("ArenaFoliageShadows: Play Mode'da çalışmaz."); return; }

        List<Renderer> targets = Collect(settings, out int groups, out int keptNear, out int shared);
        int casting = 0;
        foreach (Renderer r in targets) if (r.shadowCastingMode != ShadowCastingMode.Off) casting++;

        if (apply && casting > 0)
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Distant foliage shadows");
            foreach (Renderer r in targets)
            {
                if (r.shadowCastingMode == ShadowCastingMode.Off) continue;
                Undo.RecordObject(r, "Distant foliage shadows");
                r.shadowCastingMode = ShadowCastingMode.Off;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        string result = apply ? (casting > 0 ? $"{casting} renderer'da gölge kapatıldı, sahne kaydedildi" : "değişiklik yok")
                              : (casting == 0 ? "tamam" : $"{casting} uzak LOD renderer'ı hâlâ gölge düşürüyor (Apply çalıştırın)");
        Debug.Log($"SE417 UZAK BİTKİ GÖLGELERİ {(apply ? "UYGULAMA" : "DOĞRULAMA")}\n" +
                  $"  bitki LOD grubu {groups}, uzak LOD renderer'ı {targets.Count}, yakın tutulan seviye {keptNear}, LOD0 ile paylaşılan atlandı {shared}\n" +
                  $"  eşik {settings.minLodStartDistance:0} m (lodBias 1, FOV {settings.referenceFov:0})\n" +
                  $"  SONUÇ: {result}");
    }

    static List<Renderer> Collect(ArenaFoliageShadowSettings s, out int groups, out int keptNear, out int shared)
    {
        var result = new List<Renderer>();
        groups = keptNear = shared = 0;
        float halfTan = Mathf.Tan(s.referenceFov * 0.5f * Mathf.Deg2Rad);
        foreach (LODGroup g in Object.FindObjectsOfType<LODGroup>(true))
        {
            if (!IsFoliage(g, s)) continue;
            groups++;
            LOD[] lods = g.GetLODs();
            Vector3 ls = g.transform.lossyScale;
            float size = g.size * Mathf.Max(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z));
            var near = new HashSet<Renderer>();
            for (int i = 0; i < lods.Length; i++)
            {
                bool distant = false;
                if (i > 0)
                {
                    float h = Mathf.Max(1e-4f, lods[i - 1].screenRelativeTransitionHeight);
                    distant = size / (2f * halfTan * h) >= s.minLodStartDistance;
                }
                if (!distant)
                {
                    if (i > 0) keptNear++;
                    foreach (Renderer r in lods[i].renderers) if (r != null) near.Add(r);
                    continue;
                }
                foreach (Renderer r in lods[i].renderers)
                {
                    if (r == null || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                    if (near.Contains(r)) { shared++; continue; }
                    if (!result.Contains(r)) result.Add(r);
                }
            }
        }
        return result;
    }

    static bool IsFoliage(LODGroup g, ArenaFoliageShadowSettings s)
    {
        string n = g.name;
        foreach (string p in s.excludedPrefixes) if (!string.IsNullOrEmpty(p) && n.StartsWith(p)) return false;
        foreach (string p in s.namePrefixes) if (!string.IsNullOrEmpty(p) && n.StartsWith(p)) return true;
        foreach (string k in s.nameKeywords) if (!string.IsNullOrEmpty(k) && n.Contains(k)) return true;
        foreach (LOD l in g.GetLODs())
            foreach (Renderer r in l.renderers)
                if (r != null && r.sharedMaterial != null && r.sharedMaterial.shader != null &&
                    System.Array.IndexOf(s.foliageShaders, r.sharedMaterial.shader.name) >= 0) return true;
        return false;
    }
}
