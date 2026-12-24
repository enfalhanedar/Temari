using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Yalnız editör ölçüm aracı (Aşama 3, geçici): R1 topping deformasyon yollarını (A köşe başına, B parça başına katı,
/// C hibrit) aynı senaryoda karşılaştırır. Play Mode'da, ChallengeR1Toppings kurulu arenada çalışır; asset, sahne ve
/// PlayerPrefs yazmaz. Rapor ve ekran görüntüleri verilen klasöre yazılır. Bot ölçümüdür; elle oyun testi değildir.
/// Senaryo (Time.captureFramerate = 60): yerleştir → 40 kare dinlen → 2,5 m'den düşüş (90 kare) → 5 m/s yuvarlanma
/// (90 kare) → maliyet ölçümü (yumuşak gövde Step × 200, katı güncelleme × 200, kurulum × 5).
/// </summary>
public static class ToppingDeformBench
{
    sealed class Sample { public ChallengeR1Toppings.Piece piece; public int v; public Vector3 rest, dir; public int[] rice; public ChallengeR1Toppings.Piece below; public int belowV; public float restGap; }

    sealed class Stats
    {
        public readonly List<float> err = new List<float>(), tang = new List<float>();
        public float minRadial = float.MaxValue, maxRadial = float.MinValue, minGround = float.MaxValue, minLayerGap = float.MaxValue;
        public int layerPairs, inversions, frames;
        public float maxDepth;   // dinlenmeye göre pirince geometrik giriş artışı (m)
        public void Add(float e, float t, float radial) { err.Add(e); tang.Add(t); minRadial = Mathf.Min(minRadial, radial); maxRadial = Mathf.Max(maxRadial, radial); }
        static float P(List<float> l, float q) { if (l.Count == 0) return 0f; var a = l.ToArray(); System.Array.Sort(a); return a[Mathf.Clamp(Mathf.RoundToInt(q * (a.Length - 1)), 0, a.Length - 1)]; }
        public string Row(float mm) =>
            $"{P(err, 0.5f) * mm:0.00} | {P(err, 0.95f) * mm:0.00} | {P(err, 1f) * mm:0.00} | {P(tang, 0.95f) * mm:0.00} | {-Mathf.Min(0f, minRadial) * mm:0.00} | {Mathf.Max(0f, maxRadial) * mm:0.00} | " +
            $"{maxDepth * mm:0.00} | {inversions}/{layerPairs} | {(minLayerGap == float.MaxValue ? 0f : minLayerGap * mm):0.00} | {(minGround == float.MaxValue ? 0f : minGround * 1000f):0.0}";
    }

    sealed class Run
    {
        public string name, set;
        public ToppingDeformMode? mode;
        public Stats drop = new Stats(), roll = new Stats();
        public double stepMs, stepBaseMs, rigidMs, showMs, showMaxMs;
        public long stepBytes, showBytes, itemMaxBytes;
        public double itemMaxMs;
        public int perVertexVerts, rigidPieces, perVertexPieces, samples, sparsePieces, sparseVerts, controls;
        public double coldMs, coldItemMs, sparseMs, sparseCpuForcedMs, frameSparseMs;
    }

    static readonly List<(string name, string[] set, ToppingDeformMode? mode, bool scenario, bool compress)> plan = new List<(string, string[], ToppingDeformMode?, bool, bool)>();
    static readonly List<Run> runs = new List<Run>();
    static string outDir;
    static int planIndex, frame, lastFrameCount;
    static Run cur;
    static List<Sample> samples;
    static Vector3 startPos;
    static int dropImpact = -1;
    public static bool Running { get; private set; }
    public static string Status { get; private set; } = "";
    public static string Report { get; private set; } = "";

    static readonly string[] Trio = { "Avocado", "Nori", "Shrimp" };

    /// <summary>Play Mode'da arenada başlatır. stress: 15 malzemenin maliyet ölçümü de yapılır.</summary>
    public static string Start(string folder, bool stress)
    {
        if (!EditorApplication.isPlaying) return "Play Mode değil";
        var t = Object.FindObjectOfType<ChallengeR1Toppings>();
        if (t == null || !t.Initialized) return "ChallengeR1Toppings yok ya da kurulmadı";
        outDir = folder;
        Directory.CreateDirectory(outDir);
        plan.Clear(); runs.Clear();
        plan.Add(("Baseline (no toppings)", new string[0], ToppingDeformMode.PerVertex, true, true));
        plan.Add(("A per-vertex", Trio, ToppingDeformMode.PerVertex, true, true));
        plan.Add(("C hybrid", Trio, ToppingDeformMode.Hybrid, true, true));
        plan.Add(("D1 sparse CPU", Trio, ToppingDeformMode.SparseCpu, true, true));
        plan.Add(("D2 sparse GPU", Trio, ToppingDeformMode.SparseGpu, true, true));
        plan.Add(("D2 sparse GPU, no contact compression", Trio, ToppingDeformMode.SparseGpu, true, false));
        plan.Add(("D2 sparse GPU, keep 0.05", Trio, ToppingDeformMode.SparseGpu, true, true));
        if (stress)
        {
            string[] all = t.Set.entries.Select(e => e.key).ToArray();
            plan.Add(("15: A per-vertex", all, ToppingDeformMode.PerVertex, false, true));
            plan.Add(("15: C hybrid", all, ToppingDeformMode.Hybrid, false, true));
            plan.Add(("15: D1 sparse CPU", all, ToppingDeformMode.SparseCpu, false, true));
            plan.Add(("15: D2 sparse GPU", all, ToppingDeformMode.SparseGpu, false, true));
        }
        startPos = Object.FindObjectOfType<TemariController>().GetComponent<Rigidbody>().position;
        Time.captureFramerate = 60;
        planIndex = -1; Running = true;
        NextRun();
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        return "başladı: " + plan.Count + " koşu";
    }

    static void NextRun()
    {
        planIndex++;
        if (planIndex >= plan.Count) { Finish(); return; }
        var p = plan[planIndex];
        cur = new Run { name = p.name, set = string.Join(", ", p.set), mode = p.mode };
        runs.Add(cur);
        frame = 0; dropImpact = -1; lastFrameCount = -1; samples = null;
    }

    static void Tick()
    {
        if (!Running) return;
        if (!EditorApplication.isPlaying) { Running = false; Status = "Play Mode bitti"; EditorApplication.update -= Tick; Time.captureFramerate = 0; return; }
        if (Time.frameCount == lastFrameCount) return;
        lastFrameCount = Time.frameCount;
        try { Advance(); }
        catch (System.Exception e) { Running = false; Status = "hata: " + e; Debug.LogException(e); EditorApplication.update -= Tick; Time.captureFramerate = 0; }
    }

    static void Advance()
    {
        var t = Object.FindObjectOfType<ChallengeR1Toppings>();
        var ball = t.GetComponent<TemariSoftBody>();
        var rb = t.GetComponent<Rigidbody>();
        bool scenario = plan[planIndex].scenario;
        Status = cur.name + " kare " + frame;
        if (frame == 0)
        {
            rb.position = startPos; rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.rotation = Quaternion.identity;
            t.transform.SetPositionAndRotation(startPos, Quaternion.identity);
            t.PreviewSet(new string[0]);
            t.SetModeOverride(cur.mode);
            t.CompressionOverride = plan[planIndex].compress;
            t.KeepThicknessOverride = plan[planIndex].name.EndsWith("keep 0.05") ? 0.05f : (float?)null;
            ChallengeR1Toppings.ClearSparseCache();   // ilk toplama (soğuk) maliyeti
            var sw = Stopwatch.StartNew();
            long b0 = Alloc();
            t.PreviewSet(plan[planIndex].set);
            sw.Stop();
            cur.coldMs = sw.Elapsed.TotalMilliseconds; cur.showBytes = Alloc() - b0; cur.coldItemMs = t.ShowTiming.lastMs;
            foreach (var s in t.Visible) foreach (var p in s.pieces)
                {
                    if (p.sparse) { cur.sparsePieces++; cur.sparseVerts += p.binding.rest.Length; cur.controls += p.binding.ControlCount; }
                    else if (p.perVertex) { cur.perVertexPieces++; cur.perVertexVerts += p.filter.sharedMesh.vertexCount; } else cur.rigidPieces++;
                }
            samples = scenario ? BuildSamples(t, ball) : new List<Sample>();   // 15 malzemede yalnız maliyet
            cur.samples = samples.Count;
            ball.SettleToRest();
        }
        else if (scenario && frame == 40) { rb.position = startPos + Vector3.up * 2.5f; rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        else if (scenario && frame > 40 && frame <= 130)
        {
            Measure(t, ball, cur.drop);
            if (dropImpact < 0 && frame > 45 && rb.velocity.y > -0.5f) dropImpact = frame;
            if (dropImpact > 0 && frame == dropImpact + 3) Capture("drop");
        }
        else if (scenario && frame > 130 && frame <= 220)
        {
            Vector3 dir = Camera.main != null ? Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized : Vector3.forward;
            if (frame <= 190) rb.velocity = new Vector3(dir.x * 5f, rb.velocity.y, dir.z * 5f);
            Measure(t, ball, cur.roll);
            cur.frameSparseMs = System.Math.Max(cur.frameSparseMs, t.LastSparseMs);
            if (frame == 160 || frame == 175) Capture("roll" + frame);
        }
        else if (frame == (scenario ? 221 : 3))
        {
            Cost(t, ball);
            NextRun();
            return;
        }
        frame++;
    }

    static long Alloc() => System.GC.GetAllocatedBytesForCurrentThread();

    static void Cost(ChallengeR1Toppings t, TemariSoftBody ball)
    {
        MethodInfo step = typeof(TemariSoftBody).GetMethod("Step", BindingFlags.Instance | BindingFlags.NonPublic);
        const int n = 200;
        var args = new object[] { 1f / 60f };
        for (int i = 0; i < 10; i++) step.Invoke(ball, args);
        long b0 = Alloc();
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < n; i++) step.Invoke(ball, args);
        sw.Stop();
        cur.stepMs = sw.Elapsed.TotalMilliseconds / n;
        cur.stepBytes = (Alloc() - b0) / n;
        sw.Restart();
        for (int i = 0; i < n; i++) t.UpdateRigidOnce();
        sw.Stop();
        cur.rigidMs = sw.Elapsed.TotalMilliseconds / n;
        sw.Restart();
        for (int i = 0; i < n; i++) t.UpdateSparseOnce(false);
        sw.Stop();
        cur.sparseMs = sw.Elapsed.TotalMilliseconds / n;
        sw.Restart();
        for (int i = 0; i < n; i++) t.UpdateSparseOnce(true);
        sw.Stop();
        cur.sparseCpuForcedMs = sw.Elapsed.TotalMilliseconds / n;
        ball.SettleToRest();
        // Kurulum maliyeti: kompozisyonları 5 kez kaldırıp yeniden kur (toplama anı).
        string[] set = plan[planIndex].set;
        double total = 0, worst = 0;
        t.ShowTiming = default;
        for (int i = 0; i < 5; i++)
        {
            t.PreviewSet(new string[0]);
            var s2 = Stopwatch.StartNew();
            t.PreviewSet(set);
            s2.Stop();
            total += s2.Elapsed.TotalMilliseconds; worst = System.Math.Max(worst, s2.Elapsed.TotalMilliseconds);
        }
        cur.showMs = total / 5; cur.showMaxMs = worst; cur.itemMaxMs = t.ShowTiming.maxMs; cur.itemMaxBytes = t.ShowTiming.maxBytes;
        ball.SettleToRest();
    }

    static IList Targets(TemariSoftBody ball) => (IList)typeof(TemariSoftBody).GetField("targets", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ball);
    static object Field(object o, string f) => o.GetType().GetField(f).GetValue(o);

    static List<Sample> BuildSamples(ChallengeR1Toppings t, TemariSoftBody ball)
    {
        var list = new List<Sample>();
        Transform bt = ball.transform;
        Vector3[] riceRest = RiceRest(t, ball);
        var riceDir = riceRest.Select(v => v.normalized).ToArray();
        var restByPiece = new Dictionary<ChallengeR1Toppings.Piece, Vector3[]>();
        foreach (var s in t.Visible) foreach (var p in s.pieces)
            {
                Matrix4x4 m = bt.worldToLocalMatrix * p.tr.localToWorldMatrix;
                restByPiece[p] = p.filter.sharedMesh.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray();
            }
        foreach (var kv in restByPiece)
        {
            Vector3[] v = kv.Value;
            float minR = v.Min(x => x.magnitude), cut = minR + 0.04f * ball.VisualRadius / bt.lossyScale.x;
            var under = Enumerable.Range(0, v.Length).Where(i => v[i].magnitude <= cut).ToList();
            int stride = Mathf.Max(1, under.Count / 48);
            for (int k = 0; k < under.Count; k += stride)
            {
                int i = under[k];
                Vector3 d = v[i].normalized;
                var s = new Sample { piece = kv.Key, v = i, rest = v[i], dir = d, rice = Nearest(riceDir, d, 3) };
                // Alt katman: başka bir kökün parçasında, aynı yönde (≤ 2°) ve daha içte en yakın köşe.
                float bestDot = Mathf.Cos(2f * Mathf.Deg2Rad);
                foreach (var other in restByPiece)
                {
                    if (other.Key.tr.root == kv.Key.tr.root && SameComposition(other.Key, kv.Key)) continue;
                    Vector3[] ov = other.Value;
                    for (int j = 0; j < ov.Length; j++)
                    {
                        float r = ov[j].magnitude;
                        if (r >= v[i].magnitude) continue;
                        float dot = Vector3.Dot(ov[j] / r, d);
                        if (dot > bestDot) { bestDot = dot; s.below = other.Key; s.belowV = j; s.restGap = v[i].magnitude - r; }
                    }
                }
                list.Add(s);
            }
        }
        restCache = restByPiece;
        return list;
    }

    static Dictionary<ChallengeR1Toppings.Piece, Vector3[]> restCache;

    static bool SameComposition(ChallengeR1Toppings.Piece a, ChallengeR1Toppings.Piece b)
    {
        Transform ra = a.tr, rb = b.tr;
        while (ra.parent != null && ra.parent.name.StartsWith("R1_") == false) ra = ra.parent;
        while (rb.parent != null && rb.parent.name.StartsWith("R1_") == false) rb = rb.parent;
        return ra.parent == rb.parent;
    }

    static Vector3[] RiceRest(ChallengeR1Toppings t, TemariSoftBody ball)
    {
        foreach (object target in Targets(ball))
            if ((MeshFilter)Field(target, "filter") == t.Rice)
            {
                Matrix4x4 m = ball.transform.worldToLocalMatrix * t.Rice.transform.localToWorldMatrix;
                return ((Vector3[])Field(target, "rest")).Select(v => m.MultiplyPoint3x4(v)).ToArray();
            }
        throw new System.Exception("pirinç hedefi bulunamadı");
    }

    static int[] Nearest(Vector3[] dirs, Vector3 d, int k)
    {
        var best = new int[k]; var bd = new float[k];
        for (int i = 0; i < k; i++) { best[i] = -1; bd[i] = -2f; }
        for (int i = 0; i < dirs.Length; i++)
        {
            float dot = Vector3.Dot(dirs[i], d);
            if (dot <= bd[k - 1]) continue;
            int j = k - 1;
            while (j > 0 && bd[j - 1] < dot) { bd[j] = bd[j - 1]; best[j] = best[j - 1]; j--; }
            bd[j] = dot; best[j] = i;
        }
        return best;
    }

    static readonly List<Vector3> buf = new List<Vector3>();

    static void Measure(ChallengeR1Toppings t, TemariSoftBody ball, Stats st)
    {
        if (samples == null || samples.Count == 0) { st.frames++; return; }
        Transform bt = ball.transform;
        Matrix4x4 riceM = bt.worldToLocalMatrix * t.Rice.transform.localToWorldMatrix;
        t.Rice.sharedMesh.GetVertices(buf);
        Vector3[] riceNow = buf.Select(v => riceM.MultiplyPoint3x4(v)).ToArray();
        Vector3[] riceRest = RiceRest(t, ball);
        Vector3 centreL = bt.InverseTransformVector(ball.VisualOffset);
        var now = new Dictionary<ChallengeR1Toppings.Piece, Vector3[]>();
        foreach (var kv in restCache)
        {
            Matrix4x4 m = bt.worldToLocalMatrix * kv.Key.tr.localToWorldMatrix;
            t.ReadDeformed(kv.Key, buf);
            now[kv.Key] = buf.Select(v => m.MultiplyPoint3x4(v)).ToArray();
        }
        foreach (Sample s in samples)
        {
            Vector3 dp = now[s.piece][s.v] - s.rest;
            Vector3 dr = Vector3.zero;
            foreach (int i in s.rice) dr += riceNow[i] - riceRest[i];
            dr /= s.rice.Length;
            Vector3 e = dp - dr;
            float radial = Vector3.Dot(e, s.dir);
            st.Add(e.magnitude, (e - s.dir * radial).magnitude, radial);
            {
                float rr0 = 0f, rr1 = 0f;
                foreach (int i in s.rice) { rr0 += (riceRest[i] - centreL).magnitude; rr1 += (riceNow[i] - centreL).magnitude; }
                rr0 /= s.rice.Length; rr1 /= s.rice.Length;
                float depth = (rr1 - (now[s.piece][s.v] - centreL).magnitude) - (rr0 - (s.rest - centreL).magnitude);
                st.maxDepth = Mathf.Max(st.maxDepth, depth);
            }
            if (s.below != null)
            {
                st.layerPairs++;
                Vector3 a = now[s.piece][s.v], b = now[s.below][s.belowV];
                float gap = Vector3.Dot(a - b, s.dir);
                st.minLayerGap = Mathf.Min(st.minLayerGap, gap);
                if (gap <= 0f) st.inversions++;
            }
        }
        // Zemin: kompozisyon köşelerinin topun altındaki zemine göre en düşük yüksekliği (m).
        Vector3 c = bt.position;
        float groundY = float.NaN;
        foreach (RaycastHit h in Physics.RaycastAll(c + Vector3.up * 0.1f, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            if (!h.collider.transform.IsChildOf(bt)) { groundY = h.point.y; break; }
        if (!float.IsNaN(groundY))
            foreach (var kv in now)
            {
                float min = float.MaxValue;
                foreach (Vector3 v in kv.Value) min = Mathf.Min(min, bt.TransformPoint(v).y);
                st.minGround = Mathf.Min(st.minGround, min - groundY);
            }
        st.frames++;
    }

    static void Capture(string tag)
    {
        string file = Path.Combine(outDir, $"{planIndex:00}_{Safe(cur.name)}_{tag}.png");
        ScreenCapture.CaptureScreenshot(file);
        // Yakın plan: topun yanından, zemin hizasına yakın (temas ve katmanlar görünsün). Post-processing yok.
        var ball = Object.FindObjectOfType<TemariSoftBody>();
        Vector3 c = ball.transform.position + ball.VisualOffset;
        float r = ball.VisualRadius;
        Vector3 fwd = Camera.main != null ? Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, fwd);
        Shot(Path.Combine(outDir, $"{planIndex:00}_{Safe(cur.name)}_{tag}_side.png"), c + side * r * 3.2f + Vector3.up * r * 0.15f, c - Vector3.up * r * 0.2f);
        Shot(Path.Combine(outDir, $"{planIndex:00}_{Safe(cur.name)}_{tag}_top.png"), c - fwd * r * 2.6f + Vector3.up * r * 1.9f, c);
    }

    static void Shot(string file, Vector3 pos, Vector3 target)
    {
        var go = new GameObject("ToppingBenchShot");
        try
        {
            var cam = go.AddComponent<Camera>();
            if (Camera.main != null) { cam.CopyFrom(Camera.main); }
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
            cam.fieldOfView = 40f; cam.nearClipPlane = 0.02f;
            var rt = new RenderTexture(960, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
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

    static string Safe(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());

    static void Finish()
    {
        Running = false;
        EditorApplication.update -= Tick;
        Time.captureFramerate = 0;
        var tt = Object.FindObjectOfType<ChallengeR1Toppings>();
        if (tt != null) { tt.CompressionOverride = null; tt.KeepThicknessOverride = null; }
        var ball = Object.FindObjectOfType<TemariSoftBody>();
        float mm = ball.transform.lossyScale.x * 1000f;
        var sb = new StringBuilder();
        sb.AppendLine("# R1 topping deformation bench (editor, bot; not a manual test)");
        sb.AppendLine();
        sb.AppendLine($"Unity {Application.unityVersion}, editor Play Mode, Time.captureFramerate 60, ball world scale {ball.transform.lossyScale.x:0.000}, visual radius {ball.VisualRadius:0.000} m.");
        sb.AppendLine();
        sb.AppendLine("## Attachment (mm, world). err = topping underside motion minus rice motion under it.");
        sb.AppendLine();
        sb.AppendLine("| Run | Phase | samples | err p50 | err p95 | err max | slide p95 | radial in max (incl. compression) | radial out max | rice depth increase max | layer inversions | min layer gap | min height over ground (mm) |");
        sb.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (Run r in runs.Where(r => r.drop.frames > 0 && r.samples > 0))
        {
            sb.AppendLine($"| {r.name} | drop | {r.samples} | {r.drop.Row(mm)} |");
            sb.AppendLine($"| {r.name} | roll | {r.samples} | {r.roll.Row(mm)} |");
        }
        sb.AppendLine();
        sb.AppendLine("## Cost (editor, ms; Step = TemariSoftBody.Step via reflection, 200× mean)");
        sb.AppendLine();
        sb.AppendLine("| Run | per-vertex pieces / verts | rigid pieces | sparse pieces / verts / controls | Step ms | Step B/call | rigid ms | sparse ms (D1: unchanged skip) | sparse ms (D1 forced write) | cold set build ms | warm set build mean ms | warm worst composition ms | its alloc KB |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (Run r in runs)
            sb.AppendLine($"| {r.name} | {r.perVertexPieces} / {r.perVertexVerts} | {r.rigidPieces} | {r.sparsePieces} / {r.sparseVerts} / {r.controls} | {r.stepMs:0.000} | {r.stepBytes} | {r.rigidMs:0.000} | {r.sparseMs:0.000} | {r.sparseCpuForcedMs:0.000} | {r.coldMs:0.0} | {r.showMs:0.00} | {r.itemMaxMs:0.00} | {r.itemMaxBytes / 1024} |");
        Report = sb.ToString();
        File.WriteAllText(Path.Combine(outDir, "bench.md"), Report);
        Status = "bitti";
    }
}
