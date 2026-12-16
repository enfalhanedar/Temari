using UnityEngine;

/// <summary>
/// Wasabi'nin görsel hareketi: yalnızca "Visual" alt objesini oynatır, fiziğe ve yapay zekâya dokunmaz.
/// - Yürürken zıplar; yere inerken basılır, havadayken uzar (squash & stretch).
/// - Gittiği yöne (takipte Temari'ye) döner ve hızına göre öne eğilir.
/// - Eğimli zemine yaslanır; tabanı kürenin zemine değdiği noktaya oturur.
/// - Fark edince irkilir, Temari'ye çarptıktan sonra sersem sersem sallanır.
/// Blender'da model değişince yalnızca Visual alt objesi değişir; bu script olduğu gibi çalışır.
/// </summary>
public class WasabiAnimator : MonoBehaviour, IFacing
{
    /// <summary>Yüzün baktığı dünya yönü (model, yaw - modelYawOffset yönüne bakar).</summary>
    public Vector3 FaceDirection =>
        Quaternion.AngleAxis(yaw - (settings != null ? settings.modelYawOffset : 0f), Vector3.up) * Vector3.forward;

    [SerializeField] WasabiSettings settings;

    /// <summary>Ayarı çalışma anında değiştirir (Challenge Mode varyantları; objeyi aktifleştirmeden önce çağrılır). Çağrılmazsa Inspector değeri kullanılır.</summary>
    public void Configure(WasabiSettings newSettings) { if (newSettings != null) settings = newSettings; }
    [Tooltip("Oynatılacak model. Boş bırakılırsa 'Visual' adlı alt obje kullanılır.")]
    [SerializeField] Transform visual;

    WasabiMotor motor;
    WasabiBrain brain;
    Vector3 basePosition;
    Quaternion baseRotation;
    Vector3 baseScale;
    float hopPhase;
    float yaw;
    float lean;
    float reactionTimer;      // fark etme irkilmesi
    float dizzyTimer;         // çarpma sonrası sallanma
    Vector3 groundNormal = Vector3.up;

    void Awake()
    {
        motor = GetComponent<WasabiMotor>();
        brain = GetComponent<WasabiBrain>();
        if (visual == null) visual = transform.Find("Visual");
        if (visual == null) { Debug.LogWarning("WasabiAnimator: 'Visual' alt objesi bulunamadı.", this); enabled = false; return; }
        basePosition = visual.localPosition;
        baseRotation = visual.localRotation;
        baseScale = visual.localScale;
        if (settings == null) Debug.LogError("WasabiAnimator: Settings alanı boş.", this);
    }

    void OnEnable() { if (brain != null) brain.StateChanged += OnStateChanged; }
    void OnDisable() { if (brain != null) brain.StateChanged -= OnStateChanged; }

    void OnStateChanged(WasabiState state)
    {
        if (state == WasabiState.Notice) reactionTimer = 0.35f;
        if (state == WasabiState.Recover) dizzyTimer = settings != null ? settings.recoverSeconds : 1f;
    }

    void LateUpdate()
    {
        if (settings == null || visual == null) return;
        float dt = Time.deltaTime;
        float speed = motor != null ? motor.Speed : 0f;
        float moving = Mathf.Clamp01(speed / Mathf.Max(0.1f, settings.wanderSpeed));

        // Zıplama: hızla orantılı sıklıkta; |sin| tepesi havada, sıfırı yere iniş.
        hopPhase += dt * settings.hopsPerSecond * Mathf.Lerp(0.6f, 1f, moving) * Mathf.PI;
        float hop = Mathf.Abs(Mathf.Sin(hopPhase));
        float height = settings.hopHeight * hop * moving;
        float stretch = settings.squash * moving * (hop - 0.5f) * 2f;        // havada uzar, yerde basılır

        // İrkilme: kısa bir zıplama ve uzama
        if (reactionTimer > 0f)
        {
            reactionTimer -= dt;
            float k = Mathf.Sin(Mathf.Clamp01(1f - reactionTimer / 0.35f) * Mathf.PI);
            height += 0.15f * k; stretch += 0.25f * k;
        }

        // Yön: takipte ve fark ederken Temari'ye, yürürken gittiği yöne
        Vector3 look = Vector3.zero;
        bool facesTarget = brain != null && brain.Target != null &&
                           (brain.State == WasabiState.Notice || brain.State == WasabiState.Chase);
        if (facesTarget) look = brain.Target.position - transform.position;
        else if (motor != null && speed > 0.15f) look = motor.Velocity;
        look.y = 0f;
        if (look.sqrMagnitude > 0.0001f)
        {
            float targetYaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg + settings.modelYawOffset;
            yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, settings.turnDegreesPerSecond * dt);
        }

        // Sersemlik: yana yana sallanma
        float wobble = 0f;
        if (dizzyTimer > 0f) { dizzyTimer -= dt; wobble = Mathf.Sin(Time.time * 18f) * 12f * Mathf.Clamp01(dizzyTimer); }

        lean = Mathf.Lerp(lean, settings.leanDegrees * moving, 1f - Mathf.Exp(-10f * dt));

        // Eğime oturma: model zeminin yönüne yaslanır ve tabanı kürenin zemine değdiği noktaya gelir
        // (eğimde ne havada kalır ne zemine gömülür). Havadayken yavaşça dikleşir.
        Vector3 targetNormal = motor != null && motor.IsGrounded ? motor.GroundNormal : Vector3.up;
        groundNormal = Vector3.Slerp(groundNormal, targetNormal, 1f - Mathf.Exp(-12f * dt));
        Quaternion align = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, groundNormal), settings.groundAlign);

        Quaternion rot = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(lean, Vector3.right) *
                         Quaternion.AngleAxis(wobble, Vector3.forward);
        visual.localRotation = align * rot * baseRotation;
        visual.localPosition = align * (basePosition + Vector3.up * height);
        float sy = 1f + stretch, sxz = 1f / Mathf.Sqrt(Mathf.Max(0.2f, sy));    // hacim korunur
        visual.localScale = Vector3.Scale(baseScale, new Vector3(sxz, sy, sxz));
    }
}
