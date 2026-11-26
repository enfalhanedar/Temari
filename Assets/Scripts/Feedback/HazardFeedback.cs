using UnityEngine;

/// <summary>
/// Engel ve düşmanların sesleri ve efektleri. Hangi script'i bulursa onun olaylarını dinler; böylece
/// tek bileşen chopstick, wasabi ve karides prefab'larında çalışır (Temari > Setup Feedback ekler):
/// - SpinningChopsticks: savurma (şiddete göre ses ve kıvılcım, Temari'nin yanında).
/// - WasabiBrain / WasabiHazard: fark etme, takibe başlama, Temari'ye çarpma.
/// - FleeingShrimp: zıplama ve yere iniş.
/// </summary>
public class HazardFeedback : MonoBehaviour
{
    SpinningChopsticks chopsticks;
    WasabiBrain wasabiBrain;
    WasabiHazard wasabiHazard;
    FleeingShrimp shrimp;
    Transform temari;

    static FeedbackSettings Settings => FeedbackPlayer.Instance != null ? FeedbackPlayer.Instance.Settings : null;

    void Awake()
    {
        chopsticks = GetComponent<SpinningChopsticks>();
        wasabiBrain = GetComponent<WasabiBrain>();
        wasabiHazard = GetComponent<WasabiHazard>();
        shrimp = GetComponent<FleeingShrimp>();
    }

    void Start()
    {
        TemariController t = FindObjectOfType<TemariController>();
        if (t != null) temari = t.transform;
    }

    void OnEnable()
    {
        if (chopsticks != null) chopsticks.TemariLaunched += OnChopstickLaunch;
        if (wasabiBrain != null) wasabiBrain.StateChanged += OnWasabiState;
        if (wasabiHazard != null) wasabiHazard.TemariHit += OnWasabiHit;
        if (shrimp != null) { shrimp.Hopped += OnShrimpHop; shrimp.Landed += OnShrimpLand; }
    }

    void OnDisable()
    {
        if (chopsticks != null) chopsticks.TemariLaunched -= OnChopstickLaunch;
        if (wasabiBrain != null) wasabiBrain.StateChanged -= OnWasabiState;
        if (wasabiHazard != null) wasabiHazard.TemariHit -= OnWasabiHit;
        if (shrimp != null) { shrimp.Hopped -= OnShrimpHop; shrimp.Landed -= OnShrimpLand; }
    }

    /// <summary>Çarpışmanın olduğu yer: Temari'nin bu objeye bakan yüzü.</summary>
    Vector3 ContactPoint()
    {
        if (temari == null) return transform.position;
        Vector3 toThis = transform.position - temari.position; toThis.y = 0f;
        return temari.position + (toThis.sqrMagnitude > 0.0001f ? toThis.normalized * 0.5f : Vector3.zero);
    }

    void OnChopstickLaunch(float extraSpeed)
    {
        FeedbackSettings s = Settings;
        if (s == null) return;
        // Şiddet: eklenen hız / en büyük ek hız. Hafif temaslar da duyulsun diye alt sınır var.
        float max = chopsticks.Settings != null ? chopsticks.Settings.chopstickMaxExtraSpeed : 9f;
        float strength = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(extraSpeed / Mathf.Max(0.1f, max)));
        FeedbackPlayer.Play(s.chopstickHit, ContactPoint(), strength);
    }

    void OnWasabiState(WasabiState state)
    {
        FeedbackSettings s = Settings;
        if (s == null) return;
        if (state == WasabiState.Notice) FeedbackPlayer.Play(s.wasabiNotice, transform.position);
        else if (state == WasabiState.Chase) FeedbackPlayer.Play(s.wasabiChase, transform.position);
    }

    void OnWasabiHit()
    {
        FeedbackSettings s = Settings;
        if (s != null) FeedbackPlayer.Play(s.wasabiHit, ContactPoint());
    }

    void OnShrimpHop()
    {
        FeedbackSettings s = Settings;
        if (s != null) FeedbackPlayer.Play(s.shrimpHop, transform.position);
    }

    void OnShrimpLand()
    {
        FeedbackSettings s = Settings;
        if (s != null) FeedbackPlayer.Play(s.shrimpLand, transform.position);
    }
}
