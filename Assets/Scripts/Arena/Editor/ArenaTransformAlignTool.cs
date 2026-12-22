using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// SE417: elle taşınan, ölçeklenen, kopyalanan ya da silinen çevre objelerinden sonra collider ve LOD'ları görsele hizalar.
/// Temel değer: son Blender senkron export'u (edits.json; her LOD üyesi ve _COL için Blender dünya matrisi).
/// Bir objenin LOD0 görselinin Unity'deki hali ile export'taki hali arasındaki fark (D) bulunur; aynı fark _COL'e ve
/// diğer LOD seviyelerine uygulanır. Görsellere (LOD0) hiç dokunulmaz.
/// - Hizasız _COL / LOD1-2 → taşınır. Elle kopyalanan "X (1)" için X_COL'den yeni collider kopyası önerilir.
/// - Görseli silinmiş ya da kapatılmış objenin collider'ı → kapatılır (silinmez).
/// - LOD0 parçaları farklı yönlere taşınmışsa (ör. bölünen Bentendo) karar verilmez, yalnız raporlanır.
/// Önce önizleme (Scan), sonra seçilenler uygulanır (Undo'lu). Senkron hattına ve export'a dokunmaz.
/// Menü: Temari > SE417 > Align Colliders And LODs
/// </summary>
public class ArenaTransformAlignTool : EditorWindow
{
    const string Root = "Arena_BlenderEdits";
    const string PrefKey = "SE417.AlignTool.Baseline";
    const string DefaultBaseline = "../Blender/SE417_Arena/blender_export_V16_pathuv_20261221/edits.json";
    const float PosTol = 0.03f, ScaleTol = 0.01f;

    public enum Kind { AlignCollider, AlignLod, CreateCollider, DisableOrphan, Ambiguous }

    public class Item
    {
        public Kind kind;
        public bool apply = true;
        public string label;
        public Transform target;        // taşınacak / kapatılacak obje (CreateCollider'da kaynak COL)
        public Transform parentForNew;  // CreateCollider
        public string newName;
        public Matrix4x4 world;         // hedef dünya matrisi
        public float delta;             // m
    }

    [Serializable] class Entry { public string name; public float[] world; }
    [Serializable] class Export { public Entry[] objects; public Entry[] created; }

    List<Item> items = new List<Item>();
    Vector2 scroll;
    string baseline;
    string status = "Scan ile önizleme al.";

    [MenuItem("Temari/SE417/Align Colliders And LODs")]
    static void Open() => GetWindow<ArenaTransformAlignTool>("SE417 Align");

    void OnEnable() => baseline = EditorPrefs.GetString(PrefKey, DefaultBaseline);

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Elle taşınan görsellerin collider ve LOD'larını hizalar. Görseller (LOD0) değişmez. Önce Scan, sonra seçilenleri Apply.", MessageType.Info);
        EditorGUI.BeginChangeCheck();
        baseline = EditorGUILayout.TextField("Senkron edits.json", baseline);
        if (EditorGUI.EndChangeCheck()) EditorPrefs.SetString(PrefKey, baseline);
        using (new EditorGUILayout.HorizontalScope())
        {
            GUI.enabled = !EditorApplication.isPlaying;
            if (GUILayout.Button("Scan")) { items = Scan(baseline, out status); }
            GUI.enabled = !EditorApplication.isPlaying && items.Count > 0;
            if (GUILayout.Button("Apply selected")) { status = Apply(items); items = Scan(baseline, out _); }
            GUI.enabled = true;
        }
        EditorGUILayout.LabelField(status, EditorStyles.wordWrappedMiniLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var it in items)
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = it.kind != Kind.Ambiguous;
                it.apply = EditorGUILayout.Toggle(it.apply && it.kind != Kind.Ambiguous, GUILayout.Width(18));
                GUI.enabled = true;
                EditorGUILayout.LabelField(it.kind.ToString(), GUILayout.Width(105));
                if (GUILayout.Button(it.label, EditorStyles.label) && it.target != null) { Selection.activeTransform = it.target; EditorGUIUtility.PingObject(it.target); SceneView.lastActiveSceneView?.FrameSelected(); }
                EditorGUILayout.LabelField(it.delta > 0 ? it.delta.ToString("F2") + " m" : "", GUILayout.Width(60));
            }
        EditorGUILayout.EndScrollView();
    }

    // ---------------------------------------------------------------- core

    public static List<Item> Scan(string baselinePath, out string report)
    {
        var list = new List<Item>();
        var rootGo = GameObject.Find(Root);
        if (rootGo == null) { report = "Arena_BlenderEdits yok."; return list; }
        string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", baselinePath));
        if (!File.Exists(full)) { report = "edits.json bulunamadı: " + full; return list; }
        var ex = JsonUtility.FromJson<Export>(File.ReadAllText(full));
        var basis = new Dictionary<string, Matrix4x4>();
        foreach (var arr in new[] { ex.objects, ex.created })
            if (arr != null) foreach (var e in arr) if (e.world != null && e.world.Length == 16) basis[e.name] = Mat(e.world);

        Transform root = rootGo.transform;
        var byName = new Dictionary<string, Transform>();
        foreach (Transform t in root) if (!byName.ContainsKey(t.name)) byName[t.name] = t;

        int ok = 0;
        // 1) anchors with LODGroup: COL and LOD1/2 alignment
        foreach (Transform a in root)
        {
            if (a.GetComponent<LODGroup>() == null) continue;
            if (!TryDelta(a, basis, out Matrix4x4 D, out bool mixed, out bool known))
            {
                if (mixed)
                {
                    // Parçalar farklı taşınmış: LOD1/2 parça parça kendi LOD0 karşılığını izler; collider kararı kullanıcıya kalır.
                    ok += AlignLodsPerPart(a, basis, list);
                    list.Add(new Item { kind = Kind.Ambiguous, label = a.name + " collider'ı (LOD0 parçaları farklı taşınmış; elle bak)", target = a });
                }
                if (!known) TryDuplicate(a, byName, basis, list);
                continue;
            }
            // LOD1/2 children
            foreach (Transform c in a)
            {
                if (!c.name.Contains("_LOD") || c.name.Contains("_LOD0") || !basis.TryGetValue(c.name, out Matrix4x4 cb)) continue;
                if (Check(c, D * cb, out float d)) ok++;
                else list.Add(new Item { kind = Kind.AlignLod, label = c.name, target = c, world = D * cb, delta = d });
            }
            // own colliders: X_COL and X__U##_COL / X_U##_COL
            bool visible = a.gameObject.activeInHierarchy && AnyActiveLod0(a);
            foreach (var col in CollidersOf(a.name, root))
            {
                if (!visible) { if (col.gameObject.activeSelf) list.Add(new Item { kind = Kind.DisableOrphan, label = col.name + " (görsel kapalı)", target = col }); continue; }
                if (!basis.TryGetValue(col.name, out Matrix4x4 colB)) continue;
                if (Check(col, D * colB, out float d)) ok++;
                else list.Add(new Item { kind = Kind.AlignCollider, label = col.name, target = col, world = D * colB, delta = d });
            }
        }
        // 2) colliders whose visual no longer exists (deleted in Unity)
        foreach (Transform t in root)
        {
            if (!t.name.EndsWith("_COL") || !t.gameObject.activeSelf) continue;
            string anchor = AnchorOf(t.name);
            if (byName.ContainsKey(anchor)) continue;
            bool hadVisual = false;
            foreach (var k in basis.Keys) if (k.StartsWith(anchor + "_LOD0")) { hadVisual = true; break; }
            if (hadVisual) list.Add(new Item { kind = Kind.DisableOrphan, label = t.name + " (görsel silinmiş)", target = t });
        }
        report = $"{list.Count} öneri, {ok} parça hizalı. Temel: {Path.GetFileName(Path.GetDirectoryName(full))}";
        return list;
    }

    public static string Apply(List<Item> list)
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("SE417 align colliders/LODs");
        var log = new StringBuilder("kind\tobject\tdelta_m\told_pos\tnew_pos\n");
        int n = 0;
        var touchedGroups = new HashSet<LODGroup>();
        foreach (var it in list)
        {
            if (!it.apply || it.kind == Kind.Ambiguous || it.target == null) continue;
            switch (it.kind)
            {
                case Kind.AlignCollider:
                case Kind.AlignLod:
                    Undo.RecordObject(it.target, "align");
                    log.Append($"{it.kind}\t{it.target.name}\t{it.delta:F3}\t{it.target.position:F3}\t");
                    SetWorld(it.target, it.world);
                    log.Append($"{it.target.position:F3}\n");
                    var g = it.target.GetComponentInParent<LODGroup>();
                    if (g != null) touchedGroups.Add(g);
                    break;
                case Kind.CreateCollider:
                    var copy = Instantiate(it.target.gameObject, it.parentForNew);
                    copy.name = it.newName;
                    Undo.RegisterCreatedObjectUndo(copy, "create collider");
                    SetWorld(copy.transform, it.world);
                    log.Append($"{it.kind}\t{it.newName}\t\t\t{copy.transform.position:F3}\n");
                    break;
                case Kind.DisableOrphan:
                    Undo.RecordObject(it.target.gameObject, "disable");
                    it.target.gameObject.SetActive(false);
                    log.Append($"{it.kind}\t{it.target.name}\n");
                    break;
            }
            n++;
        }
        foreach (var g in touchedGroups) { Undo.RecordObject(g, "bounds"); g.RecalculateBounds(); }
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        string dir = Path.Combine(Application.dataPath, "..", "Library", "ClaudeCaptures");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, "align_tool_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".tsv");
        File.WriteAllText(file, log.ToString());
        return $"{n} düzeltme uygulandı (Undo ile geri alınabilir). Log: {file}. Sahneyi kaydetmeyi unutma.";
    }

    // ---------------------------------------------------------------- helpers

    static readonly Regex UnitSuffix = new Regex(@"_{1,2}U\d+_COL$");

    static string AnchorOf(string colName)
    {
        var m = UnitSuffix.Match(colName);
        return m.Success ? colName.Substring(0, m.Index) : colName.Substring(0, colName.Length - 4);
    }

    static IEnumerable<Transform> CollidersOf(string anchor, Transform root)
    {
        foreach (Transform t in root)
            if (t.name.EndsWith("_COL") && AnchorOf(t.name) == anchor) yield return t;
    }

    static bool AnyActiveLod0(Transform a)
    {
        foreach (Transform c in a)
            if (c.name.Contains("_LOD0") && c.gameObject.activeInHierarchy && c.TryGetComponent(out Renderer r) && r.enabled) return true;
        return false;
    }

    /// <summary>LOD0 parçalarının export'a göre ortak taşınma farkı. Parçalar farklıysa mixed.</summary>
    static bool TryDelta(Transform a, Dictionary<string, Matrix4x4> basis, out Matrix4x4 D, out bool mixed, out bool known)
    {
        D = Matrix4x4.identity; mixed = false; known = false;
        bool first = true;
        foreach (Transform c in a)
        {
            if (!c.name.Contains("_LOD0") || !basis.TryGetValue(c.name, out Matrix4x4 b)) continue;
            known = true;
            Matrix4x4 d = c.localToWorldMatrix * b.inverse;
            if (first) { D = d; first = false; continue; }
            if (!Similar(d, D)) { mixed = true; return false; }
        }
        return known;
    }

    /// <summary>X_LOD1_Part.003 → X_LOD0_Part.003'ün taşınma farkı.</summary>
    static int AlignLodsPerPart(Transform a, Dictionary<string, Matrix4x4> basis, List<Item> list)
    {
        int ok = 0;
        var lod0 = new Dictionary<string, Transform>();
        foreach (Transform c in a) if (c.name.Contains("_LOD0")) lod0[c.name] = c;
        foreach (Transform c in a)
        {
            var m = Regex.Match(c.name, @"_LOD[1-9]");
            if (!m.Success || !basis.TryGetValue(c.name, out Matrix4x4 cb)) continue;
            string partner = c.name.Substring(0, m.Index) + "_LOD0" + c.name.Substring(m.Index + m.Length);
            if (!lod0.TryGetValue(partner, out Transform p) || !basis.TryGetValue(partner, out Matrix4x4 pb)) continue;
            Matrix4x4 want = p.localToWorldMatrix * pb.inverse * cb;
            if (Check(c, want, out float d)) ok++;
            else list.Add(new Item { kind = Kind.AlignLod, label = c.name, target = c, world = want, delta = d });
        }
        return ok;
    }

    /// <summary>Elle kopyalanmış "X (n)": export'ta yok; kaynağı X ise X_COL'den collider kopyası önerilir.</summary>
    static void TryDuplicate(Transform dup, Dictionary<string, Transform> byName, Dictionary<string, Matrix4x4> basis, List<Item> list)
    {
        var m = Regex.Match(dup.name, @"^(.*) \(\d+\)$");
        if (!m.Success) return;
        string src = m.Groups[1].Value;
        if (byName.ContainsKey(dup.name + "_COL") || !byName.TryGetValue(src + "_COL", out Transform srcCol) || !basis.TryGetValue(src + "_COL", out Matrix4x4 colB)) return;
        if (!dup.gameObject.activeInHierarchy) return;
        // kopyanın LOD0'ı ↔ kaynağın export'taki LOD0'ı (aynı alt ad)
        foreach (Transform c in dup)
        {
            if (!c.name.Contains("_LOD0")) continue;
            string srcChild = src + c.name.Substring(c.name.IndexOf("_LOD0", StringComparison.Ordinal));
            if (!basis.TryGetValue(srcChild, out Matrix4x4 b)) continue;
            Matrix4x4 D = c.localToWorldMatrix * b.inverse;
            list.Add(new Item { kind = Kind.CreateCollider, label = dup.name + "_COL (" + srcCol.name + " kopyası)", target = srcCol, parentForNew = srcCol.parent, newName = dup.name + "_COL", world = D * colB });
            return;
        }
    }

    static bool Check(Transform t, Matrix4x4 want, out float delta)
    {
        Matrix4x4 cur = t.localToWorldMatrix;
        delta = Vector3.Distance(cur.GetColumn(3), want.GetColumn(3));
        if (delta > PosTol) return false;
        // Dönüş + ölçek: 3x3 kısmı doğrudan karşılaştırılır (aynalı objelerde Euler/quaternion ayrıştırması belirsizdir).
        float s = Mathf.Max(1e-3f, ((Vector3)want.GetColumn(0)).magnitude, ((Vector3)want.GetColumn(1)).magnitude, ((Vector3)want.GetColumn(2)).magnitude);
        for (int c = 0; c < 3; c++)
            for (int r = 0; r < 3; r++)
                if (Mathf.Abs(cur[r, c] - want[r, c]) > ScaleTol * s) { delta = Mathf.Max(delta, 0.001f); return false; }
        return true;
    }

    static bool Similar(Matrix4x4 x, Matrix4x4 y)
    {
        for (int i = 0; i < 16; i++)
            if (Mathf.Abs(x[i] - y[i]) > (i % 4 == 3 ? PosTol : 0.01f)) return false;
        return true;
    }

    static void SetWorld(Transform t, Matrix4x4 w)
    {
        Matrix4x4 local = t.parent != null ? t.parent.worldToLocalMatrix * w : w;
        t.localPosition = local.GetColumn(3);
        Vector3 x = local.GetColumn(0), y = local.GetColumn(1), z = local.GetColumn(2);
        float sx = x.magnitude, sy = y.magnitude, sz = z.magnitude;
        if (Vector3.Dot(Vector3.Cross(x, y), z) < 0f) sx = -sx;   // aynalı
        t.localRotation = Quaternion.LookRotation(z / sz, y / sy);
        t.localScale = new Vector3(sx, sy, sz);
    }

    static Matrix4x4 Mat(float[] w)
    {
        var m = new Matrix4x4();
        for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) m[r, c] = w[r * 4 + c];
        return m;
    }
}
