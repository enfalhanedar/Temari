using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// SE417 arena terrain'inin yükseklik aralığı (TerrainData.size.y). Seviye sahibinin aracıdır.
/// Aralık genişletilirken yükseklikler yeniden ölçeklenir: dünyadaki şekil değişmez (16 bit hassasiyet içinde, &lt; 1 mm).
/// Blender'dan tavanın üstünde bir yükseklik gelirse Apply Blender Edits aralığı kendiliğinden genişletir; böylece tepe
/// noktaları kırpılmaz ve aynı noktalar her dry run'da yeniden "değişti" görünmez.
/// </summary>
public static class ArenaTerrainRange
{
    /// <summary>Tavanın üstünde bırakılan pay (m): küçük Blender düzenlemeleri aralığı her seferinde büyütmez.</summary>
    public const float Headroom = 16f;
    const string LayoutPath = "Assets/Settings/Arena/ArenaLayout.asset";

    [MenuItem("Temari/SE417/Terrain/Fit Height Range (level owner)", false, 240)]
    static void FitMenu()
    {
        Terrain t = ArenaTerrain();
        if (t == null) { Debug.LogError("SE417: open SE417_OpenArena (no terrain found)."); return; }
        float top = MaxWorldHeight(t);
        float need = top - t.transform.position.y + Headroom;
        Debug.Log(need > t.terrainData.size.y + 0.01f
            ? Extend(t, Mathf.Ceil(need))
            : $"SE417 terrain range OK: highest point {top:F2} m, ceiling {t.transform.position.y + t.terrainData.size.y:F1} m.");
    }

    public static Terrain ArenaTerrain() =>
        Object.FindObjectsOfType<Terrain>().FirstOrDefault(x => x.terrainData != null &&
            x.gameObject.scene == EditorSceneManager.GetActiveScene() && x.gameObject.scene.name == "SE417_OpenArena");

    public static float MaxWorldHeight(Terrain t)
    {
        TerrainData td = t.terrainData;
        int res = td.heightmapResolution;
        float[,] h = td.GetHeights(0, 0, res, res);
        float m = 0f;
        foreach (float v in h) if (v > m) m = v;
        return t.transform.position.y + m * td.size.y;
    }

    /// <summary>Tavanı yükseltir (alçaltmaz); dünya yükseklikleri aynı kalır. Rapor döner.</summary>
    public static string Extend(Terrain t, float newHeight)
    {
        TerrainData td = t.terrainData;
        float old = td.size.y;
        if (newHeight <= old) return $"SE417 terrain range unchanged ({old:F1} m).";
        int res = td.heightmapResolution;
        float[,] h = td.GetHeights(0, 0, res, res);
        float k = old / newHeight;
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++) h[z, x] *= k;
        Undo.RegisterCompleteObjectUndo(td, "Fit Terrain Height Range");
        td.size = new Vector3(td.size.x, newHeight, td.size.z);
        td.SetHeights(0, 0, h);
        EditorUtility.SetDirty(td);

        // Üretici ayarı da aynı aralığı göstersin (üretici kilitli; yalnız bilgi tutarlılığı).
        var layout = AssetDatabase.LoadAssetAtPath<ArenaLayoutSettings>(LayoutPath);
        if (layout != null && !Mathf.Approximately(layout.terrainHeight, newHeight))
        {
            Undo.RecordObject(layout, "Fit Terrain Height Range");
            layout.terrainHeight = newHeight;
            EditorUtility.SetDirty(layout);
        }
        AssetDatabase.SaveAssets();
        float baseY = t.transform.position.y;
        return $"SE417 terrain height range {baseY:F1}..{baseY + old:F1} m → {baseY:F1}..{baseY + newHeight:F1} m (shape unchanged).";
    }
}
