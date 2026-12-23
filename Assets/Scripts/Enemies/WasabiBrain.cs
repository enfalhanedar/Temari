using System;
using UnityEngine;

public enum WasabiState { Wander, Notice, Chase, Search, Recover }

/// <summary>
/// Wasabi'nin yapay zekâsı: yalnızca karar verir, hareketi WasabiMotor'a yaptırır.
/// Gideceği yere WasabiNavigator'ın bulduğu rotayla gider (rampaları kullanır); yol ağı yoksa doğrudan yürür.
/// - Dolaş: dolaşma alanında rotayla ulaşılabilen rastgele noktalara yürür. Yol ağı yoksa arada yönünü
///   çevirerek yürür, duvar ya da uçurum görünce açık bir yöne döner.
/// - Temari'yi görünce (mesafe + kat farkı + arada görüşü kapatan engel yok) kısa bir irkilmeyle kovalar.
/// - Gözden kaybedince son gördüğü yere gider; forgetSeconds içinde bulamazsa dolaşmaya döner.
/// - Temari'ye çarpınca kısa süre dinlenir.
/// - ZoneConstraint varsa: bölgesinin dışındaki Temari'yi görmez, dolaşma hedeflerini bölge içinden seçer.
/// Durum değişiklikleri olay olarak yayınlanır; animasyon, ses ve efekt bunları dinler.
/// </summary>
[RequireComponent(typeof(WasabiMotor))]
public class WasabiBrain : MonoBehaviour
{
    [SerializeField] WasabiSettings settings;

    /// <summary>Ayarı çalışma anında değiştirir (Challenge Mode varyantları; objeyi aktifleştirmeden önce çağrılır). Çağrılmazsa Inspector değeri kullanılır.</summary>
    public void Configure(WasabiSettings newSettings) { if (newSettings != null) settings = newSettings; }
    [Tooltip("Boş bırakılırsa sahnedeki Temari bulunur.")]
    [SerializeField] Transform target;

    public WasabiState State { get; private set; }
    /// <summary>Takip edilen Temari (yoksa null).</summary>
    public Transform Target => target;
    /// <summary>Temari şu an görülüyor mu?</summary>
    public bool SeesTarget { get; private set; }

    /// <summary>Durum her değiştiğinde çağrılır (animasyon, ses, efekt için).</summary>
    public event Action<WasabiState> StateChanged;

    static readonly float[] Detours = { 90f, -90f, 135f, -135f, 45f, -45f, 180f };

    WasabiMotor motor;
    WasabiNavigator navigator;
    ZoneConstraint zone;      // varsa: bölge dışındaki Temari görülmez, dolaşma hedefleri bölge içinden seçilir
    Vector3 home;
    Vector3 wanderDestination;
    bool hasWanderDestination;
    Vector3 lastKnownPosition;
    float heading;            // dolaşma yönü (derece, +Z'den saat yönünde)
    float stateTimer;
    float turnTimer;
    float stuckTimer;
    Vector3 stuckCheckPosition;

    void Awake()
    {
        motor = GetComponent<WasabiMotor>();
        navigator = GetComponent<WasabiNavigator>();
        zone = GetComponent<ZoneConstraint>();
        if (settings == null) Debug.LogError("WasabiBrain: Settings alanı boş.", this);
    }

    void Start()
    {
        home = transform.position;
        heading = UnityEngine.Random.Range(0f, 360f);
        if (target == null)
        {
            TemariController temari = FindObjectOfType<TemariController>();
            if (temari != null) target = temari.transform;
        }
        WasabiHazard hazard = GetComponent<WasabiHazard>();
        if (hazard != null) hazard.TemariHit += OnTemariHit;
        Enter(WasabiState.Wander, 0f);
    }

    void OnDestroy()
    {
        WasabiHazard hazard = GetComponent<WasabiHazard>();
        if (hazard != null) hazard.TemariHit -= OnTemariHit;
    }

    void Update()
    {
        if (settings == null) return;
        float dt = Time.deltaTime;
        stateTimer -= dt;

        // Haritadan düştüyse başlangıca dön.
        if (transform.position.y < home.y - settings.respawnDepth)
        {
            motor.Teleport(home);
            hasWanderDestination = false;
            Enter(WasabiState.Wander, 0f);
            return;
        }

        bool chasing = State == WasabiState.Chase;
        SeesTarget = CanSeeTarget(chasing ? settings.loseRadius : settings.detectRadius);
        if (SeesTarget) lastKnownPosition = target.position;

        switch (State)
        {
            case WasabiState.Wander:
                if (SeesTarget) { Enter(WasabiState.Notice, settings.noticeSeconds); break; }
                Wander(dt);
                break;

            case WasabiState.Notice:
                motor.Stop();
                if (stateTimer <= 0f) Enter(WasabiState.Chase, 0f);
                break;

            case WasabiState.Chase:
                if (!SeesTarget) { Enter(WasabiState.Search, settings.forgetSeconds); break; }
                GoTo(target.position, settings.chaseSpeed);
                if (IsStuck(dt)) Enter(WasabiState.Search, settings.forgetSeconds);
                break;

            case WasabiState.Search:
                if (SeesTarget) { Enter(WasabiState.Chase, 0f); break; }
                GoTo(lastKnownPosition, settings.chaseSpeed);
                if (stateTimer <= 0f || Reached(lastKnownPosition) || (!UsesNavMesh && motor.IsBlocked) || IsStuck(dt))
                    Enter(WasabiState.Wander, 0f);
                break;

            case WasabiState.Recover:
                motor.Stop();
                if (stateTimer <= 0f) Enter(SeesTarget ? WasabiState.Chase : WasabiState.Search, settings.forgetSeconds);
                break;
        }
    }

    // ------------------------------------------------------------------ hareket ve dolaşma

    bool UsesNavMesh => navigator != null && navigator.HasNavMesh;

    /// <summary>Hedefe rotayla (yol ağı yoksa doğrudan) yürü.</summary>
    void GoTo(Vector3 destination, float speed) =>
        motor.MoveTowards(UsesNavMesh ? navigator.SteerTowards(destination) : destination, speed);

    void Wander(float dt)
    {
        if (UsesNavMesh && WanderAlongNavMesh(dt)) return;
        WanderByHeading(dt);
    }

    /// <summary>Dolaşma alanında rotayla ulaşılabilen rastgele noktalara yürü (rampaları kendiliğinden kullanır).</summary>
    bool WanderAlongNavMesh(float dt)
    {
        bool arrived = hasWanderDestination && Reached(wanderDestination, 0.8f);
        if (!hasWanderDestination || arrived || IsStuck(dt))
        {
            Vector3 center = settings.roamRadius > 0f ? home : transform.position;
            float radius = settings.roamRadius > 0f ? settings.roamRadius : 12f;
            hasWanderDestination = navigator.TryRandomDestination(center, radius, out wanderDestination,
                                                                  zone != null ? zone.Allows : (System.Predicate<Vector3>)null);
            if (!hasWanderDestination) return false;
        }
        GoTo(wanderDestination, settings.wanderSpeed);
        return true;
    }

    /// <summary>Yol ağı yoksa: yönünü arada çevirerek yürü, engelde dön.</summary>
    void WanderByHeading(float dt)
    {
        // Arada yönü biraz çevir: doğal, kıvrımlı bir yürüyüş.
        turnTimer -= dt;
        if (turnTimer <= 0f)
        {
            heading += UnityEngine.Random.Range(-60f, 60f);
            turnTimer = settings.wanderTurnInterval * UnityEngine.Random.Range(0.7f, 1.3f);
        }

        // Başlangıçtan fazla uzaklaştıysa geri kıvrıl.
        Vector3 toHome = home - transform.position; toHome.y = 0f;
        if (settings.roamRadius > 0f && toHome.magnitude > settings.roamRadius)
            heading = Mathf.MoveTowardsAngle(heading, Angle(toHome), 180f * dt);

        // Önü kapalıysa (duvar, uçurum, dik yüzey) açık bir yön bul; takıldıysa geri dön.
        if (!motor.CanStepTowards(Direction(heading))) heading = OpenHeading(heading);
        if (IsStuck(dt)) heading += 180f + UnityEngine.Random.Range(-45f, 45f);

        motor.MoveTowards(transform.position + Direction(heading) * 2f, settings.wanderSpeed);
    }

    float OpenHeading(float current)
    {
        int side = UnityEngine.Random.value < 0.5f ? 1 : -1;     // hep aynı yöne dönmesin
        foreach (float offset in Detours)
        {
            float h = current + offset * side;
            if (motor.CanStepTowards(Direction(h))) return h;
        }
        return current + 180f;
    }

    static Vector3 Direction(float degrees) => Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;
    static float Angle(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

    // ------------------------------------------------------------------ algılama

    /// <summary>Temari menzilde, aynı katta ve arada görüşü kapatan bir engel yoksa görülür.</summary>
    bool CanSeeTarget(float range)
    {
        if (target == null || !target.gameObject.activeInHierarchy) return false;
        // Bölge dışındaki (ör. tabak kaidesindeki ya da arenadan inmiş) Temari takip edilmez.
        if (zone != null && !zone.Allows(target.position)) return false;
        Vector3 to = target.position - transform.position;
        if (Mathf.Abs(to.y) > settings.maxHeightDifference) return false;
        to.y = 0f;
        if (to.magnitude > range) return false;

        Vector3 eye = transform.position + Vector3.up * settings.eyeHeight;
        if (!Physics.Linecast(eye, target.position, out RaycastHit hit, settings.sightBlockers, QueryTriggerInteraction.Ignore))
            return true;
        return hit.collider.GetComponentInParent<TemariController>() != null;   // ilk çarptığı şey Temari'yse görüş açık
    }

    // ------------------------------------------------------------------ yardımcılar

    void OnTemariHit()
    {
        // Çarpışma yeri bilinen son konumdur: Temari o an görülmüyorsa (bölge sınırı, görüş engeli) arama, hiç görülmemişse
        // dünya merkezine (0,0,0), görülmüşse eski bir konuma yönelmez.
        if (target != null) lastKnownPosition = target.position;
        Enter(WasabiState.Recover, settings != null ? settings.recoverSeconds : 1f);
    }

    void Enter(WasabiState state, float seconds)
    {
        stateTimer = seconds;
        stuckTimer = 0f;
        stuckCheckPosition = transform.position;
        if (State == state) return;
        State = state;
        StateChanged?.Invoke(state);
    }

    bool Reached(Vector3 point, float distance = 0.5f)
    {
        Vector3 to = point - transform.position; to.y = 0f;
        return to.magnitude < distance;
    }

    /// <summary>Yürümeye çalışırken stuckSeconds boyunca yarım metre bile ilerleyemediyse takılmıştır.</summary>
    bool IsStuck(float dt)
    {
        Vector3 moved = transform.position - stuckCheckPosition; moved.y = 0f;
        if (moved.magnitude > 0.5f) { stuckCheckPosition = transform.position; stuckTimer = 0f; return false; }
        stuckTimer += dt;
        if (stuckTimer < settings.stuckSeconds) return false;
        stuckTimer = 0f; stuckCheckPosition = transform.position;
        return true;
    }

#if UNITY_EDITOR
    // Algılama mesafesi her zaman, diğerleri obje seçiliyken görünür.
    void OnDrawGizmos()
    {
        if (settings == null) return;
        UnityEditor.Handles.color = new Color(1f, 0.55f, 0.15f, 0.9f);
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, settings.detectRadius);
    }

    void OnDrawGizmosSelected()
    {
        if (settings == null) return;
        UnityEditor.Handles.color = new Color(1f, 0.55f, 0.15f, 0.35f);
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, settings.loseRadius);       // bırakma
        if (settings.roamRadius > 0f)
        {
            UnityEditor.Handles.color = new Color(0.5f, 0.9f, 0.3f, 0.8f);
            UnityEditor.Handles.DrawWireDisc(Application.isPlaying ? home : transform.position, Vector3.up, settings.roamRadius);
        }
        if (!Application.isPlaying || target == null) return;
        Gizmos.color = SeesTarget ? Color.green : Color.red;                                        // görüş hattı
        Gizmos.DrawLine(transform.position + Vector3.up * settings.eyeHeight, target.position);
        if (State == WasabiState.Search)
        {
            Gizmos.color = Color.yellow;                                                             // son görülen yer
            Gizmos.DrawWireSphere(lastKnownPosition, 0.4f);
        }
    }
#endif
}
