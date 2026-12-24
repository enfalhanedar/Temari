using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SE417 akıllı küresel topping prototipi: editör ön izleme aracı (Temari > SE417 > Toppings > Preview).
/// Yalnız Play Mode'da SE417_OpenArena'da çalışır. Asset, sahne ya da ayar yazmaz:
/// - Malzemeyi gerçek yoldan toplar (OrderManager.TryCollect: puan dahil) ya da yalnız görsel ön izleme kümesi kurar.
/// - Kapasiteleri oturum için geçersiz kılar (asset değişmez).
/// - Görüntüleri Library/ClaudeCaptures/Toppings altına alır: top yakın plan (6 açı), küme matrisi, iniş dizisi.
/// - Ölçüm: köşe sayıları, malzeme yuvaları, yumuşak gövde adım süresi ve bellek ayırma, uyarlama süreleri.
/// Geçicidir; katalog genişletme onayından sonra gözden geçirilir.
/// </summary>
public class ArenaToppingPreview : EditorWindow
{
    const string Menu = "Temari/SE417/Toppings/Preview";
    public const string CaptureDir = "Library/ClaudeCaptures/Toppings";

    readonly HashSet<ToppingDefinition> previewSet = new HashSet<ToppingDefinition>();
    ToppingCapacities caps = ToppingCapacities.Default;
    Vector2 scroll;
    string lastReport = "";

    [MenuItem(Menu)]
    static void Open() => GetWindow<ArenaToppingPreview>("Topping Preview");

    static ChallengeTemariToppings Find() => Object.FindObjectOfType<ChallengeTemariToppings>();

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (!EditorApplication.isPlaying) { EditorGUILayout.HelpBox("Play Mode'da SE417_OpenArena açıkken kullanılır.", MessageType.Info); EditorGUILayout.EndScrollView(); return; }
        ChallengeTemariToppings t = Find();
        if (t == null || t.Settings == null) { EditorGUILayout.HelpBox("ChallengeTemariToppings yok (Challenge.asset › toppingLayout boş mu?).", MessageType.Warning); EditorGUILayout.EndScrollView(); return; }

        GameManager game = GameManager.Instance;
        EditorGUILayout.LabelField("State", game != null ? game.State + (Time.timeScale == 0f ? " (paused)" : "") : "—");
        if (GUILayout.Button("Force Playing (close intro, long timer)")) ForcePlaying();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Collect (real path, scores)", EditorStyles.boldLabel);
        foreach (ToppingDefinition d in t.Settings.catalogue)
        {
            if (d == null) continue;
            EditorGUILayout.BeginHorizontal();
            t.TryGetPlacement(d, out ToppingPlacement p);
            EditorGUILayout.LabelField($"{d.name}  [{d.category}, {d.rarity}]", t.CollectedSet.Contains(d) ? p.ToString() : "—");
            if (GUILayout.Button("Collect", GUILayout.Width(70))) Collect(d);
            bool on = previewSet.Contains(d);
            bool now = GUILayout.Toggle(on, "preview", GUILayout.Width(70));
            if (now != on) { if (now) previewSet.Add(d); else previewSet.Remove(d); }
            EditorGUILayout.EndHorizontal();
        }
        if (GUILayout.Button("Apply preview set (visual only)")) { t.PreviewSet(previewSet); }
        if (GUILayout.Button("Finish transitions")) t.FinishTransitions();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Capacities (session override) — current " + t.Capacities, EditorStyles.boldLabel);
        caps.northPole = EditorGUILayout.IntField("North pole", caps.northPole);
        caps.upperBand = EditorGUILayout.IntField("Upper band", caps.upperBand);
        caps.equator = EditorGUILayout.IntField("Equator", caps.equator);
        caps.lowerBand = EditorGUILayout.IntField("Lower band", caps.lowerBand);
        caps.southPole = EditorGUILayout.IntField("South pole", caps.southPole);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Apply override")) t.SetCapacityOverride(caps);
        if (GUILayout.Button("Clear override")) { t.SetCapacityOverride(null); caps = t.Settings.capacities; }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Capture → " + CaptureDir, EditorStyles.boldLabel);
        if (GUILayout.Button("Hold ball still (upright, zero velocity)")) HoldBall();
        if (GUILayout.Button("Capture 6 angles")) Report(Capture6(t, "angles"));
        if (GUILayout.Button("Capture set matrix (bare, singles, pairs, all)")) Report(CaptureMatrix(t));
        if (GUILayout.Button("Drop 3 m and capture landing")) DropAndCapture(t);
        if (GUILayout.Button("Measure (vertices, draw slots, soft-body cost)")) Report(Measure(t));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Relayout: " + t.RelayoutTiming);
        EditorGUILayout.LabelField("Apply+rebind: " + t.ApplyTiming);
        if (!string.IsNullOrEmpty(lastReport)) EditorGUILayout.HelpBox(lastReport, MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    void Report(string s) { lastReport = s; Debug.Log("[Topping Preview] " + s); }

    // ------------------------------------------------------------------ oyun durumu

    public static void ForcePlaying()
    {
        GameManager game = GameManager.Instance;
        if (game == null) return;
        if (TutorialDirector.Instance != null && TutorialDirector.Instance.IntroOpen)
            typeof(TutorialDirector).GetMethod("CloseIntro", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(TutorialDirector.Instance, new object[] { false });
        if (game.State != GameState.Playing)
            typeof(GameManager).GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(game, new object[] { GameState.Playing });
        game.SetTimeLeft(9999f);
        Time.timeScale = 1f;
    }

    public static bool Collect(ToppingDefinition d)
    {
        ForcePlaying();
        return OrderManager.Instance != null && OrderManager.Instance.TryCollect(d.ingredient);
    }

    public static void HoldBall()
    {
        TemariController c = Object.FindObjectOfType<TemariController>();
        if (c == null) return;
        Rigidbody rb = c.GetComponent<Rigidbody>();
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.rotation = Quaternion.identity;
        c.transform.rotation = Quaternion.identity;
    }

    // ------------------------------------------------------------------ görüntü

    static Camera captureCam;

    static Camera CaptureCamera()
    {
        if (captureCam != null) return captureCam;
        var go = new GameObject("ToppingPreviewCamera") { hideFlags = HideFlags.HideAndDontSave };
        captureCam = go.AddComponent<Camera>();
        captureCam.enabled = false;
        captureCam.fieldOfView = 28f;
        captureCam.nearClipPlane = 0.05f;
        captureCam.farClipPlane = 400f;
        captureCam.allowHDR = true;
        Camera main = Camera.main;
        if (main != null) { captureCam.clearFlags = main.clearFlags; captureCam.backgroundColor = main.backgroundColor; captureCam.cullingMask = main.cullingMask; }
        return captureCam;
    }

    public static string Render(Camera cam, string file, int w = 900, int h = 900)
    {
        Directory.CreateDirectory(CaptureDir);
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        RenderTexture prevTarget = cam.targetTexture, prevActive = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        RenderTexture.ReleaseTemporary(rt);
        string path = Path.Combine(CaptureDir, file + ".png");
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return path;
    }

    /// <summary>Topu yemek uzayındaki bir yönden yakın planda çeker (yön yemek modeline göredir, top dönse de aynı yüz).</summary>
    public static string CaptureFrom(ChallengeTemariToppings t, Vector3 dishDir, string file, float distance = 3.4f)
    {
        Transform dish = t.Dish;
        Vector3 c = t.transform.position;
        Vector3 dir = dish.TransformDirection(dishDir.normalized);
        Vector3 up = Mathf.Abs(Vector3.Dot(dir, dish.up)) > 0.95f ? dish.forward : dish.up;
        Camera cam = CaptureCamera();
        cam.transform.position = c + dir * distance;
        cam.transform.rotation = Quaternion.LookRotation(-dir, up);
        return Render(cam, file);
    }

    static readonly (string name, Vector3 dir)[] SixAngles =
    {
        ("front", new Vector3(0f, 0.25f, 1f)), ("back", new Vector3(0f, 0.25f, -1f)), ("left", new Vector3(-1f, 0.25f, 0f)),
        ("right", new Vector3(1f, 0.25f, 0f)), ("top", new Vector3(0f, 1f, 0.02f)), ("bottom", new Vector3(0f, -1f, 0.02f)),
    };

    public static string Capture6(ChallengeTemariToppings t, string prefix)
    {
        t.FinishTransitions();
        var sb = new StringBuilder();
        foreach (var a in SixAngles) sb.AppendLine(CaptureFrom(t, a.dir, prefix + "_" + a.name));
        return sb.ToString();
    }

    /// <summary>Çıplak pirinç, tekler, ikililer ve üçü birlikte — yalnız görsel ön izleme kümesiyle (puan değişmez).</summary>
    public static string CaptureMatrix(ChallengeTemariToppings t)
    {
        List<ToppingDefinition> cat = t.Settings.catalogue.Where(d => d != null).ToList();
        var keep = new HashSet<ToppingDefinition>(t.CollectedSet);
        var sb = new StringBuilder();
        int n = cat.Count;
        for (int mask = 0; mask < (1 << n); mask++)
        {
            var set = new List<ToppingDefinition>();
            for (int i = 0; i < n; i++) if ((mask & (1 << i)) != 0) set.Add(cat[i]);
            t.PreviewSet(set);
            t.FinishTransitions();
            string name = set.Count == 0 ? "bare" : string.Join("+", set.Select(d => d.name.Replace("Topping_", "")));
            sb.AppendLine(CaptureFrom(t, new Vector3(0.55f, 0.55f, 1f), "set_" + name + "_34"));
            sb.AppendLine(CaptureFrom(t, new Vector3(-0.9f, 0.1f, -0.6f), "set_" + name + "_side"));
        }
        t.PreviewSet(keep);
        t.FinishTransitions();
        return sb.ToString();
    }

    // ------------------------------------------------------------------ iniş

    static int dropFrames;
    static float dropPrevVy;
    static bool dropLanded;
    static int dropShot;

    static void DropAndCapture(ChallengeTemariToppings t)
    {
        ForcePlaying();
        TemariController c = Object.FindObjectOfType<TemariController>();
        Rigidbody rb = c.GetComponent<Rigidbody>();
        rb.position += Vector3.up * 3f;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.rotation = Quaternion.identity;
        dropFrames = 0; dropLanded = false; dropShot = 0; dropPrevVy = 0f;
        EditorApplication.update -= DropTick;
        EditorApplication.update += DropTick;
    }

    static void DropTick()
    {
        ChallengeTemariToppings t = Find();
        if (!EditorApplication.isPlaying || t == null || ++dropFrames > 600) { EditorApplication.update -= DropTick; return; }
        Rigidbody rb = t.GetComponent<Rigidbody>();
        float vy = rb.velocity.y;
        if (!dropLanded && dropPrevVy < -3f && vy > dropPrevVy * 0.4f) dropLanded = true;
        dropPrevVy = vy;
        if (!dropLanded) return;
        // İniş anından itibaren birkaç kare: sıkışma ve toparlanma.
        if (dropShot < 8 && (dropShot < 4 || dropFrames % 4 == 0))
        {
            CaptureFrom(t, new Vector3(0.0f, 0.05f, 1f), "landing_" + dropShot.ToString("00"), 3.6f);
            dropShot++;
        }
        if (dropShot >= 8) { EditorApplication.update -= DropTick; Debug.Log("[Topping Preview] landing sequence captured (8 frames)."); }
    }

    // ------------------------------------------------------------------ ölçüm

    public static string Measure(ChallengeTemariToppings t)
    {
        var sb = new StringBuilder();
        int visibleV = 0, visibleSlots = 0;
        foreach (ChallengeTemariToppings.Composition c in t.Compositions)
        {
            int v = 0, slots = 0;
            foreach (ChallengeTemariToppings.Part p in c.parts)
            {
                v += p.mesh.vertexCount;
                Renderer r = p.filter.GetComponent<Renderer>();
                slots += r != null ? r.sharedMaterials.Length : 0;
            }
            bool vis = c.root.activeInHierarchy;
            if (vis) { visibleV += v; visibleSlots += slots; }
            sb.AppendLine($"{c.def.name}: {v} verts, {slots} material slots, {(vis ? "visible" : "hidden")} {c.placement} {(c.hasApplied ? c.applied + $" · grain penetration {c.penetrationBeforeLift * 1000f:0.0} mm → {c.penetrationAfterLift * 1000f:0.0} mm after local lift (max {c.lift * 1000f:0.0} mm)" : "")}");
        }
        sb.AppendLine($"Visible toppings: {visibleV} verts, {visibleSlots} material slots (≈ draw calls before batching)");
        sb.AppendLine(SoftBodyCost(t));
        sb.AppendLine("Relayout: " + t.RelayoutTiming);
        sb.AppendLine("Apply+rebind: " + t.ApplyTiming);
        return sb.ToString();
    }

    /// <summary>Yumuşak gövdenin bir adımını (Step) aynı durumda N kez çağırıp süre ve bellek ayırmayı ölçer (editör, Mono).</summary>
    public static string SoftBodyCost(ChallengeTemariToppings t, int iterations = 300)
    {
        TemariSoftBody sb = t.GetComponent<TemariSoftBody>();
        MethodInfo step = typeof(TemariSoftBody).GetMethod("Step", BindingFlags.Instance | BindingFlags.NonPublic);
        if (sb == null || step == null) return "Soft body: —";
        var call = (System.Action<float>)System.Delegate.CreateDelegate(typeof(System.Action<float>), sb, step);
        for (int i = 0; i < 20; i++) call(1f / 60f);
        long b0 = System.GC.GetTotalMemory(false);
        var w = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < iterations; i++) call(1f / 60f);
        w.Stop();
        long bytes = System.GC.GetTotalMemory(false) - b0;
        return $"Soft body Step: {w.Elapsed.TotalMilliseconds / iterations:0.000} ms/step, {bytes / iterations} B/step over {iterations} steps (editor, Mono)";
    }
}
