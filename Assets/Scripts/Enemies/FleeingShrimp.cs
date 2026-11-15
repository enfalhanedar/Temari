using System;
using UnityEngine;

public enum ShrimpHopState { Idle, Curling, Airborne }

/// <summary>
/// Temari yaklaþýnca zýplayarak kaçan karides (GDD: ortalama 6 m/s).
/// Döngü: kývrýl (yerinde) -> sýçra (ileri) -> in. Platformdan düþmez: zýplamanýn ineceði
/// yerde zemin yoksa ya da arada duvar varsa baþka bir yön dener.
/// Bu script yalnýzca kök objeyi yerde ilerletir; gövdenin bükülmesi ve zýplama yayý
/// ShrimpHopAnimator'dadýr.
/// </summary>
[RequireComponent(typeof(IngredientPickup))]
public class FleeingShrimp : MonoBehaviour, ISlowable
{
    [SerializeField] ShrimpSettings settings;
    [Tooltip("Boþ býrakýlýrsa sahnedeki Temari bulunur.")]
    [SerializeField] Transform temari;
    [Tooltip("Hangi katmanlar zemin ve duvar sayýlýr.")]
    [SerializeField] LayerMask groundMask = ~0;

    public ShrimpHopState State { get; private set; }
    /// <summary>Bulunulan durumun ilerlemesi: 0 = yeni baþladý, 1 = bitti.</summary>
    public float Phase01 { get; private set; }
    public bool IsFleeing => State != ShrimpHopState.Idle;
    public bool IsSlowed => slowTimer > 0f;

    /// <summary>Yerden ayrýldýðýnda çaðrýlýr (ses ve efekt için).</summary>
    public event Action Hopped;
    /// <summary>Yere indiðinde çaðrýlýr.</summary>
    public event Action Landed;

    // Önce tam ters yön denenir, olmuyorsa sýrayla yanlara kýrýlýr.
    static readonly float[] Angles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 150f, -150f };

    float slowTimer;
    float slowMultiplier = 1f;
    Vector3 hopStart;
    Vector3 hopEnd;

    void Start()
    {
        if (temari == null)
        {
            TemariController controller = FindObjectOfType<TemariController>();
            if (controller != null) temari = controller.transform;
        }
        if (settings == null) Debug.LogError("FleeingShrimp: Settings alaný boþ.", this);
    }

    void Update()
    {
        if (settings == null || temari == null) return;
        if (slowTimer > 0f) slowTimer -= Time.deltaTime;

        // Yavaþlatýlýnca bütün döngü aðýrlaþýr: animasyon da ortalama hýz da düþer.
        float dt = Time.deltaTime * (IsSlowed ? slowMultiplier : 1f);

        switch (State)
        {
            case ShrimpHopState.Idle:
                if (TemariIsNear()) Enter(ShrimpHopState.Curling);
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
                    Enter(TemariIsNear() ? ShrimpHopState.Curling : ShrimpHopState.Idle);
                }
                break;
        }
    }

    public void ApplySlow(float multiplier, float seconds)
    {
        slowMultiplier = multiplier;
        slowTimer = seconds;
    }

    void Enter(ShrimpHopState state)
    {
        State = state;
        Phase01 = 0f;
    }

    void StartHop()
    {
        // Bir zýplamanýn mesafesi: ortalama hýz, kývrýlma süresi dahil moveSpeed olsun.
        float distance = settings.moveSpeed * (settings.curlSeconds + settings.hopSeconds);
        Vector3 away = AwayFromTemari();

        // Önce tam mesafe, sýðmýyorsa yarým zýplama denenir.
        for (int attempt = 0; attempt < 2; attempt++)
        {
            float d = attempt == 0 ? distance : distance * 0.5f;
            foreach (float angle in Angles)
            {
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * away;
                if (!CanHop(dir, d)) continue;

                hopStart = transform.position;
                hopEnd = hopStart + dir * d;
                Enter(ShrimpHopState.Airborne);
                Hopped?.Invoke();
                return;
            }
        }

        // Gidecek yer yok: yerinde yeniden kývrýl.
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

    bool CanHop(Vector3 dir, float distance)
    {
        Vector3 origin = transform.position;
        // Yolda duvar var mý?
        if (Physics.Raycast(origin, dir, distance, groundMask, QueryTriggerInteraction.Ignore)) return false;
        // Yolun ortasýnda ve ineceði yerde zemin var mý?
        float depth = settings.groundCheckDepth;
        return Physics.Raycast(origin + dir * (distance * 0.5f), Vector3.down, depth, groundMask, QueryTriggerInteraction.Ignore)
            && Physics.Raycast(origin + dir * distance, Vector3.down, depth, groundMask, QueryTriggerInteraction.Ignore);
    }
}