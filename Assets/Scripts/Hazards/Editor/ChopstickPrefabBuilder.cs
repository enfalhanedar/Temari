using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menü: Temari > Create Chopstick Prefab
/// Dönen chopstick engelinin prefab'ını ve görünüşünü hazırlar:
/// - Ahşap damarlı ve sakura desenli kumaş dokularını (PNG) kodla çizer: Assets/Art/Textures
/// - Mat ahşap, kumaş ve şerit malzemelerini oluşturur: Assets/Art/Materials/Chopstick
/// - Prefab'ı kaydeder: Assets/Prefabs/Hazards/Hazard_Chopsticks.prefab
///   (Rigidbody + SpinningChopsticks + ChopstickModel + her çubuğa bir MeshCollider)
/// - Açık sahnede, Scene görünümünün baktığı yere bir örnek koyar ve seçer (Ctrl+Z ile geri alınır).
/// Tekrar çalıştırılırsa dokular yeniden çizilir, prefab güncellenir (sahnedeki bağlantılar korunur).
/// </summary>
public static class ChopstickPrefabBuilder
{
    const string TextureFolder = "Assets/Art/Textures";
    const string MaterialFolder = "Assets/Art/Materials/Chopstick";
    const string PrefabFolder = "Assets/Prefabs/Hazards";
    const string PrefabPath = PrefabFolder + "/Hazard_Chopsticks.prefab";
    const string HazardSettingsPath = "Assets/Settings/HazardSettings.asset";
    const string PhysicMaterialPath = "Assets/Settings/Chopstick.physicMaterial";

    // Renkler: bal rengi ahşap, kırmızıdan sakura pembesine kumaş, krem-altın şerit
    static readonly Color Honey = new Color(0.96f, 0.76f, 0.48f);
    static readonly Color HoneyDark = new Color(0.80f, 0.56f, 0.31f);
    static readonly Color FabricRed = new Color(0.91f, 0.29f, 0.33f);
    static readonly Color FabricPink = new Color(0.99f, 0.72f, 0.76f);
    static readonly Color Cream = new Color(1.00f, 0.95f, 0.86f);
    static readonly Color TrimGold = new Color(0.95f, 0.82f, 0.52f);

    // Doku ölçüleri: UV'nin u'su metre cinsinden çubuk boyu, v'si çevre (0-1).
    const float WoodTileLength = 2f;   // ahşap dokusu çubuk boyunca 2 m'de bir tekrar eder
    const int FabricWraps = 3;         // kumaş dokusu 3 sargı turunda bir tekrar eder: çiçekler sıra sıra dizilmez

    // Sakura çiçekleri: doku içindeki yer (0-1), büyüklük (doku genişliğine oran), dönüş (derece)
    static readonly Vector4[] Flowers =
    {
        new Vector4(0.08f, 0.12f, 0.042f, 10f), new Vector4(0.41f, 0.29f, 0.030f, 40f),
        new Vector4(0.73f, 0.07f, 0.037f, 70f), new Vector4(0.22f, 0.55f, 0.035f, 25f),
        new Vector4(0.58f, 0.66f, 0.045f, 55f), new Vector4(0.89f, 0.47f, 0.028f, 5f),
        new Vector4(0.33f, 0.88f, 0.033f, 80f),
    };

    /// <summary>Çubukları yandan biraz basık gösteren ölçek (playtest'te Z = 0.8 daha hoş bulundu).</summary>
    public static readonly Vector3 DefaultScale = new Vector3(1f, 1f, 0.8f);

    [MenuItem("Temari/Create Chopstick Prefab")]
    static void Create()
    {
        GameObject prefab = CreatePrefabAsset();

        // ---- Önizleme için sahneye bir örnek ----
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(instance, "Create Chopstick Prefab");
        SceneView view = SceneView.lastActiveSceneView;
        if (view != null) instance.transform.position = view.pivot;
        Selection.activeGameObject = instance;
        if (view != null) view.FrameSelected();

        Debug.Log($"Chopstick prefab hazır: {PrefabPath}. Sahneye bir örnek kondu; ayarları Inspector'daki ChopstickModel'den değiştirebilirsin.", prefab);
    }

    /// <summary>Prefab varsa onu, yoksa yeni oluşturup döndürür (Wood Park kurulumu kullanır).</summary>
    public static GameObject LoadOrCreatePrefab()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        return prefab != null ? prefab : CreatePrefabAsset();
    }

    /// <summary>Dokuları, malzemeleri ve prefab'ı oluşturur ya da günceller.</summary>
    public static GameObject CreatePrefabAsset()
    {
        EnsureFolder(TextureFolder);
        EnsureFolder(MaterialFolder);
        EnsureFolder(PrefabFolder);

        // Prefab'daki varsayılan ölçülerden doku oranlarını al: desen sündürülmüş görünmesin.
        var probe = new GameObject("probe");
        probe.AddComponent<MeshCollider>();
        probe.AddComponent<MeshCollider>();
        probe.AddComponent<MeshCollider>();
        ChopstickModel defaults = probe.AddComponent<ChopstickModel>();
        float wrapPitch = defaults.wrapPitch;
        float fabricCircumference = 2f * Mathf.PI * defaults.handleRadius * (1f + defaults.fabricThickness);
        float woodCircumference = 2f * Mathf.PI * defaults.handleRadius;
        Object.DestroyImmediate(probe);

        Texture2D wood = SaveTexture(DrawWood(512, Mathf.RoundToInt(512 * woodCircumference / WoodTileLength)), "T_ChopstickWood");
        int fabricHeight = 512;
        float fabricTileLength = wrapPitch * FabricWraps;
        int fabricWidth = Mathf.Max(16, Mathf.RoundToInt(fabricHeight * fabricTileLength / fabricCircumference));
        Texture2D fabric = SaveTexture(DrawFabric(fabricWidth, fabricHeight), "T_ChopstickFabric");

        Material woodMat = MakeMaterial("M_ChopstickWood", Color.white, wood, new Vector2(1f / WoodTileLength, 1f), 0.12f);
        Material fabricMat = MakeMaterial("M_ChopstickFabric", Color.white, fabric, new Vector2(1f / fabricTileLength, 1f), 0.05f);
        Material trimMat = MakeMaterial("M_ChopstickTrim", TrimGold, null, Vector2.one, 0.3f);

        // ---- Prefab ----
        var root = new GameObject("Hazard_Chopsticks");
        root.transform.localScale = DefaultScale;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var physicMaterial = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(PhysicMaterialPath);
        for (int i = 0; i < 3; i++) // iki çubuk + dönme tabanı
        {
            var col = root.AddComponent<MeshCollider>();
            col.convex = true;
            col.sharedMaterial = physicMaterial;
        }

        var spinner = root.AddComponent<SpinningChopsticks>();
        var so = new SerializedObject(spinner);
        so.FindProperty("settings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<HazardSettings>(HazardSettingsPath);
        so.ApplyModifiedPropertiesWithoutUndo();

        root.AddComponent<ChopstickModel>(); // MeshFilter ve MeshRenderer'ı kendisi ekler, collider'ları bağlar
        Material hubMat = MakeMaterial("M_ChopstickHub", new Color(0.72f, 0.52f, 0.34f), wood, new Vector2(1f / WoodTileLength, 1f), 0.12f);
        root.GetComponent<MeshRenderer>().sharedMaterials = new[] { woodMat, fabricMat, trimMat, hubMat };

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    // ------------------------------------------------------------------ dokular

    /// <summary>Bal rengi ahşap: çubuk boyunca uzanan, hafif dalgalı damarlar ve yumuşak renk farkları.</summary>
    static Texture2D DrawWood(int width, int height)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGB24, true);
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (float)x / width, v = (float)y / height;
                // Her iki yönde de tekrar eden dalgalanma: dokuda dikiş görünmez.
                float wobble = 0.030f * Mathf.Sin(2f * Mathf.PI * (1f * u + v)) +
                               0.010f * Mathf.Sin(2f * Mathf.PI * (3f * u - 2f * v));
                float rings = Mathf.Sin(2f * Mathf.PI * 7f * (v + wobble));
                float grain = Mathf.Pow(Mathf.Abs(rings), 10f);                  // ince, seyrek koyu damarlar
                float fine = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (41f * v + 2f * u + 3f * wobble));
                float patch = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (u + 2f * v)) * Mathf.Sin(2f * Mathf.PI * 2f * u);

                Color c = Color.Lerp(Honey, HoneyDark, 0.32f * grain + 0.06f * fine + 0.10f * patch);
                pixels[y * width + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    /// <summary>
    /// Kumaş sargı: çapraz şeritler (her tur bir şerit), kırmızıdan sakura pembesine geçen katmanlar,
    /// şerit kenarlarında koyu kıvrım çizgisi ve krem sakura çiçekleri.
    /// Çapraz şerit, modeldeki sarmal kabarıklıkla aynı hizadadır.
    /// </summary>
    static Texture2D DrawFabric(int width, int height)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGB24, true);
        var pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (float)x / width, v = (float)y / height;
                float band = Frac(FabricWraps * u + v);        // 0-1: bir sargı turunun içindeki yer
                float turn = Mathf.Floor(FabricWraps * u + v); // kaçıncı tur: turlar arasında hafif ton farkı

                // Her tur kırmızıdan pembeye açılır; üst üste binen kenar koyu bir kıvrım çizgisi bırakır.
                Color c = Color.Lerp(FabricRed, FabricPink, 0.15f + 0.55f * Smooth(0.05f, 1f, band));
                c = Color.Lerp(c, FabricPink, 0.12f * Frac(turn * 0.618f));
                c *= Mathf.Lerp(0.70f, 1f, Smooth(0f, 0.07f, band));
                // Kenardaki ince krem iplik
                c = Color.Lerp(c, Cream, 0.55f * (1f - Smooth(0.07f, 0.10f, band)) * Smooth(0.04f, 0.07f, band));

                // Sakura çiçekleri: farklı büyüklükte, dönük ve dağınık
                foreach (Vector4 f in Flowers)
                {
                    float dx = WrapDelta(x - f.x * width, width), dy = WrapDelta(y - f.y * height, height);
                    float radius = f.z * height;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                    if (r > 1.1f) continue;
                    float angle = Mathf.Atan2(dy, dx) + f.w * Mathf.Deg2Rad;
                    float petal = 0.55f + 0.45f * Mathf.Abs(Mathf.Cos(2.5f * angle)); // 5 yaprak
                    if (r < petal) c = r < 0.22f ? Color.Lerp(Cream, FabricRed, 0.35f) : Color.Lerp(Cream, FabricPink, 0.15f);
                }
                pixels[y * width + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    static float Frac(float value) => value - Mathf.Floor(value);
    /// <summary>Shader'lardaki smoothstep: x, edge0..edge1 arasında 0'dan 1'e yumuşakça geçer. (Mathf.SmoothStep farklı çalışır.)</summary>
    static float Smooth(float edge0, float edge1, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, x));
    static float WrapDelta(float d, float size) => d - size * Mathf.Round(d / size);

    // ------------------------------------------------------------------ asset yardımcıları

    static Texture2D SaveTexture(Texture2D tex, string name)
    {
        string path = $"{TextureFolder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 4;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MakeMaterial(string name, Color color, Texture2D texture, Vector2 tiling, float smoothness)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        // Mat, yumuşak görünüm: metalik değil, düşük parlaklık.
        SetColor(material, color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
        if (material.HasProperty("_SpecularHighlights")) material.SetFloat("_SpecularHighlights", 1f);
        foreach (string prop in new[] { "_BaseMap", "_MainTex" })
        {
            if (!material.HasProperty(prop)) continue;
            material.SetTexture(prop, texture);
            material.SetTextureScale(prop, tiling);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static void SetColor(Material material, Color color)
    {
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
    }

    static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
