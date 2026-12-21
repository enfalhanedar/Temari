using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SE417'ye özel, bağımsız araç: V16 Blender terrain boyasını arena TerrainData'sına uygular.
/// Senkron hattına (ArenaBlenderBridge) dokunmaz. Yalnız splat haritası ve TerrainLayer listesi değişir; yükseklik değişmez.
/// Dokular ve TerrainLayer'lar Assets/Art/Arena/Terrain_V16 altına yazılır (başka levellerle paylaşılmaz).
/// Not: ArtKit'teki ArenaTerrainSurface.applyAfterBlenderImport açıkken yükseklik değiştiren bir Apply Blender Edits
/// yüzeyi genel kurallarla yeniden boyar; bu durumda bu menü yeniden çalıştırılır.
/// </summary>
public static class ArenaV16TerrainSurfaceTool
{
    const string SettingsPath = "Assets/Settings/Arena/ArenaV16TerrainSurface.asset";
    const string OutFolder = "Assets/Art/Arena/Terrain_V16";

    [MenuItem("Temari/SE417/Terrain/Apply V16 Surface", false, 420)]
    public static void Menu()
    {
        string r = Apply(true);
        Debug.Log(r);
        EditorUtility.DisplayDialog("V16 Terrain Surface", r, "OK");
    }

    public static string Apply(bool apply)
    {
        if (ArenaArtTools.Role == "Art") return "V16 surface: not applied. The arena TerrainData belongs to the level owner.";
        var s = AssetDatabase.LoadAssetAtPath<ArenaV16TerrainSurface>(SettingsPath);
        if (s == null || s.layers.Count == 0) return "V16 surface: settings missing (" + SettingsPath + ").";
        Terrain terrain = null;
        foreach (Terrain t in Object.FindObjectsOfType<Terrain>())
            if (t.terrainData != null && AssetDatabase.GetAssetPath(t.terrainData).EndsWith("SE417_Arena_TerrainData.asset")) terrain = t;
        if (terrain == null) return "V16 surface: SE417 arena terrain not found in the open scene.";

        string src = Path.GetFullPath(s.sourceFolder);
        string wfile = Path.Combine(src, s.weightsFile);
        if (!File.Exists(wfile)) return "V16 surface: weights not found: " + wfile;
        int n = s.sourceResolution, L = s.layers.Count;
        byte[] raw = File.ReadAllBytes(wfile);
        if (raw.Length != n * n * L * 4) return $"V16 surface: weights size {raw.Length} != {n}x{n}x{L}x4.";
        float[] w = new float[n * n * L];
        System.Buffer.BlockCopy(raw, 0, w, 0, raw.Length);

        // --- textures and layers
        var layers = new TerrainLayer[L];
        if (apply)
        {
            Directory.CreateDirectory(OutFolder + "/Textures");
            Directory.CreateDirectory(OutFolder + "/Layers");
        }
        Vector2 size = new Vector2(terrain.terrainData.size.x, terrain.terrainData.size.z);
        for (int i = 0; i < L; i++)
        {
            var ls = s.layers[i];
            string texSrc = Path.Combine(src, ls.textureFile);
            if (!File.Exists(texSrc)) return "V16 surface: texture missing: " + texSrc;
            if (!apply) continue;
            string texPath = OutFolder + "/Textures/" + ls.textureFile;
            File.Copy(texSrc, texPath, true);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 4; ti.maxTextureSize = s.maxTextureSize;
            ti.textureCompression = TextureImporterCompression.Compressed; ti.alphaSource = TextureImporterAlphaSource.None;
            ti.streamingMipmaps = true;
            ti.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            string lp = OutFolder + "/Layers/TL_V16_" + ls.name + ".terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(lp);
            if (layer == null) { layer = new TerrainLayer(); AssetDatabase.CreateAsset(layer, lp); }
            layer.diffuseTexture = tex; layer.normalMapTexture = null; layer.maskMapTexture = null;
            layer.tileSize = new Vector2(ls.tileSize, ls.tileSize);
            // Blender FLAT projeksiyonuyla aynı faz: terrain yerel koordinatı = offset - blender ekseni.
            float off = Mathf.Repeat(ls.tileSize - s.blenderOriginOffset, ls.tileSize);
            layer.tileOffset = new Vector2(off, off);
            layer.smoothness = ls.smoothness; layer.metallic = ls.metallic;
            layer.specular = Color.black;
            EditorUtility.SetDirty(layer);
            layers[i] = layer;
        }

        // --- alphamap: 1025 köşe ızgarası → texel merkezleri (bilinear), normalize
        int R = s.alphamapResolution;
        var maps = new float[R, R, L];
        float scale = (n - 1) / (float)R;
        double[] cov = new double[L];
        for (int z = 0; z < R; z++)
        {
            float fz = (z + 0.5f) * scale; int z0 = Mathf.Min((int)fz, n - 2); float tz = fz - z0;
            for (int x = 0; x < R; x++)
            {
                float fx = (x + 0.5f) * scale; int x0 = Mathf.Min((int)fx, n - 2); float tx = fx - x0;
                float sum = 0f;
                for (int k = 0; k < L; k++)
                {
                    float a = w[(z0 * n + x0) * L + k], b = w[(z0 * n + x0 + 1) * L + k];
                    float c = w[((z0 + 1) * n + x0) * L + k], d = w[((z0 + 1) * n + x0 + 1) * L + k];
                    float v = Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
                    maps[z, x, k] = v; sum += v;
                }
                if (sum <= 1e-6f) { maps[z, x, 0] = 1f; sum = 1f; }
                for (int k = 0; k < L; k++) { maps[z, x, k] /= sum; cov[k] += maps[z, x, k]; }
            }
        }
        var sb = new System.Text.StringBuilder();
        for (int k = 0; k < L; k++) sb.Append($"{s.layers[k].name} {cov[k] / (R * R) * 100:F1}%  ");
        if (!apply) return "V16 surface (dry run): " + sb;

        TerrainData td = terrain.terrainData;
        Undo.RegisterCompleteObjectUndo(td, "Apply V16 Surface");
        td.alphamapResolution = R;
        td.terrainLayers = layers;
        td.SetAlphamaps(0, 0, maps);
        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssets();
        return $"V16 surface applied: {L} layers, alphamap {R}, coverage {sb}. Heights unchanged.";
    }
}
