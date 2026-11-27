using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Menü: Temari > Setup Rice Throw
/// - Assets/Settings/RiceSettings.asset yoksa oluşturur (varsa değerlerine dokunmaz).
/// - Assets/Art/Materials/Rice: nişan çizgisinin noktalı dokusu, ensō halkası dokusu ve materyalleri,
///   topağın krem rengi materyali. Boş olan materyal alanlarını doldurur.
/// - Açık sahnedeki her TemariRiceThrower'a ayarları bağlar (Undo ile geri alınabilir) ve sahneyi kaydetmeyi sorar.
/// Tekrar çalıştırılırsa dokuları yeniden üretir, bağlantıları günceller.
/// </summary>
public static class RiceSetupTool
{
    const string SettingsPath = "Assets/Settings/RiceSettings.asset";
    const string Folder = "Assets/Art/Materials/Rice";
    const string BuiltInShader = "Legacy Shaders/Particles/Alpha Blended";
    const string UrpShader = "Universal Render Pipeline/Particles/Unlit";

    [MenuItem("Temari/Setup Rice Throw")]
    public static void Setup()
    {
        RiceSettings settings = EnsureSettings();
        if (!AssetDatabase.IsValidFolder("Assets/Art/Materials")) AssetDatabase.CreateFolder("Assets/Art", "Materials");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Rice");

        Texture2D dot = SaveTexture("FX_RiceAimDot", 64, 32, Dot, TextureWrapMode.Repeat);
        Texture2D ring = SaveTexture("FX_RiceAimRing", 256, 256, Enso, TextureWrapMode.Clamp);
        Material line = TransparentMaterial("M_RiceAimLine", dot);
        Material ringMat = TransparentMaterial("M_RiceAimRing", ring);
        Material rice = RiceMaterial();
        if (line == null || ringMat == null) return;

        if (settings.aimLineMaterial == null) settings.aimLineMaterial = line;
        if (settings.aimRingMaterial == null) settings.aimRingMaterial = ringMat;
        if (settings.riceMaterial == null) settings.riceMaterial = rice;
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();

        int count = AssignInScene(settings);
        Selection.activeObject = settings;
        if (count == 0)
        {
            string scene = SceneManager.GetActiveScene().name;
            Debug.LogWarning($"Setup Rice Throw: '{scene}' sahnesinde Temari (TemariRiceThrower) yok. Level sahnesini açıp tekrar çalıştırın.");
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("Setup Rice Throw", $"'{scene}' sahnesinde Temari bulunamadı; ayarlar bağlanmadı.\n\nLevel sahnesini açıp tekrar çalıştırın.", "Tamam");
            return;
        }
        Debug.Log($"Pirinç atışı kuruldu: {count} TemariRiceThrower bağlandı. Ayarlar: {SettingsPath}", settings);
    }

    static RiceSettings EnsureSettings()
    {
        var settings = AssetDatabase.LoadAssetAtPath<RiceSettings>(SettingsPath);
        if (settings != null) return settings;
        settings = ScriptableObject.CreateInstance<RiceSettings>();
        AssetDatabase.CreateAsset(settings, SettingsPath);
        return settings;
    }

    static int AssignInScene(RiceSettings settings)
    {
        Scene scene = SceneManager.GetActiveScene();
        int count = 0, changed = 0;
        foreach (TemariRiceThrower thrower in Object.FindObjectsOfType<TemariRiceThrower>(true))
        {
            count++;
            var so = new SerializedObject(thrower);
            SerializedProperty p = so.FindProperty("riceSettings");
            if (p.objectReferenceValue == settings) continue;
            Undo.RecordObject(thrower, "Setup Rice Throw");
            p.objectReferenceValue = settings;
            so.ApplyModifiedProperties();
            changed++;
        }
        if (changed == 0) return count;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!Application.isBatchMode &&
            EditorUtility.DisplayDialog("Setup Rice Throw", "Pirinç ayarları sahnedeki Temari'ye bağlandı. Sahne şimdi kaydedilsin mi?", "Kaydet", "Sonra"))
            EditorSceneManager.SaveScene(scene);
        return count;
    }

    // ------------------------------------------------------------------ materyaller

    static Material TransparentMaterial(string name, Texture2D texture)
    {
        bool urp = GraphicsSettings.currentRenderPipeline != null;
        string shaderName = urp ? UrpShader : BuiltInShader;
        Shader shader = Shader.Find(shaderName);
        if (shader == null) { Debug.LogError($"Shader bulunamadı: {shaderName}"); return null; }

        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.mainTexture = texture;
        if (urp)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", (float)CullMode.Off);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        // Legacy parçacık shader'ı rengi 2 ile çarpar: gri (0.5) ton köşe ve blok rengini olduğu gibi bırakır.
        else if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Topak: pişmiş pirinç gibi sıcak krem, hafif parlak.</summary>
    static Material RiceMaterial()
    {
        string path = $"{Folder}/M_Rice.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        Shader shader = GraphicsSettings.currentRenderPipeline != null
            ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        m = new Material(shader) { color = new Color(0.96f, 0.94f, 0.87f) };
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.3f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.3f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ------------------------------------------------------------------ dokular

    static Texture2D SaveTexture(string name, int w, int h, System.Func<float, float, Color> pixel, TextureWrapMode wrap)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var colors = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                colors[y * w + x] = pixel((x + 0.5f) / w, (y + 0.5f) / h);
        tex.SetPixels(colors);
        string path = $"{Folder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true;
        importer.wrapMode = wrap;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>Noktalı çizginin bir tekrarı: ortada yumuşak kenarlı, hafif yassı bir pirinç tanesi.</summary>
    static Color Dot(float u, float v)
    {
        Vector2 p = new Vector2((u - 0.5f) / 0.34f, (v - 0.5f) / 0.42f);
        float a = 1f - Smooth(0.75f, 1f, p.magnitude);
        return new Color(1f, 1f, 1f, a);
    }

    /// <summary>
    /// Ensō: fırçayla tek darbede çizilmiş çember. Kalınlık darbe boyunca değişir, sonunda incelip açık kalır;
    /// kenarlar kâğıda işlemiş mürekkep gibi hafif pürüzlü.
    /// </summary>
    static Color Enso(float u, float v)
    {
        Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
        float r = p.magnitude;
        float angle = Mathf.Atan2(p.y, p.x) / (2f * Mathf.PI);
        float t = Mathf.Repeat(angle + 0.15f, 1f);                       // darbe 0'dan 1'e ilerler
        if (t > 0.9f) return Color.clear;                                 // darbenin bittiği boşluk
        float thickness = Mathf.Lerp(0.2f, 0.07f, t / 0.9f) * (1f + 0.15f * Mathf.Sin(t * 37f));
        float rough = (Mathf.PerlinNoise(u * 40f, v * 40f) - 0.5f) * 0.035f;
        float d = Mathf.Abs(r - 0.78f + rough) - thickness * 0.5f;
        float a = 1f - Smooth(-0.015f, 0.015f, d);
        a *= Mathf.Lerp(1f, 0.75f, Mathf.PerlinNoise(u * 12f + 3f, v * 12f));   // kuru fırça izleri
        return new Color(1f, 1f, 1f, Mathf.Clamp01(a));
    }

    static float Smooth(float edge0, float edge1, float x)
    {
        float k = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return k * k * (3f - 2f * k);
    }
}
