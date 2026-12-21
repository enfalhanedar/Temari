using UnityEngine;

/// <summary>
/// SE417 arenası: Nerikiri çiçeği top üstüne inince hafifçe basılır, yumuşak bir yayla toparlanır.
/// Yalnız görseldir: collider, zıplama ve hareket değişmez; MochiBounce gibi fırlatma yoktur.
/// Çiçeğin collider objesine eklenir (Temari > SE417 > Interactive > Setup); visuals aynı çiçeğin LOD gövdeleridir
/// (pivot tabanda). Görseller Batching Static olmamalıdır (kurulum aracı kaldırır).
/// </summary>
[RequireComponent(typeof(Collider))]
public class NerikiriSquash : MonoBehaviour
{
    [SerializeField] ArenaInteractivePropSettings settings;
    [Tooltip("Basılan görseller (aynı çiçeğin LOD gövdeleri).")]
    [SerializeField] Transform[] visuals;

    Vector3[] baseScales;
    float squash, squashVelocity;
    float contactTimer;
    Collider col;

    void Awake()
    {
        col = GetComponent<Collider>();
        if (visuals == null) visuals = new Transform[0];
        baseScales = new Vector3[visuals.Length];
        for (int i = 0; i < visuals.Length; i++) if (visuals[i] != null) baseScales[i] = visuals[i].localScale;
        enabled = false;   // yalnız temas ve toparlanma sırasında çalışır
    }

    void OnCollisionEnter(Collision c)
    {
        if (!OnTop(c, out TemariController temari)) return;
        float impact = Mathf.Clamp01(-temari.PreStepVelocity.y / settings.nerikiriImpactSpeed);
        // İniş: yay, düşüş hızıyla orantılı bir basılma hızıyla tetiklenir.
        squashVelocity += settings.nerikiriLandSquash * Mathf.Lerp(0.25f, 1f, impact) * Mathf.Sqrt(settings.nerikiriStiffness);
        contactTimer = 0.15f;
        enabled = true;
    }

    void OnCollisionStay(Collision c)
    {
        if (!OnTop(c, out _)) return;
        contactTimer = 0.15f;
        enabled = true;
    }

    bool OnTop(Collision c, out TemariController temari)
    {
        temari = null;
        if (settings == null || c.rigidbody == null) return false;
        temari = c.rigidbody.GetComponent<TemariController>();
        if (temari == null) return false;
        // Üstten temas: topun merkezi temas noktasının belirgin biçimde üstünde.
        Vector3 p = temari.transform.position;
        for (int i = 0; i < c.contactCount; i++)
            if (p.y - c.GetContact(i).point.y > 0.3f) return true;
        return false;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);   // oyun duraklayınca durur
        if (dt <= 0f) return;
        contactTimer -= dt;
        float target = contactTimer > 0f ? settings.nerikiriRestSquash : 0f;
        float accel = -settings.nerikiriStiffness * (squash - target) - settings.nerikiriDamping * squashVelocity;
        squashVelocity += accel * dt;
        squash = Mathf.Clamp(squash + squashVelocity * dt, -0.12f, 0.35f);

        if (contactTimer <= 0f && Mathf.Abs(squash) < 1e-3f && Mathf.Abs(squashVelocity) < 1e-2f)
        {
            squash = squashVelocity = 0f;
            Apply();
            enabled = false;
            return;
        }
        Apply();
    }

    void Apply()
    {
        float widen = 1f + squash * settings.nerikiriWiden;
        var k = new Vector3(widen, 1f - squash, widen);
        for (int i = 0; i < visuals.Length; i++)
            if (visuals[i] != null) visuals[i].localScale = Vector3.Scale(baseScales[i], k);
    }
}
