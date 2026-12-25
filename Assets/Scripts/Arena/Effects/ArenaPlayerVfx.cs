using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SE417 arenası: topun görsel efektleri. ArenaPlayer oyun başında ekler; yalnız olayları dinler, oynanışa dokunmaz.
/// - Yere çarpma (TemariController.Landed): düşüş hızına göre pirinç taneleri saçılır.
/// - Dokukinoko zehri (GameplayEffectController): etkinken toptan mor kurukafalar ve duman çıkar, top hafif morarır.
/// - Hasar (TemariHealth.HeartsChanged): top kısa süre kızarır, kırmızı kızgınlık işareti belirir. Düşmede (Respawned) iptal edilir.
/// - Toplama (OrderManager / ChallengeManager): nadirlik renginde yıldız parıltıları, topla birlikte gider.
/// Parçacık sistemleri bir kez kurulur (havuz). Kızarma ve morarma Soft Cartoon shader'larının _DamageTint değeridir ve yalnız
/// MaterialPropertyBlock ile yazılır: materyaller, köşe renkleri (nehir/soya boyası) ve kafes değişmez.
/// </summary>
[DefaultExecutionOrder(200)]    // TemariCamera ve ChallengeR1Toppings.LateUpdate'ten sonra (o da property block yazar)
public class ArenaPlayerVfx : MonoBehaviour
{
    static readonly int DamageTintId = Shader.PropertyToID("_DamageTint");
    static readonly int TintColorId = Shader.PropertyToID("_TintColor");

    ArenaPlayerVfxSettings settings;
    TemariController controller;
    TemariHealth health;
    TemariRiverStain river;
    Rigidbody body;
    SphereCollider ball;
    GameplayEffectController effects;
    OrderManager order;
    ChallengeManager challenge;

    Transform root;
    ParticleSystem grains, skulls, smoke, stars;
    Mesh grainMesh;
    float skullDebt, smokeDebt;
    bool poisoned;

    int lastHearts = -1;
    float tintAge = -1f, angerAge = -1f;
    Transform anger;
    MeshRenderer angerRenderer;
    Mesh angerMesh;
    MaterialPropertyBlock block, angerBlock;
    readonly List<Renderer> tinted = new List<Renderer>();
    readonly List<bool> hadBlock = new List<bool>();
    bool recollect;

    public void Bind(ArenaPlayerVfxSettings s) => settings = s;

    /// <summary>Kızarmanın şu anki gücü (0: yok).</summary>
    public float DamageTintAmount { get; private set; }
    /// <summary>Zehir morarmasının şu anki gücü (0: yok).</summary>
    public float PoisonTintAmount { get; private set; }

    float Radius => ball != null ? ball.radius * transform.lossyScale.x : 0.6f;

    void Start()
    {
        if (settings == null) { enabled = false; return; }
        controller = GetComponent<TemariController>();
        health = GetComponent<TemariHealth>();
        body = GetComponent<Rigidbody>();
        ball = GetComponent<SphereCollider>();
        effects = GetComponent<GameplayEffectController>();
        order = OrderManager.Instance;
        challenge = ChallengeManager.Instance;
        block = new MaterialPropertyBlock();
        angerBlock = new MaterialPropertyBlock();
        BuildSystems();

        if (controller != null) controller.Landed += OnLanded;
        if (health != null)
        {
            lastHearts = health.Hearts;
            health.HeartsChanged += OnHearts;
            health.Respawned += OnRespawned;
        }
        if (order != null) { order.IngredientCollected += OnIngredient; order.IngredientRepeated += OnIngredient; }
        if (challenge != null) challenge.CollectibleCollected += OnCollectible;
    }

    void OnDestroy()
    {
        if (controller != null) controller.Landed -= OnLanded;
        if (health != null) { health.HeartsChanged -= OnHearts; health.Respawned -= OnRespawned; }
        if (order != null) { order.IngredientCollected -= OnIngredient; order.IngredientRepeated -= OnIngredient; }
        if (challenge != null) challenge.CollectibleCollected -= OnCollectible;
        if (root != null) Destroy(root.gameObject);
        if (grainMesh != null) Destroy(grainMesh);
        if (angerMesh != null) Destroy(angerMesh);
    }

    void LateUpdate()
    {
        if (root == null) return;
        root.position = transform.position;
        UpdatePoison(Time.deltaTime);
        // Son kalp gidince oyun donar (timeScale 0); kızarma sonuç ekranında takılı kalmasın.
        bool ended = GameManager.Instance != null && GameManager.Instance.State == GameState.Lost;
        float dt = ended ? Time.unscaledDeltaTime : Time.deltaTime;
        UpdateTint(dt);
        UpdateAnger(dt);
    }

    // ------------------------------------------------------------------ yere çarpma

    void OnLanded(float fallSpeed)
    {
        if (grains == null || fallSpeed < settings.grainMinFallSpeed) return;
        if (river == null) TryGetComponent(out river);      // ArenaPlayer.Start ekler
        if (river != null && river.InRiver) return;
        float t = Mathf.InverseLerp(settings.grainMinFallSpeed, settings.grainFullFallSpeed, fallSpeed);
        int count = Mathf.RoundToInt(Mathf.Lerp(settings.grainCount.x, settings.grainCount.y, t));
        float r = Radius, spin = Random.value * 360f;
        Vector3 feet = transform.position + Vector3.down * r * 0.8f;
        Vector3 carry = Horizontal(body) * 0.45f;
        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, spin + 360f * (i + Random.value * 0.7f) / count, 0f) * Vector3.forward;
            float length = Random.Range(settings.grainLength.x, settings.grainLength.y);
            float thick = length * settings.grainThickness;
            grains.Emit(new ParticleSystem.EmitParams
            {
                position = feet + dir * r * 0.75f,
                velocity = carry + dir * Mathf.Lerp(settings.grainOutSpeed.x, settings.grainOutSpeed.y, t) * Random.Range(0.45f, 1.1f)
                         + Vector3.up * Mathf.Lerp(settings.grainUpSpeed.x, settings.grainUpSpeed.y, t) * Random.Range(0.45f, 1.1f),
                startSize3D = new Vector3(thick, length, thick),
                rotation3D = new Vector3(Random.value, Random.value, Random.value) * 360f,
                angularVelocity3D = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 540f,
                startLifetime = Random.Range(settings.grainLifetime.x, settings.grainLifetime.y)
            }, 1);
        }
    }

    // ------------------------------------------------------------------ mantar zehri

    void UpdatePoison(float dt)
    {
        bool now = effects != null && settings.poisonEffect != null && effects.Has(settings.poisonEffect);
        if (now && !poisoned)
        {
            skullDebt = settings.skullBurst;
            smokeDebt = settings.smokeBurst;
        }
        poisoned = now;
        if (!now || dt <= 0f) return;
        skullDebt += settings.skullRate * dt;
        smokeDebt += settings.smokeRate * dt;
        for (; smokeDebt >= 1f; smokeDebt -= 1f) EmitPoison(smoke, settings.smokeSize, settings.smokeColor, 0.75f, 1f, 1.5f);
        for (; skullDebt >= 1f; skullDebt -= 1f) EmitPoison(skulls, settings.skullSize, Color.white, 0.6f, 1.1f, 1.6f);
    }

    // Topun içinde doğar; pirincin arkasında kaldığı için yüzeyden çıkıyormuş gibi görünür.
    void EmitPoison(ParticleSystem system, Vector2 size, Color color, float inside, float lifeMin, float lifeMax)
    {
        if (system == null) return;
        Vector3 offset = Random.insideUnitSphere * Radius * inside;
        offset.y = Mathf.Abs(offset.y);
        Vector3 side = new Vector3(offset.x, 0f, offset.z) / Mathf.Max(0.01f, Radius);
        system.Emit(new ParticleSystem.EmitParams
        {
            position = transform.position + offset,
            velocity = Horizontal(body) * settings.poisonFollow + side * 0.8f
                     + Vector3.up * Random.Range(settings.poisonRise.x, settings.poisonRise.y),
            startSize = Random.Range(size.x, size.y),
            startColor = color,
            rotation = Random.Range(-14f, 14f),
            startLifetime = Random.Range(lifeMin, lifeMax)
        }, 1);
    }

    // ------------------------------------------------------------------ hasar

    void OnHearts(int hearts)
    {
        bool lost = lastHearts >= 0 && hearts < lastHearts;
        lastHearts = hearts;
        if (!lost) return;
        tintAge = 0f;
        angerAge = 0f;
    }

    /// <summary>Düşme de kalp götürür ama kimse vurmamıştır: kızarma ve işaret yalnız vuruşta görünür.</summary>
    void OnRespawned()
    {
        tintAge = -1f;
        HideAnger();
    }

    void CollectTinted()
    {
        recollect = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (!(r is MeshRenderer) || r.sharedMaterial == null || !r.sharedMaterial.HasProperty(DamageTintId) || tinted.Contains(r)) continue;
            tinted.Add(r);
            hadBlock.Add(r.HasPropertyBlock());
        }
    }

    /// <summary>Zehir (mor, sürdükçe) ve hasar (kırmızı, kısa) renklerini tek değerde birleştirir; hasar öne çıkar.</summary>
    void UpdateTint(float dt)
    {
        float damage = 0f;
        if (tintAge >= 0f)
        {
            tintAge += dt;
            float k = 1f - Mathf.Clamp01((tintAge - settings.damageTintTiming.x) / Mathf.Max(0.01f, settings.damageTintTiming.y));
            damage = settings.damageTint * Mathf.SmoothStep(0f, 1f, k);
            if (k <= 0f) tintAge = -1f;
        }
        DamageTintAmount = damage;
        float fade = Mathf.Max(0.01f, poisoned ? settings.poisonTintFade.x : settings.poisonTintFade.y);
        PoisonTintAmount = Mathf.MoveTowards(PoisonTintAmount, poisoned ? settings.poisonTint : 0f, settings.poisonTint * dt / fade);
        if (settings.poisonTint <= 0f) PoisonTintAmount = 0f;

        float poison = PoisonTintAmount * (1f - damage), amount = damage + poison;
        if (amount <= 0f) { ClearTint(); return; }
        if (tinted.Count == 0 || recollect) CollectTinted();
        Color c = Color.Lerp(settings.poisonColor, settings.damageColor, damage / amount);
        c.a = amount;
        WriteTint(c);
    }

    void WriteTint(Color c)
    {
        foreach (Renderer r in tinted)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);          // topping'in deformasyon değerleri korunur
            block.SetColor(DamageTintId, c);
            r.SetPropertyBlock(block);
        }
    }

    void ClearTint()
    {
        if (tinted.Count == 0) return;
        WriteTint(Color.clear);
        for (int i = 0; i < tinted.Count; i++)
            if (tinted[i] != null && !hadBlock[i]) tinted[i].SetPropertyBlock(null);
        tinted.Clear();
        hadBlock.Clear();
    }

    void HideAnger()
    {
        angerAge = -1f;
        if (angerRenderer != null) angerRenderer.enabled = false;
    }

    void UpdateAnger(float dt)
    {
        if (angerAge < 0f || anger == null) return;
        angerAge += dt;
        Camera cam = Camera.main;
        if (angerAge >= settings.angerSeconds || cam == null) { HideAnger(); return; }

        // Fırlayarak büyür (hafif taşar), iki kez nabız atar, sonda söner.
        float pop = Mathf.Clamp01(angerAge / 0.22f) - 1f;
        float scale = 1f + 2.7f * pop * pop * pop + 1.7f * pop * pop;
        scale *= 1f + 0.12f * Mathf.Max(0f, Mathf.Sin((angerAge - 0.22f) * 15f)) * (angerAge > 0.22f ? 1f : 0f);
        float fade = Mathf.Clamp01((settings.angerSeconds - angerAge) / 0.25f);

        Transform view = cam.transform;
        float r = Radius;
        anger.position = transform.position + view.right * r * settings.angerOffset.x + view.up * r * settings.angerOffset.y - view.forward * r;
        anger.rotation = view.rotation * Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(angerAge * 26f) * fade);
        anger.localScale = Vector3.one * Mathf.Max(0.001f, scale * settings.angerSize);
        Color tint = angerRenderer.sharedMaterial.GetColor(TintColorId);
        tint.a *= fade;
        angerBlock.SetColor(TintColorId, tint);
        angerRenderer.SetPropertyBlock(angerBlock);
        angerRenderer.enabled = true;
    }

    // ------------------------------------------------------------------ toplama

    void OnIngredient(Ingredient ingredient)
    {
        recollect = true;       // zehirliyken eklenen topping de boyansın
        Color color = settings.collectColor;
        if (settings.rarityColors != null && settings.rarityColors.TryGetDisplay(ingredient, out _, out Color rarity)) color = rarity;
        CollectBurst(color);
    }

    void OnCollectible(ChallengeCollectible c, int points, bool firstOfType) => CollectBurst(settings.collectColor);

    void CollectBurst(Color color)
    {
        Color.RGBToHSV(color, out float h, out float s, out float v);
        color = Color.HSVToRGB(h, Mathf.Max(s, settings.collectMinSaturation), Mathf.Max(v, 0.95f));
        Color pale = Color.Lerp(color, Color.white, 0.6f);

        if (stars == null) return;
        Vector3 carry = Horizontal(body) * 0.85f;
        float r = Radius;
        for (int i = 0; i < settings.starCount; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.9f + 0.15f;
            stars.Emit(new ParticleSystem.EmitParams
            {
                position = transform.position + dir * r * 0.9f,
                velocity = carry + dir * Random.Range(settings.starSpeed.x, settings.starSpeed.y),
                startSize = Random.Range(settings.starSize.x, settings.starSize.y),
                startColor = i % 3 == 0 ? pale : color,
                rotation = Random.Range(0f, 90f),
                angularVelocity = Random.Range(-160f, 160f),
                startLifetime = Random.Range(0.6f, 1.05f)
            }, 1);
        }
    }

    // ------------------------------------------------------------------ kurulum

    static Vector3 Horizontal(Rigidbody b)
    {
        if (b == null) return Vector3.zero;
        Vector3 v = b.velocity;
        v.y = 0f;
        return v;
    }

    void BuildSystems()
    {
        root = new GameObject("ArenaPlayerVfx").transform;
        root.position = transform.position;

        if (settings.grainMaterial != null) grains = BuildGrains();
        smoke = Build("PoisonSmoke", settings.smokeMaterial, 48, true, 0f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.5f, 1f), new Keyframe(1f, 1.35f)), 0.12f, 0.6f);
        skulls = Build("PoisonSkulls", settings.skullMaterial, 16, true, 0f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.18f, 1.12f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.9f)), 0.05f, 0.82f);
        stars = Build("CollectStars", settings.starMaterial, 120, true, 0.55f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f)), 0.02f, 0.75f);
        // Kurukafa dumanın önünde çizilir.
        if (skulls != null) skulls.GetComponent<ParticleSystemRenderer>().sortingFudge = -20f;
        if (stars != null)
        {
            var limit = stars.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 2f;
            limit.dampen = 0.08f;
        }
        if (settings.angerMaterial != null) BuildAnger();
    }

    /// <summary>Emisyonu kapalı, yalnız Emit ile çalışan billboard sistemi.</summary>
    ParticleSystem Build(string name, Material material, int max, bool world, float gravity, AnimationCurve size, float fadeIn, float fadeOut)
    {
        if (material == null) return null;
        ParticleSystem ps = NewSystem(name, max, world, gravity);
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, fadeOut), new GradientAlphaKey(0f, 1f) });
        color.color = g;
        var s = ps.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1f, size);
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        ps.Play();
        return ps;
    }

    ParticleSystem NewSystem(string name, int max, bool world, float gravity)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        main.maxParticles = max;
        main.gravityModifier = gravity;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.maxParticleSize = 2f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    ParticleSystem BuildGrains()
    {
        ParticleSystem ps = NewSystem("RiceGrains", 96, true, 1.3f);
        var main = ps.main;
        main.startSize3D = true;
        main.startRotation3D = true;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
        var hit = ps.collision;
        hit.enabled = true;
        hit.type = ParticleSystemCollisionType.World;
        hit.mode = ParticleSystemCollisionMode.Collision3D;
        hit.quality = ParticleSystemCollisionQuality.High;
        hit.enableDynamicColliders = false;     // yalnız harita; topun kendisine çarpmaz
        hit.bounce = 0.35f;
        hit.dampen = 0.45f;
        hit.lifetimeLoss = 0f;
        hit.radiusScale = 0.3f;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.alignment = ParticleSystemRenderSpace.World;
        r.mesh = grainMesh = GrainMesh();
        r.enableGPUInstancing = false;          // Soft Cartoon shader'ı parçacık instancing'ini desteklemez
        r.sharedMaterial = settings.grainMaterial;
        ps.Play();
        return ps;
    }

    /// <summary>Alçak çokgenli tane: çapı 1 küre; en/boy parçacık boyutundan gelir.</summary>
    static Mesh GrainMesh()
    {
        const int lon = 8, lat = 5;
        var v = new Vector3[(lon + 1) * (lat + 1)];
        var n = new Vector3[v.Length];
        for (int y = 0; y <= lat; y++)
            for (int x = 0; x <= lon; x++)
            {
                float a = (float)y / lat * Mathf.PI, b = (float)x / lon * Mathf.PI * 2f;
                int i = y * (lon + 1) + x;
                n[i] = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                v[i] = n[i] * 0.5f;
            }
        var tris = new List<int>(lon * lat * 6);
        for (int y = 0; y < lat; y++)
            for (int x = 0; x < lon; x++)
            {
                int a = y * (lon + 1) + x, b = a + lon + 1;
                tris.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }
        var mesh = new Mesh { name = "ScatterRiceGrain", vertices = v, normals = n, uv = new Vector2[v.Length] };
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    void BuildAnger()
    {
        angerMesh = new Mesh
        {
            name = "AngerQuad",
            vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) },
            uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) },
            colors = new[] { Color.white, Color.white, Color.white, Color.white },
            triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };
        var go = new GameObject("AngerMark");
        anger = go.transform;
        anger.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = angerMesh;
        angerRenderer = go.AddComponent<MeshRenderer>();
        angerRenderer.sharedMaterial = settings.angerMaterial;
        angerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        angerRenderer.receiveShadows = false;
        angerRenderer.enabled = false;
    }
}
