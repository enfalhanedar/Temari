using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// GEÇİCİ (Aşama 6–15 görsel incelemesi; yalnız editör, bot): SE417_OpenArena Play Mode'da R1 kompozisyon aşamalarını
/// ön izleme kümesiyle (puan ve sipariş fişi değişmez) kurar ve görüntü alır:
/// - oyun kamerası (HUD dahil) top dururken ve yuvarlanırken,
/// - yakın plan: top havaya kaldırılıp kinematik tutulurken altı yönden (ön, arka, sol, sağ, üst, alt).
/// Asset, sahne ya da ayar yazmaz. Görüntüler Library/ClaudeCaptures/ToppingsR1/Compositions altına.
/// Çağrı: ToppingCompositionCapture.Begin(...) (execute_code ile). İş bitince Report dolar.
/// </summary>
public static class ToppingCompositionCapture
{
    public const string Dir = "Library/ClaudeCaptures/ToppingsR1/Compositions";
    public static bool Running { get; private set; }
    public static string Status = "";
    public static string Report = "";

    struct Stage { public string name; public string[] keys; }
    static readonly List<Stage> stages = new List<Stage>();
    static int stageIndex, frame, phase;
    static Vector3 startPos;
    static Quaternion startRot;
    static string outDir;
    static StringBuilder sb;
    static bool closeups, roll;

    public static void Begin(string tag, string[] names, string[][] sets, bool withCloseups, bool withRoll)
    {
        if (!EditorApplication.isPlaying || Running) { Status = "Play Mode gerekli ya da zaten çalışıyor"; return; }
        stages.Clear();
        for (int i = 0; i < names.Length; i++) stages.Add(new Stage { name = names[i], keys = sets[i] });
        outDir = Path.Combine(Dir, tag);
        Directory.CreateDirectory(outDir);
        closeups = withCloseups; roll = withRoll;
        sb = new StringBuilder();
        sb.AppendLine($"# R1 compositions ({tag}) — editor Play Mode bot captures, not a manual test");
        sb.AppendLine();
        stageIndex = 0; frame = 0; phase = 0;
        var ball = Object.FindObjectOfType<TemariSoftBody>();
        startPos = ball.transform.position; startRot = ball.transform.rotation;
        Running = true; Report = ""; Status = "başladı";
        EditorApplication.update += Tick;
    }

    static ChallengeR1Toppings T => Object.FindObjectOfType<ChallengeR1Toppings>();

    static void Tick()
    {
        if (!EditorApplication.isPlaying) { Finish("Play Mode kapandı"); return; }
        var t = T;
        var ball = Object.FindObjectOfType<TemariSoftBody>();
        var rb = ball.GetComponent<Rigidbody>();
        frame++;
        Stage st = stages[stageIndex];
        switch (phase)
        {
            case 0:   // kur
                rb.isKinematic = false;
                rb.position = startPos; ball.transform.rotation = startRot;
                rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
                t.PreviewSet(st.keys);
                Measure(t, st);
                frame = 0; phase = 1; break;
            case 1:   // dinlenme
                if (frame < 90) break;
                ScreenCapture.CaptureScreenshot(Path.Combine(outDir, $"{st.name}_gamecam_rest.png"));
                GameCamCrop(ball, Path.Combine(outDir, $"{st.name}_gamecam_rest_crop.png"));
                frame = 0; phase = roll ? 2 : 4; break;
            case 2:   // yuvarlanma: kamera ileri yönünde 4 m/s (hız doğrudan; yalnız görüntü için)
                {
                    Vector3 fwd = Camera.main != null ? Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized : Vector3.forward;
                    if (frame <= 40) rb.velocity = new Vector3(fwd.x * 4f, rb.velocity.y, fwd.z * 4f);
                    if (frame == 40)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, $"{st.name}_gamecam_roll.png"));
                        GameCamCrop(ball, Path.Combine(outDir, $"{st.name}_gamecam_roll_crop.png"));
                    }
                    if (frame >= 42) { frame = 0; phase = 4; }
                    break;
                }
            case 4:   // yakın plan hazırlığı
                if (!closeups) { NextStage(); break; }
                rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
                ball.transform.position = startPos + Vector3.up * 2.5f;
                ball.transform.rotation = startRot;
                frame = 0; phase = 5; break;
            case 5:
                if (frame < 45) break;
                Closeups(ball, st.name);
                NextStage(); break;
        }
    }

    static void NextStage()
    {
        stageIndex++; frame = 0; phase = 0;
        if (stageIndex >= stages.Count) Finish("bitti");
    }

    static void Finish(string why)
    {
        EditorApplication.update -= Tick;
        Running = false;
        var ball = Object.FindObjectOfType<TemariSoftBody>();
        if (ball != null)
        {
            var rb = ball.GetComponent<Rigidbody>();
            rb.isKinematic = false;
            ball.transform.position = startPos; ball.transform.rotation = startRot;
            rb.velocity = Vector3.zero;
        }
        Report = sb != null ? sb.ToString() : "";
        if (outDir != null) File.WriteAllText(Path.Combine(outDir, "report.md"), Report);
        Status = why;
    }

    static void Measure(ChallengeR1Toppings t, Stage st)
    {
        sb.AppendLine($"## {st.name}: {string.Join(", ", st.keys)}");
        sb.AppendLine();
        sb.AppendLine($"- Layout: {t.LastLayout}");
        sb.AppendLine($"- Layout + reposition (last call): {t.LayoutTiming.lastMs:0.00} ms; show timing {t.ShowTiming}");
        int verts = 0, pieces = 0;
        foreach (var s in t.Visible) foreach (var p in s.pieces) { pieces++; verts += p.binding != null ? p.binding.rest.Length : p.filter.sharedMesh.vertexCount; }
        sb.AppendLine($"- Visible roots {t.Visible.Count}, pieces {pieces}, vertices {verts}");
        sb.AppendLine();
        sb.AppendLine("| Root | Pose |");
        sb.AppendLine("|---|---|");
        foreach (var kv in t.Poses.OrderBy(k => k.Key, System.StringComparer.Ordinal)) sb.AppendLine($"| {kv.Key} | {kv.Value} |");
        sb.AppendLine();
        // Ayak izi örtüşmesi: 2°'lik açısal hücrelerde iki eş olmayan kökün birlikte bulunduğu hücreler / küçük ayak izi.
        var cells = new Dictionary<string, HashSet<long>>();
        Transform dish = t.Dish;
        Vector3 c = dish.TransformPoint(t.RiceCenterDish);
        foreach (var s in t.Visible)
        {
            var set = new HashSet<long>();
            foreach (MeshFilter mf in s.root.GetComponentsInChildren<MeshFilter>())
            {
                Mesh m = mf.sharedMesh; if (m == null) continue;
                Vector3[] v = m.vertices;
                int stride = Mathf.Max(1, v.Length / 1500);
                for (int i = 0; i < v.Length; i += stride)
                {
                    Vector3 d = (mf.transform.TransformPoint(v[i]) - c);
                    d = dish.InverseTransformDirection(d).normalized;
                    float lat = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg, lon = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    float w = Mathf.Max(0.05f, Mathf.Cos(lat * Mathf.Deg2Rad));
                    set.Add(((long)Mathf.FloorToInt(lat / 2f) << 32) | (uint)Mathf.FloorToInt(lon * w / 2f));
                }
            }
            cells[s.key] = set;
        }
        var lines = new List<string>();
        var keys = cells.Keys.OrderBy(k => k, System.StringComparer.Ordinal).ToList();
        for (int i = 0; i < keys.Count; i++)
            for (int j = i + 1; j < keys.Count; j++)
            {
                string a = keys[i], b = keys[j];
                if (Partners(t, a, b) || t.Poses.TryGetValue(a, out var pa) && pa.region == ToppingR1Region.Equator || t.Poses.TryGetValue(b, out var pb) && pb.region == ToppingR1Region.Equator) continue;
                int shared = cells[a].Count(x => cells[b].Contains(x));
                if (shared == 0) continue;
                float frac = shared / (float)Mathf.Min(cells[a].Count, cells[b].Count);
                lines.Add($"{a}/{b} {frac * 100f:0.0}%");
            }
        sb.AppendLine($"- Footprint overlap between non-partner roots (2° cells, share of the smaller footprint): {(lines.Count == 0 ? "none" : string.Join(", ", lines))}");
        sb.AppendLine();
    }

    static bool Partners(ChallengeR1Toppings t, string a, string b)
    {
        string ha = t.Poses.TryGetValue(a, out var pa) && pa.partner != null ? pa.partner : a;
        string hb = t.Poses.TryGetValue(b, out var pb) && pb.partner != null ? pb.partner : b;
        return ha == hb;
    }

    static void Closeups(TemariSoftBody ball, string name)
    {
        Vector3 c = ball.transform.position + ball.VisualOffset;
        float r = ball.VisualRadius;
        Vector3 fwd = Camera.main != null ? Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, fwd);
        float dist = r * 4.2f;
        var views = new (string, Vector3)[]
        {
            ("front", -fwd), ("back", fwd), ("left", -side), ("right", side),
            ("top", (Vector3.up * 0.97f - fwd * 0.24f).normalized), ("bottom", (Vector3.down * 0.97f - fwd * 0.24f).normalized),
            ("three_quarter", (-fwd + Vector3.up * 0.75f + side * 0.5f).normalized),
        };
        foreach (var (tag, dir) in views)
            Shot(Path.Combine(outDir, $"{name}_close_{tag}.png"), c + dir * dist, c);
        // Astra'nın kamera yönleri (yemek uzayında; Blender kameraları Unity'ye çevrildi: Front (0, 2.91, 5.25), Rear (0, 2.44, −5.48),
        // Left/Right ekvatora yakın, Top/Under kutuptan). Karşılaştırma görüntüleri: Temari_Review_Pack/Final/SetXX*.png.
        var t = T;
        Transform dish = t != null ? t.Dish : ball.transform;
        var astra = new (string, Vector3, Vector3)[]
        {
            ("Front", new Vector3(0f, 2.909f, 5.248f), Vector3.up), ("Rear", new Vector3(0f, 2.440f, -5.481f), Vector3.up),
            ("Left", new Vector3(5.942f, 0.835f, 0f), Vector3.up), ("Right", new Vector3(-5.942f, 0.835f, 0f), Vector3.up),
            ("Top", new Vector3(0f, 6f, 0.005f), Vector3.back), ("Under", new Vector3(0f, -6f, 0.005f), Vector3.forward),
        };
        foreach (var (tag, d, up) in astra)
            Shot(Path.Combine(outDir, $"{name}_astra_{tag}.png"), c + dish.TransformDirection(d.normalized) * r * 6.2f, c, dish.TransformDirection(up), 24f);
    }

    /// <summary>Oyun kamerasının kendisiyle (aynı konum, açı, FOV, post) 1920×1080 çizim; topun çevresinden 720×540 kesit (HUD yok).</summary>
    static void GameCamCrop(TemariSoftBody ball, string file)
    {
        Camera main = Camera.main;
        if (main == null) return;
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        RenderTexture prevTarget = main.targetTexture;
        main.targetTexture = rt;
        main.Render();
        main.targetTexture = prevTarget;
        Vector3 sp = main.WorldToViewportPoint(ball.transform.position + ball.VisualOffset);
        int w = 720, h = 540;
        int x = Mathf.Clamp(Mathf.RoundToInt(sp.x * 1920 - w / 2), 0, 1920 - w), y = Mathf.Clamp(Mathf.RoundToInt(sp.y * 1080 - h / 2), 0, 1080 - h);
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(x, y, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        File.WriteAllBytes(file, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release(); Object.DestroyImmediate(rt);
    }

    static void Shot(string file, Vector3 pos, Vector3 target) => Shot(file, pos, target, Vector3.zero, 30f);

    static void Shot(string file, Vector3 pos, Vector3 target, Vector3 up, float fov)
    {
        var go = new GameObject("ToppingCompositionShot");
        try
        {
            var cam = go.AddComponent<Camera>();
            if (Camera.main != null) cam.CopyFrom(Camera.main);
            Vector3 upHint = up.sqrMagnitude > 0f ? up : Mathf.Abs(Vector3.Dot((target - pos).normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, upHint));
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f;
            var rt = new RenderTexture(900, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            rt.Release(); Object.DestroyImmediate(rt);
        }
        finally { Object.DestroyImmediate(go); }
    }
}
