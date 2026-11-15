using UnityEngine;

/// <summary>
/// Temari yaklaþýnca ondan uzaða kaçan karides (GDD: 6 m/s).
/// Platformdan düþmez: önünde zemin yoksa ya da duvar varsa yana kýrar.
/// IngredientPickup olan karides objesine eklenir; pickup'ta "Bob In Place" kapatýlmalý.
/// </summary>
[RequireComponent(typeof(IngredientPickup))]
public class FleeingShrimp : MonoBehaviour, ISlowable
{
    [SerializeField] ShrimpSettings settings;
    [Tooltip("Boþ býrakýlýrsa sahnedeki Temari bulunur.")]
    [SerializeField] Transform temari;
    [Tooltip("Hangi katmanlar zemin ve duvar sayýlýr.")]
    [SerializeField] LayerMask groundMask = ~0;

    public bool IsFleeing { get; private set; }
    public bool IsSlowed => slowTimer > 0f;

    // Önce tam ters yön denenir, olmuyorsa sýrayla yanlara kýrýlýr.
    static readonly float[] Angles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 150f, -150f };

    float slowTimer;
    float slowMultiplier = 1f;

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

        Vector3 away = transform.position - temari.position;
        away.y = 0f;
        IsFleeing = away.magnitude < settings.fleeRadius;
        if (!IsFleeing) return;

        away = away.sqrMagnitude < 0.0001f ? Vector3.forward : away.normalized;
        float speed = settings.moveSpeed * (IsSlowed ? slowMultiplier : 1f);

        foreach (float angle in Angles)
        {
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * away;
            if (!CanMove(dir)) continue;
            transform.position += dir * speed * Time.deltaTime;
            return;
        }
    }

    public void ApplySlow(float multiplier, float seconds)
    {
        slowMultiplier = multiplier;
        slowTimer = seconds;
    }

    bool CanMove(Vector3 dir)
    {
        float d = settings.edgeCheckDistance;
        // Önünde duvar var mý?
        if (Physics.Raycast(transform.position, dir, d, groundMask, QueryTriggerInteraction.Ignore)) return false;
        // Ýleride zemin var mý?
        Vector3 ahead = transform.position + dir * d;
        return Physics.Raycast(ahead, Vector3.down, settings.groundCheckDepth, groundMask, QueryTriggerInteraction.Ignore);
    }
}