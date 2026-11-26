using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menü: Temari > Setup Pickup Beacons
/// Assets/Prefabs/Pickups altındaki bütün malzeme prefab'larına PickupBeacon ekler (sahneye dokunmaz;
/// sahnedeki malzemeler prefab'a bağlı olduğu için kendiliğinden güncellenir):
/// - Assets/Settings/PickupSettings.asset yoksa oluşturur.
/// - Assets/Art/Materials/Pickups/M_PickupGlow.mat: saydam, köşe rengini kullanan, iki yüzlü materyal
///   (Built-in render hattında Legacy Particles/Alpha Blended, URP etkinse URP Particles/Unlit).
///   Materyal asset olarak durur ki build'de shader varyantı dışarıda kalmasın.
/// - Kaçan karides gibi kendi hareketini yöneten pickup'larda model büyütülmez (boyutu sahnede ayarlanır).
/// Tekrar çalıştırılırsa yalnızca bağlantıları günceller.
/// </summary>
public static class PickupBeaconSetupTool
{
    const string PrefabFolder = "Assets/Prefabs/Pickups";
    const string SettingsPath = "Assets/Settings/PickupSettings.asset";
    const string MaterialFolder = "Assets/Art/Materials/Pickups";
    const string MaterialPath = MaterialFolder + "/M_PickupGlow.mat";
    // Köşe rengini ve saydamlığı kullanan, iki yüzlü, derinlik yazmayan shader. Proje yerleşik (Built-in) render
    // hattını kullanıyor; ileride URP'ye geçilirse URP'nin karşılığı kendiliğinden seçilir.
    const string BuiltInShader = "Legacy Shaders/Particles/Alpha Blended";
    const string UrpShader = "Universal Render Pipeline/Particles/Unlit";

    [MenuItem("Temari/Setup Pickup Beacons")]
    static void Setup()
    {
        var settings = AssetDatabase.LoadAssetAtPath<PickupSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<PickupSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }
        Material material = EnsureMaterial();
        if (material == null) return;
        AssetDatabase.SaveAssets();

        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<IngredientPickup>() == null) continue;
                PickupBeacon beacon = root.GetComponent<PickupBeacon>();
                if (beacon == null) beacon = root.AddComponent<PickupBeacon>();
                var so = new SerializedObject(beacon);
                so.FindProperty("settings").objectReferenceValue = settings;
                so.FindProperty("glowMaterial").objectReferenceValue = material;
                so.FindProperty("scaleModel").boolValue = root.GetComponent<FleeingShrimp>() == null;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                count++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        Selection.activeObject = settings;
        Debug.Log($"Malzeme işaretleri kuruldu: {count} prefab. Ayarlar: {SettingsPath}", settings);
    }

    static Material EnsureMaterial()
    {
        bool urp = GraphicsSettings.currentRenderPipeline != null;
        string shaderName = urp ? UrpShader : BuiltInShader;
        Shader shader = Shader.Find(shaderName);
        if (shader == null) { Debug.LogError($"Shader bulunamadı: {shaderName}"); return null; }

        if (!AssetDatabase.IsValidFolder("Assets/Art/Materials")) AssetDatabase.CreateFolder("Assets/Art", "Materials");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Pickups");

        var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, MaterialPath);
        }
        m.shader = shader;
        if (!urp)
        {
            // Legacy parçacık shader'ı zaten saydam, iki yüzlü ve derinlik yazmaz; rengi 2 ile çarpar.
            // Gri (0.5) ton köşe rengini olduğu gibi bırakır.
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            EditorUtility.SetDirty(m);
            return m;
        }
        // URP: saydam (alpha blend), iki yüzlü, derinlik yazmaz; renk ve opaklık mesh'in köşe renginden gelir.
        Set(m, "_Surface", 1f);
        Set(m, "_Blend", 0f);
        Set(m, "_Cull", (float)CullMode.Off);
        Set(m, "_SrcBlend", (float)BlendMode.SrcAlpha);
        Set(m, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        Set(m, "_ZWrite", 0f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Set(Material m, string property, float value)
    {
        if (m.HasProperty(property)) m.SetFloat(property, value);
    }
}
