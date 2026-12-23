using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Açık sahnenin yürünebilir yüzey ağını (NavMesh) çalışma anında, sahnedeki collider'lardan üretir.
/// Haritaya özel hiçbir ayar yoktur: Blender'dan yeni bir harita gelse de, başka bir level sahnesi açılsa da
/// ilk ihtiyaç duyulduğunda kendiliğinden kurulur. Sahneye bir şey eklemek ya da elle bake etmek gerekmez.
/// - Trigger'lar ve Rigidbody'ye bağlı (hareket eden) collider'lar sayılmaz: Temari, düşmanlar, malzemeler,
///   dönen chopstick'ler yüzey değildir.
/// - Yürünemez işaretli LevelZone'lar (blocksNavigation) ağdan çıkarılır.
/// - Ajan ölçüsü (yarıçap, boy, en dik eğim, basamak) çağıran düşmanın ayarlarından gelir.
/// - İsteğe bağlı bake (AgentProfile.bake, P5): atanmışsa ve parmak izi sahnenin şu anki kaynaklarıyla
///   uyuşuyorsa ağ üretilmez, bake yüklenir. Eksik, bozuk ya da eski bake'te eski yoldan (çalışma anında) üretilir.
///   Atanmamışsa davranış eskisiyle aynıdır.
/// </summary>
public static class LevelNavMesh
{
    /// <summary>Yürüyen bir düşmanın ölçüleri.</summary>
    public struct AgentProfile
    {
        public float radius, height, maxSlope, stepHeight;
        /// <summary>Unity Terrain'i de yüzey say (açık arena). Varsayılan false: eski davranış (yalnız collider'lar).</summary>
        public bool includeTerrain;
        /// <summary>İsteğe bağlı çevrimdışı bake. Boşsa (varsayılan) ağ her zaman çalışma anında üretilir.</summary>
        public NavMeshBake bake;
    }

    /// <summary>Kurulan ağın kaynağı.</summary>
    public enum BuildSource { None, Runtime, Baked }

    /// <summary>Sahnenin yürünebilir kaynaklarının parmak izi (bölüm bölüm).</summary>
    public struct Fingerprint
    {
        public ulong colliders, terrain, zones, settings, total;
        public int sourceCount;
        public static string Hex(ulong v) => v.ToString("X16");
    }

    /// <summary>Son kurulumun süresi (ms; bake yolunda doğrulama + yükleme dahil).</summary>
    public static float LastBuildMilliseconds { get; private set; }
    /// <summary>Son kurulumda parmak izi doğrulamasının süresi (ms; bake atanmamışsa 0).</summary>
    public static float LastValidationMilliseconds { get; private set; }
    /// <summary>Son kurulum bake'ten mi, çalışma anında mı yapıldı.</summary>
    public static BuildSource LastBuildSource { get; private set; }
    /// <summary>Bake atanmış ama kullanılmadıysa nedeni; kullanıldıysa ya da atanmamışsa boş.</summary>
    public static string LastBakeRejectReason { get; private set; } = "";
    /// <summary>Son doğrulamanın ya da zorlanmış üretimin parmak izi (bake aracı ve doğrulama kullanır).</summary>
    public static Fingerprint LastFingerprint { get; private set; }
    /// <summary>Yalnız ForceRuntimeBuild ile üretilen son veri (bake aracı kaydeder); oyunda hep boş.</summary>
    public static NavMeshData LastRuntimeData { get; private set; }
    /// <summary>Son kurulumda kullanılan ajan ölçüsü (bake aracı ve doğrulama kullanır).</summary>
    public static AgentProfile LastAgent { get; private set; }

    /// <summary>Yalnız editör araçları için: bake atanmış olsa bile çalışma anında üret (yeniden bake, eşdeğerlik testi).</summary>
    public static bool ForceRuntimeBuild;

    /// <summary>Unity'nin yerleşik "Not Walkable" alanı.</summary>
    const int NotWalkableArea = 1;

    static NavMeshDataInstance instance;
    static int builtSceneHandle = -1;
    /// <summary>Terrain yükseklik karması, TerrainData başına bir kez (oyun sırasında terrain değişmez).</summary>
    static readonly Dictionary<int, ulong> terrainHashCache = new Dictionary<int, ulong>();

    public static bool IsReady => instance.valid;

    /// <summary>Bu sahne için NavMesh henüz yoksa üretir. Üretilemezse (zemin collider'ı yoksa) false.</summary>
    public static bool EnsureBuilt(AgentProfile agent)
    {
        int scene = SceneManager.GetActiveScene().handle;
        if (instance.valid && builtSceneHandle == scene) return true;
        return Build(agent);
    }

    /// <summary>NavMesh'i baştan kurar: geçerli bir bake varsa yükler, yoksa üretir (Editor'deki test aracı da kullanır).</summary>
    public static bool Build(AgentProfile agent)
    {
        Clear();
        var timer = System.Diagnostics.Stopwatch.StartNew();
        LastBuildSource = BuildSource.None;
        LastBakeRejectReason = "";
        LastValidationMilliseconds = 0f;
        LastAgent = agent;
        if (!SceneBounds(out Bounds bounds)) return false;

        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
                                      new List<NavMeshBuildMarkup>(), sources);
        // Terrain kaynağının bileşeni Collider değil Terrain'dir; yalnız istenirse (includeTerrain) tutulur.
        sources.RemoveAll(s => !(agent.includeTerrain && IsWalkableTerrain(s.component as Terrain))
                               && !IsWalkableSource(s.component as Collider));
        if (sources.Count == 0) return false;

        // Yürünemez işaretli bölgeler (LevelZone.blocksNavigation, ör. tabak kaidesi): rotalar etrafından dolaşır.
        foreach (LevelZone zone in Object.FindObjectsOfType<LevelZone>())
        {
            if (!zone.BlocksNavigation) continue;
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox, transform = zone.BoxMatrix, size = zone.BoxSize,
                area = NotWalkableArea,
            });
        }

        NavMeshBuildSettings settings = BuildSettings(agent);

        // Bake yolu: parmak izi şu anki kaynaklarla uyuşursa üretmeden yükle.
        if (agent.bake != null && !ForceRuntimeBuild)
        {
            var validation = System.Diagnostics.Stopwatch.StartNew();
            Fingerprint current = ComputeFingerprint(settings, bounds, sources);
            LastFingerprint = current;
            string reason = RejectReason(agent, current);
            LastValidationMilliseconds = (float)validation.Elapsed.TotalMilliseconds;
            if (reason == null)
            {
                instance = NavMesh.AddNavMeshData(agent.bake.data);
                if (instance.valid)
                {
                    builtSceneHandle = SceneManager.GetActiveScene().handle;
                    LastBuildSource = BuildSource.Baked;
                    LastBuildMilliseconds = (float)timer.Elapsed.TotalMilliseconds;
                    return true;
                }
                reason = "bake verisi yüklenemedi";
            }
            LastBakeRejectReason = reason;
            Debug.LogWarning($"LevelNavMesh: '{agent.bake.name}' bake'i kullanılmadı ({reason}); yol ağı çalışma anında üretiliyor. " +
                             "Arena düzenlendiyse Temari > SE417 > Navigation > Rebake Arena NavMesh çalıştırılmalı.");
        }

        NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data == null) return false;
        instance = NavMesh.AddNavMeshData(data);
        builtSceneHandle = SceneManager.GetActiveScene().handle;
        LastBuildSource = BuildSource.Runtime;
        LastBuildMilliseconds = (float)timer.Elapsed.TotalMilliseconds;
        // Yalnız bake aracı (ForceRuntimeBuild) üretilen veriyi ve parmak izini alır; oyunda ek iş ve ek referans yok.
        if (ForceRuntimeBuild)
        {
            LastRuntimeData = data;
            LastFingerprint = ComputeFingerprint(settings, bounds, sources);
        }
        return instance.valid;
    }

    public static void Clear()
    {
        if (instance.valid) instance.Remove();
        instance = default;
        builtSceneHandle = -1;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        instance = default;
        builtSceneHandle = -1;
        terrainHashCache.Clear();
        LastRuntimeData = null;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    static void OnSceneUnloaded(Scene scene)
    {
        if (scene.handle == builtSceneHandle) Clear();
    }

#if UNITY_EDITOR
    // Editör Play Mode bitişinde sceneUnloaded göndermez; kalıcı bake asset'i kayıtlı kalır ve Unity
    // "leaked navmesh data" uyarısıyla kendisi kaldırır. Burada çıkışta kaldırılır. Build'e girmez.
    // Önce -= sonra += : domain reload kapalıyken de abonelik birikmez. Clear() tekrar çağrılabilir.
    [UnityEditor.InitializeOnLoadMethod]
    static void HookPlayModeExit()
    {
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    static void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange state)
    {
        if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode) Clear();
    }
#endif

    /// <summary>Ajan ölçüsünden üretim ayarları (çalışma anı üretimi ve bake aynı ayarı kullanır).</summary>
    static NavMeshBuildSettings BuildSettings(AgentProfile agent)
    {
        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        settings.agentRadius = agent.radius;
        settings.agentHeight = agent.height;
        settings.agentSlope = agent.maxSlope;
        settings.agentClimb = agent.stepHeight;
        settings.overrideVoxelSize = true;
        settings.voxelSize = Mathf.Max(0.05f, agent.radius / 3f);
        settings.minRegionArea = 1f;
        return settings;
    }

    /// <summary>Bake bu sahnede ve bu ajanla kullanılabilir mi? Kullanılabilirse null, değilse nedeni.</summary>
    static string RejectReason(AgentProfile agent, Fingerprint current)
    {
        NavMeshBake bake = agent.bake;
        if (bake.data == null) return "bake verisi eksik";
        if (bake.sceneName != SceneManager.GetActiveScene().name) return $"bake '{bake.sceneName}' sahnesi için";
        if (bake.unityVersion != Application.unityVersion) return $"Unity sürümü değişti ({bake.unityVersion} → {Application.unityVersion})";
        if (bake.settingsHash != Fingerprint.Hex(current.settings)) return "ajan ölçüsü ya da üretim ayarları değişti";
        if (bake.terrainHash != Fingerprint.Hex(current.terrain)) return "terrain değişti";
        if (bake.zonesHash != Fingerprint.Hex(current.zones)) return "yürünemez bölgeler değişti";
        if (bake.sourceCount != current.sourceCount) return $"yürünebilir collider sayısı değişti ({bake.sourceCount} → {current.sourceCount})";
        if (bake.collidersHash != Fingerprint.Hex(current.colliders)) return "collider konumu, ölçüsü, mesh'i ya da etkinliği değişti";
        if (bake.fingerprint != Fingerprint.Hex(current.total)) return "parmak izi uyuşmuyor";
        return null;
    }

    // ---------- Parmak izi ----------
    // Kaynakların sırası sahneye ve platforma göre değişebilir; her kaynak ayrı karılıp sıralanır (sıradan bağımsız).
    // Konumlar 0,1 mm, dönüş/ölçek 1e-4 hassasiyetle nicelenir. Mesh içeriği okunmaz (build'de Read/Write kapalı olabilir):
    // ad, köşe sayısı, alt mesh ve indeks sayıları ile sınır kutusu karılır.

    /// <summary>Kaynakların parmak izi (bake aracı ve yükleme doğrulaması aynı hesabı kullanır).</summary>
    public static Fingerprint ComputeFingerprint(NavMeshBuildSettings settings, Bounds bounds, List<NavMeshBuildSource> sources)
    {
        var colliderHashes = new List<ulong>(sources.Count);
        var zoneHashes = new List<ulong>();
        ulong terrain = Seed;
        foreach (NavMeshBuildSource s in sources)
        {
            if (s.shape == NavMeshBuildSourceShape.ModifierBox) { zoneHashes.Add(SourceHash(s)); continue; }
            if (s.shape == NavMeshBuildSourceShape.Terrain) { terrain = Add(terrain, (long)TerrainHash(s)); continue; }
            colliderHashes.Add(SourceHash(s));
        }

        ulong st = Seed;
        st = Add(st, settings.agentTypeID); st = AddF(st, settings.agentRadius); st = AddF(st, settings.agentHeight);
        st = AddF(st, settings.agentSlope); st = AddF(st, settings.agentClimb); st = AddF(st, settings.voxelSize);
        st = Add(st, settings.overrideVoxelSize ? 1 : 0); st = AddF(st, settings.minRegionArea);
        st = Add(st, settings.overrideTileSize ? 1 : 0); st = Add(st, settings.tileSize);
        st = AddF(st, settings.ledgeDropHeight); st = AddF(st, settings.maxJumpAcrossDistance);
        st = Add(st, settings.buildHeightMesh ? 1 : 0);

        // Üretim sınırları collider'lardan gelir; collider bölümüne katılır.
        ulong colliders = Combine(colliderHashes);
        colliders = AddV(colliders, bounds.center, 10000f); colliders = AddV(colliders, bounds.size, 10000f);

        var fp = new Fingerprint
        {
            colliders = colliders, zones = Combine(zoneHashes), terrain = terrain, settings = st,
            sourceCount = colliderHashes.Count,
        };
        ulong total = Seed;
        total = Add(total, (long)fp.colliders); total = Add(total, (long)fp.zones); total = Add(total, (long)fp.terrain);
        total = Add(total, (long)fp.settings); total = Add(total, fp.sourceCount);
        fp.total = total;
        return fp;
    }

    static ulong SourceHash(NavMeshBuildSource s)
    {
        ulong h = Seed;
        h = Add(h, (int)s.shape); h = Add(h, s.area);
        Matrix4x4 m = s.transform;
        for (int i = 0; i < 16; i++) h = Add(h, Quantize(m[i], 10000f));
        h = AddV(h, s.size, 10000f);
        Collider col = s.component as Collider;
        if (col != null)
        {
            h = Add(h, col.enabled && col.gameObject.activeInHierarchy ? 1 : 0);
            if (col is MeshCollider mc) h = Add(h, mc.convex ? 1 : 0);
        }
        if (s.sourceObject is Mesh mesh)
        {
            h = AddS(h, mesh.name);
            h = Add(h, mesh.vertexCount); h = Add(h, mesh.subMeshCount);
            for (int i = 0; i < mesh.subMeshCount; i++) h = Add(h, (long)mesh.GetIndexCount(i));
            h = AddV(h, mesh.bounds.center, 10000f); h = AddV(h, mesh.bounds.size, 10000f);
        }
        return h;
    }

    /// <summary>Terrain: konum, ölçü, çözünürlük, tüm yükseklikler, delikler ve ağaçlar.</summary>
    static ulong TerrainHash(NavMeshBuildSource s)
    {
        ulong h = Seed;
        Matrix4x4 m = s.transform;
        for (int i = 0; i < 16; i++) h = Add(h, Quantize(m[i], 10000f));
        h = AddV(h, s.size, 10000f);
        TerrainData td = s.sourceObject as TerrainData;
        if (td == null) { Terrain t = s.component as Terrain; td = t != null ? t.terrainData : null; }
        if (td == null) return Add(h, -1);
        h = AddV(h, td.size, 10000f);
        h = Add(h, td.heightmapResolution);
        h = Add(h, (long)TerrainContentHash(td));
        return h;
    }

    static ulong TerrainContentHash(TerrainData td)
    {
        int id = td.GetInstanceID();
        if (terrainHashCache.TryGetValue(id, out ulong cached)) return cached;

        ulong h = Seed;
        int n = td.heightmapResolution;
        float[,] heights = td.GetHeights(0, 0, n, n);
        var words = new ulong[(n * n + 1) / 2];
        System.Buffer.BlockCopy(heights, 0, words, 0, n * n * sizeof(float));
        for (int i = 0; i < words.Length; i++) h = Add(h, (long)words[i]);

        int hr = td.holesResolution;
        bool[,] holes = td.GetHoles(0, 0, hr, hr);
        var holeWords = new ulong[(holes.Length + 7) / 8];
        System.Buffer.BlockCopy(holes, 0, holeWords, 0, holes.Length);
        h = Add(h, hr);
        for (int i = 0; i < holeWords.Length; i++) h = Add(h, (long)holeWords[i]);

        TreeInstance[] trees = td.treeInstances;
        h = Add(h, trees.Length); h = Add(h, td.treePrototypes.Length);
        foreach (TreeInstance tree in trees) { h = AddV(h, tree.position, 10000f); h = Add(h, tree.prototypeIndex); }

        terrainHashCache[id] = h;
        return h;
    }

    const ulong Seed = 0xCBF29CE484222325UL;

    static ulong Mix(ulong v)
    {
        v ^= v >> 33; v *= 0xFF51AFD7ED558CCDUL;
        v ^= v >> 33; v *= 0xC4CEB9FE1A85EC53UL;
        v ^= v >> 33;
        return v;
    }

    static ulong Add(ulong h, long v) => (h ^ Mix((ulong)v)) * 0x100000001B3UL;
    static long Quantize(float v, float scale) => (long)System.Math.Round((double)v * scale);
    static ulong AddF(ulong h, float v) => Add(h, Quantize(v, 10000f));
    static ulong AddV(ulong h, Vector3 v, float scale) => Add(Add(Add(h, Quantize(v.x, scale)), Quantize(v.y, scale)), Quantize(v.z, scale));

    static ulong AddS(ulong h, string s)
    {
        if (s == null) return Add(h, -1);
        for (int i = 0; i < s.Length; i++) h = Add(h, s[i]);
        return Add(h, s.Length);
    }

    static ulong Combine(List<ulong> hashes)
    {
        hashes.Sort();
        ulong h = Seed;
        foreach (ulong v in hashes) h = Add(h, (long)v);
        return Add(h, hashes.Count);
    }

    /// <summary>Yüzey sayılan collider: sahnede sabit duran, trigger olmayan, etkin.</summary>
    static bool IsWalkableSource(Collider c) =>
        c != null && c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger && c.attachedRigidbody == null;

    /// <summary>Yüzey sayılan Terrain: etkin ve etkin bir TerrainCollider'ı var.</summary>
    static bool IsWalkableTerrain(Terrain t)
    {
        if (t == null || !t.isActiveAndEnabled) return false;
        TerrainCollider c = t.GetComponent<TerrainCollider>();
        return c != null && c.enabled;
    }

    static bool SceneBounds(out Bounds bounds)
    {
        bounds = default;
        bool any = false;
        foreach (Collider c in Object.FindObjectsOfType<Collider>())
        {
            if (!IsWalkableSource(c)) continue;
            if (!any) { bounds = c.bounds; any = true; }
            else bounds.Encapsulate(c.bounds);
        }
        if (any) bounds.Expand(2f);
        return any;
    }
}
