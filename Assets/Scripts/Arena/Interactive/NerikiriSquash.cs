using UnityEngine;

/// <summary>
/// SE417 arenası: yumuşak platform. Top üstüne inince görsel hafifçe basılır, yumuşak bir yayla toparlanır.
/// Profiller: Nerikiri çiçekleri ve lotus platformları/yaprakları (değerler ArenaInteractivePropSettings'te).
/// Yalnız görseldir: collider, zıplama ve hareket değişmez; MochiBounce gibi fırlatma yoktur.
/// Platformun collider objesine eklenir (Temari > SE417 > Interactive > Setup); visuals aynı objenin LOD gövdeleridir
/// (pivot tabanda). Görseller Batching Static olmamalıdır (kurulum aracı kaldırır).
/// </summary>
[RequireComponent(typeof(Collider))]
public class NerikiriSquash : MonoBehaviour
{
    public enum Profile { Nerikiri, Lotus }

    [SerializeField] ArenaInteractivePropSettings settings;
    [SerializeField] Profile profile = Profile.Nerikiri;
    [Tooltip("Basılan görseller (aynı objenin LOD gövdeleri).")]
    [SerializeField] Transform[] visuals;

    Vector3[] baseScales;
    float squash, squashVelocity;
    float contactTimer;

    bool Lotus => profile == Profile.Lotus;
    float RestSquash => Lotus ? settings.lotusRestSquash : settings.nerikiriRestSquash;
    float LandSquash => Lotus ? settings.lotusLandSquash : settings.nerikiriLandSquash;
    float ImpactSpeed => Lotus ? settings.lotusImpactSpeed : settings.nerikiriImpactSpeed;
    float Widen => Lotus ? settings.lotusWiden : settings.nerikiriWiden;
    float Stiffness => Lotus ? settings.lotusStiffness : settings.nerikiriStiffness;
    float Damping => Lotus ? settings.lotusDamping : settings.nerikiriDamping;

    void Awake()
    {
        if (visuals == null) visuals = new Transform[0];
        baseScales = new Vector3[visuals.Length];
        for (int i = 0; i < visuals.Length; i++) if (visuals[i] != null) baseScales[i] = visuals[i].localScale;
        enabled = false;   // yalnız temas ve toparlanma sırasında çalışır
    }

    void OnCollisionEnter(Collision c)
    {
        if (!OnTop(c, out TemariController temari)) return;
        float impact = Mathf.Clamp01(-temari.PreStepVelocity.y / ImpactSpeed);
        // İniş: yay, düşüş hızıyla orantılı bir basılma hızıyla tetiklenir.
        squashVelocity += LandSquash * Mathf.Lerp(0.25f, 1f, impact) * Mathf.Sqrt(Stiffness);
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
        float target = contactTimer > 0f ? RestSquash : 0f;
        float accel = -Stiffness * (squash - target) - Damping * squashVelocity;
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
        float widen = 1f + squash * Widen;
        var k = new Vector3(widen, 1f - squash, widen);
        for (int i = 0; i < visuals.Length; i++)
            if (visuals[i] != null) visuals[i].localScale = Vector3.Scale(baseScales[i], k);
    }
}
