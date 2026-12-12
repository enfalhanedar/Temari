using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Blender'dan gelen FBX'leri (Assets/Art/Blender altı) her import'ta aynı biçimde hazırlar:
/// - Animasyon, kamera ve ışık alınmaz; ölçek metre olarak kalır; mesh'ler okunabilir (yol ağı için).
/// - Adı "_COL" ile biten mesh'ler görünmez MeshCollider olur (dönen engellerde konveks).
/// - Materyallere BlenderImportSettings'teki parlaklık, metaliklik, saydamlık ve ışıma uygulanır. Bu yalnızca FBX'in
///   içindeki materyaller içindir: Temari > Extract Blender Materials ile projeye çıkarılan (.mat) materyaller
///   Unity'de düzenlenir ve burada değiştirilmez.
/// Blender'da tekrar export edip Unity'ye dönünce hepsi kendiliğinden yeniden uygulanır.
/// Gameplay script'leri ve fizik bileşenleri FBX'te değil, prefab kökünde durur; bu yüzden etkilenmez.
/// </summary>
public class BlenderModelPostprocessor : AssetPostprocessor
{
    static BlenderImportSettings settings;
    static BlenderImportSettings Settings => settings != null ? settings : (settings = BlenderImportSettings.Load());

    bool InModelFolder => assetPath.Replace('\\', '/').StartsWith(Settings.modelFolder);

    /// <summary>Kurallar değişince artırılır: Unity Blender modellerini kendiliğinden yeniden içe aktarır.</summary>
    public override uint GetVersion() => 3;

    /// <summary>Mutfak (Level 1) FBX'leri: ek kurallar yalnızca bunlara uygulanır, Momentum Arena etkilenmez.</summary>
    bool InKitchenFolder => assetPath.Replace('\\', '/').Contains("/Level01_Kitchen/");

    /// <summary>
    /// Blender Custom Properties (ör. chopstick'in speedMultiplier'ı) BlenderUserProperties bileşenine yazılır.
    /// </summary>
    void OnPostprocessGameObjectWithUserProperties(GameObject go, string[] names, object[] values)
    {
        if (!InKitchenFolder) return;
        BlenderUserProperties props = null;
        for (int i = 0; i < names.Length; i++)
        {
            float v;
            switch (values[i])
            {
                case float f: v = f; break;
                case double d: v = (float)d; break;
                case int n: v = n; break;
                default: continue;
            }
            if (props == null) props = go.AddComponent<BlenderUserProperties>();
            props.values.Add(new BlenderUserProperties.Entry { name = names[i], value = v });
        }
    }

    /// <summary>
    /// Yeni gelen dokular (ilk import) için doğru tip: normal map'ler NormalMap, yaprak kartları alpha'lı ve
    /// mip seviyelerinde kapsamayı koruyan (uzaktan bakınca kartlar incelip kaybolmaz). Mevcut dokulara dokunulmaz.
    /// </summary>
    void OnPreprocessTexture()
    {
        if (!assetImporter.importSettingsMissing) return;
        string path = assetPath.Replace('\\', '/');
        if (!path.StartsWith(Settings.modelFolder)) return;
        var importer = (TextureImporter)assetImporter;
        string file = System.IO.Path.GetFileNameWithoutExtension(path);
        if (file.Contains("_nor_gl") || file.EndsWith("_Normal"))
            importer.textureType = TextureImporterType.NormalMap;
        if (file.EndsWith("Cards") || file.Contains("Cards_"))
        {
            importer.alphaIsTransparency = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.45f;
        }
        if (file.EndsWith("_2k")) importer.maxTextureSize = 1024;      // mutfak için 1K yeterli
    }

    void OnPreprocessModel()
    {
        settings = null; // ayarlar değişmiş olabilir: her import'ta yeniden oku
        if (!InModelFolder) return;
        var importer = (ModelImporter)assetImporter;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.useFileScale = true;
        importer.globalScale = 1f;
        importer.addCollider = false;
        // Wasabi'nin yol ağı (LevelNavMesh) oyun sırasında collider mesh'lerinden üretilir; build'de bunun için
        // mesh'lerin CPU'dan okunabilir olması gerekir (Editor'da okunamasa da çalışır, build'de çalışmaz).
        importer.isReadable = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
    }

    void OnPostprocessModel(GameObject root)
    {
        if (!InModelFolder) return;
        string suffix = Settings.collisionSuffix;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!IsCollision(t.name, suffix)) continue;
            var filter = t.GetComponent<MeshFilter>();
            if (filter == null) continue;
            var col = t.gameObject.AddComponent<MeshCollider>();
            col.sharedMesh = filter.sharedMesh;
            col.convex = HasAncestorWithPrefix(t, Settings.convexRootPrefix);
            Object.DestroyImmediate(t.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(filter);
        }
    }

    void OnPostprocessMaterial(Material material)
    {
        if (!InModelFolder) return;
        BlenderImportSettings.MaterialOverride o = Settings.Find(CleanName(material.name));
        SetFloat(material, "_Smoothness", o != null ? o.smoothness : Settings.defaultSmoothness);
        SetFloat(material, "_Metallic", o != null ? o.metallic : 0f);
        if (o == null) return;

        if (o.transparent) MakeTransparent(material, o.alpha);
        if (o.emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", o.emissionColor);
            if (o.emissionFromBaseMap && material.HasProperty("_EmissionMap") && material.HasProperty("_BaseMap"))
                material.SetTexture("_EmissionMap", material.GetTexture("_BaseMap"));
        }
    }

    // ------------------------------------------------------------------ yardımcılar

    /// <summary>"Ad_COL" ya da Unity'nin çakışan adlara eklediği "Ad_COL.001" / "Ad_COL 1" biçimleri.</summary>
    static bool IsCollision(string name, string suffix)
    {
        int i = name.LastIndexOf(suffix, System.StringComparison.Ordinal);
        if (i < 0) return false;
        string rest = name.Substring(i + suffix.Length);
        return rest.Length == 0 || rest[0] == '.' || rest[0] == ' ';
    }

    static bool HasAncestorWithPrefix(Transform t, string prefix)
    {
        if (string.IsNullOrEmpty(prefix)) return false;
        for (Transform p = t; p != null; p = p.parent)
            if (p.name.StartsWith(prefix)) return true;
        return false;
    }

    static string CleanName(string name)
    {
        int dot = name.IndexOf('.');
        return dot > 0 ? name.Substring(0, dot) : name;
    }

    static void SetFloat(Material m, string prop, float value)
    {
        if (m.HasProperty(prop)) m.SetFloat(prop, value);
    }

    /// <summary>URP Lit'i saydam (alpha blend) yapar.</summary>
    static void MakeTransparent(Material m, float alpha)
    {
        SetFloat(m, "_Surface", 1f);
        SetFloat(m, "_Blend", 0f);
        SetFloat(m, "_SrcBlend", (float)BlendMode.SrcAlpha);
        SetFloat(m, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        SetFloat(m, "_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        if (m.HasProperty("_BaseColor"))
        {
            Color c = m.GetColor("_BaseColor"); c.a = alpha; m.SetColor("_BaseColor", c);
        }
    }
}
