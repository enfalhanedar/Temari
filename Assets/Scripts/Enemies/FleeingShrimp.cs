using System;
using UnityEngine;

public enum ShrimpHopState { Idle, Curling, Airborne }

/// <summary>
/// Temari yaklaşınca zıplayarak kaçan karides (GDD: ortalama 6 m/s).
/// Döngü: kıvrıl (yerinde) -> sıçra (ileri) -> in. Platformdan düşmez: zıplamanın ineceği
/// yerde zemin yoksa ya da arada duvar varsa başka bir yön dener. ZoneConstraint varsa bölgesinin dışına zıplamaz.
/// Eğimli zeminde iniş noktası zemine oturtulur; yokuş yukarı ve aşağı zıplayabilir,
/// ama groundCheckDepth'ten büyük yükseklik farkına ya da maxSlope'tan dik yüzeye zıplamaz.
/// Bu script yalnızca kök objeyi yerde ilerletir; gövdenin bükülmesi ve zıplama yayı
/// ShrimpHopAnimator'dadır.
/// </summary>
[RequireComponent(typeof(IngredientPickup))]
public class FleeingShrimp : MonoBehaviour, ISlowable, IRiceAimTarget, IRiceTarget
{
    [SerializeField] ShrimpSettings settings;
    [Tooltip("Boş bırakılırsa sahnedeki Temari bulunur.")]
    [SerializeField] Transform temari;
    [Tooltip("Hangi katmanlar zemin ve duvar sayılır.")]
    [SerializeField] LayerMask groundMask = ~0;

    public ShrimpHopState State { get; private set; }
    /// <summary>Bulunulan durumun ilerlemesi: 0 = yeni başladı, 1 = bitti.</summary>
    public float Phase01 { get; private set; }
    public bool IsFleeing => State != ShrimpHopState.Idle;
    public bool IsSlowed => slowTimer > 0f;
    /// <summary>Pirinçle yapıştırıldı: yerinde kalır, kolayca toplanır.</summary>
    public bool IsGlued => glueTimer > 0f;

    /// <summary>Pirinçle yapıştırıldığında çağrılır (ses ve efekt için).</summary>
    public event Action Glued;
    /// <summary>Yerden ayrıldığında çağrılır (ses ve efekt için).</summary>
    public event Action Hopped;
    /// <summary>Yere indiğinde çağrılır.</summary>
    public event Action Landed;

    // Önce tam ters yön denenir, olmuyorsa sırayla yanlara kırılır.
    static readonly float[] Angles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 150f, -150f };

    float slowTimer;
    float slowMultiplier = 1f;
    Vector3 hopStart;
    Vector3 hopEnd;
    float footOffset;   // kök objenin zeminden yüksekliği; inişte korunur
    Collider body;
    ZoneConstraint zone;    // varsa karides bu bölgenin dışına zıplamaz
    float glueTimer;
    float pendingGlue;                  // havadayken yapıştırıldıysa inince başlayacak süre
    float lastRiceHit = float.NegativeInfinity;

    // Pirinç atışının hedef yardımı için: gövdenin ortası ve sıçramanın kalanına göre tahmini konum.
    public Vector3 AimPoint => body != null ? body.bounds.center : transform.position;

    public Vector3 PredictAimPoint(float seconds)
    {
        if (State != ShrimpHopState.Airborne || settings == null || IsGlued) return AimPoint;
        float rate = (IsSlowed ? slowMultiplier : 1f) / Mathf.Max(0.01f, settings.hopSeconds);
        float phase = Mathf.Clamp01(Phase01 + seconds * rate);           // sıçrama bitince inişte durur
        return Vector3.Lerp(hopStart, hopEnd, phase) + (AimPoint - transform.position);
    }

    void OnEnable()
    {
        body = GetComponent<Collider>();
        zone = GetComponent<ZoneConstraint>();
        RiceTargets.Register(this);
    }

    void OnDisable() => RiceTargets.Unregister(this);

    void Start()
    {
        if (temari == null)
        {
            TemariController controller = FindObjectOfType<TemariController>();
            if (controller != null) temari = controller.transform;
        }
        if (settings == null) { Debug.LogError("FleeingShrimp: Settings alanı boş.", this); return; }

        if (FindGround(transform.position, out RaycastHit ground))
            footOffset = Mathf.Max(0f, transform.position.y - ground.point.y);
    }

    void Update()
    {
        if (settings == null || temari == null) return;
        if (slowTimer > 0f) slowTimer -= Time.deltaTime;
        if (glueTimer > 0f) glueTimer -= Time.deltaTime;

        // Yavaşlatılınca bütün döngü ağırlaşır: animasyon da ortalama hız da düşer. Yapışıkken durur.
        float dt = IsGlued ? 0f : Time.deltaTime * (IsSlowed ? slowMultiplier : 1f);

        switch (State)
        {
            case ShrimpHopState.Idle:
                if (!IsGlued && TemariIsNear()) Enter(ShrimpHopState.Curling);
                break;

            case ShrimpHopState.Curling:
                TurnTowards(AwayFromTemari());
                Phase01 += dt / Mathf.Max(0.01f, settings.curlSeconds);
                if (Phase01 >= 1f) StartHop();
                break;

            case ShrimpHopState.Airborne:
                Phase01 += dt / Mathf.Max(0.01f, settings.hopSeconds);
                transform.position = Vector3.Lerp(hopStart, hopEnd, Mathf.Clamp01(Phase01));
                TurnTowards(hopEnd - hopStart);
                if (Phase01 >= 1f)
                {
                    Landed?.Invoke();
                    if (pendingGlue > 0f)
                    {
                        Enter(ShrimpHopState.Idle);
                        Glue(pendingGlue);
                    }
                    else Enter(TemariIsNear() ? ShrimpHopState.Curling : ShrimpHopState.Idle);
                }
                break;
        }
    }

    /// <summary>
    /// Yavaşlatmalar birleşir: daha güçlü çarpan ve daha uzun süre geçerli olur.
    /// Böylece birikintinin kısa yavaşlatması doğrudan isabetin süresini kısaltmaz.
    /// </summary>
    public void ApplySlow(float multiplier, float seconds)
    {
        slowMultiplier = IsSlowed ? Mathf.Min(slowMultiplier, multiplier) : multiplier;
        slowTimer = Mathf.Max(slowTimer, seconds);
    }

    /// <summary>
    /// Pirinç isabeti: yavaşlar. glueWindow içinde ikinci isabet gelirse yapışır (havadaysa inince).
    /// </summary>
    public void OnRiceHit(RiceSettings rice)
    {
        ApplySlow(rice.slowMultiplier, rice.slowSeconds);
        bool second = Time.time - lastRiceHit <= rice.glueWindow;
        lastRiceHit = Time.time;
        if (!second || IsGlued) return;
        lastRiceHit = float.NegativeInfinity;                            // sayaç sıfırlanır
        if (State == ShrimpHopState.Airborne) pendingGlue = rice.glueSeconds;
        else Glue(rice.glueSeconds);
    }

    void Glue(float seconds)
    {
        pendingGlue = 0f;
        glueTimer = seconds;
        // Üzerindeki pirinç kümeleri yapışma bitene kadar kalsın.
        RiceCling cling = GetComponent<RiceCling>();
        if (cling != null) cling.Hold(seconds);
        Glued?.Invoke();
    }

    void Enter(ShrimpHopState state)
    {
        State = state;
        Phase01 = 0f;
    }

    void StartHop()
    {
        // Bir zıplamanın mesafesi: ortalama hız, kıvrılma süresi dahil moveSpeed olsun.
        float distance = settings.moveSpeed * (settings.curlSeconds + settings.hopSeconds);
        Vector3 away = AwayFromTemari();

        // Önce tam mesafe, sığmıyorsa yarım zıplama denenir.
        for (int attempt = 0; attempt < 2; attempt++)
        {
            float d = attempt == 0 ? distance : distance * 0.5f;
            foreach (float angle in Angles)
            {
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * away;
                if (!CanHop(dir, d, out Vector3 landing)) continue;

                hopStart = transform.position;
                hopEnd = landing;
                Enter(ShrimpHopState.Airborne);
                Hopped?.Invoke();
                return;
            }
        }

        // Gidecek yer yok: yerinde yeniden kıvrıl.
        Enter(ShrimpHopState.Curling);
    }

    bool TemariIsNear()
    {
        Vector3 offset = transform.position - temari.position;
        offset.y = 0f;
        return offset.magnitude < settings.fleeRadius;
    }

    Vector3 AwayFromTemari()
    {
        Vector3 away = transform.position - temari.position;
        away.y = 0f;
        return away.sqrMagnitude < 0.0001f ? transform.forward : away.normalized;
    }

    void TurnTowards(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;
        Quaternion target = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target,
                                                      settings.turnDegreesPerSecond * Time.deltaTime);
    }

    /// <summary>
    /// Bu yöne zıplanabilir mi? Zıplanabiliyorsa landing = zemine oturtulmuş iniş noktası.
    /// </summary>
    bool CanHop(Vector3 dir, float distance, out Vector3 landing)
    {
        landing = Vector3.zero;
        Vector3 origin = transform.position;
        float depth = settings.groundCheckDepth;

        // Yolda duvar var mı? Zıplama yayı yüksekliğinden bakılır: hafif yokuşlar duvar sayılmaz,
        // platform duvarları ve engeller sayılır.
        Vector3 raised = origin + Vector3.up * depth;
        if (Physics.Raycast(raised, dir, distance, groundMask, QueryTriggerInteraction.Ignore)) return false;

        // Yolun ortasında ve ineceği yerde, en fazla depth kadar yukarıda ya da aşağıda zemin var mı?
        if (!FindGround(origin + dir * (distance * 0.5f), out _)) return false;
        if (!FindGround(origin + dir * distance, out RaycastHit ground)) return false;
        if (Vector3.Angle(ground.normal, Vector3.up) > settings.maxSlope) return false;

        landing = ground.point + Vector3.up * footOffset;
        // Bölge sınırı (ZoneConstraint): iniş noktası ve yolun ortası izinli bölgede olmalı.
        if (zone != null && (!zone.Allows(landing) || !zone.Allows(origin + dir * (distance * 0.5f)))) return false;
        return true;
    }

    /// <summary>
    /// Noktanın groundCheckDepth kadar üstünden aşağı bakar; o kadar altına kadar zemin arar.
    /// Temari'ye denk gelirse zemin sayılmaz.
    /// </summary>
    bool FindGround(Vector3 point, out RaycastHit hit)
    {
        float depth = settings.groundCheckDepth;
        if (!Physics.Raycast(point + Vector3.up * depth, Vector3.down, out hit, depth * 2f, groundMask,
                             QueryTriggerInteraction.Ignore))
            return false;
        return hit.collider.GetComponentInParent<TemariController>() == null;
    }
}