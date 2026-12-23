using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// SE417 arenasının yol ağı bake'i (P5). Arena her yüklemede ve her Retry'da NavMesh'i baştan üretiyordu (~0,35–0,45 s).
/// Bu araç oyunun çalışma anında kurduğu ağın kendisini kaydeder; oyun parmak izi uyuşursa onu yükler, uyuşmazsa eskisi gibi üretir.
/// - Rebake: arenayı Play Mode'da açar, ağı eski yoldan (çalışma anında) ürettirir ve onu, parmak izi ve ajan ölçüsüyle
///   Assets/Data/Arena/Navigation/SE417_OpenArena_NavMesh.asset'e yazar. Arena wasabi ayarlarına (Settings/Arena/Wasabi) bağlar.
///   Arena geometrisi, collider'lar, terrain ya da wasabi yol ayarları değiştikten sonra çalıştırılır.
/// - Validate: arenayı Play Mode'da açar; bake kullanıldı mı (değilse neden), bake ile yeni üretimin geometrisi,
///   18 spawn noktasının ağ üstünde ve bağlı olması ve temsilî rotalar aynı mı, raporlar.
/// Yalnız seviye sahibi çalıştırır (Role = Art makinesinde engelli). Sahne değiştirilmez ve kaydedilmez.
/// </summary>
[InitializeOnLoad]
public static class ArenaNavMeshBakeTool
{
    public const string ArenaScenePath = "Assets/Scenes/SE417_OpenArena.unity";
    public const string BakeFolder = "Assets/Data/Arena/Navigation";
    public const string BakePath = BakeFolder + "/SE417_OpenArena_NavMesh.asset";
    const string WasabiSettingsFolder = "Assets/Settings/Arena/Wasabi";
    const string ModeKey = "Temari.SE417.NavBake.Mode";
    const string ReturnKey = "Temari.SE417.NavBake.Return";
    /// <summary>Son çalıştırmanın raporu (SessionState; Console'a da yazılır).</summary>
    public const string ReportKey = "Temari.SE417.NavBake.Report";
    const int SettleFrames = 30, TimeoutFrames = 3000;
    static int readyFrames, arenaFrames;

    static ArenaNavMeshBakeTool()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        string mode = SessionState.GetString(ModeKey, "");
        if (mode.Length == 0 || !EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (ForcesRuntime(mode)) LevelNavMesh.ForceRuntimeBuild = true;
        Arm();
    }

    /// <summary>Bake ve doğrulamanın ilk oturumu ağı çalışma anında ürettirir; doğrulamanın ikinci oturumu oyunun normal yoludur.</summary>
    static bool ForcesRuntime(string mode) => mode == "bake" || mode == "validate-runtime";

    [MenuItem("Temari/SE417/Navigation/Rebake Arena NavMesh", false, 400)]
    static void Rebake() => Begin("bake");

    [MenuItem("Temari/SE417/Navigation/Validate Arena NavMesh Bake", false, 401)]
    static void Validate() => Begin("validate-runtime");

    static void Begin(string mode)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("SE417 NavMesh: önce Play Mode'u durdur."); return; }
        if (ArenaArtTools.Role == "Art") { Debug.LogWarning("SE417 NavMesh: bake seviye sahibinindir (Role = Art)."); return; }
        Scene active = SceneManager.GetActiveScene();
        if (active.isDirty)
        {
            Debug.LogWarning($"SE417 NavMesh: açık sahnede kaydedilmemiş değişiklik var ({active.name}). Önce kaydet; " +
                             "bake build'e girecek kayıtlı sahneyle eşleşmeli.");
            return;
        }
        if (active.path != ArenaScenePath)
        {
            SessionState.SetString(ReturnKey, active.path);
            EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
        }
        else SessionState.EraseString(ReturnKey);

        SessionState.SetString(ModeKey, mode);
        SessionState.EraseString(ReportKey);
        LevelNavMesh.ForceRuntimeBuild = ForcesRuntime(mode);
        Arm();
        EditorApplication.isPlaying = true;
    }

    static void Arm()
    {
        readyFrames = 0; arenaFrames = 0;
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
    }

    static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.update -= Poll;
        LevelNavMesh.ForceRuntimeBuild = false;
        if (SessionState.GetString(ModeKey, "") == "validate-baked")
        {
            // Doğrulamanın ikinci oturumu: aynı sahne, bu kez oyunun normal yolu (bake).
            // Play Mode'dan çıkışın hemen ardından verilen giriş isteği yok sayılabiliyor; birkaç editör karesi beklenir.
            int wait = 0;
            EditorApplication.CallbackFunction restart = null;
            restart = () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || ++wait < 10) return;
                EditorApplication.update -= restart;
                Arm();
                EditorApplication.isPlaying = true;
            };
            EditorApplication.update += restart;
            return;
        }
        SessionState.SetString(ModeKey, "");      // yarıda kesilen çalıştırma da temizlenir
        string back = SessionState.GetString(ReturnKey, "");
        SessionState.EraseString(ReturnKey);
        if (back.Length > 0 && System.IO.File.Exists(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
    }

    static void Poll()
    {
        if (!EditorApplication.isPlaying) return;
        if (SceneManager.GetActiveScene().path != ArenaScenePath) return;
        string mode = SessionState.GetString(ModeKey, "");
        if (mode.Length == 0) { EditorApplication.update -= Poll; return; }

        bool timedOut = ++arenaFrames > TimeoutFrames;
        if (!timedOut && (!LevelNavMesh.IsReady || ++readyFrames < SettleFrames)) return;

        EditorApplication.update -= Poll;
        if (mode == "validate-runtime" && !timedOut)
        {
            try { CaptureRuntime(); SessionState.SetString(ModeKey, "validate-baked"); }
            catch (System.Exception e) { SessionState.SetString(ModeKey, ""); Debug.LogError("SE417 NavMesh: HATA " + e); }
            finally { LevelNavMesh.ForceRuntimeBuild = false; }
            EditorApplication.isPlaying = false;
            return;
        }
        string report;
        bool ok;
        try
        {
            if (timedOut) { report = "SE417 NavMesh: yol ağı kurulmadı (arenada wasabi yok mu?). Hiçbir şey yazılmadı."; ok = false; }
            else if (mode == "bake") ok = DoBake(out report);
            else ok = DoValidate(out report);
        }
        catch (System.Exception e) { report = "SE417 NavMesh: HATA " + e; ok = false; }
        finally { LevelNavMesh.ForceRuntimeBuild = false; }

        SessionState.SetString(ReportKey, report);
        SessionState.SetString(ModeKey, "");
        if (ok) Debug.Log(report); else Debug.LogError(report);
        EditorApplication.isPlaying = false;
    }

    // ---------- Bake ----------

    static bool DoBake(out string report)
    {
        if (LevelNavMesh.LastBuildSource != LevelNavMesh.BuildSource.Runtime || LevelNavMesh.LastRuntimeData == null)
        {
            report = "SE417 NavMesh: çalışma anı üretimi yakalanamadı; bake yazılmadı.";
            return false;
        }
        LevelNavMesh.AgentProfile agent = LevelNavMesh.LastAgent;
        LevelNavMesh.Fingerprint fp = LevelNavMesh.LastFingerprint;
        string geometry = Canonical(out int tris, out double area);

        NavMeshData copy = Object.Instantiate(LevelNavMesh.LastRuntimeData);
        copy.name = "SE417_OpenArena_NavMeshData";

        EnsureFolder(BakeFolder);
        var bake = AssetDatabase.LoadAssetAtPath<NavMeshBake>(BakePath);
        bool created = bake == null;
        if (created)
        {
            bake = ScriptableObject.CreateInstance<NavMeshBake>();
            AssetDatabase.CreateAsset(bake, BakePath);       // GUID bir kez oluşur; yeniden bake'te korunur
        }
        else if (bake.data != null) Object.DestroyImmediate(bake.data, true);
        AssetDatabase.AddObjectToAsset(copy, bake);

        bake.data = copy;
        bake.sceneName = SceneManager.GetActiveScene().name;
        bake.unityVersion = Application.unityVersion;
        bake.fingerprint = LevelNavMesh.Fingerprint.Hex(fp.total);
        bake.collidersHash = LevelNavMesh.Fingerprint.Hex(fp.colliders);
        bake.terrainHash = LevelNavMesh.Fingerprint.Hex(fp.terrain);
        bake.zonesHash = LevelNavMesh.Fingerprint.Hex(fp.zones);
        bake.settingsHash = LevelNavMesh.Fingerprint.Hex(fp.settings);
        bake.sourceCount = fp.sourceCount;
        bake.agentRadius = agent.radius;
        bake.agentHeight = agent.height;
        bake.agentMaxSlope = agent.maxSlope;
        bake.agentStepHeight = agent.stepHeight;
        bake.includeTerrain = agent.includeTerrain;
        bake.bakedAt = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        bake.triangles = tris;
        bake.geometryHash = geometry;
        bake.bakeContext = Context();
        EditorUtility.SetDirty(bake);

        int linked = LinkToArenaSettings(bake, out int settingsTotal);
        AssetDatabase.SaveAssets();

        report = "SE417 NAVMESH BAKE: yazıldı " + BakePath + (created ? " (yeni)" : " (güncellendi, GUID aynı)") + "\n" +
                 $"  kaynak: çalışma anı üretimi, {LevelNavMesh.LastBuildMilliseconds:F0} ms; {bake.bakeContext}\n" +
                 $"  ajan: r {agent.radius:F3} h {agent.height:F3} eğim {agent.maxSlope} basamak {agent.stepHeight} terrain {agent.includeTerrain}\n" +
                 $"  {fp.sourceCount} collider kaynağı, parmak izi {bake.fingerprint}; {tris} üçgen, alan {area:F2} m², geometri {geometry}\n" +
                 $"  arena wasabi ayarları: {settingsTotal} ayardan {linked} tanesine yeni bağlandı (diğerleri zaten bağlıydı).";
        return true;
    }

    static int LinkToArenaSettings(NavMeshBake bake, out int total)
    {
        int linked = 0; total = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:WasabiSettings", new[] { WasabiSettingsFolder }))
        {
            var s = AssetDatabase.LoadAssetAtPath<WasabiSettings>(AssetDatabase.GUIDToAssetPath(guid));
            if (s == null) continue;
            total++;
            if (s.navBake == bake) continue;
            s.navBake = bake;
            EditorUtility.SetDirty(s);
            linked++;
        }
        return linked;
    }

    // ---------- Validate ----------

    // Doğrulama iki Play oturumudur. Ağ, oyunun ilk karesinde (ilk wasabi'nin Start'ında) kurulur; o andaki collider
    // durumu sonraki karelerden farklıdır. Bu yüzden karşılaştırılan çalışma anı ağı da o anda, ayrı bir oturumda üretilir:
    // 1. oturum: ForceRuntimeBuild (eski yol) → geometri, rotalar ve parmak izi kaydedilir.
    // 2. oturum: oyunun normal yolu (bake) → aynı ölçümler, karşılaştırma.
    const string RtGeoKey = "Temari.SE417.NavBake.RtGeo", RtTrisKey = "Temari.SE417.NavBake.RtTris",
                 RtAreaKey = "Temari.SE417.NavBake.RtArea", RtPathsKey = "Temari.SE417.NavBake.RtPaths",
                 RtFpKey = "Temari.SE417.NavBake.RtFp", RtMsKey = "Temari.SE417.NavBake.RtMs",
                 RtCountsKey = "Temari.SE417.NavBake.RtCounts";

    static void CaptureRuntime()
    {
        SessionState.SetString(RtGeoKey, Canonical(out int tris, out double area));
        SessionState.SetInt(RtTrisKey, tris);
        SessionState.SetString(RtAreaKey, area.ToString("F2"));
        SessionState.SetString(RtPathsKey, string.Join("\n", Paths(out int onMesh, out int connected, out _)));
        SessionState.SetString(RtCountsKey, onMesh + "/" + connected);
        SessionState.SetString(RtFpKey, LevelNavMesh.LastBuildSource == LevelNavMesh.BuildSource.Runtime
            ? LevelNavMesh.Fingerprint.Hex(LevelNavMesh.LastFingerprint.total) : "(çalışma anı üretimi yakalanamadı)");
        SessionState.SetString(RtMsKey, LevelNavMesh.LastBuildMilliseconds.ToString("F0"));
    }

    static bool DoValidate(out string report)
    {
        var sb = new StringBuilder("SE417 NAVMESH BAKE DOĞRULAMA\n");
        var bake = AssetDatabase.LoadAssetAtPath<NavMeshBake>(BakePath);
        sb.AppendLine("  " + Context());
        if (bake == null) { report = sb + "  Bake asset'i yok: " + BakePath + ". Rebake çalıştır."; return false; }

        LevelNavMesh.BuildSource source = LevelNavMesh.LastBuildSource;
        sb.AppendLine($"  yükleme: {source}, {LevelNavMesh.LastBuildMilliseconds:F1} ms (parmak izi {LevelNavMesh.LastValidationMilliseconds:F1} ms)" +
                      (source == LevelNavMesh.BuildSource.Baked ? "" : $"; neden: {LevelNavMesh.LastBakeRejectReason}"));

        string loadedGeo = Canonical(out int loadedTris, out double loadedArea);
        List<string> loadedPaths = Paths(out int onMesh, out int connected, out int spawnCount);

        string runtimeGeo = SessionState.GetString(RtGeoKey, "");
        int runtimeTris = SessionState.GetInt(RtTrisKey, -1);
        string runtimeArea = SessionState.GetString(RtAreaKey, "");
        var runtimePaths = new List<string>(SessionState.GetString(RtPathsKey, "").Split('\n'));
        string runtimeCounts = SessionState.GetString(RtCountsKey, "?");
        string runtimeFp = SessionState.GetString(RtFpKey, "");
        string runtimeMs = SessionState.GetString(RtMsKey, "?");
        foreach (string k in new[] { RtGeoKey, RtAreaKey, RtPathsKey, RtCountsKey, RtFpKey, RtMsKey }) SessionState.EraseString(k);
        SessionState.EraseInt(RtTrisKey);

        int pathDiff = 0;
        for (int i = 0; i < Mathf.Min(loadedPaths.Count, runtimePaths.Count); i++) if (loadedPaths[i] != runtimePaths[i]) pathDiff++;
        pathDiff += Mathf.Abs(loadedPaths.Count - runtimePaths.Count);

        bool geoSame = loadedGeo == runtimeGeo && loadedTris == runtimeTris;
        bool fpSame = runtimeFp == bake.fingerprint;
        sb.AppendLine($"  bake: {bake.bakedAt}, {bake.triangles} üçgen, parmak izi {bake.fingerprint}; şimdiki sahne {runtimeFp} → {(fpSame ? "aynı" : "FARKLI (bake eski)")}");
        sb.AppendLine($"  yüklenen ağ: {loadedTris} üçgen, alan {loadedArea:F2}, geometri {loadedGeo}");
        sb.AppendLine($"  çalışma anı üretimi (1. oturum): {runtimeTris} üçgen, alan {runtimeArea}, geometri {runtimeGeo}, {runtimeMs} ms → {(geoSame ? "EŞDEĞER" : "FARKLI")}");
        sb.AppendLine($"  spawn noktaları: {spawnCount}; bake: ağ üstünde {onMesh}, oyuncu başlangıcına bağlı {connected}; çalışma anı: {runtimeCounts}");
        sb.AppendLine($"  temsilî rotalar: {loadedPaths.Count}, farklı olan {pathDiff}");
        foreach (string p in loadedPaths.Take(40)) sb.AppendLine("    " + p);

        bool ok = source == LevelNavMesh.BuildSource.Baked && geoSame && fpSame && pathDiff == 0;
        sb.AppendLine(ok ? "  SONUÇ: bake geçerli ve çalışma anı ağıyla eşdeğer." :
                           "  SONUÇ: bake kullanılamıyor ya da eşdeğer değil; oyun çalışma anında üretir. Rebake çalıştır.");
        report = sb.ToString();
        return ok;
    }

    /// <summary>Oyuncu başlangıcından her spawn noktasına ve ardışık spawn'lar arasına rotalar.</summary>
    static List<string> Paths(out int onMesh, out int connected, out int spawnCount)
    {
        var lines = new List<string>();
        onMesh = 0; connected = 0;
        ChallengeWasabiSpawn[] spawns = Object.FindObjectsOfType<ChallengeWasabiSpawn>().OrderBy(s => s.name).ToArray();
        spawnCount = spawns.Length;
        // Sabit başlangıç: oyuncunun level başlangıç (respawn) noktası; yoksa oyuncunun konumu.
        TemariHealth health = Object.FindObjectOfType<TemariHealth>();
        Vector3 origin = health != null && health.RespawnPoint != null ? health.RespawnPoint.position
                       : health != null ? health.transform.position : Vector3.zero;
        bool originOk = NavMesh.SamplePosition(origin, out NavMeshHit oh, 4f, NavMesh.AllAreas);
        lines.Add($"oyuncu başlangıcı {origin:F1} ağ üstünde: {originOk}");

        var points = new List<Vector3>();
        foreach (ChallengeWasabiSpawn s in spawns)
        {
            bool on = NavMesh.SamplePosition(s.transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas);
            if (on) onMesh++;
            points.Add(on ? hit.position : s.transform.position);
            string route = "ağ dışı";
            if (on && originOk)
            {
                route = Route(oh.position, hit.position, out bool complete);
                if (complete) connected++;
            }
            lines.Add($"{s.name} [{s.MinDifficulty}] {route}");
        }
        for (int i = 0; i + 1 < points.Count; i++) lines.Add($"{spawns[i].name} → {spawns[i + 1].name}: {Route(points[i], points[i + 1], out _)}");
        return lines;
    }

    static string Route(Vector3 from, Vector3 to, out bool complete)
    {
        var path = new NavMeshPath();
        NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path);
        complete = path.status == NavMeshPathStatus.PathComplete;
        float length = 0f;
        for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
        return $"{path.status} {length:F2} m, {path.corners.Length} köşe";
    }

    // ---------- Yardımcılar ----------

    /// <summary>Üçgen sırasından bağımsız geometri karması (1 cm nicelenmiş, sıralı üçgenler ve alan kodları).</summary>
    public static string Canonical(out int triangles, out double area)
    {
        NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
        var list = new List<string>(tri.indices.Length / 3);
        area = 0;
        for (int t = 0; t < tri.indices.Length; t += 3)
        {
            Vector3 a = tri.vertices[tri.indices[t]], b = tri.vertices[tri.indices[t + 1]], c = tri.vertices[tri.indices[t + 2]];
            area += Vector3.Cross(b - a, c - a).magnitude * 0.5;
            var p = new[] { Q(a), Q(b), Q(c) };
            System.Array.Sort(p, System.StringComparer.Ordinal);
            list.Add(p[0] + "|" + p[1] + "|" + p[2] + "|" + tri.areas[t / 3]);
        }
        list.Sort(System.StringComparer.Ordinal);
        ulong h = 14695981039346656037UL;
        foreach (string s in list) foreach (char ch in s) { h ^= ch; h *= 1099511628211UL; }
        triangles = list.Count;
        return h.ToString("X16");
    }

    static string Q(Vector3 v) => Mathf.RoundToInt(v.x * 100) + "," + Mathf.RoundToInt(v.y * 100) + "," + Mathf.RoundToInt(v.z * 100);

    static string Context() =>
        $"bağlam: {(ChallengeLaunch.FromMenu ? "menüden" : "doğrudan açılış")}, zorluk {ChallengeDifficultySelection.Current}, " +
        $"{Object.FindObjectsOfType<WasabiNavigator>().Length} wasabi";

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
    }
}
