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
    [Tooltip("Pirinç topu fiziği (isteğe bağlı). Boşsa ya da asset'te kapalıysa orijinal fizik ayarları kullanılır.")]
    [SerializeField] RiceBallPhysicsSettings riceBall;
    [Tooltip("Çift zıplama ve hava dash'i (isteğe bağlı, Challenge Mode). Boşsa orijinal davranış.")]
    [SerializeField] AerialAbilitySettings aerialAbilities;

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
    /// <summary>Üzerinde yuvarlandığı özel zemin (ör. toprak); normal zeminde null. Havadayken son değdiği zemin kalır.</summary>
    public SurfaceSettings.Surface Surface { get; private set; }

    // ---- Ses ve efektlerin dinleyeceği olaylar ----
    /// <summary>Zemin türü değişince çağrılır (toprağa girince/çıkınca). Normal zeminde null.</summary>
    public event Action<SurfaceSettings.Surface> SurfaceChanged;
    public event Action Jumped;
    public event Action Dashed;
    /// <summary>Boost başladığında çağrılır.</summary>
    public event Action BoostStarted;
    /// <summary>Havadan yere inince çağrılır; değer, inişten hemen önceki düşüş hızıdır (m/s).</summary>
    public event Action<float> Landed;
    /// <summary>Havada zıplama yapıldı (Jumped da çağrılır).</summary>
    public event Action AirJumped;
    /// <summary>Hava dash'i yapıldı (Dashed da çağrılır).</summary>
    public event Action AirDashed;
    /// <summary>Havada haklar yenilendi (iniş ya da mochi).</summary>
    public event Action AirAbilitiesRestored;

    // ---- Havada yetenekler (AerialAbilitySettings atanmışsa) ----
    public bool HasAerialAbilities => Aerial != null;
    public int AirJumpsLeft => Aerial != null ? Mathf.Max(0, Aerial.airJumps - airJumpsUsed) : 0;
    public int AirDashesLeft => Aerial != null ? Mathf.Max(0, Aerial.airDashes - airDashesUsed) : 0;
    public int MaxAirJumps => Aerial != null ? Aerial.airJumps : 0;
    public int MaxAirDashes => Aerial != null ? Aerial.airDashes : 0;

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
    const float LaunchGroundIgnoreSeconds = 0.15f;   // zıplama ve mochi fırlatmasında zemin algılanmayan süre
    bool dashQueued;
    bool inputFrozen;           // oyun donuktu (timeScale 0): devam karesinde girdi okunmaz
    float mochiJumpGraceTimer;  // mochi fırlatmasından hemen sonra zıplama basışı yok sayılır (AerialAbilitySettings.mochiJumpGrace)
    float slowTimer;
    float slowMultiplier = 1f;
    float speedMultiplier = 1f;         // başka sistemlerin istediği hız sınırı çarpanı (ör. nişan alırken)
    Collider carryCollider;             // en son taşıyan zemin (GetComponent önbelleği)
    IMovingGround carryGround;
    Vector3 groundNormal = Vector3.up;  // altındaki yüzeyin yönü; eğimde yukarı-dışarı bakar
    float knockbackTimer;               // savrulduktan sonra fren uygulanmayan süre
    float fallSpeed;                    // havadayken ulaşılan en yüksek düşüş hızı (iniş olayı için)
    float landingTimer;                 // inişten sonra geri sekmenin söndürüldüğü süre
    bool dashExiting;                   // dash bitti, kalan fazla hız yumuşakça sönüyor (pirinç topu)
    bool jumpAirborne;                  // zıplayarak havalandı (havada fazla hız sönümü yalnız bunda)
    bool launchRise;                    // kendi zıplaması ya da mochi: yükseliş yerçekimi riseGravityScale (hız buna göre)
    bool ownJump;                       // kendi zıplaması: tuş bırakılınca jumpReleaseGravityScale
    float fallTime;                     // havada düşmeye başladıktan beri geçen süre (fallGravityRampTime)
    float releaseTime;                  // zıplama tuşu yükselirken bırakıldıktan beri geçen süre (jumpReleaseBlendTime)

    // Pirinç topu fiziği açılınca değişen Rigidbody/collider değerlerinin orijinalleri (kapatınca geri yüklenir).
    float origMass, origAngularDrag;
    PhysicMaterial origMaterial;
    bool riceApplied;
    RiceBallPhysicsSettings Rice => riceBall != null && riceBall.enabled ? riceBall : null;

    int airJumpsUsed, airDashesUsed;
    float airborneTime;                 // zeminden ayrıldıktan beri geçen süre
    float airDashCooldownTimer;
    bool airDashActive;                 // şu anki dash havada başladı (hava dash'i değerleri)
    bool dashExitAir;                   // süren dash çıkışı hava dash'inden (hava sınırı ve yönlendirme çarpanı)
    float dashExitTau;                  // dash çıkışında fazla hızın sönme süresi (s)
    float dashExitRamp;                 // sönmenin kademeli başlama süresi (s)
    float dashExitTime;                 // dash çıkışı başladığından beri geçen süre
    float dashExitStartOver;            // çıkış başında sınırın üstündeki hız (yönlendirme çarpanı için)
    float airGravityBlend;              // hava dash'inden sonra yerçekiminin normale çıkma süresi (0 = yok)
    float airGravityElapsed;
    Vector2 smoothMove;                 // yumuşak yönlendirme: zamanla değişen girdi (smoothSteering)
    AerialAbilitySettings Aerial => aerialAbilities != null && aerialAbilities.enabled ? aerialAbilities : null;

    /// <summary>
    /// Bu fizik adımında çarpışmalar çözülmeden önceki hız. Çarpışma olayları (OnCollisionEnter)
    /// çözümden sonra çalıştığı için göreceli çarpma hızını bununla hesaplar.
    /// </summary>
    public Vector3 PreStepVelocity { get; private set; }
    /// <summary>
    /// Bu fizik adımında oyuncunun istediği yatay yön (dünya uzayında, uzunluğu 0..1). Bir engele dayanan topun
    /// hızı ~0 olduğu için itme niyeti (ör. kutu itme) hızdan değil buradan okunur.
    /// </summary>
    public Vector3 MoveIntent { get; private set; }
    /// <summary>Şu anki hız (m/s).</summary>
    public Vector3 CurrentVelocity => Velocity;

    /// <summary>Altındaki yüzeyin eğimi (derece). Havadayken 0.</summary>
    public float SlopeAngle => Vector3.Angle(groundNormal, Vector3.up);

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

        origMass = rb.mass;
        origAngularDrag = rb.angularDrag;
        origMaterial = col.sharedMaterial;
        ApplyRiceBody();

        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (settings == null) Debug.LogError("TemariController: Settings alanı boş. TemariSettings asset'ini atayın.", this);
        else stamina = settings.staminaSeconds;
    }

    // Tuş basışları her karede okunur, fizik adımında (FixedUpdate) kullanılır.
    void Update()
    {
        if (settings == null) return;
        // Oyun donukken (pause, Ready, sonuç ekranı, öğretici kartı) basılan zıplama/dash biriktirilmez; FixedUpdate
        // çalışmadığı için yoksa devamda uygulanırdı. Devam karesinde de okunmaz (script sırasından bağımsız).
        if (Time.timeScale <= 0f) { ClearBufferedInput(); inputFrozen = true; return; }
        if (inputFrozen) { inputFrozen = false; ClearBufferedInput(); return; }
        if (TemariInput.JumpPressed) jumpBufferTimer = settings.jumpForgiveness;
        if (TemariInput.DashPressed) dashQueued = true;
    }

    void FixedUpdate()
    {
        if (settings == null) return;
        float dt = Time.fixedDeltaTime;
        if (slowTimer > 0f) slowTimer -= dt;

        if ((Rice != null) != riceApplied) ApplyRiceBody();   // Inspector'dan açılıp kapatılabilir
        UpdateGrounded(dt);
        Vector3 moveDir = CameraRelativeDirection(TemariInput.Move);
        MoveIntent = moveDir;
        // Yumuşak yönlendirme (arena): hareket zamanla değişen girdiyle yapılır; dash, boost ve havada zıplama
        // yönü ham girdiyi kullanır (anında tepki).
        RiceBallPhysicsSettings riceNow = Rice;
        Vector3 steerDir = riceNow != null && riceNow.arcadeControl && riceNow.smoothSteering
            ? CameraRelativeDirection(SmoothMoveInput(riceNow, dt))
            : moveDir;

        UpdateDash(dt, moveDir);
        UpdateStamina(dt, moveDir);
        if (!IsDashing) ApplyMovement(steerDir);
        ApplyMomentumDecay(dt);
        SettleSpin(dt, moveDir);
        ApplyAdhesion(dt);
        ApplyAirGravity(dt);
        UpdateJump(dt, moveDir);
        LimitAirSpeed();

        // Fizik adımından hemen önceki hız: çarpışma çözülünce değişeceği için burada saklanır.
        PreStepVelocity = Velocity;
    }

    // ------------------------------------------------------------------ zemin

    void UpdateGrounded(float dt)
    {
        groundIgnoreTimer -= dt;
        if (knockbackTimer > 0f) knockbackTimer -= dt;
        bool hit = Physics.SphereCast(transform.position, radius * 0.9f, Vector3.down, out RaycastHit groundHit,
                                      radius * 0.1f + 0.08f, groundMask, QueryTriggerInteraction.Ignore);
        bool wasGrounded = IsGrounded;
        IsGrounded = hit && groundIgnoreTimer <= 0f;
        groundNormal = IsGrounded ? groundHit.normal : Vector3.up;
        if (IsGrounded)
        {
            UpdateSurface(groundHit.collider);
            CarryWithGround(groundHit.collider);
            jumpAirborne = launchRise = ownJump = false;
        }

        // İniş: havadayken en yüksek düşüş hızı izlenir, yere değince bir kez bildirilir.
        if (!IsGrounded) fallSpeed = Mathf.Max(fallSpeed, -Velocity.y);
        else if (!wasGrounded)
        {
            if (fallSpeed > 0f) Landed?.Invoke(fallSpeed);
            fallSpeed = 0f;
            landingTimer = Rice != null ? Rice.landingAbsorbTime : 0f;
        }
        coyoteTimer = IsGrounded ? settings.jumpForgiveness : coyoteTimer - dt;

        // Havada yetenekler yalnız yere inince yenilenir.
        if (IsGrounded)
        {
            airborneTime = 0f;
            RestoreAirAbilities();
        }
        else airborneTime += dt;
        if (airDashCooldownTimer > 0f) airDashCooldownTimer -= dt;
    }

    void RestoreAirAbilities()
    {
        if (airJumpsUsed == 0 && airDashesUsed == 0) return;
        airJumpsUsed = airDashesUsed = 0;
        AirAbilitiesRestored?.Invoke();
    }

    /// <summary>
    /// Hareket eden zeminde (IMovingGround) top, zeminin bu adımdaki kaymasıyla birlikte taşınır.
    /// Hıza dokunulmaz: zeminden ayrılınca ek itme olmaz.
    /// </summary>
    void CarryWithGround(Collider ground)
    {
        if (ground != carryCollider)
        {
            carryCollider = ground;
            carryGround = ground != null ? ground.GetComponent<IMovingGround>() : null;
        }
        if (carryGround == null) return;
        Vector3 d = carryGround.StepDelta;
        if (d.sqrMagnitude > 0f) rb.position += d;
    }

    /// <summary>Altındaki collider'ın fizik materyalinden zemin türünü bulur; değişince bildirir.</summary>
    void UpdateSurface(Collider ground)
    {
        SurfaceSettings.Surface surface = settings.surfaces != null && ground != null
            ? settings.surfaces.Find(ground.sharedMaterial)
            : null;
        if (surface == Surface) return;
        Surface = surface;
        SurfaceChanged?.Invoke(surface);
    }

    // ------------------------------------------------------------------ yuvarlanma

    void ApplyMovement(Vector3 moveDir)
    {
        // Özel zemin (toprak) yalnızca yerdeyken etkiler.
        SurfaceSettings.Surface surface = IsGrounded ? Surface : null;
        RiceBallPhysicsSettings rice = Rice;
        if (rice != null && rice.arcadeControl) { ApplyArcadeMovement(moveDir, rice, surface); return; }
        bool boostPush = IsBoosting && (IsGrounded || rice == null || rice.boostInAir);
        float cap = MoveCap(boostPush);
        float accel = (boostPush ? settings.boostAcceleration : settings.acceleration) * effectAccelScale;
        if (!IsGrounded) accel *= settings.airControl;
        else if (rice != null) accel *= rice.accelerationScale;
        if (surface != null)
        {
            cap *= surface.maxSpeedMultiplier;
            accel *= surface.accelerationMultiplier;
        }

        // Yerdeyken itme ve hız yüzey boyunca ölçülür. Böylece eğimde top yönünü kaybetmez
        // ve fren yokuş aşağı kazanılan hızı yanlış eksende kesmez. Havadayken yüzey = yatay düzlem.
        Vector3 up = IsGrounded ? groundNormal : Vector3.up;
        Vector3 surfaceVelocity = Vector3.ProjectOnPlane(Velocity, up);

        if (moveDir != Vector3.zero)
        {
            Vector3 pushDir = Vector3.ProjectOnPlane(moveDir, up).normalized * moveDir.magnitude;
            // Sadece istenen yöndeki hız sınırın altındaysa it.
            // Böylece iniş, knockback ve konveyör topu sınırın üstüne çıkarabilir.
            float along = Vector3.Dot(surfaceVelocity, pushDir);
            // Pirinç topu: ters yöne basınca daha çabuk döner.
            float pushAccel = accel;
            if (rice != null && along < 0f && surfaceVelocity.sqrMagnitude > 0.01f)
                pushAccel *= 1f + rice.reverseAccelBoost * Mathf.Clamp01(-along / surfaceVelocity.magnitude);
            // Pirinç topu: düzde ve yokuş yukarı hızlanma kademeli (kalkış canlı, son hız yumuşak gelir).
            // Yokuş aşağı itmede bu yumuşatma kalkar: iniş momentumu orijinaldeki gibi kalır.
            if (rice != null && IsGrounded)
            {
                float downhill = Mathf.Clamp01(-pushDir.normalized.y / Mathf.Sin(Mathf.Max(1f, settings.coastSlopeAngle) * Mathf.Deg2Rad));
                float progressive = accel > 0f ? 1f / Mathf.Max(0.01f, rice.accelerationScale) : 1f;   // ölçeği geri alır
                float falloff = along > 0f && cap > 0.01f ? 1f - rice.accelerationFalloff * Mathf.Clamp01(along / cap) : 1f;
                pushAccel *= Mathf.Lerp(falloff, progressive, downhill);
            }
            if (along < cap)
                rb.AddForce(pushDir * pushAccel, ForceMode.Acceleration);

            // Pirinç topu: istenen yöne dik kayma yerde yavaşça söner (keskin dönüş). Sınırın üstündeki
            // momentuma (iniş, savrulma) ve havadaki harekete dokunmaz.
            if (rice != null && IsGrounded && knockbackTimer <= 0f && rice.lateralGrip > 0f
                && surfaceVelocity.magnitude <= cap * 1.05f && pushDir.sqrMagnitude > 1e-4f)
            {
                Vector3 dir = pushDir.normalized;
                Vector3 lateral = surfaceVelocity - dir * Vector3.Dot(surfaceVelocity, dir);
                Velocity -= Vector3.ClampMagnitude(lateral, rice.lateralGrip * moveDir.magnitude * Time.fixedDeltaTime);
                surfaceVelocity = Vector3.ProjectOnPlane(Velocity, up);
            }
        }

        // Savrulduktan hemen sonra fren yok: savrulma kısa kesilmesin.
        if (!IsGrounded || knockbackTimer > 0f) return;

        float speed = surfaceVelocity.magnitude;
        if (speed < 0.01f) return;

        float brake = 0f;
        float target = 0f;
        if (speed > cap)
        {
            // Sınırın üstündeki hız (iniş, savrulma, boost sonrası) yavaş yavaş söner: momentum korunur.
            // Toprakta daha çabuk söner.
            brake = settings.overSpeedBraking * (surface != null ? surface.overSpeedBrakingMultiplier : 1f);
            target = cap;
        }
        else if (moveDir == Vector3.zero)
        {
            // Tuş bırakılınca düzde durur; eğim arttıkça fren azalır ve top kaseden kendiliğinden yuvarlanır.
            float flatness = 1f - Mathf.Clamp01(SlopeAngle / Mathf.Max(0.01f, settings.coastSlopeAngle));
            brake = settings.braking * flatness;
        }
        // Toprağın yuvarlanma direnci: her durumda hıza karşı koyar (tuş basılıyken de, yokuş aşağı da).
        if (surface != null) brake += surface.rollingResistance;
        // Pirinç topunun yuvarlanma direnci: düzde hafif, eğimde söner (yokuş aşağı momentum korunur).
        if (rice != null)
            brake += rice.rollingResistance * (1f - Mathf.Clamp01(SlopeAngle / Mathf.Max(0.01f, settings.coastSlopeAngle)));
        if (brake <= 0f) return;

        float newSpeed = Mathf.MoveTowards(speed, target, brake * Time.fixedDeltaTime);
        // Yalnızca yüzey boyunca olan hız değişir; yüzeye dik bileşen (yerçekimi, temas) korunur.
        Velocity = Velocity - surfaceVelocity + surfaceVelocity / speed * newSpeed;
    }

    /// <summary>
    /// Arcade kontrol (SE417 arenası). Orijinal kontrolde kuvvet merkeze uygulanır; dönen top ise sürtünmeyle
    /// eski yönünde yuvarlanmaya devam eder (yön değişimi ve fren dönüşle savaşır). Burada:
    /// 1) hız yönü girdiye belirli bir açısal hızla döndürülür, hız korunur (W+A/D anında kıvrılır);
    /// 2) ters yöne basınca önce sert fren yapılır;
    /// 3) istenen yönde sınırın altındaki hız ivmeyle artar (yerde ve havada ayrı);
    /// 4) yerde topun dönüşü yuvarlanmaya eşitlenir; böylece sürtünme hıza karışmaz.
    /// Eğimdeki yerçekimi momentumu, sınır üstü hızın yavaş sönmesi ve frenler orijinaldeki gibi kalır.
    /// </summary>
    void ApplyArcadeMovement(Vector3 moveDir, RiceBallPhysicsSettings rice, SurfaceSettings.Surface surface)
    {
        float dt = Time.fixedDeltaTime;
        // Kendi zıplaması olmadan zeminden bir anlığına ayrılan top (tümsek) yer kontrolünü korur.
        bool grounded = IsGrounded || (coyoteTimer > 0f && !ownJump && !launchRise);
        bool boostPush = IsBoosting && (grounded || rice.boostInAir);
        float cap = MoveCap(boostPush);
        float accel = (grounded ? (boostPush ? settings.boostAcceleration : settings.acceleration) : rice.airAcceleration) * effectAccelScale;
        if (surface != null)
        {
            cap *= surface.maxSpeedMultiplier;
            accel *= surface.accelerationMultiplier;
        }

        Vector3 up = IsGrounded ? groundNormal : Vector3.up;
        Vector3 v = Velocity;
        Vector3 planar = Vector3.ProjectOnPlane(v, up);
        Vector3 normalPart = v - planar;
        float speed = planar.magnitude;
        float input = moveDir.magnitude;

        if (input > 0.01f)
        {
            Vector3 want = Vector3.ProjectOnPlane(moveDir, up).normalized;
            float steer = knockbackTimer > 0f ? rice.knockbackSteerScale : 1f;
            if (speed > 0.05f)
            {
                Vector3 dir = planar / speed;
                float angle = Vector3.Angle(dir, want);
                if (grounded && angle > rice.reverseAngle)
                    speed = Mathf.MoveTowards(speed, 0f, rice.reverseBraking * input * steer * dt);
                else
                {
                    float t = Mathf.Clamp01(speed / Mathf.Max(0.1f, settings.maxSpeed));
                    float rate = grounded ? Mathf.Lerp(rice.turnRateSlow, rice.turnRateFast, t) : rice.airTurnRate;
                    if (rice.smoothSteering) rate = SmoothTurnRate(rice, rate, grounded, speed, angle);
                    float turn = Mathf.Min(angle, rate * input * steer * dt);
                    dir = Vector3.RotateTowards(dir, want, turn * Mathf.Deg2Rad, 0f);
                    if (grounded) speed *= 1f - rice.turnSpeedLoss * turn / 90f;
                }
                planar = dir * speed;
            }

            // İstenen yöndeki hız sınırın altındaysa ivmelen (sınırın üstündeki momentuma dokunmaz).
            float along = Vector3.Dot(planar, want);
            float target = cap * input;
            if (along < target)
                planar += want * Mathf.Min(accel * steer * dt, target - along);
        }

        // Frenler (yalnız yerde, savrulma koruması bitince): orijinal kurallar.
        if (IsGrounded && knockbackTimer <= 0f)
        {
            speed = planar.magnitude;
            if (speed > 0.01f)
            {
                float brake = 0f, target = 0f;
                if (speed > cap)
                {
                    brake = settings.overSpeedBraking * (surface != null ? surface.overSpeedBrakingMultiplier : 1f);
                    target = cap;
                }
                else if (input <= 0.01f)
                    brake = settings.braking * (1f - Mathf.Clamp01(SlopeAngle / Mathf.Max(0.01f, settings.coastSlopeAngle)));
                else if (rice.smoothSteering && input < 0.99f && speed > cap * input)
                {
                    // Tuş bırakılırken girdi kademeli söner: fren de onunla birlikte kademeli gelir.
                    brake = settings.braking * (1f - input) * (1f - Mathf.Clamp01(SlopeAngle / Mathf.Max(0.01f, settings.coastSlopeAngle)));
                    target = cap * input;
                }
                if (surface != null) brake += surface.rollingResistance;
                brake += rice.rollingResistance * (1f - Mathf.Clamp01(SlopeAngle / Mathf.Max(0.01f, settings.coastSlopeAngle)));
                if (brake > 0f) planar = planar / speed * Mathf.MoveTowards(speed, target, brake * dt);
            }
        }

        Velocity = planar + normalPart;

        // Dönüşü yuvarlanmaya eşitle: temas noktası kaymaz, sürtünme hızı eski yöne çekmez.
        if (IsGrounded && rice.spinSync > 0f && radius > 0.01f)
        {
            Vector3 roll = Vector3.Cross(up, planar) / radius;
            rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, roll, rice.spinSync);
        }
    }

    /// <summary>
    /// Yumuşak yönlendirme: ham klavye girdisinin yönü inputTurnRate ile döner, büyüklüğü inputRiseTime /
    /// inputReleaseTime ile değişir. Ters yöne basış (reverseAngle) ve duruştan ilk basış anında geçer.
    /// </summary>
    Vector2 SmoothMoveInput(RiceBallPhysicsSettings rice, float dt)
    {
        Vector2 raw = Vector2.ClampMagnitude(TemariInput.Move, 1f);
        float rawMag = raw.magnitude;
        float curMag = smoothMove.magnitude;
        Vector2 dir = curMag > 1e-3f ? smoothMove / curMag : Vector2.zero;
        if (rawMag > 0.01f)
        {
            Vector2 rawDir = raw / rawMag;
            if (curMag <= 1e-3f || Vector2.Angle(dir, rawDir) > rice.reverseAngle) dir = rawDir;
            else
            {
                Vector3 d = Vector3.RotateTowards(dir, rawDir, rice.inputTurnRate * Mathf.Deg2Rad * dt, 0f);
                dir = new Vector2(d.x, d.y).normalized;
            }
        }
        float time = rawMag > curMag ? rice.inputRiseTime : rice.inputReleaseTime;
        float mag = time > 0f ? Mathf.MoveTowards(curMag, rawMag, dt / time) : rawMag;
        smoothMove = mag > 1e-3f ? dir * mag : Vector2.zero;
        return smoothMove;
    }

    /// <summary>
    /// Yumuşak yönlendirmede dönüş hızı (derece/s): yanal ivmeyle sınırlanır (hız arttıkça kavis genişler),
    /// hedef yöne yaklaşırken yumuşar ve hava dash'i çıkışında fazla hız varken azalır.
    /// </summary>
    float SmoothTurnRate(RiceBallPhysicsSettings rice, float rate, bool grounded, float speed, float angle)
    {
        float lateral = grounded ? rice.steerLateralAccel : rice.airSteerLateralAccel;
        if (lateral > 0f) rate = Mathf.Min(rate, lateral / Mathf.Max(0.1f, speed) * Mathf.Rad2Deg);
        if (rice.steerEaseAngle > 0f) rate *= Mathf.Clamp(angle / rice.steerEaseAngle, rice.steerEaseMinRate, 1f);
        AerialAbilitySettings a = Aerial;
        if (dashExiting && dashExitAir && !grounded && a != null && a.airDashExitSteerScale < 1f && dashExitStartOver > 0.01f)
        {
            float over = Mathf.Clamp01((speed - MoveCap(IsBoosting && rice.boostInAir)) / dashExitStartOver);
            rate *= Mathf.Lerp(1f, a.airDashExitSteerScale, over);
        }
        return rate;
    }

    /// <summary>Hız sınırı: boost, yavaşlama ve dış çarpan dahil (zemin türü hariç).</summary>
    float MoveCap(bool boost)
    {
        float cap = boost ? settings.boostSpeed : settings.maxSpeed;
        if (IsSlowed) cap *= slowMultiplier;
        return cap * speedMultiplier * effectSpeedScale;
    }

    /// <summary>
    /// Pirinç topu (Faz 1): dash'ten kalan fazla yatay hız üstel olarak normal sınıra iner (yerde ve havada);
    /// zıplayarak havalanan topun sınır üstündeki yatay hızı yavaşça söner. Yokuştan kendiliğinden kopan,
    /// savrulan ya da mochi'den seken topun momentumuna dokunmaz. Ayar yoksa hiçbir şey yapmaz.
    /// </summary>
    void ApplyMomentumDecay(float dt)
    {
        RiceBallPhysicsSettings rice = Rice;
        if (rice == null) { dashExiting = jumpAirborne = false; return; }
        if (IsDashing || knockbackTimer > 0f) return;

        Vector3 v = Velocity;
        float hs = new Vector2(v.x, v.z).magnitude;
        if (hs < 0.01f) { dashExiting = false; return; }
        float newHs = hs;

        if (dashExiting)
        {
            // Hava dash'i çıkışında hedef, havadaki normal sınırdır (boostInAir dahil); yer dash'i önceki gibi.
            float cap = MoveCap(IsBoosting && (IsGrounded || (dashExitAir && rice.boostInAir)));
            dashExitTime += dt;
            float k = dashExitRamp > 0f ? Mathf.SmoothStep(0f, 1f, dashExitTime / dashExitRamp) : 1f;
            if (hs <= cap + 0.05f) dashExiting = false;
            else newHs = cap + (hs - cap) * Mathf.Exp(-dt * k / Mathf.Max(0.02f, dashExitTau));
        }
        else if (jumpAirborne && !IsGrounded && rice.airOverSpeedDrag > 0f)
        {
            float cap = MoveCap(IsBoosting && rice.boostInAir);
            if (hs > cap) newHs = Mathf.MoveTowards(hs, cap, rice.airOverSpeedDrag * dt);
        }

        if (newHs < hs) Velocity = new Vector3(v.x / hs * newHs, v.y, v.z / hs * newHs);
    }

    /// <summary>Zıplarken yumuşak sınırın üstündeki yatay hızın yalnız bir kısmı korunur (Faz 1).</summary>
    void LimitJumpSpeed(RiceBallPhysicsSettings rice)
    {
        jumpAirborne = true;
        if (rice.jumpSpeedSoftCap <= 0f || rice.jumpOverSpeedKeep >= 1f || dashExiting) return;
        Vector3 v = Velocity;
        float hs = new Vector2(v.x, v.z).magnitude;
        float soft = rice.jumpSpeedSoftCap;
        if (hs <= soft) return;
        float newHs = soft + (hs - soft) * rice.jumpOverSpeedKeep;
        Velocity = new Vector3(v.x / hs * newHs, v.y, v.z / hs * newHs);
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

    // ------------------------------------------------------------------ pirinç topu

    /// <summary>Rigidbody ve collider'a pirinç topu değerlerini uygular; ayar kapalıysa orijinalleri geri yükler.</summary>
    void ApplyRiceBody()
    {
        RiceBallPhysicsSettings rice = Rice;
        SphereCollider col = GetComponent<SphereCollider>();
        if (rice != null)
        {
            rb.mass = Mathf.Max(0.01f, rice.mass);
            rb.angularDrag = Mathf.Max(0f, rice.angularDrag);
            if (rice.material != null) col.sharedMaterial = rice.material;
            // Dolu küre: I = 0.4·m·r². Collider değişmez, yalnız dönüş ağırlığı ayarlanır.
            rb.inertiaTensor = Vector3.one * (0.4f * rb.mass * radius * radius * Mathf.Max(0.1f, rice.inertiaScale));
            rb.inertiaTensorRotation = Quaternion.identity;
        }
        else
        {
            rb.mass = origMass;
            rb.angularDrag = origAngularDrag;
            col.sharedMaterial = origMaterial;
            rb.ResetInertiaTensor();
        }
        riceApplied = rice != null;
    }

    /// <summary>
    /// Yerdeyken topu yüzeye hafifçe bastırır (tümsek ve tepelerde kopmayı azaltır) ve inişte geri sekmeyi söndürür.
    /// Zıplama, mochi/savrulma, dash ve buhar sırasında uygulanmaz; yatay hıza dokunmaz.
    /// </summary>
    void ApplyAdhesion(float dt)
    {
        if (landingTimer > 0f) landingTimer -= dt;
        RiceBallPhysicsSettings rice = Rice;
        if (rice == null || !IsGrounded || knockbackTimer > 0f || groundIgnoreTimer > 0f || IsDashing) return;
        if (SteamVent.AnyPlayerInside || SlopeAngle > rice.adhesionMaxSlope) return;

        float away = Vector3.Dot(Velocity, groundNormal);   // yüzeyden uzaklaşma hızı
        // Yalnız top yüzeyden ayrılmaya başlarken (tümsek/tepe) bastırır. Düzde yuvarlanırken ya da bir köşeye
        // doğru giderken (away ≤ 0) kuvvet yok; yoksa top basamak köşesine bastırılıp daha çok fırlar.
        if (away <= 0.02f || away > rice.adhesionReleaseSpeed) return;
        rb.AddForce(-groundNormal * rice.adhesion, ForceMode.Acceleration);

        if (landingTimer > 0f)
            Velocity -= groundNormal * (away * rice.landingAbsorb);
    }

    /// <summary>
    /// Havada ek yerçekimi (pirinç topu ayarındaki çarpanlar; hepsi 1 ise hiçbir şey yapmaz).
    /// Yükselişte riseGravityScale (zıplama/mochi) ya da freeRiseGravityScale, düşüşte fallGravityScale.
    /// Buharın içinde uygulanmaz (buhar kendi kaldırma kuvvetini Physics.gravity'ye göre hesaplar).
    /// </summary>
    void ApplyAirGravity(float dt)
    {
        RiceBallPhysicsSettings rice = Rice;
        if (rice == null || IsGrounded || SteamVent.AnyPlayerInside) { fallTime = releaseTime = 0f; airGravityBlend = 0f; return; }
        float vy = Velocity.y;
        float rising = launchRise ? rice.riseGravityScale : rice.freeRiseGravityScale;
        if (vy > 0f && ownJump && !TemariInput.JumpHeld)
        {
            releaseTime += dt;
            float k = rice.jumpReleaseBlendTime > 0f ? Mathf.Clamp01(releaseTime / rice.jumpReleaseBlendTime) : 1f;
            rising = Mathf.Max(rising, Mathf.Lerp(rising, rice.jumpReleaseGravityScale, k));
        }
        else releaseTime = 0f;
        fallTime = vy < 0f ? fallTime + dt : 0f;

        float scale = AirGravityScale(rice, vy, rising, fallTime);
        // Hava dash'inden sonra yerçekimi kademeli geri gelir (dash süresince yükseklik sabit tutulur).
        if (airGravityBlend > 0f && !IsDashing)
        {
            airGravityElapsed += dt;
            float k = Mathf.SmoothStep(0f, 1f, airGravityElapsed / airGravityBlend);
            if (k >= 1f) airGravityBlend = 0f;
            scale *= k;
            fallTime = 0f;   // düşüş rampası yerçekimi geri geldikten sonra başlar
        }
        if (!Mathf.Approximately(scale, 1f)) rb.AddForce(Physics.gravity * (scale - 1f), ForceMode.Acceleration);
        if (rice.maxFallSpeed > 0f && vy < -rice.maxFallSpeed)
            Velocity = new Vector3(Velocity.x, -rice.maxFallSpeed, Velocity.z);
    }

    /// <summary>
    /// Dikey hıza göre havadaki yerçekimi çarpanı. Yumuşak yay alanları 0 ise orijinal: yükselirken rising, düşerken fallGravityScale.
    /// apexBlendSpeed: tepe bandında iki çarpan (ya da apexGravityScale üzerinden) yumuşakça geçer.
    /// fallGravityRampTime: düşüş çarpanı tepe değerinden (yoksa 1'den) zamanla fallGravityScale'e çıkar.
    /// </summary>
    static float AirGravityScale(RiceBallPhysicsSettings rice, float vy, float rising, float fallSeconds)
    {
        float apex = rice.apexGravityScale;
        float falling = rice.fallGravityScale;
        if (rice.fallGravityRampTime > 0f)
            falling = Mathf.Lerp(apex > 0f ? apex : 1f, falling, fallSeconds / rice.fallGravityRampTime);
        float band = rice.apexBlendSpeed;
        if (band <= 0f || Mathf.Abs(vy) >= band) return vy > 0f ? rising : falling;
        if (apex <= 0f) return Mathf.Lerp(falling, rising, Mathf.SmoothStep(0f, 1f, (vy / band + 1f) * 0.5f));
        return vy >= 0f
            ? Mathf.Lerp(apex, rising, Mathf.SmoothStep(0f, 1f, vy / band))
            : Mathf.Lerp(apex, falling, Mathf.SmoothStep(0f, 1f, -vy / band));
    }

    /// <summary>
    /// Verilen tepe yüksekliğine (m) çıkmak için gereken dikey hız; yükseliş yerçekimi çarpanını hesaba katar.
    /// Pirinç topu ayarı yoksa ya da çarpan 1 ise orijinal formül (√(2gh)). Tepe bandı açıksa bandın içindeki
    /// (daha düşük) yerçekimiyle kazanılan yükseklik düşülür; tepe yüksekliği (zıplama, mochi) aynı kalır.
    /// </summary>
    public float LaunchSpeedFor(float height)
    {
        RiceBallPhysicsSettings rice = Rice;
        float g = Mathf.Abs(Physics.gravity.y);
        float scale = rice != null ? Mathf.Max(0.1f, rice.riseGravityScale) : 1f;
        height = Mathf.Max(0f, height);
        if (rice == null || rice.apexBlendSpeed <= 0f || g < 0.01f) return Mathf.Sqrt(2f * g * scale * height);

        // Tepeden (vy = 0) yukarı doğru bandın içinde biriken yükseklik: dh = v dv / (g·s(v)).
        float band = rice.apexBlendSpeed;
        const int steps = 24;
        float dv = band / steps, acc = 0f;
        for (int i = 0; i < steps; i++)
        {
            float v = (i + 0.5f) * dv;
            float dh = v * dv / (g * Mathf.Max(0.05f, AirGravityScale(rice, v, scale, 0f)));
            if (acc + dh >= height) return i * dv + dv * (height - acc) / dh;
            acc += dh;
        }
        return Mathf.Sqrt(2f * g * scale * (height - acc) + band * band);
    }

    // ------------------------------------------------------------------ zıplama

    void UpdateJump(float dt, Vector3 moveDir)
    {
        // Mochi temasıyla aynı anda basılan tuş çift zıplamaya dönüşmez: fırlatmadan sonra en az mochiJumpGrace süresince
        // ve top havada zıplama hızından hızlı yükselirken basış yok sayılır (o anda çift zıplama yükseklik katmaz, yalnız
        // hakkı harcar ve tuş bırakılınca yükselişi kısaltır). Yükseliş yavaşlayınca çift zıplama normal çalışır.
        if (mochiJumpGraceTimer > 0f) mochiJumpGraceTimer -= dt;
        AerialAbilitySettings air = Aerial;
        if (air != null && air.mochiJumpGrace > 0f && launchRise && !ownJump && !IsGrounded
            && (mochiJumpGraceTimer > 0f || Velocity.y > LaunchSpeedFor(air.airJumpHeight)))
            jumpBufferTimer = 0f;
        jumpBufferTimer -= dt;
        if (jumpBufferTimer > 0f && coyoteTimer <= 0f && !IsGrounded) TryAirJump(moveDir);
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            float jumpVelocity = LaunchSpeedFor(settings.jumpHeight * effectJumpScale);
            Vector3 v = Velocity;
            v.y = jumpVelocity;
            Velocity = v;

            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            groundIgnoreTimer = LaunchGroundIgnoreSeconds;
            IsGrounded = false;
            launchRise = ownJump = true;
            airGravityBlend = 0f;
            if (Rice != null) LimitJumpSpeed(Rice);
            Jumped?.Invoke();
        }
    }

    /// <summary>
    /// Havada zıplama: dikey hız havada zıplama hızına çıkarılır (daha hızlı yükseliyorsa korunur; hız eklenmez),
    /// yatay hız büyüklüğü korunarak kısmen girdiye çevrilir. Zemin çok yakınsa tuş yer zıplamasına bırakılır.
    /// </summary>
    void TryAirJump(Vector3 moveDir)
    {
        AerialAbilitySettings a = Aerial;
        if (a == null || airJumpsUsed >= a.airJumps || airborneTime < a.airJumpMinDelay || IsDashing) return;
        if (SteamVent.AnyPlayerInside) return;
        Vector3 v = Velocity;
        if (v.y < 0f && a.groundJumpBufferDistance > 0f &&
            Physics.SphereCast(transform.position, radius * 0.9f, Vector3.down, out _, radius * 0.1f + a.groundJumpBufferDistance,
                               groundMask, QueryTriggerInteraction.Ignore))
            return;

        v.y = Mathf.Max(v.y, LaunchSpeedFor(a.airJumpHeight));
        Vector3 h = Horizontal(v);
        if (moveDir.sqrMagnitude > 1e-4f)
        {
            Vector3 want = Horizontal(moveDir).normalized;
            float speed = h.magnitude;
            Vector3 dir = speed > 0.05f ? Vector3.Slerp(h / speed, want, a.airJumpRedirect).normalized : want;
            h = dir * Mathf.Max(speed, a.airJumpMinHorizontalSpeed * moveDir.magnitude);
        }
        Velocity = new Vector3(h.x, v.y, h.z);

        airJumpsUsed++;
        jumpBufferTimer = 0f;
        airGravityBlend = 0f;
        launchRise = ownJump = jumpAirborne = true;
        Jumped?.Invoke();
        AirJumped?.Invoke();
    }

    /// <summary>Havada hız birikmesini önler (dash sırasında uygulanmaz). Ayar yoksa hiçbir şey yapmaz.</summary>
    void LimitAirSpeed()
    {
        AerialAbilitySettings a = Aerial;
        if (a == null || IsGrounded || IsDashing) return;
        Vector3 v = Velocity;
        bool changed = false;
        if (a.maxRiseSpeed > 0f && v.y > a.maxRiseSpeed) { v.y = a.maxRiseSpeed; changed = true; }
        float hs = new Vector2(v.x, v.z).magnitude;
        // Hava dash'i çıkışında fazla hız zaten söner ve dash hızını aşamaz; sınır onu tek adımda kesmez.
        if (a.maxAirHorizontalSpeed > 0f && hs > a.maxAirHorizontalSpeed && !(dashExiting && dashExitAir))
        {
            float k = a.maxAirHorizontalSpeed / hs;
            v.x *= k; v.z *= k; changed = true;
        }
        if (changed) Velocity = v;
    }

    // ------------------------------------------------------------------ boost

    void UpdateStamina(float dt, Vector3 moveDir)
    {
        bool held = TemariInput.BoostHeld;
        bool wasBoosting = IsBoosting;
        IsBoosting = held && moveDir != Vector3.zero && stamina > 0f && !IsDashing;
        if (IsBoosting && !wasBoosting) BoostStarted?.Invoke();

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
            AerialAbilitySettings a = Aerial;
            if (a != null && !IsGrounded && coyoteTimer <= 0f)
            {
                // Hava dash'i: kendi hak sayısı ve bekleme süresi; yer dash'inin bekleme süresine dokunmaz.
                if (!IsDashing && airDashesUsed < a.airDashes && airDashCooldownTimer <= 0f && !SteamVent.AnyPlayerInside)
                {
                    dashDirection = moveDir != Vector3.zero ? moveDir.normalized : CameraRelativeDirection(Vector2.up);
                    if (dashDirection != Vector3.zero)
                    {
                        airDashActive = true;
                        dashTimer = Mathf.Max(0.02f, a.airDashDuration);
                        airDashCooldownTimer = a.airDashCooldown;
                        airDashesUsed++;
                        dashExiting = false;
                        airGravityBlend = 0f;
                        Dashed?.Invoke();
                        AirDashed?.Invoke();
                    }
                }
            }
            else if (dashCooldownTimer <= 0f && !IsDashing)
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

        AerialAbilitySettings air = airDashActive ? Aerial : null;
        float dashSpeed = air != null
            ? air.airDashDistance / Mathf.Max(0.02f, air.airDashDuration)
            : settings.dashDistance / Mathf.Max(0.02f, settings.dashDuration);
        Vector3 v = dashDirection * dashSpeed;
        Velocity = new Vector3(v.x, air != null ? air.airDashVerticalSpeed : Velocity.y, v.z);

        dashTimer -= dt;
        if (dashTimer <= 0f)
        {
            // Dash bitince normal hız sınırına dön, yoksa top fırlayıp gider.
            // Pirinç topu: dash hızının bir kısmı korunur, fazlası ApplyMomentumDecay ile yumuşakça söner.
            dashTimer = 0f;
            airDashActive = false;
            RiceBallPhysicsSettings rice = Rice;
            float keep = air != null ? (rice != null ? air.airDashExitKeep : 0f) : (rice != null ? rice.dashExitSpeedKeep : 0f);
            Vector3 end = dashDirection * Mathf.Max(Mathf.Min(dashSpeed, settings.maxSpeed), dashSpeed * keep);
            Velocity = new Vector3(end.x, Velocity.y, end.z);
            dashExiting = keep > 0f;
            // Çıkış ayarları: hava dash'inin kendi değerleri, boşsa (0) pirinç topu ayarındaki yer dash'i değeri.
            dashExitAir = air != null;
            dashExitTau = air != null && air.airDashExitDecayTime > 0f ? air.airDashExitDecayTime
                        : rice != null ? rice.dashExitDecayTime : 0.15f;
            dashExitRamp = air != null ? air.airDashExitDecayRamp : 0f;
            dashExitTime = 0f;
            dashExitStartOver = Mathf.Max(0f, end.magnitude - MoveCap(IsBoosting && (rice == null || rice.boostInAir)));
            airGravityBlend = air != null && !IsGrounded ? air.airDashGravityBlendTime : 0f;
            airGravityElapsed = 0f;
        }
    }

    // ------------------------------------------------------------------ dışarıdan kullanılacaklar

    /// <summary>Respawn için: topu durdurup verilen noktaya taşır; hareket durumu sıfırlanır (ResetMotionState).</summary>
    public void Teleport(Vector3 position)
    {
        ResetMotionState();
        rb.position = position;
        transform.position = position;
    }

    /// <summary>
    /// Topu durdurur ve geçici hareket durumunu sıfırlar: dash ve çıkışı, zıplama/dash tamponu, coyote, savrulma,
    /// yavaşlama (ApplySlow), iniş, havada haklar ve yerçekimi geçişleri, yumuşak yönlendirme.
    /// Kaynaklara ve başka sistemlerin sahip olduğu çarpanlara dokunmaz: stamina, dash bekleme süresi,
    /// SetSpeedMultiplier (pirinç nişanı) ve SetEffectScales (GameplayEffectController) aynı kalır.
    /// </summary>
    public void ResetMotionState()
    {
        Velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        dashTimer = 0f;
        ClearBufferedInput();
        coyoteTimer = groundIgnoreTimer = knockbackTimer = landingTimer = 0f;
        slowTimer = 0f;
        slowMultiplier = 1f;
        fallSpeed = fallTime = releaseTime = 0f;
        IsGrounded = false;
        groundNormal = Vector3.up;
        dashExiting = dashExitAir = jumpAirborne = launchRise = ownJump = airDashActive = false;
        dashExitTime = dashExitStartOver = 0f;
        airJumpsUsed = airDashesUsed = 0;
        airborneTime = airDashCooldownTimer = 0f;
        airGravityBlend = airGravityElapsed = 0f;
        mochiJumpGraceTimer = 0f;
        smoothMove = Vector2.zero;
    }

    void ClearBufferedInput()
    {
        jumpBufferTimer = 0f;
        dashQueued = false;
    }

    /// <summary>
    /// Tehlikeler çağırır: topun hızını verilen hızla değiştirir, dash'i keser.
    /// Ardından knockbackGrace süresince fren uygulanmaz.
    /// </summary>
    public void Knockback(Vector3 velocity) => Knockback(velocity, false);

    /// <summary>
    /// launch true: dikey hız LaunchSpeedFor ile hesaplandı (ör. mochi); yükselişte riseGravityScale uygulanır
    /// ve tepe yüksekliği korunur. false: savrulma, yükseliş freeRiseGravityScale ile.
    /// </summary>
    public void Knockback(Vector3 velocity, bool launch)
    {
        Velocity = velocity;
        dashTimer = 0f;
        dashExiting = jumpAirborne = ownJump = airDashActive = false;
        airGravityBlend = 0f;
        launchRise = launch;
        knockbackTimer = settings != null ? settings.knockbackGrace : 0f;
        if (launch)
        {
            // Fırlatma bir zıplama gibi zeminden ayırır: sonraki adımda top hâlâ mochi'ye değiyor sayılıp
            // yer zıplaması (coyote + tampon) fırlatma hızını ~1 m'lik zıplamayla ezmesin, launchRise silinmesin.
            groundIgnoreTimer = LaunchGroundIgnoreSeconds;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            fallSpeed = 0f;
            IsGrounded = false;
            mochiJumpGraceTimer = Aerial != null ? Aerial.mochiJumpGrace : 0f;
        }
        // Mochi fırlatması (launch) havada hakları yeniler: mochi zinciri.
        if (launch && Aerial != null && Aerial.resetOnMochiBounce) RestoreAirAbilities();
    }

    /// <summary>
    /// Çarpışmadan gelen ek hız: mevcut hıza eklenir (üzerine yazmaz), dash'i keser.
    /// brakeFreeSeconds boyunca fren uygulanmaz; böylece kazanılan momentum hemen sönmez.
    /// </summary>
    public void ApplyImpact(Vector3 deltaVelocity, float brakeFreeSeconds)
    {
        Velocity += deltaVelocity;
        dashTimer = 0f;
        airDashActive = false;
        knockbackTimer = Mathf.Max(knockbackTimer, brakeFreeSeconds);
    }

    /// <summary>En yüksek hızı bir süreliğine çarpanla düşürür (0.5 = yarı hız).</summary>
    public void ApplySlow(float multiplier, float seconds)
    {
        slowMultiplier = multiplier;
        slowTimer = seconds;
    }

    /// <summary>
    /// En yüksek hızı, çağıran sistem 1'e geri çekene kadar çarpanla sınırlar (ör. pirinç nişanı: 0.7).
    /// Sınırın üstündeki hız aniden kesilmez, momentum gibi yavaşça söner.
    /// </summary>
    public void SetSpeedMultiplier(float multiplier) => speedMultiplier = Mathf.Clamp(multiplier, 0.05f, 1f);

    /// <summary>
    /// Geçici oynanış efektlerinin çarpanları (Challenge Mode, GameplayEffectController). Ayar asset'leri değişmez;
    /// varsayılan 1 = orijinal davranış. Hız sınırı (boost dahil), ivme ve zıplama yüksekliğini ölçekler.
    /// </summary>
    public void SetEffectScales(float maxSpeed, float acceleration, float jumpHeight)
    {
        effectSpeedScale = Mathf.Clamp(maxSpeed, 0.1f, 3f);
        effectAccelScale = Mathf.Clamp(acceleration, 0.1f, 3f);
        effectJumpScale = Mathf.Clamp(jumpHeight, 0.1f, 3f);
    }

    float effectSpeedScale = 1f, effectAccelScale = 1f, effectJumpScale = 1f;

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
