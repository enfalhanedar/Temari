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
/// </summary>
public static class LevelNavMesh
{
    /// <summary>Yürüyen bir düşmanın ölçüleri.</summary>
    public struct AgentProfile
    {
        public float radius, height, maxSlope, stepHeight;
        /// <summary>Unity Terrain'i de yüzey say (açık arena). Varsayılan false: eski davranış (yalnız collider'lar).</summary>
        public bool includeTerrain;
    }

    /// <summary>Son üretimin süresi (ms; ölçüm ve performans testi için).</summary>
    public static float LastBuildMilliseconds { get; private set; }

    /// <summary>Unity'nin yerleşik "Not Walkable" alanı.</summary>
    const int NotWalkableArea = 1;

    static NavMeshDataInstance instance;
    static int builtSceneHandle = -1;

    public static bool IsReady => instance.valid;

    /// <summary>Bu sahne için NavMesh henüz yoksa üretir. Üretilemezse (zemin collider'ı yoksa) false.</summary>
    public static bool EnsureBuilt(AgentProfile agent)
    {
        int scene = SceneManager.GetActiveScene().handle;
        if (instance.valid && builtSceneHandle == scene) return true;
        return Build(agent);
    }

    /// <summary>NavMesh'i baştan üretir (Editor'deki test aracı da kullanır).</summary>
    public static bool Build(AgentProfile agent)
    {
        Clear();
        var timer = System.Diagnostics.Stopwatch.StartNew();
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

        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        settings.agentRadius = agent.radius;
        settings.agentHeight = agent.height;
        settings.agentSlope = agent.maxSlope;
        settings.agentClimb = agent.stepHeight;
        settings.overrideVoxelSize = true;
        settings.voxelSize = Mathf.Max(0.05f, agent.radius / 3f);
        settings.minRegionArea = 1f;

        NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data == null) return false;
        instance = NavMesh.AddNavMeshData(data);
        builtSceneHandle = SceneManager.GetActiveScene().handle;
        LastBuildMilliseconds = (float)timer.Elapsed.TotalMilliseconds;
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
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    static void OnSceneUnloaded(Scene scene)
    {
        if (scene.handle == builtSceneHandle) Clear();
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
