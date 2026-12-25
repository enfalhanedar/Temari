using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Onaylı objelere Soft Cartoon materyallerini atar; değerler Settings/SoftCartoonLook.asset'ten gelir. Tekrar çalıştırılabilir.
/// - Prefab'lar (yemek, pickup'lar, wasabi, mochi): kaynak materyalin Art/Materials/SoftCartoon altındaki kopyası kullanılır.
///   Kaynaklar değişmez; menü ortamı ve süs objeleri aynı kalır.
/// - Yalnız onaylı objelerin kullandığı materyaller (topping deform, R1 pickup, arena mochi ve lotus platformu) yerinde çevrilir.
///   Eski değerleri materyalde kalır: shader Standard'a (topping'lerde Temari/ToppingDeform) alınınca eski görünüm döner.
/// Import R1 / Rebuild R1 Deform Materials ve Apply Pickup Glow kendi materyallerini Convert ile çevirir.
/// </summary>
public static class SoftCartoonSetupTool
{
    const string SettingsPath = "Assets/Settings/SoftCartoonLook.asset";
    const string CopyFolder = "Assets/Art/Materials/SoftCartoon";
    const string SurfaceShader = "Temari/SoftCartoon", ToppingShader = "Temari/SoftCartoonTopping";
    const string Level01Path = "Assets/Scenes/Level01_Kitchen.unity";
    static readonly string[] Level01Mochi = { "GP_Mochi_01", "GP_Mochi_02" };

    static SoftCartoonLookSettings Settings => AssetDatabase.LoadAssetAtPath<SoftCartoonLookSettings>(SettingsPath);

    [MenuItem("Temari/Materials/Apply Soft Cartoon")]
    static void Menu() => Debug.Log(Run());

    public static string Run()
    {
        SoftCartoonLookSettings s = Settings;
        if (s == null) return "Soft Cartoon: " + SettingsPath + " yok.";
        var log = new StringBuilder("Soft Cartoon:\n");
        foreach (Material m in s.inPlace) if (m != null) Convert(m);
        foreach (var p in s.pairs) if (p.source != null && p.copy != null) Refresh(p, s);

        foreach (GameObject prefab in s.prefabs)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            if (string.IsNullOrEmpty(path)) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int n = 0;
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) n += Assign(r, KindOf(path, r), s);
                if (n > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                log.AppendLine($"- {prefab.name}: {n} yuva değişti");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        RiceSettings rice = s.thrownRice;
        if (rice != null && rice.riceMaterial != null && rice.riceMaterial.shader.name == "Standard")
        {
            rice.riceMaterial = CopyOf(rice.riceMaterial, SoftCartoonLookSettings.Kind.Rice, s);
            EditorUtility.SetDirty(rice);
            log.AppendLine("- fırlatılan pirinç: materyal değişti");
        }
        EditorUtility.SetDirty(s);
        AssetDatabase.SaveAssets();
        log.AppendLine($"{s.pairs.Count} kopya, {s.inPlace.Length} yerinde materyal.");
        return log.ToString();
    }

    /// <summary>
    /// Level01'in mochi platformları model örneğidir, materyal sahnede atanır. Sahneyi kaydetmez. Build Level bu iki objeyi
    /// yeniden kurarsa tekrar çalıştırılır.
    /// </summary>
    [MenuItem("Temari/Materials/Apply Soft Cartoon To Level01 Mochi")]
    static void MenuLevel01() => Debug.Log(ApplyLevel01Mochi());

    public static string ApplyLevel01Mochi()
    {
        SoftCartoonLookSettings s = Settings;
        var scene = EditorSceneManager.GetActiveScene();
        if (s == null || scene.path != Level01Path) return "Soft Cartoon: önce Level01_Kitchen sahnesini aç.";
        int n = 0;
        foreach (MeshRenderer r in Object.FindObjectsOfType<MeshRenderer>(true))
        {
            if (System.Array.IndexOf(Level01Mochi, r.name) < 0) continue;
            Undo.RecordObject(r, "Soft Cartoon Mochi");
            int c = Assign(r, SoftCartoonLookSettings.Kind.Default, s);
            if (c > 0) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            n += c;
        }
        if (n > 0) EditorSceneManager.MarkSceneDirty(scene);
        EditorUtility.SetDirty(s);
        AssetDatabase.SaveAssets();
        return $"Soft Cartoon: {n} mochi yuvası değişti (sahne kaydedilmedi).";
    }

    /// <summary>Opak bir materyali yerinde Soft Cartoon'a çevirir; dokular, renkler ve diğer değerler korunur.</summary>
    public static void Convert(Material m) => Convert(m, SoftCartoonLookSettings.Kind.Default, Settings);

    static void Convert(Material m, SoftCartoonLookSettings.Kind kind, SoftCartoonLookSettings s)
    {
        if (m == null || s == null) return;
        bool topping = m.shader.name == "Temari/ToppingDeform" || m.shader.name == ToppingShader;
        Shader shader = Shader.Find(topping ? ToppingShader : SurfaceShader);
        if (shader == null) { Debug.LogWarning("Soft Cartoon shader'ı bulunamadı: " + m.name); return; }
        int queue = m.renderQueue;
        if (m.shader != shader) { m.shader = shader; m.renderQueue = queue; }

        bool rice = kind == SoftCartoonLookSettings.Kind.Rice, face = kind == SoftCartoonLookSettings.Kind.Wasabi;
        m.SetColor("_ShadeTint", s.shadeTint);
        m.SetFloat("_RampCenter", rice ? s.riceRampCenter : s.rampCenter);
        m.SetFloat("_RampSoft", s.rampSoftness);
        m.SetFloat("_Sheen", s.sheen);
        m.SetFloat("_Rim", s.rim);
        m.SetFloat("_Split", s.split);
        m.SetFloat("_Scatter", s.scatter);
        m.SetFloat("_Richness", s.richness);
        m.SetFloat("_Brightness", rice ? s.riceBrightness : s.brightness);
        m.SetFloat("_MipBias", s.mipBias);
        m.SetFloat("_ReliefScale", s.relief);
        if (m.HasProperty("_FaceProtect"))
        {
            m.SetFloat("_FaceProtect", face ? 1f : 0f);
            if (face) m.EnableKeyword("_FACE_PROTECT"); else m.DisableKeyword("_FACE_PROTECT");
        }
        EditorUtility.SetDirty(m);
    }

    static SoftCartoonLookSettings.Kind KindOf(string prefabPath, Renderer r)
    {
        if (prefabPath.Contains("Hazard_Wasabi")) return SoftCartoonLookSettings.Kind.Wasabi;
        return prefabPath.Contains("/Dishes/") && r.GetComponentInParent<ToppingPart>(true) == null
            ? SoftCartoonLookSettings.Kind.Rice : SoftCartoonLookSettings.Kind.Default;
    }

    static int Assign(Renderer r, SoftCartoonLookSettings.Kind kind, SoftCartoonLookSettings s)
    {
        Material[] mats = r.sharedMaterials;
        int n = 0;
        for (int i = 0; i < mats.Length; i++)
        {
            Material src = mats[i];
            // Saydam materyaller (kabarcık) ve çevrilmiş olanlar atlanır.
            if (src == null || src.shader.name != "Standard" || src.renderQueue >= 2500) continue;
            mats[i] = CopyOf(src, kind, s);
            n++;
        }
        if (n > 0) r.sharedMaterials = mats;
        return n;
    }

    static Material CopyOf(Material src, SoftCartoonLookSettings.Kind kind, SoftCartoonLookSettings s)
    {
        var pair = s.pairs.FirstOrDefault(p => p.source == src && p.kind == kind);
        if (pair != null && pair.copy != null) return pair.copy;
        if (!AssetDatabase.IsValidFolder(CopyFolder)) AssetDatabase.CreateFolder("Assets/Art/Materials", "SoftCartoon");
        string path = AssetDatabase.GenerateUniqueAssetPath($"{CopyFolder}/{src.name}_SoftCartoon.mat");
        if (pair == null) { pair = new SoftCartoonLookSettings.Pair { source = src, kind = kind }; s.pairs.Add(pair); }
        pair.copy = new Material(src);
        AssetDatabase.CreateAsset(pair.copy, path);
        Refresh(pair, s);
        return pair.copy;
    }

    static void Refresh(SoftCartoonLookSettings.Pair p, SoftCartoonLookSettings s)
    {
        if (p.copy.parent != null) p.copy.parent = null;   // kaynak Material Variant ise kopya bağımsız olur
        p.copy.shader = p.source.shader;
        p.copy.CopyPropertiesFromMaterial(p.source);
        p.copy.renderQueue = p.source.renderQueue;
        Convert(p.copy, p.kind, s);
    }
}
