using System;
using UnityEngine;

/// <summary>
/// Pirinç atışı (sol tık). Temari objesine eklenir.
/// - Tık: hızlı atış. Kameranın baktığı yöndeki koni içinde en uygun hedefe, onun varacağı yere doğru atar;
///   hedef yoksa önündeki noktaya yumuşak bir yayla atar. Hareket hâlindeyken kullanmak için.
/// - Basılı tut: nişan. Ekranın ortasının baktığı noktaya yay hesaplanır; yol ve düşüş noktası görünür,
///   Temari bu sırada biraz yavaşlar. Bırakınca atar; dash nişanı iptal eder (hak harcanmaz).
/// - Momentum: Temari'nin atış yönündeki hızı topağın hızına ve menziline eklenir.
/// - Hak: settings.charges kadar topak; her biri settings.rechargeSeconds'ta sırayla dolar.
/// </summary>
[RequireComponent(typeof(TemariController))]
public class TemariRiceThrower : MonoBehaviour
{
    [SerializeField] RiceSettings riceSettings;
    [Tooltip("Boş bırakılırsa Main Camera kullanılır.")]
    [SerializeField] Transform cameraTransform;
    [Tooltip("İsteğe bağlı: pirinç modeli. Boşsa küçük bir küre kullanılır.")]
    [SerializeField] GameObject ricePrefab;

    public RiceSettings Settings => riceSettings;
    public int Charges { get; private set; }
    public int MaxCharges => riceSettings != null ? riceSettings.charges : 0;
    /// <summary>Dolmakta olan topağın ilerlemesi (0..1). Bütün haklar doluysa 1.</summary>
    public float Recharge01 => riceSettings == null || Charges >= MaxCharges ? 1f : Mathf.Clamp01(rechargeTimer / riceSettings.rechargeSeconds);
    public bool IsAiming { get; private set; }
    /// <summary>Son atış nişanlı mıydı (false = hızlı atış).</summary>
    public bool LastThrowAimed { get; private set; }

    /// <summary>Pirinç atıldığında çağrılır (ses ve efekt için).</summary>
    public event Action RiceThrown;
    /// <summary>Nişan başladığında (true) ve bittiğinde ya da iptal edildiğinde (false) çağrılır.</summary>
    public event Action<bool> AimChanged;
    /// <summary>Bir topak yeniden dolduğunda çağrılır (HUD için).</summary>
    public event Action ChargeRestored;

    TemariController controller;
    RiceAimView aimView;
    float rechargeTimer;
    bool pressing;
    float pressTime;

    void Awake()
    {
        controller = GetComponent<TemariController>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (riceSettings == null) { Debug.LogError("TemariRiceThrower: Rice Settings alanı boş (Temari > Setup Rice Throw).", this); return; }
        Charges = riceSettings.charges;
        aimView = RiceAimView.Create(riceSettings);
    }

    void OnEnable() => controller.Dashed += CancelAim;

    void OnDisable()
    {
        controller.Dashed -= CancelAim;
        pressing = false;
        SetAiming(false);
    }

    void OnDestroy() { if (aimView != null) Destroy(aimView.gameObject); }

    void Update()
    {
        if (riceSettings == null) return;
        Recharge(Time.deltaTime);

        GameManager game = GameManager.Instance;
        bool playing = game == null || (game.State == GameState.Playing && !game.IsPaused);
        if (!playing) { pressing = false; SetAiming(false); return; }

        if (TemariInput.ThrowPressed && Charges > 0) { pressing = true; pressTime = 0f; }

        if (pressing)
        {
            if (TemariInput.ThrowHeld)
            {
                pressTime += Time.deltaTime;
                if (!IsAiming && pressTime >= riceSettings.holdThreshold) SetAiming(true);
            }
            else
            {
                pressing = false;
                bool aimed = IsAiming;
                Vector3 velocity = aimed ? AimedVelocity(out _) : QuickVelocity();
                SetAiming(false);
                Throw(velocity, aimed);
            }
        }

        if (IsAiming) UpdatePreview();
    }

    // ------------------------------------------------------------------ hak

    void Recharge(float dt)
    {
        if (Charges >= riceSettings.charges) { rechargeTimer = 0f; return; }
        rechargeTimer += dt;
        if (rechargeTimer < riceSettings.rechargeSeconds) return;
        rechargeTimer = 0f;
        Charges++;
        ChargeRestored?.Invoke();
    }

    // ------------------------------------------------------------------ nişan

    void SetAiming(bool aiming)
    {
        if (IsAiming == aiming) return;
        IsAiming = aiming;
        controller.SetSpeedMultiplier(aiming ? riceSettings.aimMoveSpeedMultiplier : 1f);
        if (aimView != null) aimView.SetVisible(aiming);
        AimChanged?.Invoke(aiming);
    }

    void CancelAim()
    {
        if (!IsAiming) return;
        pressing = false;
        SetAiming(false);
    }

    void UpdatePreview()
    {
        Vector3 velocity = AimedVelocity(out bool locked);
        if (aimView != null) aimView.Show(Origin, velocity, transform, locked);
    }

    // ------------------------------------------------------------------ atış

    void Throw(Vector3 velocity, bool aimed)
    {
        if (Charges <= 0) return;
        // Kök hareket eder ve gidiş yönüne bakar; görsel alt objede basılıp uzar.
        var rice = new GameObject("Rice");
        GameObject model;
        if (ricePrefab != null) model = Instantiate(ricePrefab, rice.transform, false);
        else
        {
            model = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            model.transform.SetParent(rice.transform, false);
            model.transform.localScale = Vector3.one * riceSettings.radius * 2f;
            if (riceSettings.riceMaterial != null) model.GetComponent<Renderer>().sharedMaterial = riceSettings.riceMaterial;
        }
        model.name = "Visual";

        rice.AddComponent<RiceProjectile>().Launch(Origin, velocity, riceSettings, transform, model.transform);

        Charges--;
        LastThrowAimed = aimed;
        RiceThrown?.Invoke();
    }

    Vector3 Origin => transform.position + Vector3.up * riceSettings.spawnHeight;

    /// <summary>Kameranın yatay bakış yönü.</summary>
    Vector3 Forward
    {
        get
        {
            Vector3 f = cameraTransform != null ? RiceTrajectory.Flat(cameraTransform.forward) : Vector3.forward;
            return f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized;
        }
    }

    /// <summary>Atış yönündeki momentumla yatay hız: ileri giderken artar, geri giderken azalır.</summary>
    float HorizontalSpeed(Vector3 flatDirection)
    {
        float along = Vector3.Dot(RiceTrajectory.Flat(controller.CurrentVelocity), flatDirection);
        return Mathf.Max(riceSettings.minHorizontalSpeed, riceSettings.horizontalSpeed + riceSettings.momentumInherit * along);
    }

    /// <summary>Menzil de yatay hızla oranlı.</summary>
    float Range(float horizontalSpeed) => riceSettings.maxRange * horizontalSpeed / riceSettings.horizontalSpeed;

    /// <summary>Hedefe giden atış hızı; yatay mesafe menzille sınırlanır.</summary>
    Vector3 SolveTo(Vector3 target)
    {
        Vector3 origin = Origin;
        Vector3 flat = RiceTrajectory.Flat(target - origin);
        Vector3 dir = flat.sqrMagnitude > 1e-4f ? flat.normalized : Forward;
        float speed = HorizontalSpeed(dir);
        float range = Range(speed);
        if (flat.magnitude > range) target = new Vector3(origin.x, target.y, origin.z) + dir * range;
        return RiceTrajectory.Solve(origin, target, speed, riceSettings.minFlightTime, RiceTrajectory.Gravity(riceSettings));
    }

    /// <summary>Hızlı atış: koni içindeki hedefe, yoksa öndeki zemine.</summary>
    Vector3 QuickVelocity()
    {
        Vector3 forward = Forward;
        IRiceAimTarget target = FindAssistTarget(forward);
        if (target != null) return SolveTo(Predict(target));

        Vector3 point = Origin + forward * riceSettings.tapRange;
        // Düşüş noktası öndeki zemin; zemin bulunamazsa Temari'nin altı hizası.
        if (Physics.Raycast(point + Vector3.up * 4f, Vector3.down, out RaycastHit ground, 12f,
                            riceSettings.collisionMask, QueryTriggerInteraction.Ignore))
            point = ground.point;
        else point.y = transform.position.y - 0.5f;
        return SolveTo(point);
    }

    /// <summary>Nişanlı atış: ekranın ortasının baktığı nokta; yakında bir hedef varsa ona kilitlenir.</summary>
    Vector3 AimedVelocity(out bool locked)
    {
        locked = false;
        Vector3 point;
        if (cameraTransform == null) point = Origin + Forward * riceSettings.tapRange;
        else
        {
            const float rayLength = 80f;
            point = RiceTrajectory.Cast(cameraTransform.position, 0.05f, cameraTransform.forward, rayLength,
                                        riceSettings.collisionMask, transform, out RaycastHit hit)
                ? hit.point
                : cameraTransform.position + cameraTransform.forward * rayLength;
        }

        IRiceAimTarget nearest = null;
        float best = riceSettings.aimSnapRadius;
        foreach (IRiceAimTarget t in RiceTargets.All)
        {
            float d = RiceTrajectory.Flat(t.AimPoint - point).magnitude;
            if (d < best) { best = d; nearest = t; }
        }
        if (nearest != null) { locked = true; point = Predict(nearest); }
        return SolveTo(point);
    }

    IRiceAimTarget FindAssistTarget(Vector3 forward)
    {
        Vector3 origin = Origin;
        IRiceAimTarget best = null;
        float bestScore = float.MaxValue;
        foreach (IRiceAimTarget t in RiceTargets.All)
        {
            Vector3 flat = RiceTrajectory.Flat(t.AimPoint - origin);
            float distance = flat.magnitude;
            if (distance < 0.5f || distance > riceSettings.assistRange) continue;
            float angle = Vector3.Angle(forward, flat);
            if (angle > riceSettings.assistAngle) continue;
            // Arada duvar ya da platform varsa seçilmez.
            if (Physics.Linecast(origin, t.AimPoint, out RaycastHit block, riceSettings.collisionMask, QueryTriggerInteraction.Ignore)
                && !block.transform.IsChildOf(transform) && block.collider.GetComponentInParent<IRiceAimTarget>() != t)
                continue;
            float score = angle + distance * 0.5f;                       // açı öncelikli, sonra yakınlık
            if (score < bestScore) { bestScore = score; best = t; }
        }
        return best;
    }

    /// <summary>Hedefin, topak oraya varana kadar gideceği nokta (uçuş süresine göre, üç tur yaklaşım).</summary>
    Vector3 Predict(IRiceAimTarget target)
    {
        Vector3 origin = Origin;
        Vector3 point = target.AimPoint;
        for (int i = 0; i < 3; i++)
        {
            Vector3 flat = RiceTrajectory.Flat(point - origin);
            Vector3 dir = flat.sqrMagnitude > 1e-4f ? flat.normalized : Forward;
            float t = Mathf.Max(riceSettings.minFlightTime, flat.magnitude / HorizontalSpeed(dir));
            point = target.PredictAimPoint(t);
        }
        return point;
    }
}
