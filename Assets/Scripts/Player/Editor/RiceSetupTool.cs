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
/// - Karides ve Wasabi prefab'larına RiceCling ekler (gövdeye tutunan pirinç kümeleri).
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
        // Kümelerdeki taneler aynı mesh ve materyali kullanır: GPU instancing ile toplu çizilsin.
        if (settings.riceMaterial != null && !settings.riceMaterial.enableInstancing)
        {
            settings.riceMaterial.enableInstancing = true;
            EditorUtility.SetDirty(settings.riceMaterial);
        }
        AssetDatabase.SaveAssets();
        int clingCount = SetupClingPrefabs();
        Debug.Log($"Pirinç kümeleri: {clingCount} karakter prefab'ına RiceCling eklendi/güncellendi.");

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

    // ------------------------------------------------------------------ canlılar (prefab'lar; sahneye dokunmaz)

    /// <summary>
    /// Karides ve Wasabi prefab'larına RiceCling ekler; kütle tam isabet noktasında oluşur. Kütle boyutu modelin
    /// boyundan hesaplanır. Tekrar çalıştırılırsa değerleri yeniler.
    /// </summary>
    static int SetupClingPrefabs()
    {
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool shrimp = root.GetComponent<FleeingShrimp>() != null;
                bool wasabi = root.GetComponent<WasabiMotor>() != null;
                if (!shrimp && !wasabi) continue;

                Transform surface = shrimp ? ShrimpModel(root) : root.transform.Find("Visual");
                if (surface == null) { Debug.LogWarning($"RiceCling: {path} içinde model bulunamadı.", root); continue; }

                // Kütle boyutu karakterin boyuyla oranlı: ~1 m'lik Wasabi'de tam boy, küçük karideste biraz küçük.
                Bounds bounds = new Bounds(surface.position, Vector3.zero);
                bool any = false;
                foreach (MeshRenderer r in surface.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
                }
                float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                float multiplier = Mathf.Clamp(longest, 0.7f, 1.2f);

                // Kütle gövdenin gerçek yüzeyini izlesin diye modelin köşe noktaları oyunda (build'de de) okunabilmeli.
                foreach (MeshFilter mf in surface.GetComponentsInChildren<MeshFilter>(true))
                {
                    string modelPath = mf.sharedMesh != null ? AssetDatabase.GetAssetPath(mf.sharedMesh) : null;
                    if (string.IsNullOrEmpty(modelPath) || !(AssetImporter.GetAtPath(modelPath) is ModelImporter importer) || importer.isReadable) continue;
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                    Debug.Log($"RiceCling: {modelPath} için Read/Write açıldı (kütle gövde yüzeyini izlesin).");
                }

                RiceCling cling = root.GetComponent<RiceCling>();
                if (cling == null) cling = root.AddComponent<RiceCling>();
                var so = new SerializedObject(cling);
                so.FindProperty("surfaceRoot").objectReferenceValue = surface;
                so.FindProperty("excludedParts").arraySize = 0;            // tam isabet noktası: her gövde parçası
                so.FindProperty("maxClusters").intValue = 3;
                so.FindProperty("sizeMultiplier").floatValue = multiplier;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"RiceCling: {path} (model boyu {longest:0.00} m, kütle çarpanı {multiplier:0.00})");
                count++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        return count;
    }

    static Transform ShrimpModel(GameObject root)
    {
        var animator = root.GetComponent<ShrimpHopAnimator>();
        if (animator != null)
        {
            var model = new SerializedObject(animator).FindProperty("model").objectReferenceValue as Transform;
            if (model != null) return model;
        }
        return root.transform.childCount > 0 ? root.transform.GetChild(0) : null;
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
