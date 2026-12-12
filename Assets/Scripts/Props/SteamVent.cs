using System;
using UnityEngine;

/// <summary>
/// Seiro (bambu buhar sepeti) buharı: sütunun içindeki topu kademeli olarak yukarı taşır.
/// - Kuvvet ani değildir: girişte steamRampTime boyunca artar, dikey hız steamMaxRiseSpeed'e yumuşakça yaklaşır.
///   Sütunun üst kısmında (steamTopFade) kaldırma zayıflar; top orada süzülerek dengede kalır, fırlamaz.
/// - Havada kontrol topta kalır (TemariController'ın hava kontrolü). Buhar yatay hızı biraz söndürür ki top savrulmasın.
/// - Akış (drift) verilen sütun, topu üst kısımda o yöne taşır: son sepet topu ana rotaya bırakır.
/// - Ayarlar: ortak değerler PropSettings'te (Buhar başlıkları), her sepete özel olanlar burada (Inspector).
/// Kurulum: Temari > Kitchen > Build Level, Blender'daki STEAM_Vent_ işaretlerinde kurar. Taban = sepetin üstü (bu obje).
/// Ses ve efekt Entered/Exited olaylarını dinler.
/// </summary>
public class SteamVent : MonoBehaviour
{
    [SerializeField] PropSettings settings;

    [Header("Bu sepet")]
    [Tooltip("Sütunun yüksekliği (m), tabandan (sepetin üstü). Top bu yüksekliğin ~%80-85'inde süzülür.")]
    [Min(0.5f)] [SerializeField] float height = 3f;
    [Tooltip("Genişlik çarpanı: yarıçap = PropSettings.steamRadius x bu.")]
    [Range(0.2f, 3f)] [SerializeField] float widthMultiplier = 1f;
    [Tooltip("Kuvvet çarpanı: kaldırma ivmesi = PropSettings.steamLiftAcceleration x bu.")]
    [Range(0f, 3f)] [SerializeField] float forceMultiplier = 1f;
    [Tooltip("En yüksek yükselme hızı çarpanı: PropSettings.steamMaxRiseSpeed x bu.")]
    [Range(0.1f, 3f)] [SerializeField] float riseSpeedMultiplier = 1f;
    [Tooltip("Tabanın altında da etkili olan pay (m): sepetin yanına yuvarlanan top yan duvar boyunca yükselir.")]
    [Min(0f)] [SerializeField] float slackBelow = 1f;
    [Tooltip("Üst kısımdaki yatay akış (dünya uzayında, m/s). Sıfır = yalnızca yukarı. Son sepet topu ana rotaya taşır.")]
    [SerializeField] Vector3 drift = Vector3.zero;
    [Tooltip("Görsel buhar (isteğe bağlı). Yükseklik, genişlik ve hıza göre bu script ayarlar.")]
    [SerializeField] ParticleSystem steam;

    /// <summary>Top sütuna girince / çıkınca.</summary>
    public event Action Entered;
    public event Action Exited;

    public float Height => height;
    public float Radius => (settings != null ? settings.steamRadius : 2f) * widthMultiplier;
    public bool PlayerInside { get; private set; }
    /// <summary>Top herhangi bir buhar sütununun içinde mi? (TemariController zemine tutunmayı buharda kapatır.)</summary>
    public static bool AnyPlayerInside
    {
        get
        {
            foreach (SteamVent v in active) if (v.PlayerInside) return true;
            return false;
        }
    }

    TemariController player;
    Rigidbody body;
    float ramp;             // 0..1: girişten sonra kuvvetin tam güce çıkışı

    // Yan yana sütunlar üst üste bindiğinde kuvvet paylaştırılır (iki sütunun arası iki kat kaldırmaz).
    static readonly System.Collections.Generic.List<SteamVent> active = new System.Collections.Generic.List<SteamVent>();

    void OnEnable() => active.Add(this);
    void OnDisable() { active.Remove(this); ramp = 0f; PlayerInside = false; }

    void Awake()
    {
        if (settings == null) Debug.LogError("SteamVent: Settings alanı boş (PropSettings).", this);
        ApplyVisual();
    }

    /// <summary>Bu noktada sütunun etkisi (0..1): yatayda çekirdekte 1, kenara doğru söner; sütunun dışında 0.</summary>
    public float WeightAt(Vector3 position)
    {
        if (settings == null) return 0f;
        Vector3 local = position - transform.position;
        float radius = Radius;
        float r = new Vector2(local.x, local.z).magnitude;
        if (local.y <= -slackBelow || local.y >= height || r >= radius) return 0f;
        return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(radius * settings.steamCoreFraction, radius, r));
    }

    void Start()
    {
        player = FindObjectOfType<TemariController>();
        if (player != null) body = player.GetComponent<Rigidbody>();
    }

    void OnValidate() => ApplyVisual();

    void FixedUpdate()
    {
        if (settings == null || body == null) return;
        float dt = Time.fixedDeltaTime;
        Vector3 local = body.position - transform.position;
        float h = local.y;
        Vector3 offset = new Vector3(local.x, 0f, local.z);
        float r = offset.magnitude;
        float radius = Radius;

        bool inside = h > -slackBelow && h < height && r < radius;
        if (inside != PlayerInside)
        {
            PlayerInside = inside;
            if (inside) Entered?.Invoke(); else Exited?.Invoke();
        }
        if (!inside) { ramp = 0f; return; }

        float rampTime = Mathf.Max(0.01f, settings.steamRampTime);
        ramp = Mathf.Min(1f, ramp + dt / rampTime);
        float radial = WeightAt(body.position);
        float total = 0f;
        foreach (SteamVent other in active) total += other.WeightAt(body.position);
        float share = total > 1f ? radial / total : radial;      // çakışan sütunlarda toplam etki en fazla bir sütun kadar
        float w = share * Mathf.SmoothStep(0f, 1f, ramp);
        if (w <= 0f) return;

        // Dikey: yerçekimini karşılayan pay + hedef hıza yaklaşma. Üstte ikisi de söner: top orada süzülür.
        float fadeStart = height * (1f - settings.steamTopFade);
        float top = h <= fadeStart ? 1f : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fadeStart, height, h));
        float g = Mathf.Abs(Physics.gravity.y);
        Vector3 v = body.velocity;
        float targetVy = settings.steamMaxRiseSpeed * riseSpeedMultiplier * top;
        float ay = (g * top + (targetVy - v.y) * settings.steamResponse) * w;
        float cap = settings.steamLiftAcceleration * forceMultiplier;
        ay = Mathf.Clamp(ay, -cap, cap);

        // Yatay: hafif sönüm (akış hızına göre), akış ve ortaya çekme.
        float driftWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.75f, h / height));
        Vector3 driftVel = new Vector3(drift.x, 0f, drift.z);
        Vector3 vh = new Vector3(v.x, 0f, v.z);
        Vector3 a = -(vh - driftVel * driftWeight) * settings.steamHorizontalDrag * w;
        if (driftVel.sqrMagnitude > 1e-4f)
        {
            Vector3 dir = driftVel.normalized;
            if (Vector3.Dot(vh, dir) < driftVel.magnitude) a += dir * settings.steamDriftAcceleration * driftWeight * w;
        }
        else if (player.MoveIntent.sqrMagnitude < 0.01f && r > 0.05f)
        {
            a -= offset / radius * settings.steamCentering * w;
        }
        a.y = ay;
        body.AddForce(a, ForceMode.Acceleration);
    }

    /// <summary>Görsel buharı sütunun boyuna göre ayarlar (değerler PropSettings'te).</summary>
    void ApplyVisual()
    {
        if (steam == null || settings == null) return;
        float radius = Radius;
        float speed = Mathf.Max(0.5f, settings.steamMaxRiseSpeed * riseSpeedMultiplier * 0.75f);
        var main = steam.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.75f, speed * 1.1f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(height / speed * 0.9f, height / speed * 1.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(settings.steamParticleSize.x * widthMultiplier, settings.steamParticleSize.y * widthMultiplier);
        main.startColor = settings.steamParticleColor;
        main.maxParticles = 160;
        var emission = steam.emission;
        emission.rateOverTime = settings.steamParticleRate * Mathf.Max(0.5f, radius / 2f);
        var shape = steam.shape;
        shape.radius = radius * 0.5f;
    }

    void OnDrawGizmosSelected()
    {
        float radius = settings != null ? Radius : 2f * widthMultiplier;
        Gizmos.color = new Color(1f, 1f, 1f, 0.6f);
        Vector3 p = transform.position;
        for (int k = 0; k < 3; k++)
        {
            float y = k == 0 ? -slackBelow : k == 1 ? height * (1f - (settings != null ? settings.steamTopFade : 0.35f)) : height;
            Vector3 prev = p + new Vector3(radius, y, 0f);
            for (int i = 1; i <= 32; i++)
            {
                float a = i / 32f * Mathf.PI * 2f;
                Vector3 q = p + new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                Gizmos.DrawLine(prev, q);
                prev = q;
            }
        }
        if (drift.sqrMagnitude > 1e-4f) Gizmos.DrawLine(p + Vector3.up * height * 0.8f, p + Vector3.up * height * 0.8f + drift);
    }
}
