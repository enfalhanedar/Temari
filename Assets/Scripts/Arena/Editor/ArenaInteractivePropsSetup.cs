using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// SE417: Nerikiri çiçeklerine NerikiriSquash, Dokukinoko kümelerine DokukinokoReactor kurar (yalnız SE417_OpenArena).
/// Bir kez çalışır; var olan bileşenleri yeniden kurmaz, yalnız boş alanları doldurur. Undo'ludur.
/// - Nerikiri: Arena_BlenderEdits altındaki TRV-WAGASHI-NERIKIRI_A__*_COL objelerine eklenir; görseller aynı çiçeğin LOD gövdeleri.
/// - Dokukinoko: her kümenin altına "DK_Interact" çocuğu (Ignore Raycast katmanında tetikleyici küre + bileşen) eklenir.
/// - Hareket eden görsellerden yalnız Batching Static bayrağı kaldırılır (statik birleştirme transformu dondurur).
/// Collider, transform ya da materyal değişmez. Blender senkronu bu bileşenlere ve yeni çocuklara dokunmaz.
/// </summary>
public static class ArenaInteractivePropsSetup
{
    const string SettingsPath = "Assets/Settings/Arena/ArenaInteractiveProps.asset";
    public const string DressingRoot = "SE417_ManualDressing";
    const string SporeMaterialPath = "Assets/Art/Arena/Interactive/M_DokukinokoSpore.mat";
    const string Root = "Arena_BlenderEdits";

    [MenuItem("Temari/SE417/Interactive/Setup Nerikiri and Dokukinoko")]
    public static void SetupMenu()
    {
        string report = Setup();
        Debug.Log(report);
        EditorUtility.DisplayDialog("SE417 Interactive", report, "OK");
    }

    [MenuItem("Temari/SE417/Interactive/Setup Nerikiri and Dokukinoko", true)]
    static bool Validate() => !EditorApplication.isPlaying && GameObject.Find(Root) != null
                              && EditorSceneManager.GetActiveScene().name == "SE417_OpenArena";

    public static string Setup()
    {
        var sb = new StringBuilder("SE417 Interactive setup\n");
        if (EditorApplication.isPlaying) return "Play Mode'da çalışmaz.";
        GameObject rootGo = GameObject.Find(Root);
        if (rootGo == null) return "Arena_BlenderEdits bulunamadı.";
        var settings = EnsureSettings(sb);
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("SE417 Interactive setup");
        Transform root = rootGo.transform;

        // --- Nerikiri ---
        var nerikiriAnchors = new List<Transform>();
        foreach (Transform t in root)
            if (t.name.StartsWith("TRV-WAGASHI-NERIKIRI") && t.GetComponent<LODGroup>() != null) nerikiriAnchors.Add(t);
        int nAdded = 0, nKept = 0;
        foreach (Transform t in root)
        {
            if (!t.name.StartsWith("TRV-WAGASHI-NERIKIRI") || !t.name.EndsWith("_COL")) continue;
            var col = t.GetComponent<Collider>();
            if (col == null) continue;
            Vector3 c = col.bounds.center;
            var visuals = new List<Transform>();
            foreach (Transform a in nerikiriAnchors)
                foreach (Transform v in a)
                    if (v.TryGetComponent(out Renderer r))
                    {
                        Vector3 d = r.bounds.center - c; d.y = 0f;
                        if (d.magnitude < 0.6f) visuals.Add(v);
                    }
            if (visuals.Count == 0) { sb.AppendLine("  Nerikiri: görsel bulunamadı, atlandı: " + t.name); continue; }
            var comp = t.GetComponent<NerikiriSquash>();
            if (comp == null) { comp = Undo.AddComponent<NerikiriSquash>(t.gameObject); nAdded++; } else nKept++;
            var so = new SerializedObject(comp);
            if (so.FindProperty("settings").objectReferenceValue == null) so.FindProperty("settings").objectReferenceValue = settings;
            var vp = so.FindProperty("visuals");
            if (vp.arraySize == 0)
            {
                vp.arraySize = visuals.Count;
                for (int i = 0; i < visuals.Count; i++) vp.GetArrayElementAtIndex(i).objectReferenceValue = visuals[i];
            }
            so.ApplyModifiedProperties();
            foreach (var v in visuals) ClearBatchingStatic(v.gameObject);
        }
        sb.AppendLine($"  Nerikiri: {nAdded} eklendi, {nKept} zaten vardı.");

        // --- Lotus platform ve yaprakları: aynı bileşen, Lotus profili; görseller aynı adlı objenin LOD gövdeleri ---
        int lAdded = 0, lKept = 0;
        foreach (Transform t in root)
        {
            if (!(t.name.StartsWith("TRV-LOTUS-PLATFORM") || t.name.StartsWith("TRV-LOTUS-PAD")) || !t.name.EndsWith("_COL")) continue;
            if (t.GetComponent<Collider>() == null) continue;
            Transform anchor = root.Find(t.name.Substring(0, t.name.Length - 4));
            if (anchor == null) { sb.AppendLine("  Lotus: görsel bulunamadı, atlandı: " + t.name); continue; }
            var visuals = new List<Transform>();
            foreach (Transform v in anchor) if (v.GetComponent<Renderer>() != null) visuals.Add(v);
            if (visuals.Count == 0) continue;
            var comp = t.GetComponent<NerikiriSquash>();
            if (comp == null) { comp = Undo.AddComponent<NerikiriSquash>(t.gameObject); lAdded++; } else { lKept++; }
            var so = new SerializedObject(comp);
            if (so.FindProperty("settings").objectReferenceValue == null) so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("profile").enumValueIndex = (int)NerikiriSquash.Profile.Lotus;
            var vp = so.FindProperty("visuals");
            if (vp.arraySize == 0)
            {
                vp.arraySize = visuals.Count;
                for (int i = 0; i < visuals.Count; i++) vp.GetArrayElementAtIndex(i).objectReferenceValue = visuals[i];
            }
            so.ApplyModifiedProperties();
            foreach (var v in visuals) ClearBatchingStatic(v.gameObject);
        }
        sb.AppendLine($"  Lotus: {lAdded} eklendi, {lKept} zaten vardı.");

        // --- Dokukinoko ---
        int dAdded = 0, dKept = 0;
        var dkAnchors = new List<Transform>();
        foreach (Transform a in root) dkAnchors.Add(a);
        // Elle eklenen süsleme kökü (senkron dışı): üçüncü küme vb.
        var dressing = GameObject.Find(DressingRoot);
        if (dressing != null) foreach (Transform a in dressing.GetComponentsInChildren<Transform>(true)) if (a != dressing.transform) dkAnchors.Add(a);
        foreach (Transform a in dkAnchors)
        {
            if (!a.name.StartsWith("VEG-POISON-DOKUKINOKO") || a.GetComponent<LODGroup>() == null) continue;
            var visuals = new List<Transform>();
            Bounds b = default; bool has = false;
            foreach (Transform v in a)
                if (v.TryGetComponent(out Renderer r))
                {
                    visuals.Add(v);
                    if (!has) { b = r.bounds; has = true; }
                }
            if (!has) continue;
            Transform interact = a.Find("DK_Interact");
            if (interact == null)
            {
                var go = new GameObject("DK_Interact");
                Undo.RegisterCreatedObjectUndo(go, "DK_Interact");
                go.layer = 2;   // Ignore Raycast: zemin, kamera ve atış sorguları görmez
                interact = go.transform;
                interact.SetParent(a, false);
                interact.localPosition = Vector3.zero;
                interact.localRotation = Quaternion.identity;
                interact.localScale = Vector3.one;
                float s = Mathf.Max(1e-3f, Mathf.Max(a.lossyScale.x, a.lossyScale.y, a.lossyScale.z));
                float footR = Mathf.Max(b.extents.x, b.extents.z);
                float h = b.max.y - a.position.y;
                var sc = go.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = (footR + settings.mushroomSensePadding) / s;
                sc.center = a.InverseTransformVector(Vector3.up * h * 0.5f);
                dAdded++;
            }
            else dKept++;
            var comp = interact.GetComponent<DokukinokoReactor>();
            if (comp == null) comp = Undo.AddComponent<DokukinokoReactor>(interact.gameObject);
            var so = new SerializedObject(comp);
            if (so.FindProperty("settings").objectReferenceValue == null) so.FindProperty("settings").objectReferenceValue = settings;
            if (so.FindProperty("pivot").objectReferenceValue == null) so.FindProperty("pivot").objectReferenceValue = a;
            var vp = so.FindProperty("visuals");
            if (vp.arraySize == 0)
            {
                vp.arraySize = visuals.Count;
                for (int i = 0; i < visuals.Count; i++) vp.GetArrayElementAtIndex(i).objectReferenceValue = visuals[i];
            }
            so.ApplyModifiedProperties();
            foreach (var v in visuals) ClearBatchingStatic(v.gameObject);
        }
        sb.AppendLine($"  Dokukinoko: {dAdded} küme kuruldu, {dKept} zaten vardı.");

        // --- Mochi: boyuta bağlı zıplama + elle kopyalanan "X (n)_COL"un ezilme görseli kendi görseli olmalı ---
        int mAdded = 0, mFixed = 0;
        foreach (var mb in Object.FindObjectsOfType<MochiBounce>(true))
        {
            if (mb.gameObject.scene != rootGo.scene) continue;
            if (mb.GetComponent<ArenaMochiSizeTier>() == null)
            {
                var tier = Undo.AddComponent<ArenaMochiSizeTier>(mb.gameObject);
                var tso = new SerializedObject(tier);
                tso.FindProperty("settings").objectReferenceValue = settings;
                tso.ApplyModifiedProperties();
                mAdded++;
            }
            if (mb.name.EndsWith("_COL") && mb.transform.parent == root)
            {
                string own = mb.name.Substring(0, mb.name.Length - 4);
                Transform ownVis = root.Find(own);
                var mso = new SerializedObject(mb);
                var vp = mso.FindProperty("visual");
                var cur = vp.objectReferenceValue as Transform;
                if (ownVis != null && cur != null && cur != ownVis && cur.parent == root)
                {
                    sb.AppendLine($"  Mochi görseli düzeltildi: {mb.name}: {cur.name} → {ownVis.name}");
                    vp.objectReferenceValue = ownVis;
                    mso.ApplyModifiedProperties();
                    mFixed++;
                }
            }
        }
        sb.AppendLine($"  Mochi: {mAdded} kademe bileşeni eklendi, {mFixed} görsel bağlantısı düzeltildi.");
        EditorSceneManager.MarkSceneDirty(rootGo.scene);
        return sb.ToString();
    }

    static void ClearBatchingStatic(GameObject go)
    {
        var flags = GameObjectUtility.GetStaticEditorFlags(go);
        if ((flags & StaticEditorFlags.BatchingStatic) == 0) return;
        Undo.RecordObject(go, "static");
        GameObjectUtility.SetStaticEditorFlags(go, flags & ~StaticEditorFlags.BatchingStatic);
    }

    static ArenaInteractivePropSettings EnsureSettings(StringBuilder sb)
    {
        var settings = AssetDatabase.LoadAssetAtPath<ArenaInteractivePropSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<ArenaInteractivePropSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            sb.AppendLine("  Ayar oluşturuldu: " + SettingsPath);
        }
        if (settings.sporeMaterial == null)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SporeMaterialPath);
            if (mat == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Art/Arena/Interactive")) AssetDatabase.CreateFolder("Assets/Art/Arena", "Interactive");
                mat = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended"));
                mat.SetTexture("_MainTex", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
                mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
                AssetDatabase.CreateAsset(mat, SporeMaterialPath);
                sb.AppendLine("  Spor materyali oluşturuldu: " + SporeMaterialPath);
            }
            settings.sporeMaterial = mat;
            EditorUtility.SetDirty(settings);
        }
        AssetDatabase.SaveAssets();
        return settings;
    }
}
