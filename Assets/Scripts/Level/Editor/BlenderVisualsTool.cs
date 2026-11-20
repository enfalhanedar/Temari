using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menü: Temari > Apply Blender Visuals
/// Açık sahnedeki gameplay objelerinin yer tutucu şekillerini Blender FBX modelleriyle değiştirir:
/// - Avocado, Nori (IngredientPickup), Wasabi (WasabiHazard), ServingPlate (ServingPlate).
/// - Kökteki script'ler, ayarları ve referansları olduğu gibi kalır; yalnızca yer tutucu MeshRenderer ve
///   MeshFilter kaldırılır, FBX "Visual" adıyla alt obje olarak eklenir, collider yeni modele göre ayarlanır.
/// - Script'lerin yer tutucu boyaması kapatılır; tabağın parlama halkası activeEffect'e bağlanır.
/// - Her obje prefab olarak kaydedilir ve sahnedeki obje o prefab'a bağlanır.
/// Ayrıca chopstick FBX'inden dönen engel prefab'ı (Hazard_ChopstickPair) oluşturur (sahneye koymaz).
/// Tamamı Ctrl+Z ile geri alınabilir; sahneyi kaydetmek kullanıcıya kalır. Tekrar çalıştırılırsa
/// zaten "Visual" alt objesi olanlar atlanır. FBX tekrar export edilince prefab'lar kendiliğinden güncellenir.
/// </summary>
public static class BlenderVisualsTool
{
    const string ModelFolder = "Assets/Art/Blender";
    const string UndoName = "Apply Blender Visuals";

    [MenuItem("Temari/Apply Blender Visuals")]
    static void Apply()
    {
        Scene scene = SceneManager.GetActiveScene();
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();
        int done = 0;

        done += Pickup(scene, "Pickup_Avocado", $"{ModelFolder}/Props/Pickup_Avocado.fbx") ? 1 : 0;
        done += Pickup(scene, "Pickup_Nori", $"{ModelFolder}/Props/Pickup_Nori.fbx") ? 1 : 0;
        done += Wasabi(scene, "Wasabi", $"{ModelFolder}/Props/Hazard_Wasabi.fbx") ? 1 : 0;
        done += Plate(scene, "ServingPlate", $"{ModelFolder}/Props/ServingPlate.fbx") ? 1 : 0;
        ChopstickPrefab($"{ModelFolder}/Hazards/Hazard_ChopstickPair_L5.fbx");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Blender görselleri uygulandı: {done} obje. Kontrol edip sahneyi kaydet (Ctrl+S). Geri almak için Ctrl+Z.");
    }

    // ------------------------------------------------------------------ objeler

    /// <summary>Malzeme: kökte IngredientPickup + trigger SphereCollider (kabarcık boyutu), model alt objede.</summary>
    static bool Pickup(Scene scene, string name, string fbx)
    {
        GameObject root = Prepare(scene, name, fbx, out GameObject model);
        if (root == null) return false;
        UseSphereCollider(root, 0.42f, Vector3.zero);
        AddVisual(root, model, Vector3.zero);
        SetBool(root.GetComponent<IngredientPickup>(), "tintPlaceholder", false);
        return SavePrefab(root, $"Assets/Prefabs/Pickups/{name}.prefab");
    }

    /// <summary>Wasabi: kökte WasabiHazard + katı SphereCollider; modelin tabanı kürenin altına oturur.</summary>
    static bool Wasabi(Scene scene, string name, string fbx)
    {
        GameObject root = Prepare(scene, name, fbx, out GameObject model);
        if (root == null) return false;
        UseSphereCollider(root, 0.45f, Vector3.zero);
        AddVisual(root, model, new Vector3(0f, -0.45f, 0f));
        SetBool(root.GetComponent<WasabiHazard>(), "tintPlaceholder", false);
        return SavePrefab(root, $"Assets/Prefabs/Hazards/Hazard_{name}.prefab");
    }

    /// <summary>Tabak: kökte ServingPlate + trigger BoxCollider; topun üstünde yuvarlandığı yüzey modelin _COL'u.</summary>
    static bool Plate(Scene scene, string name, string fbx)
    {
        Transform t = Find(scene, name);
        float oldHalfHeight = t != null ? t.lossyScale.y : 0f;  // yer tutucu silindirin yarı yüksekliği
        GameObject root = Prepare(scene, name, fbx, out GameObject model);
        if (root == null) return false;
        BoxCollider box = root.GetComponent<BoxCollider>();
        if (box == null) box = Undo.AddComponent<BoxCollider>(root);
        Undo.RecordObject(box, UndoName);
        box.size = new Vector3(2.8f, 0.8f, 2.8f); box.center = new Vector3(0f, 0.4f - oldHalfHeight, 0f);
        RemoveOtherColliders(root, box);
        GameObject visual = AddVisual(root, model, new Vector3(0f, -oldHalfHeight, 0f));
        var plate = root.GetComponent<ServingPlate>();
        SetBool(plate, "tintPlaceholder", false);
        Transform glow = FindChild(visual.transform, "PROP_ServingPlate_Glow");
        if (plate != null && glow != null)
        {
            var so = new SerializedObject(plate);
            so.FindProperty("activeEffect").objectReferenceValue = glow.gameObject;
            so.ApplyModifiedProperties();
        }
        return SavePrefab(root, $"Assets/Prefabs/Orders/{name}.prefab");
    }

    /// <summary>Dönen chopstick: kökte kinematik Rigidbody + SpinningChopsticks, FBX alt objede (collider'ları konveks).</summary>
    static void ChopstickPrefab(string fbx)
    {
        const string path = "Assets/Prefabs/Hazards/Hazard_ChopstickPair.prefab";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (model == null) { Debug.LogWarning($"Bulunamadı: {fbx}"); return; }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;   // zaten var: FBX güncellenince kendisi güncellenir
        var root = new GameObject("Hazard_ChopstickPair");
        var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var spinner = root.AddComponent<SpinningChopsticks>();
        string[] guids = AssetDatabase.FindAssets("t:HazardSettings");
        if (guids.Length > 0)
        {
            var so = new SerializedObject(spinner);
            so.FindProperty("settings").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<HazardSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
        visual.name = "Visual";
        EnsureFolder("Assets/Prefabs/Hazards");
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        Debug.Log($"Chopstick prefab'ı oluşturuldu: {path}");
    }

    // ------------------------------------------------------------------ yardımcılar

    /// <summary>Objeyi bulur, yer tutucu görüntüsünü ve eski collider'ını kaldırır, ölçeği 1 yapar.</summary>
    static GameObject Prepare(Scene scene, string name, string fbx, out GameObject model)
    {
        model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        Transform t = Find(scene, name);
        if (t == null) { Debug.LogWarning($"Sahnede bulunamadı: {name}"); return null; }
        if (model == null) { Debug.LogWarning($"FBX bulunamadı: {fbx}. Önce Blender'dan export et."); return null; }
        if (t.Find("Visual") != null) { Debug.Log($"{name}: zaten Blender görseli var, atlandı.", t); return null; }
        GameObject go = t.gameObject;
        Undo.RecordObject(t, UndoName);
        t.localScale = Vector3.one;
        // Yer tutucu görüntü kalkar. Collider'lar burada silinmez: script'ler RequireComponent(Collider) ister;
        // önce yenisi ayarlanır, eskisi sonra kaldırılır.
        var mr = go.GetComponent<MeshRenderer>(); if (mr != null) Undo.DestroyObjectImmediate(mr);
        var mf = go.GetComponent<MeshFilter>(); if (mf != null) Undo.DestroyObjectImmediate(mf);
        return go;
    }

    static void UseSphereCollider(GameObject root, float radius, Vector3 center)
    {
        SphereCollider sphere = root.GetComponent<SphereCollider>();
        if (sphere == null) sphere = Undo.AddComponent<SphereCollider>(root);
        Undo.RecordObject(sphere, UndoName);
        sphere.radius = radius; sphere.center = center;
        RemoveOtherColliders(root, sphere);
    }

    static void RemoveOtherColliders(GameObject root, Collider keep)
    {
        foreach (Collider c in root.GetComponents<Collider>())
            if (c != keep) Undo.DestroyObjectImmediate(c);
    }

    static GameObject AddVisual(GameObject root, GameObject model, Vector3 localPosition)
    {
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
        visual.name = "Visual";
        visual.transform.localPosition = localPosition;
        visual.transform.localRotation = Quaternion.identity;
        Undo.RegisterCreatedObjectUndo(visual, UndoName);
        return visual;
    }

    static bool SavePrefab(GameObject root, string path)
    {
        EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.LogWarning($"{path} zaten var; sahnedeki obje prefab'a bağlanmadı (üzerine yazılmadı).", root);
            return true;
        }
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, path, InteractionMode.UserAction);
        return true;
    }

    static void SetBool(Object component, string field, bool value)
    {
        if (component == null) return;
        var so = new SerializedObject(component);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) return;
        p.boolValue = value; so.ApplyModifiedProperties();
    }

    static Transform Find(Scene scene, string name)
    {
        foreach (GameObject r in scene.GetRootGameObjects())
            foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                if (t.name == name && t.gameObject.activeInHierarchy) return t;
        return null;
    }

    static Transform FindChild(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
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
