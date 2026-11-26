using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level kurulum butonlarının (ör. Temari > Place Blender Map) ortak yardımcıları: obje bulma ve kapatma,
/// zemine yükseklik, doğuş noktası, kamera ve level listesi. Yalnızca Editor'de çalışır.
/// </summary>
public static class LevelBuildTools
{
    const string LevelListPath = "Assets/Data/LevelList.asset";

    // ------------------------------------------------------------------ sahne

    public static Transform FindInScene(Scene scene, string objectName)
    {
        foreach (GameObject rootObject in scene.GetRootGameObjects())
            foreach (Transform t in rootObject.GetComponentsInChildren<Transform>(true))
                if (t.name == objectName) return t;
        return null;
    }

    /// <summary>Objeyi siler gibi değil, kapatır (Ctrl+Z ile geri alınır).</summary>
    public static void Deactivate(Transform t, string undoName)
    {
        if (t == null || !t.gameObject.activeSelf) return;
        Undo.RecordObject(t.gameObject, undoName);
        t.gameObject.SetActive(false);
        Debug.Log($"'{t.name}' kapatıldı (silinmedi).", t);
    }

    /// <summary>Objenin altındaki zemine olan yüksekliği (kendi collider'ları sayılmaz).</summary>
    public static float HeightAboveGround(Transform t)
    {
        Physics.SyncTransforms();
        Vector3 origin = t.position + Vector3.up * 0.05f;
        float best = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, 50f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == t || hit.transform.IsChildOf(t)) continue;
            best = Mathf.Min(best, hit.distance);
        }
        return best == float.MaxValue ? 0.5f : Mathf.Clamp(best - 0.05f, 0f, 3f);
    }

    // ------------------------------------------------------------------ doğuş, kamera, level listesi

    /// <summary>Doğuş noktasını kurar, TemariHealth'e bağlar; kamerayı topun arkasına, verilen yöne baktırır.</summary>
    public static void SetupSpawnAndCamera(Transform root, Transform temari, float cameraYaw, string undoName)
    {
        var spawn = new GameObject("SpawnPoint").transform;
        spawn.SetParent(root, false);
        spawn.position = temari.position;

        TemariHealth health = temari.GetComponent<TemariHealth>();
        if (health != null)
        {
            var so = new SerializedObject(health);
            SerializedProperty prop = so.FindProperty("spawnPoint");
            if (prop != null) { prop.objectReferenceValue = spawn; so.ApplyModifiedProperties(); }
        }

        // TemariCamera başlangıç yönünü kameranın kendi dönüşünden alır.
        Camera cam = Camera.main;
        if (cam == null) return;
        Undo.RecordObject(cam.transform, undoName);
        Quaternion rotation = Quaternion.Euler(25f, cameraYaw, 0f);
        cam.transform.SetPositionAndRotation(temari.position - rotation * Vector3.forward * 6f + Vector3.up, rotation);
    }

    /// <summary>Açık sahne Level List'te yoksa ilk level olarak onu yazar ve GameManager'a bağlar.</summary>
    public static void SetupLevelList(Scene scene, string undoName)
    {
        var list = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
        if (list == null)
        {
            list = ScriptableObject.CreateInstance<LevelList>();
            list.scenes.Add("Level02_NarrowPaths");
            AssetDatabase.CreateAsset(list, LevelListPath);
        }
        if (!list.Contains(scene.name))
        {
            Undo.RecordObject(list, undoName);
            if (list.scenes.Count > 0 && list.scenes[0].StartsWith("Level01")) list.scenes[0] = scene.name;
            else list.scenes.Insert(0, scene.name);
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
            Debug.Log($"Level List'in ilk level'i '{scene.name}' yapıldı. Build Settings'e eklemeyi unutma.");
        }

        GameManager game = Object.FindObjectOfType<GameManager>(true);
        if (game == null) { Debug.LogWarning("GameManager bulunamadı; Level List bağlanmadı."); return; }
        var so = new SerializedObject(game);
        SerializedProperty prop = so.FindProperty("levelList");
        if (prop != null) { prop.objectReferenceValue = list; so.ApplyModifiedProperties(); }
    }
}
