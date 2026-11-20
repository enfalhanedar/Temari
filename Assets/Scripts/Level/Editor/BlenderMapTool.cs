using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menü: Temari > Place Blender Map
/// Blender'dan gelen Level01_Map.fbx'i açık sahneye yerleştirir:
/// - Eski prosedürel haritaları (WoodPark, FestivalPark) kapatır (silmez).
/// - Haritayı sahneye koyar (FBX'e bağlı kalır: Blender'dan tekrar export edince sahnede de güncellenir).
/// - Haritadaki "SPAWN_" noktalarına Hazard_ChopstickPair prefab'ını koyar.
/// - Temari, malzemeler, wasabi ve tabağı haritanın parçalarına göre yeni yerlerine taşır;
///   zemine olan yüksekliklerini korur.
/// - Doğuş noktasını ve kamerayı ayarlar.
/// Konumlar haritadaki parça adlarından okunur (PF_StartDeck, PF_Plaza...), bu yüzden harita Blender'da
/// değişse de araç çalışır. Tamamı Ctrl+Z ile geri alınır; sahneyi kaydetmek kullanıcıya kalır.
/// Önce Temari > Apply Blender Visuals çalıştırılmış olmalı.
/// </summary>
public static class BlenderMapTool
{
    const string MapPath = "Assets/Art/Blender/Level01/Level01_Map.fbx";
    const string ChopstickPrefab = "Assets/Prefabs/Hazards/Hazard_ChopstickPair.prefab";
    const string UndoName = "Place Blender Map";
    static readonly string[] OldMaps = { "WoodPark", "FestivalPark", "MomentumArena" };

    [MenuItem("Temari/Place Blender Map")]
    static void Place()
    {
        Scene scene = SceneManager.GetActiveScene();
        var mapAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MapPath);
        var chopAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ChopstickPrefab);
        if (mapAsset == null) { Debug.LogError($"Bulunamadı: {MapPath}. Önce Blender'dan export et."); return; }
        if (chopAsset == null) { Debug.LogError($"Bulunamadı: {ChopstickPrefab}. Önce Temari > Apply Blender Visuals çalıştır."); return; }
        if (LevelBuildTools.FindInScene(scene, mapAsset.name) != null)
        {
            Debug.LogWarning("Harita zaten sahnede. Yeniden yerleştirmek için önce Level01_Map ve Level01_Hazards objelerini sil.");
            return;
        }

        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();

        // 1) Taşınacak objelerin zemine yüksekliğini eski yerlerinde ölç.
        string[] movables = { "Temari", "Pickup_Avocado", "Pickup_Nori", "Pickup_Shrimp", "Wasabi", "ServingPlate" };
        var found = new Dictionary<string, Transform>();
        var heights = new Dictionary<string, float>();
        foreach (string n in movables)
        {
            Transform t = LevelBuildTools.FindInScene(scene, n);
            if (t == null || !t.gameObject.activeInHierarchy) { Debug.LogWarning($"Sahnede bulunamadı: {n}"); continue; }
            found[n] = t; heights[n] = LevelBuildTools.HeightAboveGround(t);
        }

        // 2) Eski haritaları kapat, taşınacak objeleri onların içinden çıkar.
        foreach (Transform t in found.Values)
            if (t.parent != null) Undo.SetTransformParent(t, null, UndoName);
        foreach (string old in OldMaps) LevelBuildTools.Deactivate(LevelBuildTools.FindInScene(scene, old), UndoName);

        // 3) Haritayı yerleştir.
        var map = (GameObject)PrefabUtility.InstantiatePrefab(mapAsset, scene);
        Undo.RegisterCreatedObjectUndo(map, UndoName);
        map.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Physics.SyncTransforms();

        // 4) Chopstick'ler SPAWN_ noktalarına.
        var hazards = new GameObject("Level01_Hazards");
        Undo.RegisterCreatedObjectUndo(hazards, UndoName);
        int chops = 0;
        foreach (Transform t in map.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("SPAWN_")) continue;
            var c = (GameObject)PrefabUtility.InstantiatePrefab(chopAsset, hazards.transform);
            c.name = t.name.Replace("SPAWN_", "");
            c.transform.SetPositionAndRotation(t.position, t.rotation);
            chops++;
        }

        // 5) Objeleri haritanın parçalarına göre yerleştir.
        Transform start = Part(map, "PF_StartDeck"), plaza = Part(map, "PF_Plaza");
        Vector3 startPos = start != null ? start.position : Vector3.zero;
        // Temari başlangıç güvertesinde, oradaki chopstick'ten uzak tarafta doğsun.
        Transform startChop = hazards.transform.Find("Chop_StartEdge");
        Vector3 away = startChop != null ? Flat(startPos - startChop.position).normalized : Vector3.back;
        var spots = new Dictionary<string, Vector3>
        {
            ["Temari"] = startPos + away * 3.5f,
            ["ServingPlate"] = PartPos(map, "PF_Summit"),
            ["Pickup_Avocado"] = PartPos(map, "PF_WestDeck"),
            ["Pickup_Nori"] = PartPos(map, "PF_EastDeck"),
            ["Pickup_Shrimp"] = PartPos(map, "PF_Plaza") + new Vector3(-5f, 0f, 5f),
            ["Wasabi"] = PartPos(map, "PF_Plaza") + new Vector3(5f, 0f, -5f),
        };
        foreach (var pair in spots)
        {
            if (!found.TryGetValue(pair.Key, out Transform t)) continue;
            if (!GroundAt(map, pair.Value, out float groundY)) { Debug.LogWarning($"{pair.Key}: altında zemin bulunamadı.", t); continue; }
            Undo.RecordObject(t, UndoName);
            t.position = new Vector3(pair.Value.x, groundY + heights[pair.Key], pair.Value.z);
        }

        // 6) Doğuş noktası ve kamera (meydana baksın).
        if (found.TryGetValue("Temari", out Transform temari))
        {
            Vector3 toPlaza = plaza != null ? Flat(plaza.position - temari.position) : Vector3.forward;
            float yaw = Mathf.Atan2(toPlaza.x, toPlaza.z) * Mathf.Rad2Deg;
            LevelBuildTools.SetupSpawnAndCamera(hazards.transform, temari, yaw, UndoName);
        }
        LevelBuildTools.SetupLevelList(scene, UndoName);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = map;
        Debug.Log($"Blender haritası yerleştirildi: {chops} chopstick. Kontrol edip sahneyi kaydet (Ctrl+S). Geri almak için Ctrl+Z.");
    }

    static Transform Part(GameObject map, string name)
    {
        foreach (Transform t in map.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        Debug.LogWarning($"Haritada bulunamadı: {name}");
        return null;
    }

    static Vector3 PartPos(GameObject map, string name)
    {
        Transform t = Part(map, name);
        return t != null ? t.position : Vector3.zero;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    /// <summary>Noktanın altındaki harita zemini (yalnızca haritanın collider'ları sayılır).</summary>
    static bool GroundAt(GameObject map, Vector3 p, out float y)
    {
        y = 0f; float best = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, p.y + 30f, p.z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(map.transform) || hit.distance >= best) continue;
            best = hit.distance; y = hit.point.y;
        }
        return best < float.MaxValue;
    }
}
