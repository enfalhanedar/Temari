using UnityEngine;

/// <summary>
/// Temari'nin sesleri ve efektleri: zıplama, dash, boost, iniş, pirinç atışı ve isabeti, hasar, yeniden doğma
/// ve hıza göre değişen yuvarlanma sesi. Yalnızca olayları dinler; hareket ve can koduna dokunmaz.
/// Temari objesine eklenir (Temari > Setup Feedback).
/// </summary>
[RequireComponent(typeof(TemariController))]
public class TemariFeedback : MonoBehaviour
{
    TemariController controller;
    TemariHealth health;
    TemariRiceThrower thrower;
    AudioSource rollSource;
    int lastHearts = -1;

    /// <summary>Yuvarlanma sesini susturur (ör. arenada suyun içindeyken). Varsayılan kapalı.</summary>
    public bool RollMuted { get; set; }

    static FeedbackSettings Settings => FeedbackPlayer.Instance != null ? FeedbackPlayer.Instance.Settings : null;

    void Awake()
    {
        controller = GetComponent<TemariController>();
        health = GetComponent<TemariHealth>();
        thrower = GetComponent<TemariRiceThrower>();
    }

    void OnEnable()
    {
        controller.Jumped += OnJumped;
        controller.Dashed += OnDashed;
        controller.BoostStarted += OnBoost;
        controller.Landed += OnLanded;
        if (thrower != null) thrower.RiceThrown += OnRiceThrown;
        if (health != null) { health.HeartsChanged += OnHeartsChanged; health.Respawned += OnRespawned; }
        RiceProjectile.Hit += OnRiceHit;
    }

    void OnDisable()
    {
        controller.Jumped -= OnJumped;
        controller.Dashed -= OnDashed;
        controller.BoostStarted -= OnBoost;
        controller.Landed -= OnLanded;
        if (thrower != null) thrower.RiceThrown -= OnRiceThrown;
        if (health != null) { health.HeartsChanged -= OnHeartsChanged; health.Respawned -= OnRespawned; }
        RiceProjectile.Hit -= OnRiceHit;
    }

    void Start()
    {
        if (health != null) lastHearts = health.Hearts;
        if (FeedbackPlayer.Instance != null && Settings != null)
            rollSource = FeedbackPlayer.Instance.CreateLoop(Settings.roll, transform);
    }

    void Update()
    {
        if (rollSource == null || Settings == null) return;
        // Yuvarlanma sesi yalnızca yerdeyken; oyun duraklatılınca (timeScale 0) susar.
        float speed01 = controller.IsGrounded && !RollMuted && Time.timeScale > 0f ? controller.Speed / Settings.roll.fullSpeed : 0f;
        FeedbackPlayer.Instance.UpdateLoop(rollSource, Settings.roll, speed01);
    }

    Vector3 Feet => transform.position + Vector3.down * 0.45f;

    void OnJumped() => Play(s => s.jump, Feet);
    void OnDashed() => Play(s => s.dash, transform.position);
    void OnBoost() => Play(s => s.boost, transform.position);
    void OnRiceThrown() => Play(s => s.riceThrow, transform.position);
    // Canlıya isabet tam, yüzeye yapışma yarım şiddetle.
    void OnRiceHit(Vector3 point, bool hitTarget)
    {
        FeedbackSettings s = Settings;
        if (s != null) FeedbackPlayer.Play(s.riceHit, point, hitTarget ? 1f : 0.5f);
    }
    void OnRespawned() => Play(s => s.respawn, transform.position);

    void OnLanded(float fallSpeed)
    {
        FeedbackSettings s = Settings;
        if (s == null || fallSpeed < s.landMinSpeed) return;
        float strength = Mathf.InverseLerp(s.landMinSpeed * 0.5f, s.landFullSpeed, fallSpeed);
        FeedbackPlayer.Play(s.land, Feet, strength);
    }

    void OnHeartsChanged(int hearts)
    {
        if (lastHearts >= 0 && hearts < lastHearts) Play(s => s.damage, transform.position);
        lastHearts = hearts;
    }

    static void Play(System.Func<FeedbackSettings, FeedbackCue> pick, Vector3 position)
    {
        FeedbackSettings s = Settings;
        if (s != null) FeedbackPlayer.Play(pick(s), position);
    }
}
