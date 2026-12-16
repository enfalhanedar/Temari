using UnityEngine;

/// <summary>
/// Wasabi'nin fiziği ve yürüyüşü. Karar vermez: WasabiBrain nereye ve ne hızla gideceğini söyler.
/// - Rigidbody ile yerçekimine bağlı yürür; rampada yüzeye paralel hareket eder ve durunca kaymaz.
/// - Önünde duvar varsa, zemin yoksa, düşüş çok derinse ya da yüzey çok dikse o yöne yürümez.
/// - ZoneConstraint varsa izinli bölgenin dışına ve yasak bölgelere adım atmaz.
/// - Pirinç atışıyla yavaşlatılabilir (ISlowable).
/// Kök objeye eklenir; görsel model alt objededir ve bu script ona dokunmaz.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class WasabiMotor : MonoBehaviour, ISlowable, IRiceAimTarget
{
    [SerializeField] WasabiSettings settings;

    /// <summary>Ayarı çalışma anında değiştirir (Challenge Mode varyantları; objeyi aktifleştirmeden önce çağrılır). Çağrılmazsa Inspector değeri kullanılır.</summary>
    public void Configure(WasabiSettings newSettings) { if (newSettings != null) settings = newSettings; }
    [Tooltip("Hangi katmanlar zemin sayılır.")]
    [SerializeField] LayerMask groundMask = ~0;

    public bool IsGrounded { get; private set; }
    public Vector3 GroundNormal { get; private set; } = Vector3.up;
    /// <summary>Yatay hız (m/s).</summary>
    public float Speed => new Vector3(rb.velocity.x, 0f, rb.velocity.z).magnitude;
    public Vector3 Velocity => rb.velocity;
    /// <summary>Gitmek istediği yön engellendi mi (uçurum, dik yüzey)?</summary>
    public bool IsBlocked { get; private set; }
    public bool IsSlowed => slowTimer > 0f;
    public WasabiSettings Settings => settings;

    Rigidbody rb;
    float radius;
    Vector3 desiredDirection;
    float desiredSpeed;
    float slowTimer;
    float slowMultiplier = 1f;
    Collider body;
    ZoneConstraint zone;    // varsa izinli bölgenin dışına ve yasak bölgelere adım atmaz

    // Pirinç atışının hedef yardımı için.
    public Vector3 AimPoint => body != null ? body.bounds.center : transform.position;
    public Vector3 PredictAimPoint(float seconds) =>
        AimPoint + (rb != null ? new Vector3(rb.velocity.x, 0f, rb.velocity.z) : Vector3.zero) * seconds;

    void OnEnable() => RiceTargets.Register(this);
    void OnDisable() => RiceTargets.Unregister(this);

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;                       // kök dik kalır; dönüşü görsel yapar
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        if (settings != null) rb.mass = settings.mass;

        // Sürtünmesiz: duvar ve rampa kenarlarına yapışmaz, hızını kendisi yönetir.
        Collider col = GetComponent<Collider>();
        body = col;
        col.material = new PhysicMaterial("Wasabi (no friction)")
        {
            dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f,
            frictionCombine = PhysicMaterialCombine.Minimum, bounceCombine = PhysicMaterialCombine.Minimum,
        };
        radius = col.bounds.extents.y;
        zone = GetComponent<ZoneConstraint>();
        if (settings == null) Debug.LogError("WasabiMotor: Settings alanı boş.", this);
    }

    /// <summary>Verilen noktaya doğru (yatayda) belirtilen hızla yürü.</summary>
    public void MoveTowards(Vector3 worldPoint, float speed)
    {
        Vector3 to = worldPoint - transform.position; to.y = 0f;
        desiredDirection = to.sqrMagnitude > 0.0001f ? to.normalized : Vector3.zero;
        desiredSpeed = speed;
    }

    /// <summary>Yavaşça dur.</summary>
    public void Stop()
    {
        desiredDirection = Vector3.zero;
        desiredSpeed = 0f;
    }

    /// <summary>Anında başka bir noktaya taşı (düşünce başlangıca dönmek için).</summary>
    public void Teleport(Vector3 position)
    {
        rb.position = position; transform.position = position;
        rb.velocity = Vector3.zero;
        Stop();
    }

    /// <summary>Yavaşlatmalar birleşir: daha güçlü çarpan ve daha uzun süre geçerli olur.</summary>
    public void ApplySlow(float multiplier, float seconds)
    {
        slowMultiplier = IsSlowed ? Mathf.Min(slowMultiplier, multiplier) : multiplier;
        slowTimer = Mathf.Max(slowTimer, seconds);
    }

    void FixedUpdate()
    {
        if (settings == null) return;
        float dt = Time.fixedDeltaTime;
        if (slowTimer > 0f) slowTimer -= dt;

        UpdateGround();
        IsBlocked = desiredDirection != Vector3.zero && !CanStepTowards(desiredDirection);

        float speed = IsBlocked ? 0f : desiredSpeed * (IsSlowed ? slowMultiplier : 1f);
        Vector3 up = IsGrounded ? GroundNormal : Vector3.up;
        Vector3 target = Vector3.ProjectOnPlane(desiredDirection, up).normalized * speed;

        // Yalnızca yüzey boyunca olan hız değişir; yüzeye dik bileşen (yerçekimi, savrulma) korunur.
        Vector3 v = rb.velocity;
        Vector3 along = Vector3.ProjectOnPlane(v, up);
        Vector3 newAlong = Vector3.MoveTowards(along, target, settings.acceleration * dt);
        rb.velocity = v - along + newAlong;

        // Yürünebilir eğimde yerçekiminin yokuş aşağı bileşenini dengele: dururken kaymasın.
        if (IsGrounded && Vector3.Angle(GroundNormal, Vector3.up) <= settings.maxSlope)
            rb.AddForce(-Vector3.ProjectOnPlane(Physics.gravity, GroundNormal), ForceMode.Acceleration);
    }

    void UpdateGround()
    {
        Vector3 origin = transform.position + Vector3.up * 0.05f;
        IsGrounded = Physics.SphereCast(origin, radius * 0.9f, Vector3.down, out RaycastHit hit,
                                        radius * 0.1f + 0.15f, groundMask, QueryTriggerInteraction.Ignore);
        GroundNormal = IsGrounded ? hit.normal : Vector3.up;
    }

    /// <summary>O yönde biraz ilerisi yürünebilir mi: önünde duvar yok, zemin var, düşüş sığ, yüzey dik değil.</summary>
    public bool CanStepTowards(Vector3 direction)
    {
        if (settings == null || direction == Vector3.zero) return true;

        // Bölge (ZoneConstraint): izinli yerdeyken izinsiz yere adım atmaz. Savrulup dışarı düştüyse her yöne
        // yürüyebilir; beyin onu bölgeye geri götürür.
        if (zone != null && zone.Allows(transform.position)
            && !zone.Allows(transform.position + direction * (radius + settings.edgeProbeDistance)))
            return false;

        // Duvar: önünde yürünemeyecek kadar dik bir yüzey (Temari ve trigger'lar sayılmaz).
        if (Physics.SphereCast(transform.position, radius * 0.7f, direction, out RaycastHit wall,
                               settings.edgeProbeDistance, groundMask, QueryTriggerInteraction.Ignore)
            && Vector3.Angle(wall.normal, Vector3.up) > settings.maxSlope
            && wall.collider.GetComponentInParent<TemariController>() == null)
            return false;

        // Zemin: ilerideki noktanın üstünden aşağı bakılır. Işın, en dik çıkılabilir yokuşun o mesafedeki
        // yüksekliğinin de üstünden başlar; böylece rampanın içinden başlayıp zemini kaçırmaz.
        float ahead = radius + settings.edgeProbeDistance;
        float rise = ahead * Mathf.Tan(Mathf.Clamp(settings.maxSlope, 0f, 80f) * Mathf.Deg2Rad);
        float startHeight = radius + rise + 0.1f;                  // kök (merkez) üstünden
        Vector3 probe = transform.position + direction * ahead + Vector3.up * startHeight;
        float feet = transform.position.y - radius;
        float depth = startHeight + radius + settings.maxStepDown + 0.1f;
        if (!Physics.Raycast(probe, Vector3.down, out RaycastHit hit, depth, groundMask, QueryTriggerInteraction.Ignore))
            return false;                                          // önü boşluk
        if (hit.point.y < feet - settings.maxStepDown) return false; // düşüş çok derin
        return Vector3.Angle(hit.normal, Vector3.up) <= settings.maxSlope;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (settings == null) return;
        Gizmos.color = IsBlocked ? Color.red : new Color(0.5f, 0.9f, 0.3f);
        Vector3 dir = desiredDirection == Vector3.zero ? transform.forward : desiredDirection;
        Gizmos.DrawLine(transform.position, transform.position + dir * (0.5f + settings.edgeProbeDistance));
    }
#endif
}
