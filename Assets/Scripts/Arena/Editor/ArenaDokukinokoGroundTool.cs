using UnityEditor;
using UnityEngine;

/// <summary>
/// SE417: Dokukinoko kümelerinin altına toprak, çevresine ölçülü yosun boyar (yalnız SE417_OpenArena terrain'i).
/// Noktalar ArenaInteractiveProps.asset › dokukinokoGroundSpots'ta. Tekrar çalıştırmak birikmez (max ile boyar).
/// Apply V16 Surface ya da Apply Blender Edits yüzeyi yeniden boyarsa bu menü yeniden çalıştırılır.
/// </summary>
public static class ArenaDokukinokoGroundTool
{
    const string SettingsPath = "Assets/Settings/Arena/ArenaInteractiveProps.asset";

    [MenuItem("Temari/SE417/Interactive/Paint Dokukinoko Ground")]
    public static void PaintMenu() => Debug.Log(Paint());

    [MenuItem("Temari/SE417/Interactive/Paint Dokukinoko Ground", true)]
    static bool PaintValidate() =>
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SE417_OpenArena" && !EditorApplication.isPlaying;

    public static string Paint()
    {
        var s = AssetDatabase.LoadAssetAtPath<ArenaInteractivePropSettings>(SettingsPath);
        var terrain = Terrain.activeTerrain;
        if (s == null || terrain == null) return "Dokukinoko zemini: ayar ya da terrain yok.";
        var td = terrain.terrainData;
        int soil = -1, moss = -1;
        for (int i = 0; i < td.terrainLayers.Length; i++)
        {
            if (td.terrainLayers[i] == null) continue;
            if (td.terrainLayers[i].name == s.dokukinokoSoilLayer) soil = i;
            if (td.terrainLayers[i].name == s.dokukinokoMossLayer) moss = i;
        }
        if (soil < 0 || moss < 0) return "Dokukinoko zemini: toprak ya da yosun katmanı bulunamadı.";

        Undo.RegisterCompleteObjectUndo(td, "Paint Dokukinoko Ground");
        int res = td.alphamapResolution, layers = td.alphamapLayers, painted = 0;
        Vector3 tp = terrain.transform.position, size = td.size;
        foreach (var spot in s.dokukinokoGroundSpots)
        {
            float r = spot.z, outer = r * s.dokukinokoMossRing, strength = Mathf.Clamp01(spot.w);
            int x0 = Mathf.Clamp(Mathf.FloorToInt((spot.x - outer - tp.x) / size.x * res), 0, res - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((spot.x + outer - tp.x) / size.x * res), 0, res - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((spot.y - outer - tp.z) / size.z * res), 0, res - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((spot.y + outer - tp.z) / size.z * res), 0, res - 1);
            int w = x1 - x0 + 1, h = z1 - z0 + 1;
            var a = td.GetAlphamaps(x0, z0, w, h);
            for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                float wx = tp.x + (x0 + i + 0.5f) / res * size.x, wz = tp.z + (z0 + j + 0.5f) / res * size.z;
                float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(spot.x, spot.y));
                // Düzensiz, doğal kenar
                d *= 1f + (Mathf.PerlinNoise(wx * 0.31f + 17f, wz * 0.31f + 5f) - 0.5f) * 2f * s.dokukinokoEdgeNoise;
                if (d >= outer) continue;
                float ws = d < r ? Mathf.SmoothStep(0f, 1f, 1f - d / r) * s.dokukinokoSoilMax * strength : 0f;
                float ring = d < r ? d / r : 1f - (d - r) / (outer - r);
                float wm = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(ring)) * s.dokukinokoMossMax * strength
                           * Mathf.Lerp(0.6f, 1f, Mathf.PerlinNoise(wx * 0.9f, wz * 0.9f));
                float ns = Mathf.Max(a[j, i, soil], ws);
                float nm = Mathf.Max(a[j, i, moss], Mathf.Min(wm, 1f - ns));
                float rest = 0f;
                for (int l = 0; l < layers; l++) if (l != soil && l != moss) rest += a[j, i, l];
                float remain = Mathf.Max(0f, 1f - ns - nm);
                float k = rest > 1e-5f ? remain / rest : 0f;
                for (int l = 0; l < layers; l++) if (l != soil && l != moss) a[j, i, l] *= k;
                if (rest <= 1e-5f) nm += remain;
                a[j, i, soil] = ns;
                a[j, i, moss] = nm;
                painted++;
            }
            td.SetAlphamaps(x0, z0, a);
        }
        EditorUtility.SetDirty(td);
        return $"Dokukinoko zemini: {s.dokukinokoGroundSpots.Length} nokta, {painted} piksel boyandı (yükseklik değişmedi).";
    }
}
