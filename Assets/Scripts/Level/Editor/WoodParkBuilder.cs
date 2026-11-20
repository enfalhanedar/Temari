using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Menü: Temari > Build Wood Park
/// Level 1 "Sushi Bar Skatepark" blockout'unu açık sahneye kurar:
/// - Tek parça ahşap zemin (WoodTerrain): Geta Terası, iki iniş rotası, Pirinç Vadisi,
///   Kesme Tahtası Platosu, Bento Basamağı, eğimli viraj ve Servis Tahtası.
/// - Dört chopstick (Hazard_Chopsticks prefab'ı), maki tamponları, fenerler ve bambu korusu.
/// - Var olan Temari, malzemeler, wasabi ve tabağı yeni yerlerine taşır (modellerine dokunmaz).
/// - Başıboş chopstick örneklerini silmez, kapatır.
/// Tamamı Ctrl+Z ile geri alınabilir. Sahneyi kaydetmek (Ctrl+S) kullanıcıya kalır.
/// Tekrar çalıştırılırsa eski WoodPark silinip yeniden kurulur.
///
/// Haritayı kurulumdan sonra WoodTerrain'in Features listesinden düzenleyebilirsin.
/// Bu script yalnızca Editor'de çalışır, build'e girmez.
/// </summary>
public static class WoodParkBuilder
{
    const string RootName = "WoodPark";
    const string MaterialFolder = "Assets/Art/Materials/WoodPark";
    const string TextureFolder = "Assets/Art/Textures";
    const string LevelListPath = "Assets/Data/LevelList.asset";


    // Taşınacak objeler ve yeni yerleri (x, z). Yükseklik zeminden alınır.
    static readonly (string name, Vector2 spot)[] Movables =
    {
        ("Temari",         new Vector2(-28f, 18f)),   // Geta Terası
        ("Pickup_Nori",    new Vector2(3.5f, 17f)),   // dalgalı rotanın bir tepesi
        ("Pickup_Shrimp",  new Vector2(4f, -9f)),     // Pirinç Vadisi
        ("Pickup_Avocado", new Vector2(-5f, -18f)),   // Bento Basamağı, chopstick'in yanında
        ("Wasabi",         new Vector2(-5f, -2f)),    // hızlı inişin çıkış çizgisinde
        ("ServingPlate",   new Vector2(-27f, -14f)),  // Servis Tahtası
    };

    static Dictionary<string, Material> materials;

    [MenuItem("Temari/Build Wood Park")]
    static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!EditorUtility.DisplayDialog("Wood Park",
                $"Wood Park '{scene.name}' sahnesine kurulacak. Önceki harita kapatılır (silinmez).\n\n" +
                "Yedek için önce sahneyi kopyaladın mı?", "Kur", "Vazgeç"))
            return;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Build Wood Park");
        int undoGroup = Undo.GetCurrentGroup();

        LoadMaterials();
        GameObject chopstickPrefab = ChopstickPrefabBuilder.LoadOrCreatePrefab();

        // 1) Taşınacak objeleri bul, zeminden yüksekliklerini eski yerlerinde ölç.
        var found = new Dictionary<string, Transform>();
        var heights = new Dictionary<string, float>();
        foreach (var (objectName, _) in Movables)
        {
            Transform t = FindInScene(scene, objectName);
            if (t == null) { Debug.LogWarning($"Wood Park: '{objectName}' sahnede bulunamadı, atlandı."); continue; }
            found[objectName] = t;
            heights[objectName] = HeightAboveGround(t);
        }

        // 2) Önceki kurulumu sil, başıboş chopstick örneklerini kapat.
        Transform oldPark = FindInScene(scene, RootName);
        if (oldPark != null) Undo.DestroyObjectImmediate(oldPark.gameObject);
        foreach (Transform t in found.Values)
            if (t.parent != null) Undo.SetTransformParent(t, null, "Build Wood Park");
        foreach (GameObject rootObject in scene.GetRootGameObjects())
            if (rootObject.name.StartsWith("Hazard_Chopsticks")) Deactivate(rootObject.transform);

        // 3) Haritayı kur.
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Wood Park");
        WoodTerrain terrain = BuildTerrain(root.transform);
        BuildChopsticks(root.transform, terrain, chopstickPrefab);
        BuildProps(root.transform, terrain);

        // 4) Objeleri yeni yerlerine taşı.
        foreach (var (objectName, spot) in Movables)
        {
            if (!found.TryGetValue(objectName, out Transform t)) continue;
            Undo.RecordObject(t, "Build Wood Park");
            t.position = terrain.SurfacePoint(spot.x, spot.y) + Vector3.up * heights[objectName];
        }

        // 5) Doğuş noktası, kamera, level listesi ve ışık.
        if (found.TryGetValue("Temari", out Transform temari)) SetupSpawnAndCamera(root.transform, temari);
        SetupLevelList(scene);
        SetupLighting();

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = terrain.gameObject;
        Debug.Log("Wood Park kuruldu. Kontrol et ve sahneyi kaydet (Ctrl+S). Geri almak için Ctrl+Z.");
    }

    // ------------------------------------------------------------------ zemin

    static WoodTerrain BuildTerrain(Transform root)
    {
        var go = new GameObject("WoodTerrain");
        go.transform.SetParent(root, false);
        var terrain = go.AddComponent<WoodTerrain>();
        go.GetComponent<MeshRenderer>().sharedMaterials = new[]
        {
            M("PlankLight"), M("PlankRamp"), M("Panel"), M("BambooMat"), M("Lacquer"), M("Hinoki"),
        };

        terrain.size = new Vector2(70f, 50f);
        terrain.features = new List<TerrainFeature>
        {
            // ---- Başlangıç: yüksek bambu teras ----
            Plateau("Geta Terrace", new Vector2(-25f, 17f), new Vector2(14f, 10f), 5f, TopSurface.Bamboo),

            // Hızlı rota: terastan güneye inen, doğuya kıvrılan, dışa yatık büyük iniş
            Arc("Fast Descent", new Vector2(-10f, 12f), 15f, 270f, 180f, 5f, 0f, 7f, 1.5f, 5f),

            // Kontrollü rota: kuzey kenarı boyunca dalgalarla Kesme Tahtası'na alçalan yol
            Ramp("Wave Run", new Vector2(-20f, 17f), new Vector2(19f, 17f), 5f, 3f, 7f, 8f),

            // ---- Kesme Tahtası Platosu (3 m): dik kicker ya da yumuşak rampa ile çıkılır ----
            Plateau("Cutting Board", new Vector2(24f, 12f), new Vector2(14f, 16f), 3f, TopSurface.Hinoki),
            Ramp("Kicker", new Vector2(9f, 9f), new Vector2(19f, 9f), 0f, 3f, 6f, 2f),
            Ramp("Gentle Ramp", new Vector2(24f, -10f), new Vector2(24f, 6f), 0f, 3f, 6f, 2f),

            // ---- Bento Basamağı (2 m): vadiden dalgalı basamaklarla çıkılır ----
            Plateau("Bento Box", new Vector2(-4f, -18f), new Vector2(12f, 6f), 2f, TopSurface.Lacquer, 1.8f),
            Ramp("Bento Steps", new Vector2(-2f, -5f), new Vector2(-2f, -16f), 0f, 2f, 6f, 3f),

            // ---- Servis Tahtası (4 m): eğimli virajla momentumla ya da Bento'dan köprüyle ----
            Plateau("Serving Board", new Vector2(-26f, -14f), new Vector2(12f, 8f), 4f, TopSurface.Planks),
            Arc("Bank Turn", new Vector2(-20f, -6f), 8f, 90f, 180f, 0f, 4f, 7f, 1.3f, 4f),
            Ramp("Bento Bridge", new Vector2(-9f, -18f), new Vector2(-23f, -16f), 2f, 4f, 5f, 2f),

            // ---- Ayrıntı: dalgalar, tepeler, çukur ----
            Wave("Wave Run Bumps", new Vector2(-14f, 17f), new Vector2(14f, 17f), 0.7f, 7f, 7f),
            Wave("Bento Bumps", new Vector2(-2f, -6f), new Vector2(-2f, -14f), 0.45f, 6f, 4f),
            Hill("Rice Mound", new Vector2(5f, -3f), new Vector2(8f, 6f), 1.0f),
            Hill("Small Mound", new Vector2(-5f, 3f), new Vector2(6f, 6f), 0.7f),
            Wave("Valley Rollers", new Vector2(4f, -13f), new Vector2(19f, -2f), 0.6f, 7f, 6f),
            Hill("Soy Dip", new Vector2(13f, 4f), new Vector2(7f, 5f), -0.7f),
        };
        terrain.Rebuild();
        return terrain;
    }

    static TerrainFeature Plateau(string name, Vector2 center, Vector2 size, float height, TopSurface top, float falloff = 2f) =>
        new TerrainFeature { name = name, type = TerrainFeatureType.Plateau, center = center, size = size,
                             height = height, falloff = falloff, cornerRadius = 2f, topSurface = top };

    static TerrainFeature Ramp(string name, Vector2 start, Vector2 end, float h0, float h1, float width, float falloff) =>
        new TerrainFeature { name = name, type = TerrainFeatureType.Ramp, start = start, end = end,
                             height = h0, endHeight = h1, width = width, falloff = falloff };

    static TerrainFeature Arc(string name, Vector2 center, float radius, float a0, float a1, float h0, float h1,
                              float width, float bank, float falloff) =>
        new TerrainFeature { name = name, type = TerrainFeatureType.Arc, center = center, radius = radius,
                             startAngle = a0, endAngle = a1, height = h0, endHeight = h1, width = width,
                             bankHeight = bank, falloff = falloff };

    static TerrainFeature Wave(string name, Vector2 start, Vector2 end, float height, float width, float wavelength) =>
        new TerrainFeature { name = name, type = TerrainFeatureType.Wave, start = start, end = end,
                             height = height, width = width, wavelength = wavelength, falloff = 2f };

    static TerrainFeature Hill(string name, Vector2 center, Vector2 size, float height) =>
        new TerrainFeature { name = name, type = TerrainFeatureType.Hill, center = center, size = size, height = height };

    // ------------------------------------------------------------------ chopstick'ler

    static void BuildChopsticks(Transform root, WoodTerrain terrain, GameObject prefab)
    {
        Transform group = Group("Hazards", root);
        // ad, yer (x, z), uzunluk, dönüş çarpanı (eksi = ters), yüzeye yatırılsın mı, çubuk yüksekliği
        Place("Chopstick_BoardEdge", new Vector2(19f, 13f), 6f, 1.0f, false, 0.5f);  // kicker'ın tepesi: batıya, vadiye savurur
        Place("Chopstick_BankTurn", new Vector2(-14.3f, -11.7f), 4f, -1.3f, true, 0.7f); // viraj yüzeyinde, eğik
        Place("Chopstick_BentoGuard", new Vector2(-1f, -17f), 5f, 1.2f, false, 0.5f); // avokadonun yanında: kuzeye savurur
        Place("Chopstick_WaveCrest", new Vector2(-3.5f, 17f), 4.5f, 0.8f, true, 0.5f); // dalga tepesinde: güneydeki yokuşa savurur

        void Place(string name, Vector2 spot, float length, float speed, bool alignToSlope, float height)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            instance.name = name;
            Vector3 up = alignToSlope ? terrain.NormalAt(spot.x, spot.y) : Vector3.up;
            instance.transform.SetPositionAndRotation(terrain.SurfacePoint(spot.x, spot.y),
                                                      Quaternion.FromToRotation(Vector3.up, up));
            instance.transform.localScale = ChopstickPrefabBuilder.DefaultScale;

            var model = instance.GetComponent<ChopstickModel>();
            if (model != null)
            {
                var so = new SerializedObject(model);
                so.FindProperty("length").floatValue = length;
                so.FindProperty("height").floatValue = height;
                so.ApplyModifiedPropertiesWithoutUndo();
                model.Rebuild();
            }
            var spinner = instance.GetComponent<SpinningChopsticks>();
            if (spinner != null)
            {
                var so = new SerializedObject(spinner);
                SerializedProperty prop = so.FindProperty("speedMultiplier");
                if (prop != null) { prop.floatValue = speed; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
        }
    }

    // ------------------------------------------------------------------ süsler

    static void BuildProps(Transform root, WoodTerrain terrain)
    {
        // Maki tamponları: vadide yuvarlak engeller, top çarpınca kenarından kayar
        Transform maki = Group("MakiBumpers", root);
        MakiRoll(maki, terrain, new Vector2(8f, 3f), 1.1f);
        MakiRoll(maki, terrain, new Vector2(-8f, -9f), 0.9f);

        // Fenerler: platform köşelerinde (collider yok)
        Transform lanterns = Group("Lanterns", root);
        Vector2[] lanternSpots =
        {
            new Vector2(-31f, 21f), new Vector2(-19f, 21f), new Vector2(30f, 19f), new Vector2(30f, 5f),
            new Vector2(-31f, -17.5f), new Vector2(-9.5f, -20.5f), new Vector2(1.5f, -20.5f),
        };
        foreach (Vector2 spot in lanternSpots) Lantern(lanterns, terrain.SurfacePoint(spot.x, spot.y));

        // Bambu korusu: haritanın dışında, kuzey ve batıda (collider yok)
        Transform grove = Group("BambooGrove", root);
        var random = new System.Random(11);
        for (int i = 0; i < 70; i++)
        {
            bool north = i % 2 == 0;
            float along = (float)random.NextDouble();
            float depth = 1.5f + 5f * (float)random.NextDouble();
            Vector3 p = north ? new Vector3(Mathf.Lerp(-40f, 40f, along), 0f, 25f + depth)
                              : new Vector3(-35f - depth, 0f, Mathf.Lerp(-28f, 30f, along));
            float height = 6f + 5f * (float)random.NextDouble();
            float radius = 0.12f + 0.1f * (float)random.NextDouble();
            GameObject stalk = Primitive(PrimitiveType.Cylinder, "Bamboo", grove, p + Vector3.up * (height * 0.5f - 3f),
                                         new Vector3(radius * 2f, height * 0.5f, radius * 2f), M(i % 3 == 0 ? "BambooDark" : "BambooStalk"), false);
            stalk.transform.rotation = Quaternion.Euler((float)random.NextDouble() * 4f - 2f, 0f, (float)random.NextDouble() * 4f - 2f);
        }

        // Arka plan: koca ahşap masa (collider yok; düşen top masaya takılmaz, respawn olur)
        Primitive(PrimitiveType.Cube, "Table", root, new Vector3(0f, -12.25f, 0f), new Vector3(220f, 0.5f, 220f), M("Table"), false);
    }

    /// <summary>Dik duran maki: dışı nori, üstü pirinç halkası ve somon göbek. Collider modelle aynı silindir.</summary>
    static void MakiRoll(Transform parent, WoodTerrain terrain, Vector2 spot, float radius)
    {
        const float height = 1.1f;
        Vector3 ground = terrain.SurfacePoint(spot.x, spot.y);
        var maki = new GameObject("Maki").transform;
        maki.SetParent(parent, false);
        maki.position = ground;

        GameObject nori = Primitive(PrimitiveType.Cylinder, "Nori", maki, ground + Vector3.up * (height * 0.5f - 0.2f),
                                    new Vector3(radius * 2f, height * 0.5f + 0.1f, radius * 2f), M("Nori"), false);
        var col = nori.AddComponent<MeshCollider>();
        col.sharedMesh = nori.GetComponent<MeshFilter>().sharedMesh;
        col.convex = true;
        Primitive(PrimitiveType.Cylinder, "Rice", maki, ground + Vector3.up * (height - 0.18f),
                  new Vector3(radius * 1.8f, 0.02f, radius * 1.8f), M("Rice"), false);
        Primitive(PrimitiveType.Cylinder, "Salmon", maki, ground + Vector3.up * (height - 0.15f),
                  new Vector3(radius * 0.8f, 0.02f, radius * 0.8f), M("Salmon"), false);
    }

    /// <summary>Bambu direkte asılı kırmızı kağıt fener.</summary>
    static void Lantern(Transform parent, Vector3 ground)
    {
        var lantern = new GameObject("Lantern").transform;
        lantern.SetParent(parent, false);
        lantern.position = ground;
        Primitive(PrimitiveType.Cylinder, "Pole", lantern, ground + Vector3.up * 1.4f, new Vector3(0.12f, 1.4f, 0.12f), M("BambooStalk"), false);
        Primitive(PrimitiveType.Sphere, "Body", lantern, ground + Vector3.up * 2.9f, new Vector3(0.8f, 0.95f, 0.8f), M("LanternRed"), false);
        Primitive(PrimitiveType.Cylinder, "CapTop", lantern, ground + Vector3.up * 3.36f, new Vector3(0.42f, 0.04f, 0.42f), M("Cream"), false);
        Primitive(PrimitiveType.Cylinder, "CapBottom", lantern, ground + Vector3.up * 2.44f, new Vector3(0.42f, 0.04f, 0.42f), M("Cream"), false);
    }

    // ------------------------------------------------------------------ kurulum yardımcıları

    static void SetupSpawnAndCamera(Transform root, Transform temari)
    {
        var spawn = new GameObject("SpawnPoint").transform;
        spawn.SetParent(root, false);
        spawn.position = temari.position;

        TemariHealth health = temari.GetComponent<TemariHealth>();
        if (health != null)
        {
            var so = new SerializedObject(health);
            SerializedProperty prop = so.FindProperty("spawnPoint");
            if (prop != null) { prop.objectReferenceValue = spawn; so.ApplyModifiedProperties(); }
        }

        // TemariCamera başlangıç yönünü kameranın kendi dönüşünden alır: güneydoğuya, iki rotaya baksın.
        Camera cam = Camera.main;
        if (cam != null)
        {
            Undo.RecordObject(cam.transform, "Build Wood Park");
            Quaternion rotation = Quaternion.Euler(25f, 135f, 0f);
            cam.transform.SetPositionAndRotation(temari.position - rotation * Vector3.forward * 6f + Vector3.up, rotation);
        }
    }

    /// <summary>Açık sahne Level List'te yoksa ilk level olarak onu yazar ve GameManager'a bağlar.</summary>
    static void SetupLevelList(Scene scene)
    {
        var list = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
        if (list == null)
        {
            list = ScriptableObject.CreateInstance<LevelList>();
            list.scenes.Add("Level02_NarrowPaths");
            AssetDatabase.CreateAsset(list, LevelListPath);
        }
        if (!list.Contains(scene.name))
        {
            Undo.RecordObject(list, "Build Wood Park");
            if (list.scenes.Count > 0 && list.scenes[0].StartsWith("Level01")) list.scenes[0] = scene.name;
            else list.scenes.Insert(0, scene.name);
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
            Debug.Log($"Wood Park: Level List'in ilk level'i '{scene.name}' yapıldı. Build Settings'e eklemeyi unutma.");
        }

        GameManager game = Object.FindObjectOfType<GameManager>(true);
        if (game == null) { Debug.LogWarning("Wood Park: GameManager bulunamadı; Level List bağlanmadı."); return; }
        var so = new SerializedObject(game);
        SerializedProperty prop = so.FindProperty("levelList");
        if (prop != null) { prop.objectReferenceValue = list; so.ApplyModifiedProperties(); }
    }

    static void SetupLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.85f, 0.86f, 0.95f);
        RenderSettings.ambientEquatorColor = new Color(0.95f, 0.86f, 0.76f);
        RenderSettings.ambientGroundColor = new Color(0.50f, 0.38f, 0.30f);
    }

    static void Deactivate(Transform t)
    {
        if (t == null || !t.gameObject.activeSelf) return;
        Undo.RecordObject(t.gameObject, "Build Wood Park");
        t.gameObject.SetActive(false);
        Debug.Log($"Wood Park: '{t.name}' kapatıldı (silinmedi).", t);
    }

    static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
                                Material material, bool withCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!withCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static float HeightAboveGround(Transform t)
    {
        Physics.SyncTransforms();
        Vector3 origin = t.position + Vector3.up * 0.05f;
        float best = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, 50f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == t || hit.transform.IsChildOf(t)) continue;
            best = Mathf.Min(best, hit.distance);
        }
        return best == float.MaxValue ? 0.5f : Mathf.Clamp(best - 0.05f, 0f, 3f);
    }

    static Transform FindInScene(Scene scene, string objectName)
    {
        foreach (GameObject rootObject in scene.GetRootGameObjects())
            foreach (Transform t in rootObject.GetComponentsInChildren<Transform>(true))
                if (t.name == objectName) return t;
        return null;
    }

    // ------------------------------------------------------------------ malzemeler

    static Material M(string name) => materials[name];

    static void LoadMaterials()
    {
        EnsureFolder(MaterialFolder);
        EnsureFolder(TextureFolder);
        Texture2D planks = SavePlankTexture();

        materials = new Dictionary<string, Material>();
        // ad, renk (dokuyla çarpılır), doku, parlaklık
        Make("PlankLight",  new Color(1.00f, 1.00f, 1.00f), planks, 0.15f);
        Make("PlankRamp",   new Color(0.86f, 0.76f, 0.66f), planks, 0.15f);
        Make("Panel",       new Color(0.97f, 0.93f, 0.84f), null, 0.10f);
        Make("BambooMat",   new Color(0.72f, 0.86f, 0.55f), planks, 0.15f);
        Make("Lacquer",     new Color(0.88f, 0.33f, 0.38f), null, 0.45f);
        Make("Hinoki",      new Color(1.05f, 1.00f, 0.88f), planks, 0.12f);
        Make("LanternRed",  new Color(0.93f, 0.34f, 0.38f), null, 0.20f);
        Make("Cream",       new Color(1.00f, 0.95f, 0.86f), null, 0.10f);
        Make("BambooStalk", new Color(0.58f, 0.74f, 0.40f), null, 0.30f);
        Make("BambooDark",  new Color(0.42f, 0.58f, 0.30f), null, 0.30f);
        Make("Nori",        new Color(0.16f, 0.22f, 0.17f), null, 0.30f);
        Make("Rice",        new Color(0.98f, 0.97f, 0.93f), null, 0.10f);
        Make("Salmon",      new Color(0.98f, 0.58f, 0.45f), null, 0.30f);
        Make("Table",       new Color(0.40f, 0.28f, 0.20f), null, 0.20f);
        AssetDatabase.SaveAssets();
    }

    static void Make(string name, Color color, Texture2D texture, float smoothness)
    {
        string path = $"{MaterialFolder}/M_{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
        foreach (string prop in new[] { "_BaseMap", "_MainTex" })
            if (material.HasProperty(prop)) material.SetTexture(prop, texture);
        EditorUtility.SetDirty(material);
        materials[name] = material;
    }

    /// <summary>
    /// Ahşap döşeme dokusu (2 m x 2 m): x yönünde uzanan 8 tahta, kaydırılmış ek yerleri,
    /// tahtadan tahtaya hafif ton farkı ve ince damarlar. Renk malzemenin rengiyle çarpılır.
    /// </summary>
    static Texture2D SavePlankTexture()
    {
        const int size = 512, planks = 8;
        var honey = new Color(0.93f, 0.76f, 0.53f);
        var dark = new Color(0.72f, 0.53f, 0.33f);
        var tex = new Texture2D(size, size, TextureFormat.RGB24, true);
        var pixels = new Color[size * size];
        var random = new System.Random(5);
        var tint = new float[planks];
        var seam = new float[planks];
        for (int i = 0; i < planks; i++) { tint[i] = (float)random.NextDouble(); seam[i] = (float)random.NextDouble(); }

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / size * planks;
            int plank = Mathf.FloorToInt(v);
            float across = v - plank;                       // 0-1: tahtanın enine konumu
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float grain = Mathf.Pow(Mathf.Abs(Mathf.Sin(2f * Mathf.PI * (across * 3f + 0.08f * Mathf.Sin(2f * Mathf.PI * (u * 2f + plank * 0.3f))))), 8f);
                Color c = Color.Lerp(honey, dark, 0.15f + 0.25f * tint[plank] + 0.2f * grain);
                // Tahtalar arası ince çizgi ve tahta başına bir ek yeri
                float edge = Mathf.Min(across, 1f - across) * size / planks;
                float joint = Mathf.Abs(Frac(u - seam[plank] + 0.5f) - 0.5f) * size;
                if (edge < 1.5f || joint < 1.2f) c *= 0.72f;
                pixels[y * size + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        string path = $"{TextureFolder}/T_WoodPlanks.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Frac(float value) => value - Mathf.Floor(value);

    static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
