using UnityEditor;
using UnityEngine;

/// <summary>
/// Menü: Temari > Setup Wasabi AI
/// Hazard_Wasabi prefab'ına takip yapay zekâsını ekler (sahne dosyasına dokunmaz; sahnedeki wasabi
/// prefab'a bağlı olduğu için kendiliğinden güncellenir):
/// - Assets/Settings/WasabiSettings.asset yoksa oluşturur.
/// - Kökte: WasabiMotor (+ Rigidbody), WasabiBrain, WasabiNavigator, WasabiAnimator. Mevcut WasabiHazard ve collider kalır.
/// - Ayar asset'ini ve "Visual" alt objesini bağlar.
/// Tekrar çalıştırılırsa yalnızca eksik olanı ekler.
/// </summary>
public static class WasabiSetupTool
{
    const string PrefabPath = "Assets/Prefabs/Hazards/Hazard_Wasabi.prefab";
    const string SettingsPath = "Assets/Settings/WasabiSettings.asset";

    [MenuItem("Temari/Setup Wasabi AI")]
    static void Setup()
    {
        var settings = AssetDatabase.LoadAssetAtPath<WasabiSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<WasabiSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            Debug.LogError($"Bulunamadı: {PrefabPath}. Önce Temari > Apply Blender Visuals çalıştır.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var motor = Ensure<WasabiMotor>(root);          // Rigidbody'yi RequireComponent ekler
            var brain = Ensure<WasabiBrain>(root);
            var animator = Ensure<WasabiAnimator>(root);
            var navigator = Ensure<WasabiNavigator>(root);
            Assign(motor, "settings", settings);
            Assign(brain, "settings", settings);
            Assign(animator, "settings", settings);
            Assign(navigator, "settings", settings);
            Transform visual = root.transform.Find("Visual");
            if (visual != null) Assign(animator, "visual", visual);
            else Debug.LogWarning("Hazard_Wasabi'de 'Visual' alt objesi yok; WasabiAnimator çalışmaz.");

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Selection.activeObject = settings;
        Debug.Log("Wasabi yapay zekâsı kuruldu. Ayarlar: " + SettingsPath, settings);
    }

    static T Ensure<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static void Assign(Object component, string field, Object value)
    {
        var so = new SerializedObject(component);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) return;
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
