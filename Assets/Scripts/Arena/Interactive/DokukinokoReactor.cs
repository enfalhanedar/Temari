using UnityEngine;

/// <summary>
/// SE417 arenası: Dokukinoko mantar kümesinin ilk fiziksel etkileşim sürümü (yalnız görsel).
/// - Top yaklaşınca küme toptan uzağa eğilir, üstünden geçince ezilir, hızlı çarpmada geçici olarak devrilir
///   ve yaylanarak ilk şekline ve konumuna döner. Küçük mor spor bulutu çıkar (tek, havuzlu parçacık sistemi).
/// - Algılama yalnız tetikleyicidir (Ignore Raycast katmanında küre); katı collider, kuvvet ya da hasar yoktur.
/// - Zehir isteğe bağlıdır: settings.poisonEffect atanmışsa temas GameplayEffect uygular (bkz. Poison). Boşsa yalnız görsel.
/// - Bileşen kümenin altındaki "DK_Interact" çocuğundadır; eğilme pivotu küme kökü (taban), görseller LOD gövdeleridir.
///   Görseller Batching Static olmamalıdır (kurulum aracı: Temari > SE417 > Interactive > Setup).
/// - Yalnız top tetikleyicideyken ya da toparlanırken çalışır.
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class DokukinokoReactor : MonoBehaviour
{
    [SerializeField] ArenaInteractivePropSettings settings;
    [Tooltip("Eğilme ve ezilme pivotu (küme kökü, tabanda).")]
    [SerializeField] Transform pivot;
    [Tooltip("Eğilen görseller (kümenin LOD gövdeleri; pivotları kökle aynı).")]
    [SerializeField] Transform[] visuals;

    Quaternion[] baseRotations;
    Vector3[] baseScales;
    float footRadius, height;

    TemariController temari;
    Rigidbody ballBody;
    float ballRadius;

    Vector2 bend, bendVelocity;      // dünya yatayında eğilme (yön × derece)
    float squash, squashVelocity;
    float toppleTimer;
    Vector2 toppleDirection;
    float sporeCooldown;
    bool squashBurstDone;

    void Awake()
    {
        if (pivot == null) pivot = transform.parent;
        if (visuals == null) visuals = new Transform[0];
        baseRotations = new Quaternion[visuals.Length];
        baseScales = new Vector3[visuals.Length];
        Bounds b = new Bounds(pivot.position, Vector3.zero);
        bool has = false;
        for (int i = 0; i < visuals.Length; i++)
        {
            if (visuals[i] == null) continue;
            baseRotations[i] = visuals[i].localRotation;
            baseScales[i] = visuals[i].localScale;
            if (!has && visuals[i].TryGetComponent(out Renderer r)) { b = r.bounds; has = true; }
        }
        footRadius = Mathf.Max(0.1f, Mathf.Max(b.extents.x, b.extents.z));
        height = Mathf.Max(0.1f, b.max.y - pivot.position.y);
        enabled = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (settings == null || other.attachedRigidbody == null) return;
        var t = other.attachedRigidbody.GetComponent<TemariController>();
        if (t == null) return;
        temari = t;
        ballBody = other.attachedRigidbody;
        ballRadius = other is SphereCollider s ? s.radius * MaxScale(s.transform) : 0.6f;
        squashBurstDone = false;
        enabled = true;

        Vector3 v = ballBody.velocity;
        var hv = new Vector2(v.x, v.z);
        float impact = hv.magnitude + Mathf.Max(0f, -v.y) * 0.5f;
        if (impact >= settings.mushroomToppleSpeed)
        {
            toppleDirection = hv.sqrMagnitude > 1e-4f ? hv.normalized : AwayFromBall();
            toppleTimer = settings.mushroomToppleHold;
            Spores(settings.sporesOnTopple, true);
        }
        else Spores(settings.sporesOnTouch, false);
        // Zehir burada değil, Update'te gerçek temasla uygulanır (algılama küresi temastan ~0,8 m geniştir).
    }

    /// <summary>Top kümeye gerçekten değiyor mu: taban yarıçapı + top yarıçapı içinde ve kümenin yüksekliği boyunca.</summary>
    bool TouchingCluster()
    {
        if (temari == null) return false;
        float pad = settings.poisonContactPadding;
        Vector3 p = temari.transform.position;
        Vector3 d = p - pivot.position;
        d.y = 0f;
        if (d.magnitude > footRadius + ballRadius + pad) return false;
        float baseY = pivot.position.y;
        return p.y - ballRadius <= baseY + height + pad && p.y + ballRadius >= baseY - pad;
    }

    // Zehir: tüm kümeler tek ortak kaydı (source = null) ve tek zamanlayıcıyı paylaşır. Girişte efekt yoksa hemen uygulanır;
    // içeride en fazla poisonRefreshInterval'da bir yenilenir. Yığılma kuralı tanımdadır (Refresh: süre baştan başlar).
    static float lastPoisonTime = -1000f;

    void Poison()
    {
        if (settings.poisonEffect == null) return;
        var effects = GameplayEffectController.Player;
        if (effects == null) return;
        bool active = effects.Has(settings.poisonEffect);
        if (active && Time.time - lastPoisonTime < settings.poisonRefreshInterval) return;
        lastPoisonTime = Time.time;
        // Challenge zorluğu şiddeti verebilir (preset.poisonMagnitude ≥ 0); yığılma kuralı ve kalpsiz tasarım aynı kalır.
        float magnitude = settings.poisonMagnitude;
        ChallengeManager challenge = ChallengeManager.Instance;
        if (challenge != null && challenge.Preset != null && challenge.Preset.poisonMagnitude >= 0f)
            magnitude = challenge.Preset.poisonMagnitude;
        effects.Apply(settings.poisonEffect, null, magnitude);
    }

    void OnTriggerExit(Collider other)
    {
        if (ballBody != null && other.attachedRigidbody == ballBody) { temari = null; ballBody = null; }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);   // oyun duraklayınca durur
        if (dt <= 0f || settings == null) return;
        if (sporeCooldown > 0f) sporeCooldown -= dt;
        if (TouchingCluster())
        {
            Poison();
            if (settings.muffleHearing) ArenaHearingMuffle.Trigger(settings);
        }

        Vector2 targetBend = Vector2.zero;
        float targetSquash = 0f;
        float stiffness = settings.mushroomBendStiffness;

        if (toppleTimer > 0f)
        {
            toppleTimer -= dt;
            targetBend = toppleDirection * settings.mushroomToppleAngle;
            stiffness = settings.mushroomToppleStiffness;
        }
        else if (temari != null)
        {
            Vector3 d = pivot.position - temari.transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            float reach = footRadius + ballRadius + settings.mushroomSensePadding;
            float proximity = 1f - Mathf.Clamp01(dist / reach);
            Vector3 v = ballBody.velocity;
            float speed = new Vector2(v.x, v.z).magnitude;
            Vector2 away = dist > 1e-3f ? new Vector2(d.x, d.z) / dist : AwayFromBall();
            targetBend = away * settings.mushroomBendAngle * proximity * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(speed / settings.mushroomBendSpeed));

            // Ezilme: top kümenin üstündeyken, tabanı mantar tepesinin altına indikçe.
            float over = 1f - Mathf.Clamp01(dist / (footRadius + ballRadius * 0.5f));
            float top = pivot.position.y + height;
            float ballBottom = temari.transform.position.y - ballRadius;
            if (over > 0f && ballBottom < top)
            {
                targetSquash = settings.mushroomSquash * over * Mathf.Clamp01((top - ballBottom) / height + 0.25f);
                if (!squashBurstDone && targetSquash > 0.3f * settings.mushroomSquash)
                {
                    squashBurstDone = true;
                    Spores(settings.sporesOnSquash, false);
                }
            }
        }

        // Yaylar: eğilme (2B) ve ezilme.
        Vector2 bendAccel = -stiffness * (bend - targetBend) - settings.mushroomBendDamping * bendVelocity;
        bendVelocity += bendAccel * dt;
        bend += bendVelocity * dt;
        float squashAccel = -settings.mushroomSquashStiffness * (squash - targetSquash) - settings.mushroomSquashDamping * squashVelocity;
        squashVelocity += squashAccel * dt;
        squash = Mathf.Clamp(squash + squashVelocity * dt, -0.15f, 0.85f);

        if (temari == null && toppleTimer <= 0f && bend.sqrMagnitude < 0.01f && bendVelocity.sqrMagnitude < 0.04f
            && Mathf.Abs(squash) < 1e-3f && Mathf.Abs(squashVelocity) < 1e-2f)
        {
            bend = bendVelocity = Vector2.zero;
            squash = squashVelocity = 0f;
            Apply();
            enabled = false;
            return;
        }
        Apply();
    }

    void Apply()
    {
        float angle = bend.magnitude;
        Quaternion tilt = Quaternion.identity;
        if (angle > 1e-3f)
        {
            Vector3 dir = new Vector3(bend.x, 0f, bend.y) / angle;
            Vector3 axisWorld = Vector3.Cross(Vector3.up, dir);
            Vector3 axisLocal = Quaternion.Inverse(pivot.rotation) * axisWorld;
            tilt = Quaternion.AngleAxis(angle, axisLocal);
        }
        float widen = 1f + Mathf.Max(0f, squash) * settings.mushroomWiden;
        var k = new Vector3(widen, 1f - squash, widen);
        for (int i = 0; i < visuals.Length; i++)
        {
            if (visuals[i] == null) continue;
            visuals[i].localRotation = tilt * baseRotations[i];
            visuals[i].localScale = Vector3.Scale(baseScales[i], k);
        }
    }

    Vector2 AwayFromBall()
    {
        if (temari == null) return Vector2.right;
        Vector3 d = pivot.position - temari.transform.position;
        var v = new Vector2(d.x, d.z);
        return v.sqrMagnitude > 1e-6f ? v.normalized : Vector2.right;
    }

    void Spores(int count, bool force)
    {
        if (count <= 0 || (!force && sporeCooldown > 0f)) return;
        sporeCooldown = settings.sporeCooldown;
        DokukinokoSpores.Emit(settings, pivot.position + Vector3.up * height * 0.8f, count, footRadius);
    }

    static float MaxScale(Transform t)
    {
        Vector3 s = t.lossyScale;
        return Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
    }
}

/// <summary>Tüm Dokukinoko kümelerinin paylaştığı tek parçacık sistemi (havuz). Oyun başında ilk sporla oluşturulur.</summary>
public static class DokukinokoSpores
{
    static ParticleSystem system;

    public static void Emit(ArenaInteractivePropSettings settings, Vector3 position, int count, float radius)
    {
        if (system == null) system = Create(settings);
        var shape = system.shape;
        shape.radius = Mathf.Clamp(radius * 0.6f, 0.1f, 1.2f);
        var p = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true };
        system.Emit(p, count);
    }

    static ParticleSystem Create(ArenaInteractivePropSettings settings)
    {
        var go = new GameObject("Dokukinoko_SporePool");
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;      // emisyon kapalı; yalnız Emit ile doğar, sistem hep simüle eder
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = settings.sporeMaxParticles;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
        main.startColor = settings.sporeColor;
        main.gravityModifier = -0.04f;    // hafifçe süzülür

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 1.2f;
        limit.dampen = 0.15f;

        var color = ps.colorOverLifetime;
        color.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
        color.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.3f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = settings.sporeMaterial != null
            ? settings.sporeMaterial
            : new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended"));
        ps.Play();
        return ps;
    }
}
