using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Unity'deki sahne düzenlemelerini Blender kaynağına taşır; iki taraf birbirinin işini bozmasın diye:
///
/// Temari > Kitchen > Export Scene Edits (Unity → Blender)
///   FBX örneklerinde Unity'de yapılan değişiklikleri ../Blender/sync/Level01_Kitchen_unity_edits.json'a yazar:
///   taşınan/döndürülen/ölçeklenen FBX parçaları (tam matris), silinen parçalar, FBX mesh'inden çoğaltılan objeler ve
///   aracın kurduğu objelerden elle taşınanlar (chopstick, bölge, checkpoint, kutu, malzeme/tabak/top işaretleri).
///   Blender'da scripts/temari_apply_unity_edits.py bunu uygular (önce .blend'i yedekler, silinenleri UNITY_Removed'a taşır).
///   Export ve Build Level'dan sonra artık FBX'le aynı olan override'lar kendiliğinden temizlenir.
///
/// Temari > Kitchen > Migrate To Modular FBX
///   Tek parça Level01_Kitchen.fbx örneğini kaldırıp modüler FBX'lerle Build Level çalıştırır (bir kez; önce Export Scene Edits
///   ve Blender'da uygulama + export yapılmış olmalı).
/// </summary>
public static class KitchenSceneSync
{
    const string UndoName = "Kitchen Scene Sync";
    static string SyncFile => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Blender/sync/Level01_Kitchen_unity_edits.json"));

    /// <summary>Kurulum objesi → Blender'daki işaret(ler)i. Elle taşınırlarsa işaret aynı farkla taşınır.</summary>
    static string[] MarkersFor(string ledgerKey)
    {
        if (ledgerKey.StartsWith("spot:"))
        {
            switch (ledgerKey.Substring(5))
            {
                case "Temari": return new[] { "SPAWN_Start" };
                case "Pickup_Nori": return new[] { "SPAWN_Ingredient_Nori" };
                case "Pickup_Avocado": return new[] { "SPAWN_Ingredient_Avocado" };
                case "Pickup_Shrimp": return new[] { "SPAWN_Shrimp" };
                case "Wasabi": return new[] { "SPAWN_Wasabi" };
                case "ServingPlate": return new[] { "SPAWN_ServingPlate" };
            }
            return null;
        }
        if (ledgerKey.StartsWith("Chop_")) return new[] { "HZ_Chop_" + ledgerKey.Substring(5) };
        if (ledgerKey.StartsWith("Checkpoint_")) return new[] { "SPAWN_Checkpoint_" + ledgerKey.Substring(11) };
        if (ledgerKey.StartsWith("Push_")) { string b = "GP_" + ledgerKey.Substring(5); return new[] { b, b + "_COL" }; }
        return null;
    }

    // ------------------------------------------------------------------ Unity → Blender

    [MenuItem("Temari/Kitchen/Export Scene Edits (Unity → Blender)")]
    public static void ExportEdits()
    {
        Scene scene = SceneManager.GetActiveScene();
        Transform root = LevelBuildTools.FindInScene(scene, KitchenSetupTool.RootName);
        if (root == null) { Debug.LogError("Level01_Kitchen_Root bulunamadı."); return; }

        var items = new List<string>();
        int moved = 0, removed = 0, added = 0, markers = 0;
        foreach (Transform inst in root)
        {
            GameObject go = inst.gameObject;
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
            var asset = PrefabUtility.GetCorrespondingObjectFromSource(go);
            if (asset == null || !AssetDatabase.GetAssetPath(asset).StartsWith(KitchenSetupTool.ModelFolder)) continue;

            // Taşınan parçalar: Transform override'ı olan (örneğin kökü hariç) her obje, FBX köküne göre tam matrisle.
            var movedSet = new HashSet<Transform>();
            foreach (PropertyModification m in PrefabUtility.GetPropertyModifications(go) ?? new PropertyModification[0])
            {
                if (!(m.target is Transform src) || !m.propertyPath.StartsWith("m_Local")) continue;
                if (m.propertyPath.StartsWith("m_LocalEulerAnglesHint")) continue;
                Transform t = FindInstanceOf(inst, src);
                if (t == null || t == inst) continue;
                if (!DiffersFromSource(t, src)) continue;
                movedSet.Add(t);
            }
            foreach (Transform t in movedSet)
            {
                items.Add(Item(t.name, "matrix", inst.worldToLocalMatrix * t.localToWorldMatrix));
                moved++;
            }

            // Silinen parçalar: FBX'te olup örnekte olmayanlar.
            var present = new HashSet<string>(inst.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            foreach (Transform a in asset.GetComponentsInChildren<Transform>(true))
                if (a != asset.transform && !present.Contains(a.name)) { items.Add(Item(a.name, "remove")); removed++; }

            // FBX mesh'inden çoğaltılan (Unity'de eklenen) objeler.
            foreach (AddedGameObject a in PrefabUtility.GetAddedGameObjects(go))
            {
                // Görsel parçalar MeshFilter'dan, collider'lar (_COL: import'ta yalnızca MeshCollider kalır) MeshCollider'dan.
                foreach (Transform t in a.instanceGameObject.GetComponentsInChildren<Transform>(true))
                {
                    var mf = t.GetComponent<MeshFilter>();
                    var mc = t.GetComponent<MeshCollider>();
                    Mesh mesh = mf != null ? mf.sharedMesh : mc != null ? mc.sharedMesh : null;
                    if (mesh == null || !AssetDatabase.GetAssetPath(mesh).StartsWith(KitchenSetupTool.ModelFolder)) continue;
                    items.Add(Item(t.name, "duplicate", inst.worldToLocalMatrix * t.localToWorldMatrix, mesh.name));
                    added++;
                }
            }
        }

        // Aracın kurduğu objelerden Unity'de elle taşınanlar: işaretleri aynı farkla taşınır.
        var ledger = root.GetComponent<LevelBuildLedger>();
        if (ledger != null)
        {
            foreach (LevelBuildLedger.Entry e in ledger.Entries)
            {
                string[] names = MarkersFor(e.key);
                if (names == null) continue;
                string objName = e.key.StartsWith("spot:") ? e.key.Substring(5) : e.key;
                Transform t = LevelBuildTools.FindInScene(scene, objName);
                if (t == null) continue;
                Vector3 d = t.position - e.position;
                if (d.sqrMagnitude < 0.0001f) continue;
                foreach (string n in names) { items.Add(Item(n, "offset", d)); markers++; }
            }
            // Bölgeler: işaretin yeni matrisi (konum, dönüş, ölçek = yarı boyut).
            foreach (LevelBuildLedger.Entry e in ledger.Entries.Where(x => x.key.StartsWith("Zone_")))
            {
                Transform t = LevelBuildTools.FindInScene(scene, e.key);
                if (t == null || LevelBuildSession.Matches(t, e.position, e.rotation, e.scale)) continue;
                items.Add(Item("ZONE_" + e.key.Substring(5), "matrix", root.worldToLocalMatrix * t.localToWorldMatrix));
                markers++;
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(SyncFile));
        var sb = new StringBuilder();
        sb.Append("{\n  \"scene\": \"").Append(scene.name).Append("\",\n  \"exported\": \"")
          .Append(System.DateTime.Now.ToString("s")).Append("\",\n  \"items\": [\n    ")
          .Append(string.Join(",\n    ", items)).Append("\n  ]\n}\n");
        File.WriteAllText(SyncFile, sb.ToString());
        Debug.Log($"Unity düzenlemeleri yazıldı: {moved} taşınan parça, {removed} silinen parça, {added} çoğaltılan obje, {markers} işaret → {SyncFile}\n" +
                  "Blender'da: scripts/temari_apply_unity_edits.py, ardından temari_kitchen_export.py; Unity'de Build Level.");
    }

    /// <summary>Örnekteki obje, kaynak FBX'teki karşılığından farklı mı (konum, dönüş, ölçek)?</summary>
    static bool DiffersFromSource(Transform t, Transform src) =>
        (t.localPosition - src.localPosition).sqrMagnitude > 1e-8f ||
        Quaternion.Angle(t.localRotation, src.localRotation) > 0.01f ||
        (t.localScale - src.localScale).sqrMagnitude > 1e-8f;

    static Transform FindInstanceOf(Transform inst, Transform src)
    {
        foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            if (PrefabUtility.GetCorrespondingObjectFromSource(t) == src) return t;
        return null;
    }

    static string F(float v) => v.ToString("R", CultureInfo.InvariantCulture);

    static string Item(string name, string action) =>
        $"{{\"name\": \"{Escape(name)}\", \"action\": \"{action}\"}}";

    static string Item(string name, string action, Vector3 d) =>
        $"{{\"name\": \"{Escape(name)}\", \"action\": \"{action}\", \"d\": [{F(d.x)}, {F(d.y)}, {F(d.z)}]}}";

    static string Item(string name, string action, Matrix4x4 m, string source = null)
    {
        var v = new List<string>();
        for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) v.Add(F(m[r, c]));
        string src = source != null ? $", \"source\": \"{Escape(source)}\"" : "";
        return $"{{\"name\": \"{Escape(name)}\", \"action\": \"{action}\"{src}, \"m\": [{string.Join(", ", v)}]}}";
    }

    static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");

    // ------------------------------------------------------------------ Build Level yardımcıları

    /// <summary>Kökün altındaki eski tek parça FBX örneği.</summary>
    public static Transform FindLegacyInstance(Transform root)
    {
        string legacyPath = $"{KitchenSetupTool.ModelFolder}/{KitchenSetupTool.LegacyModel}.fbx";
        foreach (Transform c in root)
        {
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(c.gameObject)) continue;
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c.gameObject) == legacyPath) return c;
        }
        return null;
    }

    /// <summary>
    /// Blender'a aktarılıp FBX'e geçmiş düzenlemelerin artık gereksiz override'larını kaldırır: değeri FBX'tekiyle aynı
    /// olan Transform override'ları ve FBX'te aynı adla artık bulunan (Unity'de çoğaltılmış) eklenen objeler.
    /// Görünüş değişmez. Override FBX'ten farklıysa (Unity'de bilerek değiştirilmiş) korunur.
    /// </summary>
    public static int RemoveRedundantOverrides(GameObject instance)
    {
        int count = 0;
        PropertyModification[] mods = PrefabUtility.GetPropertyModifications(instance);
        if (mods != null)
        {
            var keep = new List<PropertyModification>();
            foreach (PropertyModification m in mods)
            {
                if (m.target is Transform src && m.propertyPath.StartsWith("m_Local") && src != src.root &&
                    !m.propertyPath.StartsWith("m_LocalEulerAnglesHint"))
                {
                    var p = new SerializedObject(src).FindProperty(m.propertyPath);
                    if (p != null && p.propertyType == SerializedPropertyType.Float &&
                        float.TryParse(m.value, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) &&
                        Mathf.Abs(p.floatValue - v) < 1e-4f)
                    { count++; continue; }
                }
                keep.Add(m);
            }
            if (count > 0)
            {
                Undo.RecordObject(instance, UndoName);
                PrefabUtility.SetPropertyModifications(instance, keep.ToArray());
            }
        }

        var asset = PrefabUtility.GetCorrespondingObjectFromSource(instance);
        if (asset != null)
        {
            var inAsset = new HashSet<string>(asset.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            foreach (AddedGameObject a in PrefabUtility.GetAddedGameObjects(instance))
            {
                GameObject g = a.instanceGameObject;
                if (g == null || !inAsset.Contains(g.name)) continue;
                var mf = g.GetComponent<MeshFilter>();
                var mc = g.GetComponent<MeshCollider>();
                Mesh mesh = mf != null ? mf.sharedMesh : mc != null ? mc.sharedMesh : null;
                if (mesh == null || !AssetDatabase.GetAssetPath(mesh).StartsWith(KitchenSetupTool.ModelFolder)) continue;
                Undo.DestroyObjectImmediate(g);
                count++;
            }
        }
        return count;
    }

    // ------------------------------------------------------------------ tek parça FBX'ten modüllere geçiş

    [MenuItem("Temari/Kitchen/Migrate To Modular FBX")]
    public static void Migrate()
    {
        Scene scene = SceneManager.GetActiveScene();
        Transform root = LevelBuildTools.FindInScene(scene, KitchenSetupTool.RootName);
        Transform legacy = root != null ? FindLegacyInstance(root) : null;
        if (legacy == null) { Debug.Log("Eski tek parça FBX örneği yok; Build Level yeterli."); KitchenSetupTool.Build(); return; }
        var modules = KitchenSetupTool.Models
            .Select(m => AssetDatabase.LoadAssetAtPath<GameObject>($"{KitchenSetupTool.ModelFolder}/{m}.fbx"))
            .Where(a => a != null).ToList();
        if (modules.Count < 4) { Debug.LogError("Modüler FBX'ler bulunamadı. Önce Blender'da temari_kitchen_export.py çalıştır."); return; }

        // Modüllerde karşılığı olmayan, Unity'de eklenmiş objeler köke alınır (kaybolmaz).
        var moduleNames = new HashSet<string>(modules.SelectMany(a => a.GetComponentsInChildren<Transform>(true)).Select(t => t.name));
        var rescued = new List<string>();
        foreach (AddedGameObject a in PrefabUtility.GetAddedGameObjects(legacy.gameObject))
        {
            GameObject g = a.instanceGameObject;
            if (g == null || moduleNames.Contains(g.name)) continue;
            Undo.SetTransformParent(g.transform, root, UndoName);
            rescued.Add(g.name);
        }
        Undo.DestroyObjectImmediate(legacy.gameObject);
        Debug.Log("Eski Level01_Kitchen örneği kaldırıldı" + (rescued.Count > 0 ? "; köke alınanlar: " + string.Join(", ", rescued) : "") + ".");
        KitchenSetupTool.Build();
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
