using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menü: Temari > Setup Feedback
/// Ses ve efekt sistemini kurar. Tekrar çalıştırılırsa yalnızca eksik olanı ekler; atanmış sesleri ve
/// efektleri değiştirmez.
/// - Assets/Settings/FeedbackSettings.asset yoksa oluşturur.
/// - Assets/Prefabs/Feedback altında parçacık efektlerini koddan üretir (toplama parıltısı, darbe kıvılcımı,
///   iniş tozu, pirinç tozu, wasabi patlaması, servis konfetisi) ve boş efekt alanlarına bağlar.
/// - HazardFeedback'i chopstick, wasabi ve karides prefab'larına ekler.
/// - Açık sahnede: Temari'ye TemariFeedback, yeni "Feedback" objesine FeedbackPlayer + GameFeedback ekler
///   (Ctrl+Z ile geri alınır; sahneyi kaydetmek sana kalır).
/// </summary>
public static class FeedbackSetupTool
{
    const string SettingsPath = "Assets/Settings/FeedbackSettings.asset";
    const string EffectFolder = "Assets/Prefabs/Feedback";
    const string UndoName = "Setup Feedback";
    static readonly string[] HazardPrefabs =
    {
        "Assets/Prefabs/Hazards/Hazard_ChopstickPair.prefab",
        "Assets/Prefabs/Hazards/Hazard_Wasabi.prefab",
        "Assets/Prefabs/Pickups/Pickup_Shrimp.prefab",
    };

    [MenuItem("Temari/Setup Feedback")]
    static void Setup()
    {
        var settings = AssetDatabase.LoadAssetAtPath<FeedbackSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<FeedbackSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }

        CreateEffects(settings);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();

        foreach (string path in HazardPrefabs) AddToPrefab<HazardFeedback>(path);
        SetupScene(settings);

        Selection.activeObject = settings;
        Debug.Log("Ses ve efekt sistemi kuruldu. Sesleri atamak için: " + SettingsPath + ". Sahneyi kaydetmeyi unutma.", settings);
    }

    // ------------------------------------------------------------------ sahne ve prefab'lar

    static void SetupScene(FeedbackSettings settings)
    {
        TemariController temari = Object.FindObjectOfType<TemariController>();
        if (temari == null) Debug.LogWarning("Sahnede Temari yok; TemariFeedback eklenmedi.");
        else if (temari.GetComponent<TemariFeedback>() == null) Undo.AddComponent<TemariFeedback>(temari.gameObject);

        FeedbackPlayer player = Object.FindObjectOfType<FeedbackPlayer>();
        if (player == null)
        {
            var go = new GameObject("Feedback");
            Undo.RegisterCreatedObjectUndo(go, UndoName);
            player = Undo.AddComponent<FeedbackPlayer>(go);
        }
        var so = new SerializedObject(player);
        so.FindProperty("settings").objectReferenceValue = settings;
        so.ApplyModifiedProperties();
        if (player.GetComponent<GameFeedback>() == null) Undo.AddComponent<GameFeedback>(player.gameObject);
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
    }

    static void AddToPrefab<T>(string path) where T : Component
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning($"Bulunamadı: {path}"); return; }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.GetComponent<T>() != null) return;
            root.AddComponent<T>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ------------------------------------------------------------------ efektler

    static void CreateEffects(FeedbackSettings s)
    {
        if (!AssetDatabase.IsValidFolder(EffectFolder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Feedback");

        Assign(s.ingredientCollected, Effect("FX_CollectSparkle", ps =>
        {
            Main(ps, lifetime: new Vector2(0.4f, 0.8f), speed: new Vector2(2f, 4.5f), size: new Vector2(0.08f, 0.18f),
                 colorA: new Color(1f, 0.85f, 0.35f), colorB: Color.white, gravity: 0.3f);
            Burst(ps, 26);
            Shape(ps, ParticleSystemShapeType.Sphere, 0.4f, Vector3.zero);
            FadeAndShrink(ps);
        }), 2f);

        Assign(s.chopstickHit, Effect("FX_ImpactSpark", ps =>
        {
            Main(ps, lifetime: new Vector2(0.15f, 0.35f), speed: new Vector2(4f, 8f), size: new Vector2(0.05f, 0.1f),
                 colorA: new Color(1f, 0.95f, 0.75f), colorB: new Color(1f, 0.6f, 0.2f), gravity: 1f);
            Burst(ps, 14);
            Shape(ps, ParticleSystemShapeType.Sphere, 0.1f, Vector3.zero);
            FadeAndShrink(ps);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2f;
            r.velocityScale = 0.05f;
        }), 1f);

        Assign(s.land, Effect("FX_LandDust", ps =>
        {
            Main(ps, lifetime: new Vector2(0.5f, 0.9f), speed: new Vector2(1f, 2.5f), size: new Vector2(0.25f, 0.5f),
                 colorA: new Color(0.85f, 0.75f, 0.6f, 0.55f), colorB: new Color(0.95f, 0.9f, 0.8f, 0.45f), gravity: -0.05f);
            Burst(ps, 16);
            Shape(ps, ParticleSystemShapeType.Circle, 0.4f, new Vector3(-90f, 0f, 0f));   // yere paralel halka
            Grow(ps);
        }), 1.5f);

        Assign(s.riceHit, Effect("FX_RicePuff", ps =>
        {
            Main(ps, lifetime: new Vector2(0.25f, 0.5f), speed: new Vector2(1.5f, 3f), size: new Vector2(0.06f, 0.12f),
                 colorA: Color.white, colorB: new Color(0.95f, 0.93f, 0.85f), gravity: 0.8f);
            Burst(ps, 12);
            Shape(ps, ParticleSystemShapeType.Sphere, 0.15f, Vector3.zero);
            FadeAndShrink(ps);
        }), 1f);

        Assign(s.wasabiHit, Effect("FX_WasabiPuff", ps =>
        {
            Main(ps, lifetime: new Vector2(0.3f, 0.6f), speed: new Vector2(2f, 4f), size: new Vector2(0.15f, 0.3f),
                 colorA: new Color(0.55f, 0.8f, 0.25f, 0.9f), colorB: new Color(0.8f, 0.95f, 0.5f, 0.8f), gravity: 0.2f);
            Burst(ps, 18);
            Shape(ps, ParticleSystemShapeType.Sphere, 0.3f, Vector3.zero);
            FadeAndShrink(ps);
        }), 1.5f);

        Assign(s.delivered, Effect("FX_DeliverConfetti", ps =>
        {
            Main(ps, lifetime: new Vector2(2f, 3f), speed: new Vector2(6f, 10f), size: new Vector2(0.08f, 0.15f),
                 colorA: new Color(0.95f, 0.35f, 0.45f), colorB: new Color(1f, 0.85f, 0.3f), gravity: 1f);
            var main = ps.main;
            main.useUnscaledTime = true;                 // kazanınca oyun durur; konfeti yine de uçar
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            Burst(ps, 70);
            Shape(ps, ParticleSystemShapeType.Cone, 0.3f, new Vector3(-90f, 0f, 0f));      // yukarı
            ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
        }), 4f);
    }

    /// <summary>Efekt alanı boşsa bağlar; kullanıcının seçtiği efekti ezmez.</summary>
    static void Assign(FeedbackCue cue, GameObject effect, float lifetime)
    {
        if (cue.effect != null) return;
        cue.effect = effect;
        cue.effectLifetime = lifetime;
    }

    static GameObject Effect(string name, System.Action<ParticleSystem> configure)
    {
        string path = $"{EffectFolder}/{name}.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;                       // elle düzenlenmiş efekti koru

        var go = new GameObject(name);
        try
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            configure(ps);
            return PrefabUtility.SaveAsPrefabAsset(go, path);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    static void Main(ParticleSystem ps, Vector2 lifetime, Vector2 speed, Vector2 size, Color colorA, Color colorB, float gravity)
    {
        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 100;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
    }

    static void Burst(ParticleSystem ps, int count)
    {
        var emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
    }

    static void Shape(ParticleSystem ps, ParticleSystemShapeType type, float radius, Vector3 rotation)
    {
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = type;
        shape.radius = radius;
        shape.rotation = rotation;
        if (type == ParticleSystemShapeType.Cone) shape.angle = 30f;
    }

    static void FadeAndShrink(ParticleSystem ps)
    {
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        Fade(ps);
    }

    static void Grow(ParticleSystem ps)
    {
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
        Fade(ps);
    }

    static void Fade(ParticleSystem ps)
    {
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        color.color = g;
    }
}
