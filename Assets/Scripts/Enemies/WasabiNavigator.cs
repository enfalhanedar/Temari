using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Wasabi'nin rota bulucusu. Karar vermez, hareket ettirmez: "şu noktaya gitmek istiyorum" denince
/// yürünebilir yüzey ağında (LevelNavMesh) rampaları da kullanan bir rota hesaplar ve motorun yönelmesi
/// gereken bir sonraki dönüş noktasını verir. Yol ağı kurulamazsa hedefin kendisini verir (eski davranış).
/// Görsel modelden ve yapay zekâ kararlarından bağımsızdır.
/// </summary>
[RequireComponent(typeof(WasabiMotor))]
public class WasabiNavigator : MonoBehaviour
{
    [SerializeField] WasabiSettings settings;

    /// <summary>Ayarı çalışma anında değiştirir (Challenge Mode varyantları; objeyi aktifleştirmeden önce çağrılır). Çağrılmazsa Inspector değeri kullanılır.</summary>
    public void Configure(WasabiSettings newSettings) { if (newSettings != null) settings = newSettings; }

    /// <summary>Yol ağı hazır mı?</summary>
    public bool HasNavMesh => LevelNavMesh.IsReady;
    /// <summary>Son hesaplanan rota hedefe tam ulaşıyor mu?</summary>
    public bool PathReachesTarget { get; private set; }

    NavMeshPath path;
    Vector3[] corners = new Vector3[0];
    int corner;
    Vector3 pathDestination;
    float repathTimer;

    void Awake()
    {
        path = new NavMeshPath();
        if (settings == null) Debug.LogError("WasabiNavigator: Settings alanı boş.", this);
    }

    void Start() => EnsureNavMesh();

    /// <summary>
    /// Sahnenin yol ağını bu wasabi'nin ölçüleriyle kurar (ya da bake'i yükler). Sahne başına bir kez çalışır:
    /// ağ bu sahnede zaten hazırsa hiçbir şey yapmaz. Normalde Start çağırır; Challenge, ağın her açılışta aynı
    /// anda kurulması için bunu wasabi'leri doğurduktan hemen sonra kendisi çağırır.
    /// </summary>
    public bool EnsureNavMesh()
    {
        if (settings == null) return false;
        Collider col = GetComponent<Collider>();
        float radius = col != null ? col.bounds.extents.x : 0.45f;
        if (LevelNavMesh.EnsureBuilt(Profile(settings, radius))) return true;
        Debug.LogWarning("WasabiNavigator: yol ağı kurulamadı; wasabi doğrudan hedefe yürüyecek.", this);
        return false;
    }

    /// <summary>Bu ayarlarla bir düşmanın yol ağı ölçüleri.</summary>
    public static LevelNavMesh.AgentProfile Profile(WasabiSettings s, float radius) => new LevelNavMesh.AgentProfile
    {
        radius = radius, height = s.navAgentHeight, maxSlope = s.maxSlope, stepHeight = s.navStepHeight,
        includeTerrain = s.navIncludeTerrain, bake = s.navBake,
    };

    /// <summary>Hedefe giderken şu an yönelinmesi gereken nokta (rotanın sıradaki dönüşü).</summary>
    public Vector3 SteerTowards(Vector3 destination)
    {
        if (settings == null || !HasNavMesh) return destination;

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f || (destination - pathDestination).sqrMagnitude > 1f) Repath(destination);
        if (corners.Length == 0) return destination;

        // Yeterince yaklaşılan dönüş noktalarını geç.
        while (corner < corners.Length - 1 && Flat(corners[corner] - transform.position).magnitude < settings.waypointReachDistance)
            corner++;
        return corners[corner];
    }

    /// <summary>Merkezin çevresinde, rotayla ulaşılabilen rastgele bir nokta (dolaşma hedefi). accept verilirse onu da sağlamalı.</summary>
    public bool TryRandomDestination(Vector3 center, float radius, out Vector3 point, System.Predicate<Vector3> accept = null)
    {
        point = center;
        if (!HasNavMesh || !Sample(transform.position, 1.5f, out Vector3 from)) return false;
        for (int i = 0; i < 10; i++)
        {
            Vector2 r = Random.insideUnitCircle * radius;
            if (!Sample(center + new Vector3(r.x, 0f, r.y), 3f, out Vector3 candidate)) continue;
            if (Flat(candidate - transform.position).magnitude < 2f) continue;
            if (accept != null && !accept(candidate)) continue;
            if (!NavMesh.CalculatePath(from, candidate, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            point = candidate;
            repathTimer = 0f;
            return true;
        }
        return false;
    }

    void Repath(Vector3 destination)
    {
        repathTimer = settings.repathInterval;
        pathDestination = destination;
        corners = new Vector3[0];
        corner = 0;
        PathReachesTarget = false;
        if (!Sample(transform.position, 1.5f, out Vector3 from)) return;
        // Hedef havada (zıplayan Temari) ya da ağın kenarındaysa en yakın yürünebilir noktaya git.
        if (!Sample(destination, 4f, out Vector3 to)) return;
        if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.status == NavMeshPathStatus.PathInvalid) return;
        corners = path.corners;
        corner = corners.Length > 1 ? 1 : 0;
        PathReachesTarget = path.status == NavMeshPathStatus.PathComplete;
    }

    static bool Sample(Vector3 p, float maxDistance, out Vector3 result)
    {
        bool ok = NavMesh.SamplePosition(p, out NavMeshHit hit, maxDistance, NavMesh.AllAreas);
        result = ok ? hit.position : p;
        return ok;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (corners == null || corners.Length < 2) return;
        Gizmos.color = PathReachesTarget ? Color.cyan : new Color(1f, 0.4f, 0.4f);
        for (int i = 0; i < corners.Length - 1; i++) Gizmos.DrawLine(corners[i] + Vector3.up * 0.1f, corners[i + 1] + Vector3.up * 0.1f);
        if (corner < corners.Length) Gizmos.DrawWireSphere(corners[corner], 0.25f);
    }
#endif
}
