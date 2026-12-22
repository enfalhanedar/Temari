using System;
using UnityEngine;

/// <summary>
/// Zıplatan mochi. Top üstüne değince ezilir, oyuncuyu yukarı fırlatır, jöle gibi titreyerek toparlanır.
/// - Fizik: collider sabit kalır (FBX'teki _COL); fırlatma TemariController.Knockback ile, yatay hız büyük ölçüde korunur.
///   Space basılı tutulursa daha yükseğe çıkar.
/// - Görsel: ezilme 'visual' objesine uygulanır; pivot tabandadır (Blender), mochi yerinden kopmaz.
///   Sönümlü yay hafifçe öbür yöne geçer: ezilme (squash) ardından uzama (stretch) ile jöle gibi toparlanır.
///   Temas noktasından beyaz un bulutu çıkar (flourPuff; ayarları PropSettings'te, parçacık Inspector'da).
/// Kurulum: Temari > Kitchen > Build Level, adı GP_Mochi_ ile başlayan collider objelerine ekler.
/// Ses ve efekt Bounced olayını dinler.
/// </summary>
[RequireComponent(typeof(Collider))]
public class MochiBounce : MonoBehaviour
{
    [SerializeField] PropSettings settings;
    [Tooltip("Ezilen görsel (taban pivotlu). Boşsa bu obje.")]
    [SerializeField] Transform visual;
    [Tooltip("Sekmede temas noktasından çıkan un bulutu (isteğe bağlı). Emisyonu kapalı; script Emit ile tetikler.")]
    [SerializeField] ParticleSystem flourPuff;

    /// <summary>Top fırlatıldığında; değer, çıkış hızı (m/s).</summary>
    public event Action<float> Bounced;

    /// <summary>
    /// İsteğe bağlı kanca (SE417 arenası, ArenaMochiSizeTier): zıplama yüksekliği çarpanı. Varsayılan 1;
    /// kimse ayarlamazsa davranış değişmez (Level01).
    /// </summary>
    public float HeightScale { get; set; } = 1f;

    /// <summary>Ezilen görsel (salt okunur; boyut ölçümü için).</summary>
    public Transform Visual => visual != null ? visual : transform;

    Collider col;
    Vector3 baseScale;
    float squash, squashVelocity;   // 0 = normal, + = basık
    float cooldown;

    void Awake()
    {
        col = GetComponent<Collider>();
        if (visual == null) visual = transform;
        baseScale = visual.localScale;
        if (settings == null) Debug.LogError("MochiBounce: Settings alanı boş.", this);
    }

    void OnCollisionEnter(Collision c) => TryBounce(c);
    void OnCollisionStay(Collision c) => TryBounce(c);

    void TryBounce(Collision c)
    {
        if (settings == null || cooldown > 0f || c.rigidbody == null) return;
        var temari = c.rigidbody.GetComponent<TemariController>();
        if (temari == null) return;
        // Yalnızca üstten: topun merkezi mochi'nin üst yüzeyinin üstünde olmalı (yandan çarpınca sekmez).
        if (temari.transform.position.y < col.bounds.max.y + 0.15f) return;

        float height = (TemariInput.JumpHeld ? settings.mochiHeldBounceHeight : settings.mochiBounceHeight) * HeightScale;
        // Yükseliş yerçekimi çarpanı varsa (SE417 arenası) hız ona göre artar; tepe yüksekliği aynı kalır.
        float up = temari.LaunchSpeedFor(height);
        Vector3 v = temari.CurrentVelocity;
        v = new Vector3(v.x * settings.mochiKeepHorizontal, up, v.z * settings.mochiKeepHorizontal);
        temari.Knockback(v, true);

        // Ezilme: düşüş hızı arttıkça biraz daha basık.
        float impact = Mathf.Clamp01(-temari.PreStepVelocity.y / 8f);
        squash = settings.mochiSquash * Mathf.Lerp(0.6f, 1f, impact);
        squashVelocity = 0f;
        cooldown = settings.mochiCooldown;

        // Un bulutu: topun değdiği yerde, mochi'nin üst yüzeyinde.
        if (flourPuff != null && settings.mochiPuffCount > 0)
        {
            Vector3 p = temari.transform.position;
            flourPuff.transform.position = new Vector3(p.x, col.bounds.max.y, p.z);
            flourPuff.Emit(Mathf.Max(1, Mathf.RoundToInt(settings.mochiPuffCount * Mathf.Lerp(0.5f, 1f, impact))));
        }
        Bounced?.Invoke(up);
    }

    void Update()
    {
        if (settings == null) return;
        float dt = Time.deltaTime;      // oyun duraklayınca durur
        if (cooldown > 0f) cooldown -= dt;
        if (Mathf.Abs(squash) < 1e-4f && Mathf.Abs(squashVelocity) < 1e-4f) return;

        // Sönümlü yay: basıklık sıfıra döner, hafifçe öbür yöne geçip titrer.
        float accel = -settings.mochiStiffness * squash - settings.mochiDamping * squashVelocity;
        squashVelocity += accel * dt;
        squash += squashVelocity * dt;
        float widen = 1f + squash * settings.mochiWiden;
        visual.localScale = Vector3.Scale(baseScale, new Vector3(widen, 1f - squash, widen));
    }

    void OnDisable()
    {
        if (visual != null) visual.localScale = baseScale;
        squash = squashVelocity = 0f;
    }
}
