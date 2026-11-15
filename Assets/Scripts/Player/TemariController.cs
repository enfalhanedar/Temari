using System;
using UnityEngine;

/// <summary>
/// GDD slayt 15'teki "Rice Ball Controller": yuvarlanma, zıplama, boost ve dash.
/// Temari objesine eklenir (Sphere + Rigidbody + SphereCollider).
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class TemariController : MonoBehaviour, ISlowable
{
    [SerializeField] TemariSettings settings;
    [Tooltip("Boş bırakılırsa Main Camera kullanılır.")]
    [SerializeField] Transform cameraTransform;
    [Tooltip("Hangi katmanlar zemin sayılır.")]
    [SerializeField] LayerMask groundMask = ~0;

    // ---- HUD ve diğer sistemlerin okuyacağı değerler ----
    /// <summary>1 = dolu, 0 = boş.</summary>
    public float Stamina01 => settings.staminaSeconds <= 0f ? 0f : stamina / settings.staminaSeconds;
    /// <summary>0 = dash hazır, 1 = az önce kullanıldı.</summary>
    public float DashCooldown01 => settings.dashCooldown <= 0f ? 0f : Mathf.Clamp01(dashCooldownTimer / settings.dashCooldown);
    public bool IsGrounded { get; private set; }
    public bool IsBoosting { get; private set; }
    public bool IsDashing => dashTimer > 0f;
    /// <summary>Yatay hız (m/s).</summary>
    public float Speed => Horizontal(Velocity).magnitude;
    public bool IsSlowed => slowTimer > 0f;

    // ---- Ses ve efektlerin dinleyeceği olaylar ----
    public event Action Jumped;
    public event Action Dashed;

    Rigidbody rb;
    float radius;

    float stamina;
    float staminaRegenTimer;
    float dashCooldownTimer;
    float dashTimer;
    Vector3 dashDirection;
    float jumpBufferTimer;      // tuşa basıldıktan sonra zıplama isteğinin geçerli kaldığı süre
    float coyoteTimer;          // zeminden ayrıldıktan sonra hâlâ zıplanabilen süre
    float groundIgnoreTimer;    // zıpladıktan hemen sonra zemini tekrar algılamamak için
    bool dashQueued;
    float slowTimer;
    float slowMultiplier = 1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        SphereCollider col = GetComponent<SphereCollider>();
        Vector3 s = transform.lossyScale;
        radius = col.radius * Mathf.Max(s.x, s.y, s.z);

        // Unity varsayılanı 7 rad/s: top 3.5 m/s'den hızlı dönemez ve sürtünme onu frenler.
        rb.maxAngularVelocity = 50f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (settings == null) Debug.LogError("TemariController: Settings alanı boş. TemariSettings asset'ini atayın.", this);
        else stamina = settings.staminaSeconds;
    }

    // Tuş basışları her karede okunur, fizik adımında (FixedUpdate) kullanılır.
    void Update()
    {
        if (settings == null) return;
        if (TemariInput.JumpPressed) jumpBufferTimer = settings.jumpForgiveness;
        if (TemariInput.DashPressed) dashQueued = true;
    }

    void FixedUpdate()
    {
        if (settings == null) return;
        float dt = Time.fixedDeltaTime;
        if (slowTimer > 0f) slowTimer -= dt;

        UpdateGrounded(dt);
        Vector3 moveDir = CameraRelativeDirection(TemariInput.Move);

        UpdateDash(dt, moveDir);
        UpdateStamina(dt, moveDir);
        if (!IsDashing) ApplyMovement(moveDir);
        SettleSpin(dt, moveDir);
        UpdateJump(dt);
    }

    // ------------------------------------------------------------------ zemin

    void UpdateGrounded(float dt)
    {
        groundIgnoreTimer -= dt;
        bool hit = Physics.SphereCast(transform.position, radius * 0.9f, Vector3.down, out _,
                                      radius * 0.1f + 0.08f, groundMask, QueryTriggerInteraction.Ignore);
        IsGrounded = hit && groundIgnoreTimer <= 0f;
        coyoteTimer = IsGrounded ? settings.jumpForgiveness : coyoteTimer - dt;
    }

    // ------------------------------------------------------------------ yuvarlanma

    void ApplyMovement(Vector3 moveDir)
    {
        float cap = IsBoosting ? settings.boostSpeed : settings.maxSpeed;
        if (IsSlowed) cap *= slowMultiplier;
        float accel = IsBoosting ? settings.boostAcceleration : settings.acceleration;
        if (!IsGrounded) accel *= settings.airControl;

        Vector3 horizontal = Horizontal(Velocity);

        if (moveDir != Vector3.zero)
        {
            // Sadece istenen yöndeki hız sınırın altındaysa it.
            // Böylece ileride knockback ve konveyör topu sınırın üstüne çıkarabilir.
            if (Vector3.Dot(horizontal, moveDir) < cap)
                rb.AddForce(moveDir * accel, ForceMode.Acceleration);
        }

        if (IsGrounded)
        {
            float speed = horizontal.magnitude;
            bool coasting = moveDir == Vector3.zero;
            bool overCap = speed > cap;
            if ((coasting || overCap) && speed > 0.01f)
            {
                float target = coasting ? 0f : cap;
                float newSpeed = Mathf.MoveTowards(speed, target, settings.braking * Time.fixedDeltaTime);
                Vector3 v = horizontal / speed * newSpeed;
                Velocity = new Vector3(v.x, Velocity.y, v.z);
            }
        }
    }

    // ------------------------------------------------------------------ dönüş

    /// <summary>
    /// Top dururken dönmeye devam etmesin. Yalnızca açısal hıza dokunur; ilerleme hızı değişmez.
    /// Fren doğrusal hızı sıfırlar ama dönüşü sıfırlamaz; ayrıca kürenin zemine değdiği tek nokta
    /// dikey eksendeki (topaç gibi) dönüşü sürtünmeyle durduramaz.
    /// </summary>
    void SettleSpin(float dt, Vector3 moveDir)
    {
        if (!IsGrounded) return;

        Vector3 spin = rb.angularVelocity;
        float step = settings.spinBraking * dt;

        // Dikey eksendeki dönüş yuvarlanmaya katkı yapmaz; yerdeyken her zaman söndürülür.
        spin.y = Mathf.MoveTowards(spin.y, 0f, step);

        // Top duruyorsa ve yön tuşu basılı değilse kalan dönüş de söndürülür.
        if (moveDir == Vector3.zero && Speed < settings.restSpeed)
            spin = Vector3.MoveTowards(spin, Vector3.zero, step);

        rb.angularVelocity = spin;
    }

    // ------------------------------------------------------------------ zıplama

    void UpdateJump(float dt)
    {
        jumpBufferTimer -= dt;
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            float jumpVelocity = Mathf.Sqrt(2f * Mathf.Abs(Physics.gravity.y) * settings.jumpHeight);
            Vector3 v = Velocity;
            v.y = jumpVelocity;
            Velocity = v;

            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            groundIgnoreTimer = 0.15f;
            IsGrounded = false;
            Jumped?.Invoke();
        }
    }

    // ------------------------------------------------------------------ boost

    void UpdateStamina(float dt, Vector3 moveDir)
    {
        bool held = TemariInput.BoostHeld;
        IsBoosting = held && moveDir != Vector3.zero && stamina > 0f && !IsDashing;

        if (IsBoosting) stamina = Mathf.Max(0f, stamina - dt);

        // Shift basılıyken dolmaz; bırakıldıktan staminaRegenDelay sonra dolmaya başlar.
        if (held) staminaRegenTimer = settings.staminaRegenDelay;
        else staminaRegenTimer -= dt;

        if (staminaRegenTimer <= 0f && stamina < settings.staminaSeconds)
        {
            float rate = settings.staminaSeconds / Mathf.Max(0.01f, settings.staminaRefillSeconds);
            stamina = Mathf.Min(settings.staminaSeconds, stamina + rate * dt);
        }
    }

    // ------------------------------------------------------------------ dash

    void UpdateDash(float dt, Vector3 moveDir)
    {
        dashCooldownTimer -= dt;

        if (dashQueued)
        {
            dashQueued = false;
            if (dashCooldownTimer <= 0f && !IsDashing)
            {
                // Yön tuşu basılıysa o yöne, değilse kameranın baktığı yöne.
                dashDirection = moveDir != Vector3.zero ? moveDir : CameraRelativeDirection(Vector2.up);
                if (dashDirection != Vector3.zero)
                {
                    dashTimer = Mathf.Max(0.02f, settings.dashDuration);
                    dashCooldownTimer = settings.dashCooldown;
                    Dashed?.Invoke();
                }
            }
        }

        if (!IsDashing) return;

        float dashSpeed = settings.dashDistance / Mathf.Max(0.02f, settings.dashDuration);
        Vector3 v = dashDirection * dashSpeed;
        Velocity = new Vector3(v.x, Velocity.y, v.z);

        dashTimer -= dt;
        if (dashTimer <= 0f)
        {
            // Dash bitince normal hız sınırına dön, yoksa top fırlayıp gider.
            dashTimer = 0f;
            Vector3 end = dashDirection * Mathf.Min(dashSpeed, settings.maxSpeed);
            Velocity = new Vector3(end.x, Velocity.y, end.z);
        }
    }

    // ------------------------------------------------------------------ dışarıdan kullanılacaklar

    /// <summary>Respawn için: topu durdurup verilen noktaya taşır.</summary>
    public void Teleport(Vector3 position)
    {
        Velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = position;
        transform.position = position;
        dashTimer = 0f;
    }

    /// <summary>Tehlikeler çağırır: topun hızını verilen hızla değiştirir, dash'i keser.</summary>
    public void Knockback(Vector3 velocity)
    {
        Velocity = velocity;
        dashTimer = 0f;
    }

    /// <summary>En yüksek hızı bir süreliğine çarpanla düşürür (0.5 = yarı hız).</summary>
    public void ApplySlow(float multiplier, float seconds)
    {
        slowMultiplier = multiplier;
        slowTimer = seconds;
    }

    // ------------------------------------------------------------------ yardımcılar

    /// <summary>W = kameranın baktığı yön olacak şekilde girdiyi dünya yönüne çevirir.</summary>
    Vector3 CameraRelativeDirection(Vector2 input)
    {
        if (input == Vector2.zero) return Vector3.zero;

        Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 dir = forward * input.y + right * input.x;
        return dir.sqrMagnitude > 1f ? dir.normalized : dir;
    }

    static Vector3 Horizontal(Vector3 v) => new Vector3(v.x, 0f, v.z);

    // Unity 6'da Rigidbody.velocity'nin adı linearVelocity oldu; ikisinde de derlenir.
    Vector3 Velocity
    {
#if UNITY_6000_0_OR_NEWER
        get => rb.linearVelocity;
        set => rb.linearVelocity = value;
#else
        get => rb.velocity;
        set => rb.velocity = value;
#endif
    }
}
