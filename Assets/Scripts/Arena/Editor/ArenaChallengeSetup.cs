using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Temari > SE417 > Setup Challenge Content (level owner, once): Challenge Mode veri asset'lerini ve arenadaki
/// Arena_Challenge grubunu kurar. Var olan asset'lerin üzerine yazmaz; sahne grubu varsa yeniden kurmaz
/// (elle yapılan yerleşim korunur). Toplanabilir noktaları v03/v04 plan listesindedir (themed_layout.json),
/// zemine raycast ile oturtulur.
/// </summary>
public static class ArenaChallengeSetup
{
    const string ArenaScene = "Assets/Scenes/SE417_OpenArena.unity";
    const string SettingsPath = "Assets/Settings/Arena/Challenge.asset";
    const string CollectibleFolder = "Assets/Data/Arena/Collectibles";
    const string WasabiDataFolder = "Assets/Data/Arena/Wasabi";
    const string WasabiSettingsFolder = "Assets/Settings/Arena/Wasabi";
    const string LevelListPath = "Assets/Data/Arena/LevelList_SE417.asset";
    const string WasabiPrefab = "Assets/Prefabs/Hazards/Hazard_Wasabi_Kitchen.prefab";
    const string WasabiBaseSettings = "Assets/Settings/WasabiSettings_Kitchen.asset";
    const string GroupName = "Arena_Challenge";

    // Plan noktaları (Unity x, y, z; themed_layout.json "geometry.collectibles"). y yalnız raycast başlangıcıdır.
    static readonly (string tier, Vector3 p)[] Spots =
    {
        ("trail", new Vector3(56.98f, 2.19f, 33.33f)), ("trail", new Vector3(39.54f, 6.48f, 34.74f)), ("trail", new Vector3(27.86f, 9.32f, 46.37f)),
        ("trail", new Vector3(26.58f, 12.17f, 61.78f)), ("trail", new Vector3(60.62f, 1.96f, 25.69f)), ("trail", new Vector3(54.59f, 1.7f, 7.19f)),
        ("trail", new Vector3(53.27f, 1.7f, -10.34f)), ("trail", new Vector3(-18.5f, 5.38f, 0f)), ("trail", new Vector3(18.5f, 5.38f, 0f)),
        ("trail", new Vector3(-33.04f, 1.57f, 29.08f)), ("trail", new Vector3(-23.96f, 1.57f, 36.92f)), ("trail", new Vector3(34f, 1.5f, 10f)),
        ("trail", new Vector3(-4f, 1.41f, 76f)), ("trail", new Vector3(-20f, 1.27f, -38f)), ("trail", new Vector3(-24f, 2.59f, -2f)),
        ("trail", new Vector3(24f, 1.42f, -40f)),
        ("flow", new Vector3(61.78f, 3.32f, 11.11f)), ("flow", new Vector3(48.78f, 3.34f, 11.11f)), ("flow", new Vector3(46.58f, 4.5f, -21.94f)),
        ("flow", new Vector3(20.3f, 3.34f, -62.28f)), ("flow", new Vector3(-31.92f, 4.5f, -11.92f)), ("flow", new Vector3(-46.6f, 6.9f, -18f)),
        ("flow", new Vector3(-39.39f, 6.8f, 36.81f)), ("flow", new Vector3(-18.37f, 6.77f, 28.54f)), ("flow", new Vector3(75f, 6.85f, -3f)),
        ("flow", new Vector3(-4f, 6.33f, -44f)), ("flow", new Vector3(19.42f, 3.51f, 41.5f)),
        ("explore", new Vector3(6.87f, 0.8f, -65.34f)), ("explore", new Vector3(-24.9f, 0.4f, -56.5f)), ("explore", new Vector3(-53f, 0.41f, -24f)),
        ("explore", new Vector3(34f, 1.89f, -36f)), ("explore", new Vector3(0f, 3.96f, 22.5f)), ("explore", new Vector3(-66f, 0.88f, 6f)),
        ("explore", new Vector3(86f, 1.39f, 18f)), ("explore", new Vector3(-74f, -0.15f, 44f)), ("explore", new Vector3(-6f, 1.2f, 88f)),
        ("explore", new Vector3(44f, 1.8f, -76f)), ("explore", new Vector3(-36.83f, 1.37f, 25.81f)),
        ("mastery", new Vector3(48f, 23.5f, 52f)), ("mastery", new Vector3(49.82f, 20f, 47.66f)), ("mastery", new Vector3(0f, 17.9f, 3.6f)),
        ("mastery", new Vector3(0f, 21.7f, 8f)), ("mastery", new Vector3(-36.34f, 7.17f, 13.01f)), ("mastery", new Vector3(-38f, 6.7f, -18f)),
        ("mastery", new Vector3(-36.83f, 7.4f, 25.81f)),
    };

    // Wasabi doğma noktaları (öncelik sırasıyla; preset'in maxWasabi'si ilk N'i alır).
    static readonly (string variant, ChallengeDifficulty min, Vector2 xz)[] WasabiSpots =
    {
        ("Wanderer", ChallengeDifficulty.Easy, new Vector2(-20f, -38f)),
        ("Guard", ChallengeDifficulty.Easy, new Vector2(-30f, -24f)),
        ("Wanderer", ChallengeDifficulty.Normal, new Vector2(34f, 14f)),
        ("Guard", ChallengeDifficulty.Normal, new Vector2(-22f, 8f)),
        ("Hunter", ChallengeDifficulty.Hard, new Vector2(-58f, 20f)),
        ("Wanderer", ChallengeDifficulty.Hard, new Vector2(-28f, 32f)),
        ("Hunter", ChallengeDifficulty.Impossible, new Vector2(40f, -20f)),
        ("Guard", ChallengeDifficulty.Impossible, new Vector2(20f, -48f)),
    };

    [MenuItem("Temari/SE417/Setup Challenge Content (level owner, once)")]
    public static void SetupMenu()
    {
        string report = Setup();
        Debug.Log(report);
        EditorUtility.DisplayDialog("Challenge Setup", report.Length > 1500 ? report.Substring(0, 1500) + "…" : report, "OK");
    }

    public static string Setup()
    {
        var log = new StringBuilder("Challenge setup:\n");
        if (EditorSceneManager.GetActiveScene().path != ArenaScene) return "Open SE417_OpenArena first.";

        EnsureFolder(CollectibleFolder); EnsureFolder(WasabiDataFolder); EnsureFolder(WasabiSettingsFolder);

        // ---- veri
        var settings = AssetDatabase.LoadAssetAtPath<ChallengeSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<ChallengeSettings>();
            settings.ResetToDefaults();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            log.AppendLine("+ " + SettingsPath);
        }

        CollectibleDefinition petal = Def("Collectible_SakuraPetal", "Sakura Petal", CollectibleRarity.Common, 10, 0, false,
            CollectibleDefinition.PlaceholderShape.Disc, new Color(1f, 0.72f, 0.8f), 0.7f, false, log);
        CollectibleDefinition senbei = Def("Collectible_Senbei", "Golden Senbei", CollectibleRarity.Uncommon, 25, 20, false,
            CollectibleDefinition.PlaceholderShape.Disc, new Color(0.86f, 0.62f, 0.32f), 0.9f, false, log);
        CollectibleDefinition mochi = Def("Collectible_StarMochi", "Star Mochi", CollectibleRarity.Rare, 60, 40, false,
            CollectibleDefinition.PlaceholderShape.Sphere, new Color(1f, 0.86f, 0.5f), 0.9f, true, log);
        CollectibleDefinition kin = Def("Collectible_KinTemari", "Kin-Temari", CollectibleRarity.Legendary, 250, 0, true,
            CollectibleDefinition.PlaceholderShape.Sphere, new Color(1f, 0.76f, 0.3f), 1.1f, true, log);

        var variants = new Dictionary<string, WasabiVariant>
        {
            { "Wanderer", Variant("Wanderer", "Roams a wide area slowly; gives up quickly.", log, s => {
                s.roamRadius = 16f; s.detectRadius = 7f; s.loseRadius = 10f; s.chaseSpeed = 3.4f; s.wanderSpeed = 1.3f; s.forgetSeconds = 3f; }) },
            { "Guard", Variant("Guard", "Stays near its post; fast short chases, returns home.", log, s => {
                s.roamRadius = 6f; s.detectRadius = 9f; s.loseRadius = 12f; s.chaseSpeed = 4.2f; s.wanderSpeed = 0.9f; s.forgetSeconds = 2f; }) },
            { "Hunter", Variant("Hunter", "Sees far, chases long. Outrun it with boost or lose it on high ground.", log, s => {
                s.roamRadius = 30f; s.detectRadius = 13f; s.loseRadius = 18f; s.chaseSpeed = 5.2f; s.wanderSpeed = 1.8f; s.forgetSeconds = 6f;
                s.maxHeightDifference = 4.5f; }) },
        };

        // Kapanış: tekrar/menü akışı yalnız arenayı içeren bir level listesiyle (Adventure listesi değişmez).
        var levelList = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
        if (levelList == null)
        {
            levelList = ScriptableObject.CreateInstance<LevelList>();
            levelList.scenes = new List<string> { "SE417_OpenArena" };
            levelList.mainMenuScene = "MainMenu";
            AssetDatabase.CreateAsset(levelList, LevelListPath);
            log.AppendLine("+ " + LevelListPath);
        }
        AssetDatabase.SaveAssets();

        // Build Settings değişmez (SE417 kararı); editörde Retry, GameManager.ReloadLevel ile sahne yolundan yüklenir.

        // ---- sahne
        if (GameObject.Find(GroupName) != null)
        {
            log.AppendLine("= " + GroupName + " already exists; scene not changed.");
            return log.ToString();
        }
        var group = new GameObject(GroupName);
        Undo.RegisterCreatedObjectUndo(group, "Setup Challenge");

        var gm = Object.FindObjectOfType<GameManager>();
        if (gm != null)
        {
            var so = new SerializedObject(gm);
            so.FindProperty("levelList").objectReferenceValue = levelList;
            so.ApplyModifiedProperties();
        }

        var managerGo = new GameObject("ChallengeManager");
        managerGo.transform.SetParent(group.transform, false);
        var manager = managerGo.AddComponent<ChallengeManager>();
        var mso = new SerializedObject(manager);
        mso.FindProperty("settings").objectReferenceValue = settings;
        mso.FindProperty("temariHealth").objectReferenceValue = Object.FindObjectOfType<TemariHealth>();
        mso.ApplyModifiedProperties();

        var hud = managerGo.AddComponent<ChallengeHUD>();
        var hso = new SerializedObject(hud);
        hso.FindProperty("theme").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UiTheme>("Assets/Settings/UiTheme.asset");
        hso.ApplyModifiedProperties();

        // Toplanabilirler
        var collectRoot = new GameObject("Collectibles").transform;
        collectRoot.SetParent(group.transform, false);
        int placed = 0, flagged = 0;
        var counters = new Dictionary<string, int>();
        foreach (var spot in Spots)
        {
            CollectibleDefinition def = spot.tier == "mastery" ? mochi : spot.tier == "explore" ? senbei : petal;
            if (!Ground(spot.p + Vector3.up * 6f, 14f, out RaycastHit hit)) { log.AppendLine($"! no ground at {spot.p}"); flagged++; continue; }
            if (Mathf.Abs(hit.point.y - spot.p.y) > 3.5f) { log.AppendLine($"? {spot.tier} {spot.p:F1}: ground at {hit.point.y:F1} on {hit.collider.name}"); flagged++; }
            string region = Region(hit.point);
            counters.TryGetValue(region, out int n); counters[region] = n + 1;
            Transform parent = collectRoot.Find(region);
            if (parent == null) { parent = new GameObject(region).transform; parent.SetParent(collectRoot, false); }
            var c = new GameObject($"{def.name.Replace("Collectible_", "")}_{region}_{n + 1:00}").AddComponent<ChallengeCollectible>();
            c.transform.SetParent(parent, true);
            c.transform.position = hit.point + Vector3.up * 1.0f;
            c.Setup(def, region, ChallengeDifficulty.Easy, ChallengeDifficulty.Impossible);
            placed++;
        }

        // Nadir ödül: şelalenin arkasındaki mağara (tavanın altından zemine).
        GameObject roof = GameObject.Find("SakuraRiver_Cave_Roof");
        if (roof != null && roof.GetComponent<Renderer>() != null)
        {
            Bounds b = roof.GetComponent<Renderer>().bounds;
            Vector3 from = new Vector3(b.center.x, b.min.y - 0.4f, b.center.z);
            if (Ground(from, 6f, out RaycastHit hit))
            {
                Transform parent = new GameObject("Cave").transform; parent.SetParent(collectRoot, false);
                var c = new GameObject("KinTemari_Cave").AddComponent<ChallengeCollectible>();
                c.transform.SetParent(parent, true);
                c.transform.position = hit.point + Vector3.up * 1.1f;
                c.Setup(kin, "Cave", ChallengeDifficulty.Easy, ChallengeDifficulty.Impossible);
                placed++;
                log.AppendLine($"+ Kin-Temari in the cave at {c.transform.position:F1} (floor {hit.collider.name})");
            }
            else log.AppendLine("! cave floor not found");
        }
        else log.AppendLine("! SakuraRiver_Cave_Roof not found; rare reward not placed");

        // Wasabi
        var wasabiRoot = new GameObject("WasabiSpawns").transform;
        wasabiRoot.SetParent(group.transform, false);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WasabiPrefab);
        for (int i = 0; i < WasabiSpots.Length; i++)
        {
            var w = WasabiSpots[i];
            if (!Ground(new Vector3(w.xz.x, 40f, w.xz.y), 60f, out RaycastHit hit)) { log.AppendLine($"! no ground for wasabi {w.xz}"); continue; }
            if (hit.normal.y < 0.85f) log.AppendLine($"? wasabi {w.variant} at {w.xz} on a slope ({Vector3.Angle(hit.normal, Vector3.up):0}°, {hit.collider.name})");
            var s = new GameObject($"WasabiSpawn_{i:00}_{w.variant}_{w.min}").AddComponent<ChallengeWasabiSpawn>();
            s.transform.SetParent(wasabiRoot, true);
            s.transform.position = hit.point + Vector3.up * 0.1f;
            s.Setup(prefab, variants[w.variant], w.min, i);
        }

        EditorSceneManager.MarkSceneDirty(group.scene);
        log.AppendLine($"+ {placed} collectibles ({flagged} flagged), regions: " + string.Join(", ", counters.Select(kv => kv.Key + " " + kv.Value)));
        log.AppendLine($"+ {WasabiSpots.Length} wasabi spawns; GameManager level list → LevelList_SE417");
        return log.ToString();
    }

    static bool Ground(Vector3 from, float distance, out RaycastHit best)
    {
        best = default;
        var hits = Physics.RaycastAll(from, Vector3.down, distance, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        foreach (RaycastHit h in hits)
        {
            if (h.collider.GetComponentInParent<TemariController>() != null || h.collider.attachedRigidbody != null) continue;
            if (h.collider.name.Contains("SafetyWall")) continue;
            if (h.distance < nearest) { nearest = h.distance; best = h; }
        }
        return nearest < float.MaxValue;
    }

    static string Region(Vector3 p)
    {
        Vector2 xz = new Vector2(p.x, p.z);
        if (xz.magnitude < 22f) return "Castle";
        if (Vector2.Distance(xz, new Vector2(48f, 58f)) < 30f) return "Mountain";
        if (Vector2.Distance(xz, new Vector2(-38f, -18f)) < 14f) return "MochiGarden";
        if (p.x < -15f && p.z > 12f) return "Village";
        if (p.x > 44f && p.z < 15f && p.z > -25f) return "MomentumHills";
        if (xz.magnitude > 62f || p.z < -50f) return "FarBank";
        return "Meadow";
    }

    static CollectibleDefinition Def(string file, string name, CollectibleRarity rarity, int score, int firstBonus, bool rareReward,
                                     CollectibleDefinition.PlaceholderShape shape, Color color, float size, bool glow, StringBuilder log)
    {
        string path = $"{CollectibleFolder}/{file}.asset";
        var d = AssetDatabase.LoadAssetAtPath<CollectibleDefinition>(path);
        if (d != null) return d;
        d = ScriptableObject.CreateInstance<CollectibleDefinition>();
        d.displayName = name; d.rarity = rarity; d.score = score; d.firstFindBonus = firstBonus; d.countsAsRareReward = rareReward;
        d.placeholderShape = shape; d.color = color; d.size = size; d.glow = glow;
        if (rarity == CollectibleRarity.Legendary) { d.glowRange = 7f; d.glowIntensity = 2.2f; d.spinSpeed = 60f; d.bobHeight = 0.22f; }
        AssetDatabase.CreateAsset(d, path);
        log.AppendLine("+ " + path);
        return d;
    }

    static WasabiVariant Variant(string name, string description, StringBuilder log, System.Action<WasabiSettings> tune)
    {
        string settingsPath = $"{WasabiSettingsFolder}/WasabiSettings_Arena_{name}.asset";
        var s = AssetDatabase.LoadAssetAtPath<WasabiSettings>(settingsPath);
        if (s == null)
        {
            AssetDatabase.CopyAsset(WasabiBaseSettings, settingsPath);
            s = AssetDatabase.LoadAssetAtPath<WasabiSettings>(settingsPath);
            tune(s);
            EditorUtility.SetDirty(s);
            log.AppendLine("+ " + settingsPath);
        }
        string variantPath = $"{WasabiDataFolder}/WasabiVariant_{name}.asset";
        var v = AssetDatabase.LoadAssetAtPath<WasabiVariant>(variantPath);
        if (v != null) return v;
        v = ScriptableObject.CreateInstance<WasabiVariant>();
        v.displayName = name; v.description = description; v.settings = s;
        AssetDatabase.CreateAsset(v, variantPath);
        log.AppendLine("+ " + variantPath);
        return v;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
