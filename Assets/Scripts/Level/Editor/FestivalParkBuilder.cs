using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Menü: Temari > Build Festival Park
/// Level 1 "Sushi Festival Park": momentum ve savrulma üzerine kurulu, çok katlı ahşap skatepark.
///
/// Harita (tek parça WoodTerrain, yükseklikler):
///   Başlangıç Güvertesi (3 m) → Büyük İniş (kavisli, yatık) ya da düz rampa → Meydan (0 m, U oluk, dalgalar)
///   Meydan → dalgalı tırmanış → Batı Güvertesi (3 m) → Batı bağlantısı → Kuzey Güvertesi (5 m)
///   Meydan → uzun yatık viraj (rahat yol) ya da dik kicker (momentum kestirmesi) → Doğu Güvertesi (4 m) → Kuzey
///   Kuzey Güvertesi → zirve rampası → Servis Zirvesi (7 m, tabak ve torii)
///   Meydanın kuzeyindeki quarter pipe yalnızca yüksek hızla Kuzey Güvertesi'ne çıkarır (kestirme).
/// Beş chopstick farklı yüksekliklerde; her biri topu aşağıdaki bir yokuşa savurur.
/// Görsel: tahta döşeme, sakura ağaçları, fenerler, noren tezgâh, torii, dağlar ve gün batımı.
///
/// Var olan Temari, malzemeler, wasabi ve tabak taşınır (modellerine dokunulmaz).
/// Önceki haritalar silinmez, kapatılır. Tamamı Ctrl+Z ile geri alınır; kaydetmek (Ctrl+S) kullanıcıya kalır.
/// Haritayı kurulumdan sonra WoodTerrain'in Features listesinden düzenleyebilirsin.
/// </summary>
public static class FestivalParkBuilder
{
    const string RootName = "FestivalPark";
    const string Undo_ = "Build Festival Park";
    const string MaterialFolder = "Assets/Art/Materials/FestivalPark";
    static readonly Vector2 MapSize = new Vector2(72f, 60f);

    static readonly string[] OldObjects =
        { "WoodPark" };

    // Taşınacak objeler ve yerleri (x, z). Yükseklik zeminden alınır.
    static readonly (string name, Vector2 spot)[] Movables =
    {
        ("Temari",         new Vector2(-16f, -20f)),   // Başlangıç Güvertesi
        ("Pickup_Nori",    new Vector2(32.6f, -4f)),   // yatık virajın yüksek dış kenarı
        ("Pickup_Avocado", new Vector2(-27f, 16f)),    // Batı Güvertesi (dalgalı tırmanışla)
        ("Pickup_Shrimp",  new Vector2(1f, 2f)),       // Meydandaki U oluk
        ("Wasabi",         new Vector2(1.7f, -17.7f)), // Büyük İniş'in çizgisinde
        ("ServingPlate",   new Vector2(0f, 26f)),      // Servis Zirvesi
    };

    static Dictionary<string, Material> mats;

    [MenuItem("Temari/Build Festival Park")]
    static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!EditorUtility.DisplayDialog("Festival Park",
                $"Festival Park '{scene.name}' sahnesine kurulacak. Önceki haritalar kapatılır (silinmez).\n\n" +
                "Yedek için önce sahneyi kopyaladın mı?", "Kur", "Vazgeç"))
            return;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(Undo_);
        int undoGroup = Undo.GetCurrentGroup();

        LoadMaterials();
        GameObject chopstickPrefab = ChopstickPrefabBuilder.CreatePrefabAsset(); // taban ve 3 collider'lı güncel prefab

        // 1) Taşınacak objeler: zeminden yüksekliklerini eski yerlerinde ölç.
        var found = new Dictionary<string, Transform>();
        var heights = new Dictionary<string, float>();
        foreach (var (objectName, _) in Movables)
        {
            Transform t = LevelBuildTools.FindInScene(scene, objectName);
            if (t == null) { Debug.LogWarning($"Festival Park: '{objectName}' bulunamadı, atlandı."); continue; }
            found[objectName] = t;
            heights[objectName] = LevelBuildTools.HeightAboveGround(t);
        }

        // 2) Önceki kurulumu sil, eski haritaları ve başıboş chopstick'leri kapat.
        Transform old = LevelBuildTools.FindInScene(scene, RootName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        foreach (Transform t in found.Values)
            if (t.parent != null) Undo.SetTransformParent(t, null, Undo_);
        foreach (string oldName in OldObjects) LevelBuildTools.Deactivate(LevelBuildTools.FindInScene(scene, oldName), Undo_);
        foreach (GameObject rootObject in scene.GetRootGameObjects())
            if (rootObject.name.StartsWith("Hazard_Chopsticks")) LevelBuildTools.Deactivate(rootObject.transform, Undo_);

        // 3) Haritayı kur.
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, Undo_);
        WoodTerrain terrain = BuildTerrain(root.transform);
        BuildChevrons(root.transform, terrain);
        BuildChopsticks(root.transform, terrain, chopstickPrefab);
        BuildSurroundings(root.transform, terrain);

        // 4) Objeleri yeni yerlerine taşı.
        foreach (var (objectName, spot) in Movables)
        {
            if (!found.TryGetValue(objectName, out Transform t)) continue;
            Undo.RecordObject(t, Undo_);
            t.position = terrain.SurfacePoint(spot.x, spot.y) + Vector3.up * heights[objectName];
        }

        // 5) Doğuş, kamera (kuzeye, meydana bakar), level listesi, gün batımı.
        if (found.TryGetValue("Temari", out Transform temari))
            LevelBuildTools.SetupSpawnAndCamera(root.transform, temari, 0f, Undo_);
        LevelBuildTools.SetupLevelList(scene, Undo_);
        SetupSunset();

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = terrain.gameObject;
        Debug.Log("Festival Park kuruldu. Kontrol et ve sahneyi kaydet (Ctrl+S). Geri almak için Ctrl+Z.");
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
        terrain.size = MapSize;
        terrain.features = Layout();
        terrain.Rebuild();
        return terrain;
    }

    /// <summary>Harita şekilleri. Kurulumdan sonra WoodTerrain > Features'tan aynı değerler düzenlenebilir.</summary>
    static List<TerrainFeature> Layout() => new List<TerrainFeature>
    {
        // ---- Başlangıç (3 m) ve iki iniş ----
        Plateau("Start Deck", new Vector2(-12f, -20f), new Vector2(16f, 8f), 3f, TopSurface.Planks),
        Arc("Big Drop", new Vector2(-4f, -12f), 8f, 180f, 90f, 3f, 0f, 7f, 1.2f, 4f),        // doğuya çıkıp kuzeye kıvrılır
        Ramp("Plaza Ramp", new Vector2(-15f, -16f), new Vector2(-15f, -8f), 3f, 0f, 7f, 3f),  // orta eğim

        // ---- Batı: dalgalı tırmanış ve Batı Güvertesi (3 m) ----
        Ramp("Wave Climb", new Vector2(-10f, -2f), new Vector2(-22f, 10f), 0f, 3f, 7f, 4f),
        Plateau("West Deck", new Vector2(-26f, 14f), new Vector2(10f, 12f), 3f, TopSurface.Bamboo),

        // ---- Doğu: uzun yatık viraj (rahat) ya da dik kicker (kestirme) → Doğu Güvertesi (4 m) ----
        Arc("East Bank", new Vector2(24f, 1f), 7f, 180f, 1f, 0f, 4f, 7f, 1.5f, 4f),          // doğu kenarından U dönüş
        Plateau("East Deck", new Vector2(18f, 12f), new Vector2(14f, 12f), 4f, TopSurface.Hinoki),
        Ramp("Kicker", new Vector2(13f, -1f), new Vector2(13f, 9f), 0f, 4f, 6f, 2f),          // dik: momentum ister

        // ---- Kuzey Güvertesi (5 m) ve bağlantılar ----
        Plateau("North Deck", new Vector2(0f, 20f), new Vector2(18f, 8f), 5f, TopSurface.Planks),
        Ramp("West Link", new Vector2(-22f, 16f), new Vector2(-7f, 19f), 3f, 5f, 6f, 3f),
        Ramp("East Link", new Vector2(12f, 16f), new Vector2(7f, 19f), 4f, 5f, 6f, 3f),
        QuarterPipe("Deck Wall", new Vector2(-6f, 12f), new Vector2(6f, 12f), 4.5f, 3.5f, 2f), // hızla Kuzey'e kestirme

        // ---- Servis Zirvesi (7 m) ----
        Plateau("Serving Summit", new Vector2(0f, 25.5f), new Vector2(10f, 5f), 7f, TopSurface.Lacquer),
        Ramp("Summit Ramp", new Vector2(0f, 17f), new Vector2(0f, 23.5f), 5f, 7f, 5f, 2f),

        // ---- Meydanın ayrıntıları ----
        QuarterPipe("South Pipe", new Vector2(16f, -11f), new Vector2(6f, -11f), 2.5f, 3f, 3f), // savrulanı geri çevirir
        Halfpipe("Plaza Halfpipe", new Vector2(-6f, 2f), new Vector2(8f, 2f), 1.3f, 3f, 2.5f),
        Wave("Wave Climb Bumps", new Vector2(-10f, -2f), new Vector2(-22f, 10f), 0.6f, 7f, 5f),
        Wave("Plaza Rollers", new Vector2(8f, -6f), new Vector2(20f, -4f), 0.5f, 5f, 4f),
        Hill("Mound", new Vector2(-4f, 9f), new Vector2(6f, 5f), 0.8f),
    };

    static TerrainFeature Plateau(string n, Vector2 c, Vector2 s, float h, TopSurface top) =>
        new TerrainFeature { name = n, type = TerrainFeatureType.Plateau, center = c, size = s, height = h,
                             falloff = 2f, cornerRadius = 2f, topSurface = top };
    static TerrainFeature Ramp(string n, Vector2 a, Vector2 b, float h0, float h1, float w, float fo) =>
        new TerrainFeature { name = n, type = TerrainFeatureType.Ramp, start = a, end = b, height = h0, endHeight = h1,
                             width = w, falloff = fo };
    static TerrainFeature Arc(string n, Vector2 c, float r, float a0, float a1, float h0, float h1, float w, float bank, float fo) =>
        new TerrainFeature { name = n, type = TerrainFeatureType.Arc, center = c, radius = r, startAngle = a0, endAngle = a1,
                             height = h0, endHeight = h1, width = w, bankHeight = bank, falloff = fo };
    static TerrainFeature Wave(string n, Vector2 a, Vector2 b, float h, float w, float wl) =>
        new TerrainFeature { name = n, type = TerrainFeatureType.Wave, start = a, end = b, height = h, width = w,
                             wavelength = wl, falloff = 2f };
    static TerrainFeature Hill(string n, Vector2 c, Vector2 s, float h) =>
        new TerrainFeature { name = n, type = TerrainFeatureType.Hill, center = c, size = s, height = h };
    static TerrainFeature Halfpipe(string n, Vector2 a, Vector2 b, float depth, float floor, float wall) =>
        new TerrainFeature { name = n, type = TerrainFeatureType.Halfpipe, start = a, end = b, height = depth,
                             width = floor, falloff = wall };
    static TerrainFeature QuarterPipe(string n, Vector2 a, Vector2 b, float h, float curve, float fo) =>
        new TerrainFeature { name = n, type = TerrainFeatureType.QuarterPipe, start = a, end = b, height = h,
                             width = curve, falloff = fo };

    // ------------------------------------------------------------------ rampa okları

    /// <summary>Çıkış yönünü gösteren krem oklar (collider yok, yüzeyin 2 cm üstünde: takılmaz).</summary>
    static void BuildChevrons(Transform root, WoodTerrain terrain)
    {
        Transform group = LevelBuildTools.Group("RampArrows", root);
        foreach (TerrainFeature f in terrain.features)
        {
            bool uphill = f.type == TerrainFeatureType.Ramp && f.endHeight > f.height;
            bool pipe = f.type == TerrainFeatureType.QuarterPipe;
            if (!uphill && !pipe) continue;

            for (int i = 0; i < 3; i++)
            {
                Vector2 spot, dir;
                if (uphill)
                {
                    spot = Vector2.Lerp(f.start, f.end, 0.3f + 0.2f * i);
                    dir = (f.end - f.start).normalized;
                }
                else
                {
                    // Quarter pipe: oklar yolun ortasında, kavis boyunca yukarı
                    Vector2 along = (f.end - f.start).normalized;
                    dir = new Vector2(-along.y, along.x);
                    spot = (f.start + f.end) * 0.5f + dir * (f.width * (0.25f + 0.25f * i));
                }
                Vector3 p = terrain.SurfacePoint(spot.x, spot.y);
                Vector3 n = terrain.NormalAt(spot.x, spot.y);
                Vector3 forward = Vector3.ProjectOnPlane(new Vector3(dir.x, 0f, dir.y), n).normalized;
                Chevron(group, p + n * 0.02f, Quaternion.LookRotation(forward, n));
            }
        }
    }

    static void Chevron(Transform parent, Vector3 position, Quaternion rotation)
    {
        var chevron = new GameObject("Arrow").transform;
        chevron.SetParent(parent, false);
        chevron.SetPositionAndRotation(position, rotation);
        for (int side = -1; side <= 1; side += 2)
        {
            Quaternion arm = rotation * Quaternion.Euler(0f, side * 38f, 0f);
            Vector3 offset = arm * new Vector3(0f, 0f, -0.45f);
            LevelBuildTools.Primitive(PrimitiveType.Cube, "Arm", chevron, position + offset,
                                      new Vector3(0.22f, 0.02f, 1.0f), M("Arrow"), false, arm);
        }
    }

    // ------------------------------------------------------------------ chopstick'ler

    static void BuildChopsticks(Transform root, WoodTerrain terrain, GameObject prefab)
    {
        Transform group = LevelBuildTools.Group("Hazards", root);
        // ad, yer (x, z), kollar, uzunluk, pivot, dönüş çarpanı (eksi = ters), yüzeye yatık mı, çubuk yüksekliği
        Place("Chopstick_StartEdge", new Vector2(-6f, -18f), ArmLayout.Single, 5f, 0.08f, 1.0f, false, 0.5f); // güverteden Büyük İniş'e savurur
        Place("Chopstick_WestDeck", new Vector2(-25f, 12f), ArmLayout.Pair, 6f, 0.5f, 1.1f, false, 0.5f);    // dalgalı yokuşa savurur
        Place("Chopstick_Plaza", new Vector2(-8f, -4f), ArmLayout.Cross, 5f, 0.5f, 0.9f, false, 0.5f);       // meydan: U oluğa / quarter pipe'a
        Place("Chopstick_EastBank", new Vector2(31f, 1f), ArmLayout.Pair, 4f, 0.5f, -1.2f, true, 0.6f);     // yatık virajın yüzeyinde
        Place("Chopstick_Summit", new Vector2(3f, 19.5f), ArmLayout.Pair, 6f, 0.5f, 1.3f, false, 0.5f);     // zirve rampasının yanında

        void Place(string name, Vector2 spot, ArmLayout arms, float length, float pivot, float speed, bool alignToSlope, float height)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            instance.name = name;
            Vector3 up = alignToSlope ? terrain.NormalAt(spot.x, spot.y) : Vector3.up;
            instance.transform.SetPositionAndRotation(terrain.SurfacePoint(spot.x, spot.y), Quaternion.FromToRotation(Vector3.up, up));
            instance.transform.localScale = ChopstickPrefabBuilder.DefaultScale;

            var model = instance.GetComponent<ChopstickModel>();
            var so = new SerializedObject(model);
            so.FindProperty("arms").enumValueIndex = (int)arms;
            so.FindProperty("length").floatValue = length;
            so.FindProperty("pivot").floatValue = pivot;
            so.FindProperty("height").floatValue = height;
            so.ApplyModifiedPropertiesWithoutUndo();
            model.Rebuild();

            var spinner = new SerializedObject(instance.GetComponent<SpinningChopsticks>());
            spinner.FindProperty("speedMultiplier").floatValue = speed;
            spinner.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ------------------------------------------------------------------ çevre

    static void BuildSurroundings(Transform root, WoodTerrain terrain)
    {
        // Haritanın çevresinde, kenar dudağıyla aynı yükseklikte festival döşemesi (collider'lı).
        // Kenardan taşan top buraya düşer ve geri yuvarlanabilir.
        Transform ground = LevelBuildTools.Group("FestivalGround", root);
        float hx = MapSize.x * 0.5f, hz = MapSize.y * 0.5f, ring = 14f, top = terrain.lipHeight;
        LevelBuildTools.PlanarSlab("Ground_North", ground, Rect.MinMaxRect(-hx - ring, hz, hx + ring, hz + ring), top, 3f, M("Deck"));
        LevelBuildTools.PlanarSlab("Ground_South", ground, Rect.MinMaxRect(-hx - ring, -hz - ring, hx + ring, -hz), top, 3f, M("Deck"));
        LevelBuildTools.PlanarSlab("Ground_West", ground, Rect.MinMaxRect(-hx - ring, -hz, -hx, hz), top, 3f, M("Deck"));
        LevelBuildTools.PlanarSlab("Ground_East", ground, Rect.MinMaxRect(hx, -hz, hx + ring, hz), top, 3f, M("Deck"));

        // Torii: Servis Zirvesi'nin arkasında
        Transform props = LevelBuildTools.Group("Decor", root);
        Torii(props, new Vector3(0f, top, hz + 3f));

        // Noren tezgâhı: başlangıcın batısında
        FoodStall(props, new Vector3(-hx - 6f, top, -18f));

        // Sakura ağaçları: köşelerde ve kenar boyunca (oynanış alanının dışında)
        var random = new System.Random(3);
        Vector2[] trees =
        {
            new Vector2(-hx - 5f, -hz - 4f), new Vector2(hx + 5f, -hz - 5f), new Vector2(-hx - 6f, hz + 5f),
            new Vector2(hx + 6f, hz + 4f), new Vector2(-14f, hz + 7f), new Vector2(15f, hz + 8f),
            new Vector2(-hx - 7f, 6f), new Vector2(hx + 7f, 12f), new Vector2(4f, -hz - 7f),
        };
        foreach (Vector2 t in trees) SakuraTree(props, new Vector3(t.x, top, t.y), random);

        // Bambu kümeleri
        Vector2[] bamboo = { new Vector2(-hx - 9f, -6f), new Vector2(hx + 9f, -14f), new Vector2(-24f, hz + 9f), new Vector2(26f, -hz - 9f) };
        foreach (Vector2 b in bamboo) BambooCluster(props, new Vector3(b.x, top, b.y), random);

        // Fenerler: güverte köşelerinde ve festival döşemesi boyunca
        Vector2[] lanternsOnMap =
        {
            new Vector2(-19f, -23f), new Vector2(-5f, -23f), new Vector2(-30.5f, 19.5f), new Vector2(24.5f, 17.5f),
            new Vector2(-8.5f, 23.5f), new Vector2(8.5f, 23.5f), new Vector2(-4.5f, 27.5f), new Vector2(4.5f, 27.5f),
        };
        foreach (Vector2 l in lanternsOnMap) Lantern(props, terrain.SurfacePoint(l.x, l.y));
        for (float x = -hx; x <= hx; x += 12f)
        {
            Lantern(props, new Vector3(x, top, -hz - 2f));
            Lantern(props, new Vector3(x, top, hz + 2f));
        }

        // Uzakta dağlar (sis içinde kaybolur)
        Transform mountains = LevelBuildTools.Group("Mountains", root);
        for (int i = 0; i < 9; i++)
        {
            float angle = -70f + i * 140f / 8f + (float)random.NextDouble() * 8f;
            float distance = 170f + (float)random.NextDouble() * 70f;
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            float width = 90f + (float)random.NextDouble() * 80f, height = 45f + (float)random.NextDouble() * 40f;
            LevelBuildTools.Primitive(PrimitiveType.Sphere, "Mountain", mountains, dir * distance + Vector3.down * 10f,
                                      new Vector3(width, height * 2f, width * 0.6f), M(i % 2 == 0 ? "Mountain" : "MountainFar"));
        }
    }

    static void Torii(Transform parent, Vector3 basePoint)
    {
        var torii = LevelBuildTools.Group("Torii", parent);
        torii.position = basePoint;
        for (int side = -1; side <= 1; side += 2)
            LevelBuildTools.Primitive(PrimitiveType.Cylinder, "Pillar", torii, basePoint + new Vector3(side * 4.5f, 4.2f, 0f),
                                      new Vector3(0.7f, 4.2f, 0.7f), M("ToriiRed"));
        LevelBuildTools.Primitive(PrimitiveType.Cube, "Kasagi", torii, basePoint + Vector3.up * 8.7f,
                                  new Vector3(12.5f, 0.55f, 1.0f), M("ToriiBlack"));
        LevelBuildTools.Primitive(PrimitiveType.Cube, "Shimaki", torii, basePoint + Vector3.up * 8.2f,
                                  new Vector3(11.5f, 0.45f, 0.85f), M("ToriiRed"));
        LevelBuildTools.Primitive(PrimitiveType.Cube, "Nuki", torii, basePoint + Vector3.up * 6.8f,
                                  new Vector3(10.5f, 0.4f, 0.5f), M("ToriiRed"));
    }

    static void FoodStall(Transform parent, Vector3 basePoint)
    {
        var stall = LevelBuildTools.Group("NorenStall", parent);
        stall.position = basePoint;
        LevelBuildTools.Primitive(PrimitiveType.Cube, "Counter", stall, basePoint + new Vector3(0f, 0.6f, 0f), new Vector3(2.4f, 1.2f, 5f), M("WoodDark"));
        LevelBuildTools.Primitive(PrimitiveType.Cube, "CounterTop", stall, basePoint + new Vector3(0.2f, 1.25f, 0f), new Vector3(2.8f, 0.1f, 5.4f), M("Hinoki"));
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? -1.2f : 1.4f, z = i % 2 == 0 ? -2.6f : 2.6f;
            LevelBuildTools.Primitive(PrimitiveType.Cube, "Post", stall, basePoint + new Vector3(x, 1.6f, z), new Vector3(0.2f, 3.2f, 0.2f), M("WoodDark"));
        }
        LevelBuildTools.Primitive(PrimitiveType.Cube, "Roof", stall, basePoint + new Vector3(0.2f, 3.35f, 0f), new Vector3(3.6f, 0.25f, 6.2f),
                                  M("RoofDark"), false, Quaternion.Euler(0f, 0f, -10f));
        // Noren: tezgâhın önünde (haritaya bakan yüz) asılı üç kumaş
        for (int i = -1; i <= 1; i++)
            LevelBuildTools.Primitive(PrimitiveType.Cube, "Noren", stall, basePoint + new Vector3(1.55f, 2.55f, i * 1.6f),
                                      new Vector3(0.04f, 1.1f, 1.5f), M("Noren"));
        for (int i = -1; i <= 1; i++)
            LevelBuildTools.Primitive(PrimitiveType.Cylinder, "NorenMark", stall, basePoint + new Vector3(1.58f, 2.5f, i * 1.6f),
                                      new Vector3(0.6f, 0.01f, 0.6f), M("Cream"), false, Quaternion.Euler(0f, 0f, 90f));
        Lantern(stall, basePoint + new Vector3(1.6f, 0f, 3.2f));
    }

    static void SakuraTree(Transform parent, Vector3 basePoint, System.Random random)
    {
        var tree = LevelBuildTools.Group("SakuraTree", parent);
        tree.position = basePoint;
        float height = 4f + (float)random.NextDouble() * 1.5f;
        LevelBuildTools.Primitive(PrimitiveType.Cylinder, "Trunk", tree, basePoint + Vector3.up * (height * 0.5f),
                                  new Vector3(0.6f, height * 0.5f, 0.6f), M("Trunk"), false,
                                  Quaternion.Euler((float)random.NextDouble() * 8f - 4f, 0f, (float)random.NextDouble() * 8f - 4f));
        for (int i = 0; i < 9; i++)
        {
            Vector3 offset = new Vector3((float)random.NextDouble() * 4f - 2f, (float)random.NextDouble() * 1.6f, (float)random.NextDouble() * 4f - 2f);
            float size = 2.2f + (float)random.NextDouble() * 1.6f;
            LevelBuildTools.Primitive(PrimitiveType.Sphere, "Blossom", tree, basePoint + Vector3.up * (height + 0.6f) + offset,
                                      Vector3.one * size, M(i % 3 == 0 ? "SakuraDeep" : "Sakura"));
        }
    }

    static void BambooCluster(Transform parent, Vector3 basePoint, System.Random random)
    {
        var cluster = LevelBuildTools.Group("Bamboo", parent);
        cluster.position = basePoint;
        for (int i = 0; i < 9; i++)
        {
            Vector3 p = basePoint + new Vector3((float)random.NextDouble() * 4f - 2f, 0f, (float)random.NextDouble() * 4f - 2f);
            float h = 6f + (float)random.NextDouble() * 4f;
            LevelBuildTools.Primitive(PrimitiveType.Cylinder, "Stalk", cluster, p + Vector3.up * (h * 0.5f),
                                      new Vector3(0.28f, h * 0.5f, 0.28f), M(i % 3 == 0 ? "BambooDark" : "BambooStalk"));
        }
    }

    /// <summary>Bambu direkte kırmızı kağıt fener (collider yok).</summary>
    static void Lantern(Transform parent, Vector3 ground)
    {
        var lantern = LevelBuildTools.Group("Lantern", parent);
        lantern.position = ground;
        LevelBuildTools.Primitive(PrimitiveType.Cylinder, "Pole", lantern, ground + Vector3.up * 1.3f, new Vector3(0.12f, 1.3f, 0.12f), M("BambooStalk"));
        LevelBuildTools.Primitive(PrimitiveType.Sphere, "Body", lantern, ground + Vector3.up * 2.8f, new Vector3(0.75f, 0.95f, 0.75f), M("LanternGlow"));
        LevelBuildTools.Primitive(PrimitiveType.Cylinder, "CapTop", lantern, ground + Vector3.up * 3.27f, new Vector3(0.4f, 0.04f, 0.4f), M("ToriiBlack"));
        LevelBuildTools.Primitive(PrimitiveType.Cylinder, "CapBottom", lantern, ground + Vector3.up * 2.33f, new Vector3(0.4f, 0.04f, 0.4f), M("ToriiBlack"));
    }

    // ------------------------------------------------------------------ gün batımı

    /// <summary>Sıcak gün batımı: prosedürel gökyüzü, şeftali rengi sis, alçak turuncu güneş.</summary>
    static void SetupSunset()
    {
        var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "Sky_FestivalSunset" };
        sky.SetColor("_SkyTint", new Color(0.95f, 0.62f, 0.60f));
        sky.SetColor("_GroundColor", new Color(0.55f, 0.42f, 0.45f));
        sky.SetFloat("_AtmosphereThickness", 1.5f);
        sky.SetFloat("_Exposure", 1.25f);
        sky.SetFloat("_SunSize", 0.05f);
        string path = $"{MaterialFolder}/Sky_FestivalSunset.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) { existing.CopyPropertiesFromMaterial(sky); sky = existing; EditorUtility.SetDirty(sky); }
        else AssetDatabase.CreateAsset(sky, path);

        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.88f, 0.80f, 0.90f);
        RenderSettings.ambientEquatorColor = new Color(0.98f, 0.82f, 0.72f);
        RenderSettings.ambientGroundColor = new Color(0.55f, 0.40f, 0.34f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.98f, 0.80f, 0.74f);
        RenderSettings.fogStartDistance = 80f;
        RenderSettings.fogEndDistance = 280f;

        foreach (Light light in Object.FindObjectsOfType<Light>())
        {
            if (light.type != LightType.Directional) continue;
            Undo.RecordObject(light, Undo_);
            Undo.RecordObject(light.transform, Undo_);
            light.color = new Color(1f, 0.84f, 0.68f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(28f, -35f, 0f);
            RenderSettings.sun = light;
            break;
        }
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ malzemeler

    static Material M(string name) => mats[name];

    static void LoadMaterials()
    {
        Texture2D planks = LevelBuildTools.SaveTexture(DrawPlanks(), "T_FestivalPlanks");
        mats = new Dictionary<string, Material>();
        void Make(string n, Color c, Texture2D t = null, float s = 0.15f) => mats[n] = LevelBuildTools.MakeMaterial(MaterialFolder, n, c, t, s);

        // Zemin (doku x renk)
        Make("PlankLight", new Color(1.00f, 0.97f, 0.93f), planks);
        Make("PlankRamp", new Color(0.88f, 0.76f, 0.64f), planks);
        Make("Panel", new Color(0.97f, 0.91f, 0.81f));
        Make("BambooMat", new Color(0.76f, 0.88f, 0.60f), planks);
        Make("Lacquer", new Color(0.86f, 0.30f, 0.36f), null, 0.40f);
        Make("Hinoki", new Color(1.06f, 1.00f, 0.86f), planks);
        Make("Deck", new Color(0.80f, 0.66f, 0.54f), planks);
        Make("Arrow", new Color(1.00f, 0.95f, 0.87f));
        // Süsler
        Make("Sakura", new Color(0.99f, 0.78f, 0.84f), null, 0.05f);
        Make("SakuraDeep", new Color(0.96f, 0.64f, 0.75f), null, 0.05f);
        Make("Trunk", new Color(0.42f, 0.29f, 0.24f));
        Make("ToriiRed", new Color(0.84f, 0.22f, 0.22f), null, 0.30f);
        Make("ToriiBlack", new Color(0.20f, 0.13f, 0.13f), null, 0.30f);
        Make("Noren", new Color(0.86f, 0.27f, 0.32f), null, 0.05f);
        Make("Cream", new Color(1.00f, 0.95f, 0.86f), null, 0.05f);
        Make("WoodDark", new Color(0.55f, 0.37f, 0.25f));
        Make("RoofDark", new Color(0.32f, 0.23f, 0.21f));
        Make("BambooStalk", new Color(0.58f, 0.74f, 0.40f), null, 0.25f);
        Make("BambooDark", new Color(0.42f, 0.58f, 0.30f), null, 0.25f);
        Make("Mountain", new Color(0.66f, 0.54f, 0.66f), null, 0f);
        Make("MountainFar", new Color(0.78f, 0.65f, 0.74f), null, 0f);

        // Fener: içten ışıyan kağıt (emisyon)
        Make("LanternGlow", new Color(0.98f, 0.45f, 0.40f), null, 0.10f);
        Material glow = mats["LanternGlow"];
        glow.EnableKeyword("_EMISSION");
        if (glow.HasProperty("_EmissionColor")) glow.SetColor("_EmissionColor", new Color(1.0f, 0.55f, 0.35f) * 0.9f);
        glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(glow);
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// Belirgin ahşap döşeme dokusu (2 m x 2 m): 8 tahta, koyu derzler, kaydırılmış ek yerleri,
    /// tahtadan tahtaya ton farkı ve damarlar. Derzler yalnızca dokudadır; yüzey düzdür, top takılmaz.
    /// </summary>
    static Texture2D DrawPlanks()
    {
        const int size = 512, planks = 8;
        var honey = new Color(0.95f, 0.78f, 0.55f);
        var dark = new Color(0.70f, 0.50f, 0.31f);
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
            float across = v - plank;
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float wobble = 0.06f * Mathf.Sin(2f * Mathf.PI * (u * 2f + plank * 0.37f));
                float grain = Mathf.Pow(Mathf.Abs(Mathf.Sin(2f * Mathf.PI * (across * 4f + wobble))), 10f);
                float knot = Mathf.Exp(-Mathf.Pow((LevelBuildTools.Frac(u + tint[plank]) - 0.5f) * 14f, 2f) - Mathf.Pow((across - 0.5f) * 5f, 2f));
                Color c = Color.Lerp(honey, dark, 0.10f + 0.35f * tint[plank] + 0.25f * grain + 0.25f * knot);
                float edge = Mathf.Min(across, 1f - across) * size / planks;            // tahta kenarına piksel uzaklığı
                float joint = Mathf.Abs(LevelBuildTools.Frac(u - seam[plank] + 0.5f) - 0.5f) * size;
                if (edge < 2.2f || joint < 1.6f) c *= 0.62f;                             // derz
                else if (edge < 4f) c *= 0.9f;                                           // yuvarlatılmış kenar gölgesi
                pixels[y * size + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}
