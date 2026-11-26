using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menü: Temari > Test Chopstick Collisions
/// Play'e basmadan, ayrı bir fizik sahnesinde gerçek chopstick prefab'ını Temari ve Wasabi'ye çarptırır.
/// Her çubuk (Stick1 / Stick2) için ayrı ölçer:
/// - temas: o çubuk topa kaç kez dokundu / topu itti,
/// - boşluk: top itilmeye başladığında top yüzeyi ile çubuk collider'ı arasındaki mesafe (görünür boşluk),
/// - gömülme: topun çubuğun içine en fazla ne kadar girdiği (büyükse "içinden geçti"),
/// - yukarı hız ve yükseklik: top yapay olarak havalanıyor mu.
/// Senaryolar: duran top çubuğun yolunda (merkeze 1.2 / 1.9 / 2.4 m), yuvarlanan top dört yönden;
/// dönüş hızları 0.6 / 1 / 1.4 / 2 kat. Sonuç Console'a yazılır; sahneye hiçbir şey eklenmez.
/// Çubuğun kendi script'leri çalışmaz: dönüş ve top doğrudan fizik motoruyla sınanır.
/// </summary>
public static class ChopstickCollisionTest
{
    const string PrefabPath = "Assets/Prefabs/Hazards/Hazard_ChopstickPair.prefab";
    const string HazardSettingsPath = "Assets/Settings/HazardSettings.asset";
    const float BaseSpin = 90f;
    static readonly float[] SpeedMultipliers = { 0.6f, 1f, 1.4f, 2f };

    /// <summary>Karşılaştırılan fizik ayarı.</summary>
    public struct Variant
    {
        public string name;
        public bool useSettingsMaterial;      // HazardSettings'teki çubuk materyali (yoksa Unity varsayılanı)
        public CollisionDetectionMode mode;     // çubuğun çarpışma modu
        public CollisionDetectionMode ballMode; // Temari ve Wasabi'nin çarpışma modu
        public float dt;                        // fizik adımı (s)
    }

    class Stats
    {
        public int cases, pushedCases;
        public readonly int[] stickContacts = new int[2];
        public readonly List<float> gaps = new List<float>();
        public float maxPenetration, maxUpSpeed, maxRise;
        public readonly List<string> invalidCases = new List<string>();  // top başlangıçta çubuğun içindeydi
        public int deepCases;                                       // 25 cm'den derin gömülme: "içinden geçti"
        public readonly float[] penetrationBySpeed = new float[SpeedMultipliers.Length];
        public readonly float[] riseBySpeed = new float[SpeedMultipliers.Length];
        public string worstPenetrationCase = "", worstRiseCase = "";
    }

    [MenuItem("Temari/Test Chopstick Collisions")]
    static void RunFromMenu() => Debug.Log(Run(DefaultVariants()));

    /// <summary>Komut satırından: Unity -batchmode -executeMethod ChopstickCollisionTest.RunBatch -quit</summary>
    public static void RunBatch()
    {
        string report = Run(AllVariants());
        System.IO.File.WriteAllText("ChopstickCollisionReport.txt", report);
        Debug.Log(report);
    }

    /// <summary>Oyundaki ayar: çubuk materyali, Discrete çubuk, Temari/Wasabi Continuous, projenin fizik adımı.</summary>
    static Variant[] DefaultVariants() => new[]
    {
        new Variant { name = "Oyundaki ayar", useSettingsMaterial = true, mode = CollisionDetectionMode.Discrete,
                      ballMode = CollisionDetectionMode.Continuous, dt = Time.fixedDeltaTime },
    };

    static Variant[] AllVariants()
    {
        var list = new List<Variant>();
        foreach (float dt in new[] { 0.02f, 0.01f })
        {
            list.Add(new Variant { name = $"Discrete çubuk, Continuous top, adım {dt}", useSettingsMaterial = true,
                                   mode = CollisionDetectionMode.Discrete, ballMode = CollisionDetectionMode.Continuous, dt = dt });
            list.Add(new Variant { name = $"Speculative çubuk, Continuous top, adım {dt}", useSettingsMaterial = true,
                                   mode = CollisionDetectionMode.ContinuousSpeculative, ballMode = CollisionDetectionMode.Continuous, dt = dt });
        }
        return list.ToArray();
    }

    public static string Run(Variant[] variants)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) return $"Bulunamadı: {PrefabPath}";
        var settings = AssetDatabase.LoadAssetAtPath<HazardSettings>(HazardSettingsPath);
        PhysicMaterial stickMaterial = settings != null ? settings.chopstickMaterial : null;

        var log = new StringBuilder("CHOPSTICK ÇARPIŞMA TESTİ\n");
        log.AppendLine($"Çubuk materyali: {(stickMaterial != null ? $"{stickMaterial.name} (sürtünme {stickMaterial.dynamicFriction}, birleşim {stickMaterial.frictionCombine})" : "YOK")}");
        DescribeColliders(prefab, log);

        foreach (Variant variant in variants)
        {
            var temari = new Stats();
            var wasabi = new Stats();
            for (int si = 0; si < SpeedMultipliers.Length; si++)
            {
                float mult = SpeedMultipliers[si];
                foreach (float radius in new[] { 1.2f, 1.9f, 2.4f })
                    foreach (float side in new[] { 1f, -1f })
                        foreach (float zSide in new[] { 1f, -1f })   // +Z'de önce Stick2, -Z'de önce Stick1 çarpar
                        {
                            string label = $"{mult:0.0}x, duran top, merkeze {radius} m, {(side > 0 ? "saat yönü" : "ters yön")}, {(zSide > 0 ? "+Z" : "-Z")}";
                            Vector3 at = new Vector3(0f, 0f, radius * zSide);
                            Simulate(prefab, variant, stickMaterial, mult * BaseSpin * side, false, at, Vector3.zero, label, temari, si);
                            Simulate(prefab, variant, stickMaterial, mult * BaseSpin * side, true, at, Vector3.zero,
                                     label.Replace("duran top", "wasabi"), wasabi, si);
                        }
                // Yuvarlanan top: 5 m/s (normal) ve 8 m/s (boost). Top dönüş alanının dışından başlar ve merkeze
                // 1.8 m uzaktaki bir noktadan geçecek şekilde dört yönden gelir. Çubuk saat yönünde döner:
                // +Z'deki noktası +X'e gider.
                var approaches = new (string name, Vector3 dir)[]
                {
                    ("dönüşle aynı yönde", Vector3.right),
                    ("dönüşe karşı", Vector3.left),
                    ("merkeze doğru", Vector3.back),
                    ("çapraz", new Vector3(1f, 0f, -1f).normalized),
                };
                foreach (float speed in new[] { 5f, 8f })
                    foreach (var (approachName, baseDir) in approaches)
                        foreach (float zSide in new[] { 1f, -1f })   // -Z: senaryo 180° döndürülür (anlamı aynı kalır)
                        {
                            Vector3 dir = baseDir * zSide;
                            Vector3 target = new Vector3(0f, 0f, 1.8f * zSide);
                            string label = $"{mult:0.0}x, yuvarlanan top {speed} m/s, {approachName}, {(zSide > 0 ? "+Z" : "-Z")}";
                            Simulate(prefab, variant, stickMaterial, mult * BaseSpin, false, target - dir * 2.8f, dir * speed, label, temari, si);
                        }
            }
            log.AppendLine($"\n=== {variant.name} ===");
            Report(log, "Temari", temari);
            Report(log, "Wasabi", wasabi);
        }
        return log.ToString();
    }

    /// <summary>Her collider'ı adının "_COL"suz hâlindeki görsel modelle karşılaştırır (konum ve boyut farkı).</summary>
    static void DescribeColliders(GameObject prefab, StringBuilder log)
    {
        GameObject instance = Object.Instantiate(prefab);
        try
        {
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var renderers = instance.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshCollider c in instance.GetComponentsInChildren<MeshCollider>(true))
            {
                Bounds col = WorldBounds(c.transform, c.sharedMesh);
                string visualName = c.name.Replace("_COL", "");
                MeshRenderer visual = renderers.FirstOrDefault(r => r.name == visualName);
                string match = "görsel model bulunamadı";
                if (visual != null)
                {
                    Bounds vis = WorldBounds(visual.transform, visual.GetComponent<MeshFilter>().sharedMesh);
                    float offset = Vector3.Distance(col.center, vis.center);
                    float size = (col.size - vis.size).magnitude;
                    match = $"görselden kayma {offset * 100f:0.0} cm, boyut farkı {size * 100f:0.0} cm" +
                            (offset > 0.03f || size > 0.05f ? "  << UYUMSUZ" : "  (uyumlu)");
                }
                log.AppendLine($"  {c.name}: konveks={c.convex}, {match}");
            }
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    static Bounds WorldBounds(Transform t, Mesh mesh)
    {
        if (mesh == null) return new Bounds(t.position, Vector3.zero);
        Bounds b = mesh.bounds;
        var result = new Bounds(t.TransformPoint(b.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            result.Encapsulate(t.TransformPoint(corner));
        }
        return result;
    }

    static void Report(StringBuilder log, string who, Stats s)
    {
        if (s.cases == 0) return;
        string gap = s.gaps.Count > 0 ? $"ort. {s.gaps.Average() * 100f:0.0} cm, en büyük {s.gaps.Max() * 100f:0.0} cm" : "-";
        log.AppendLine($"{who}: {s.cases} senaryo, {s.pushedCases} tanesinde itildi. " +
                       $"Temas: Stick1 {s.stickContacts[0]}, Stick2 {s.stickContacts[1]}.");
        log.AppendLine($"   boşluk {gap} | gömülme en fazla {s.maxPenetration * 100f:0.0} cm ({s.worstPenetrationCase})");
        log.AppendLine($"   yukarı hız en fazla {s.maxUpSpeed:0.00} m/s, yükselme en fazla {s.maxRise * 100f:0.0} cm ({s.worstRiseCase})");
        log.AppendLine($"   içinden geçme (25 cm+ gömülme): {s.deepCases} senaryo");
        if (s.invalidCases.Count > 0)
            log.AppendLine($"   GEÇERSİZ (top başlangıçta çubuğun içinde, sayılmadı): {string.Join("; ", s.invalidCases)}");
        log.Append("   dönüş hızına göre gömülme / yükselme:");
        for (int i = 0; i < SpeedMultipliers.Length; i++)
            log.Append($"  {SpeedMultipliers[i]:0.0}x {s.penetrationBySpeed[i] * 100f:0} / {s.riseBySpeed[i] * 100f:0} cm");
        log.AppendLine();
    }

    static void Simulate(GameObject prefab, Variant variant, PhysicMaterial stickMaterial, float spinDegPerSec, bool asWasabi,
                         Vector3 start, Vector3 velocity, string label, Stats stats, int speedIndex)
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            PhysicsScene physics = scene.GetPhysicsScene();

            var ground = new GameObject("Ground");
            SceneManager.MoveGameObjectToScene(ground, scene);
            var box = ground.AddComponent<BoxCollider>();
            box.size = new Vector3(60f, 1f, 60f);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);

            var stick = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            stick.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var stickBody = stick.GetComponent<Rigidbody>();
            stickBody.isKinematic = true;
            stickBody.collisionDetectionMode = variant.mode;
            MeshCollider[] sticks = stick.GetComponentsInChildren<MeshCollider>();
            foreach (MeshCollider c in sticks) c.sharedMaterial = variant.useSettingsMaterial ? stickMaterial : null;

            // Top (Temari gibi) ya da Wasabi gibi: aynı boyut, kütle ve çarpışma ayarı.
            float radius = asWasabi ? 0.45f : 0.5f;
            var ball = new GameObject(asWasabi ? "Wasabi" : "Temari");
            SceneManager.MoveGameObjectToScene(ball, scene);
            var sphere = ball.AddComponent<SphereCollider>();
            sphere.radius = radius;
            var body = ball.AddComponent<Rigidbody>();
            body.mass = asWasabi ? 4f : 1f;
            body.maxAngularVelocity = 50f;
            body.collisionDetectionMode = variant.ballMode;
            if (asWasabi)
            {
                body.freezeRotation = true;
                sphere.sharedMaterial = new PhysicMaterial { dynamicFriction = 0f, staticFriction = 0f,
                    frictionCombine = PhysicMaterialCombine.Minimum, bounceCombine = PhysicMaterialCombine.Minimum };
            }
            Vector3 startPos = new Vector3(start.x, radius, start.z);
            ball.transform.position = startPos;
            body.position = startPos;
            body.velocity = velocity;
            if (!asWasabi && velocity != Vector3.zero)     // yuvarlanıyor: kaymadan dönen top
                body.angularVelocity = Vector3.Cross(Vector3.up, velocity) / radius;

            Physics.SyncTransforms();
            // Test geçerliliği: top başlangıçta çubuğun içinde olmamalı.
            foreach (MeshCollider c in sticks)
                if (Physics.ComputePenetration(sphere, startPos, Quaternion.identity, c, c.transform.position, c.transform.rotation, out _, out _))
                {
                    stats.invalidCases.Add(label);
                    return;
                }
            stats.cases++;
            bool pushed = false;
            float maxPen = 0f;
            Vector3 lastVelocity = body.velocity;
            float dt = variant.dt > 0f ? variant.dt : 0.02f;
            float maxRise = 0f;
            int steps = Mathf.RoundToInt(3f / dt);                           // 3 sn
            for (int step = 0; step < steps; step++)
            {
                // Bu adımdan önceki mesafeler: itme başlarsa görünür boşluk budur.
                float nearest = float.MaxValue; int nearestStick = 0;
                for (int i = 0; i < sticks.Length && i < 2; i++)
                {
                    float d = Vector3.Distance(sticks[i].ClosestPoint(body.position), body.position) - radius;
                    if (d < nearest) { nearest = d; nearestStick = i; }
                }

                stickBody.MoveRotation(stickBody.rotation * Quaternion.Euler(0f, spinDegPerSec * dt, 0f));
                if (asWasabi)                                             // WasabiMotor dururken: yatay hızı söndürür
                {
                    Vector3 v = body.velocity, h = new Vector3(v.x, 0f, v.z);
                    body.velocity = v - h + Vector3.MoveTowards(h, Vector3.zero, 10f * dt);
                }
                physics.Simulate(dt);

                Vector3 dv = body.velocity - lastVelocity; dv.y = 0f;
                if (dv.magnitude > 0.4f * dt / 0.02f && nearest < 0.6f)
                {
                    stats.stickContacts[nearestStick]++;
                    if (!pushed) stats.gaps.Add(Mathf.Max(0f, nearest));
                    pushed = true;
                }
                lastVelocity = body.velocity;

                for (int i = 0; i < sticks.Length && i < 2; i++)
                    if (Physics.ComputePenetration(sphere, body.position, body.rotation, sticks[i],
                                                   sticks[i].transform.position, sticks[i].transform.rotation, out _, out float pen))
                        maxPen = Mathf.Max(maxPen, pen);

                if (body.velocity.y > stats.maxUpSpeed) stats.maxUpSpeed = body.velocity.y;
                float rise = body.position.y - radius;
                maxRise = Mathf.Max(maxRise, rise);
                if (rise > stats.maxRise) { stats.maxRise = rise; stats.worstRiseCase = label; }
            }
            stats.penetrationBySpeed[speedIndex] = Mathf.Max(stats.penetrationBySpeed[speedIndex], maxPen);
            stats.riseBySpeed[speedIndex] = Mathf.Max(stats.riseBySpeed[speedIndex], maxRise);
            if (maxPen > 0.25f) stats.deepCases++;
            if (pushed) stats.pushedCases++;
            if (maxPen > stats.maxPenetration) { stats.maxPenetration = maxPen; stats.worstPenetrationCase = label; }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
