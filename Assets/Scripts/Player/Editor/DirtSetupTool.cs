using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menü: Temari > Setup Dirt (level sahnesi açıkken)
/// - Assets/Art/Materials/Dirt: toprak kırıntılarının üç tonlu materyali (koyu toprak, toprak, yosunlu toprak).
/// - Assets/Settings/DirtSettings.asset yoksa oluşturur; boş materyal listesini doldurur, diğer değerlere dokunmaz.
/// - Açık sahnedeki Temari'ye TemariDirt ekler ve ayarları bağlar (Undo ile geri alınabilir), sahneyi kaydetmeyi sorar.
/// </summary>
public static class DirtSetupTool
{
    const string SettingsPath = "Assets/Settings/DirtSettings.asset";
    const string MaterialFolder = "Assets/Art/Materials/Dirt";

    [MenuItem("Temari/Setup Dirt")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        TemariController[] temaris = Object.FindObjectsOfType<TemariController>(true);
        if (temaris.Length == 0)
        {
            Warn($"'{scene.name}' sahnesinde Temari yok. Level sahnesini açıp tekrar çalıştırın.");
            return;
        }

        var settings = AssetDatabase.LoadAssetAtPath<DirtSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<DirtSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }
        if (settings.materials == null || settings.materials.Length == 0 || System.Array.Exists(settings.materials, m => m == null))
            settings.materials = new[]
            {
                CrumbMaterial("M_Crumb_Dark", new Color(0.29f, 0.2f, 0.13f)),
                CrumbMaterial("M_Crumb_Soil", new Color(0.42f, 0.3f, 0.19f)),
                CrumbMaterial("M_Crumb_Moss", new Color(0.36f, 0.33f, 0.19f)),
            };
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();

        int changed = 0;
        foreach (TemariController temari in temaris)
        {
            TemariDirt dirt = temari.GetComponent<TemariDirt>();
            if (dirt == null) { dirt = Undo.AddComponent<TemariDirt>(temari.gameObject); changed++; }
            var so = new SerializedObject(dirt);
            if (so.FindProperty("settings").objectReferenceValue != settings)
            {
                Undo.RecordObject(dirt, "Setup Dirt");
                so.FindProperty("settings").objectReferenceValue = settings;
                so.ApplyModifiedProperties();
                changed++;
            }
        }
        Selection.activeObject = settings;
        Debug.Log($"Kirlenme kuruldu: {temaris.Length} Temari, ayarlar {SettingsPath}.", settings);
        if (changed == 0) return;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!Application.isBatchMode &&
            EditorUtility.DisplayDialog("Setup Dirt", "TemariDirt sahnedeki Temari'ye eklendi. Sahne şimdi kaydedilsin mi?", "Kaydet", "Sonra"))
            EditorSceneManager.SaveScene(scene);
    }

    /// <summary>Mat, hafif pürüzlü toprak materyali; kırıntılar aynı mesh'leri paylaştığı için GPU instancing açık.</summary>
    static Material CrumbMaterial(string name, Color color)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art/Materials")) AssetDatabase.CreateFolder("Assets/Art", "Materials");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Dirt");
        string path = $"{MaterialFolder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Standard")) { color = color, enableInstancing = true };
        m.SetFloat("_Glossiness", 0.08f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void Warn(string message)
    {
        Debug.LogWarning("Setup Dirt: " + message);
        if (!Application.isBatchMode) EditorUtility.DisplayDialog("Setup Dirt", message, "Tamam");
    }
}
