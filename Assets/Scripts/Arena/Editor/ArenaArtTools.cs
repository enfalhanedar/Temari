using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.SceneManagement;

/// <summary>
/// SE417 iki kişilik çalışma düzeni (sanat tarafı ↔ seviye tarafı):
/// - Art Kit: sanat tarafının asset'leri (materyal eşlemesi, terrain yüzeyi, ortam profili, post-processing, ses)
///   ve sahneye tek prefab olarak giren Arena_Art. Sanat tarafı yalnız bunları değiştirir; arena sahnesine dokunmaz.
/// - Sanat sandbox'ı (SE417_ArtSandbox): Arena_Art'ın aynı prefab'ını ve arenanın kaydedilmeyen, salt görüntü bir
///   kopyasını açar. Sandbox'ta yapılan prefab ve asset değişiklikleri arenaya kendiliğinden yansır.
/// - Rol uyarısı: bu makinede rol "Art" seçiliyse arena sahnesi kaydedilirken uyarı verilir.
/// </summary>
[InitializeOnLoad]
public static class ArenaArtTools
{
    public const string ArenaScenePath = "Assets/Scenes/SE417_OpenArena.unity";
    public const string SandboxScenePath = "Assets/Scenes/SE417_ArtSandbox.unity";
    public const string KitFolder = "Assets/Art/Arena/ArtKit";
    public const string MaterialMapPath = KitFolder + "/ArenaMaterialMap.asset";
    public const string SurfacePath = KitFolder + "/Terrain/ArenaTerrainSurface.asset";
    public const string EnvironmentPath = KitFolder + "/Lighting/ArenaEnvironment.asset";
    public const string PostProfilePath = KitFolder + "/Lighting/SE417_Arena_PostProcess.asset";
    public const string AmbiencePath = KitFolder + "/Audio/ArenaAmbience.asset";
    public const string PrefabPath = KitFolder + "/Prefabs/Arena_Art.prefab";
    const string ArtRootName = "Arena_Art";
    const string PreviewRootName = "__ArenaPreview (not saved)";
    const string RoleKey = "Temari.SE417.Role";

    static readonly string[] NonVisualRoots =
        { "GameManager", "OrderManager", "Feedback", "Main Camera", "Directional Light", "EventSystem", "HUD",
          "GameMenus", "SpawnPoint", "Temari", "ArenaSession", ArtRootName };

    static ArenaArtTools()
    {
        EditorSceneManager.sceneSaving += OnSceneSaving;
        EditorSceneManager.sceneOpened += OnSceneOpened;
        // Kaydedilmeyen önizleme objeleri sahne kapanınca elle temizlenir; Play Mode'dan dönünce yeniden kurulur.
        EditorSceneManager.sceneClosing += (scene, removing) =>
        {
            if (scene.path != SandboxScenePath || !scene.isLoaded) return;
            foreach (GameObject g in scene.GetRootGameObjects())
                if (g.name == PreviewRootName) Object.DestroyImmediate(g);
        };
        // Arenanın ışık bake'i seviye sahibinindir; rol "Art" iken arena açıkken bake durdurulur (sandbox'ta serbest).
        Lightmapping.bakeStarted += () =>
        {
            if (Role != "Art" || SceneManager.GetActiveScene().path != ArenaScenePath) return;
            Lightmapping.Cancel();
            Debug.LogWarning("SE417: lighting bakes of SE417_OpenArena are done by the level owner. " +
                             "Bake in SE417_ArtSandbox to preview; the result there is local and never committed.");
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            Scene sb = SceneManager.GetSceneByPath(SandboxScenePath);
            if (sb.IsValid() && sb.isLoaded && !sb.GetRootGameObjects().Any(g => g.name == PreviewRootName))
                EditorApplication.delayCall += () => Debug.Log(RefreshPreview());
        };
    }

    // ================================================================== rol

    public static string Role => EditorPrefs.GetString(RoleKey, "");

    [MenuItem("Temari/SE417/Role/Level Owner (Blender, layout, gameplay)", false, 300)]
    static void RoleLevel() => EditorPrefs.SetString(RoleKey, "Level");
    [MenuItem("Temari/SE417/Role/Level Owner (Blender, layout, gameplay)", true)]
    static bool RoleLevelCheck() { Menu.SetChecked("Temari/SE417/Role/Level Owner (Blender, layout, gameplay)", Role == "Level"); return true; }

    [MenuItem("Temari/SE417/Role/Art Owner (materials, lighting, VFX, audio)", false, 301)]
    static void RoleArt() => EditorPrefs.SetString(RoleKey, "Art");
    [MenuItem("Temari/SE417/Role/Art Owner (materials, lighting, VFX, audio)", true)]
    static bool RoleArtCheck() { Menu.SetChecked("Temari/SE417/Role/Art Owner (materials, lighting, VFX, audio)", Role == "Art"); return true; }

    static void OnSceneSaving(Scene scene, string path)
    {
        // Kaydın kendisi ArenaOwnershipGuard'da engellenir; burada yalnız açıklama gösterilir.
        if (Role != "Art" || path.Replace('\\', '/') != ArenaScenePath) return;
        Debug.LogWarning("SE417: SE417_OpenArena.unity is owned by the level owner and was not saved. Art changes belong " +
                         "in the Art Kit assets and the Arena_Art prefab (open SE417_ArtSandbox).");
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("SE417 — scene owned by the level owner",
                "SE417_OpenArena.unity was not saved because your role is Art.\n\nPut art changes in the Arena_Art prefab " +
                "or the Art Kit assets (open SE417_ArtSandbox). Lighting bakes and scene integration are done by the " +
                "level owner.", "OK");
    }

    /// <summary>Yalnız seviye sahibinin çalıştırdığı araçlar için. Rol "Art" ise reddeder.</summary>
    public static bool RequireLevelOwner(string tool)
    {
        if (Role != "Art") return true;
        Debug.LogError($"SE417: {tool} changes level-owner files (arena scene or TerrainData). Your role is Art; " +
                       "ask the level owner to run it.");
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("SE417 — level owner tool", tool + " is run by the level owner.\n\n" +
                "Preview your change in SE417_ArtSandbox and tell the level owner which asset to apply.", "OK");
        return false;
    }

    /// <summary>Seviye sahibinin dosyaları (rol "Art" iken kaydedilmez).</summary>
    public static bool IsLevelOwnerFile(string path)
    {
        path = path.Replace('\\', '/');
        return path == ArenaScenePath || path == TerrainDataPath || path.StartsWith("Assets/Scenes/SE417_OpenArena/");
    }

    public const string TerrainDataPath = "Assets/Art/Arena/Greybox/SE417_Arena_TerrainData.asset";

    // ================================================================== Art Kit kurulumu

    /// <summary>Art Kit asset'lerini (yoksa) oluşturur, Arena_Art prefab'ını arena sahnesine koyar, sandbox sahnesini kurar.
    /// Mevcut asset'lerin üzerine yazmaz. Arena sahnesi açık olmalı; sahne kaydedilmez.</summary>
    [MenuItem("Temari/SE417/Art/Setup Art Kit (level owner, once)", false, 220)]
    public static void SetupArtKitMenu() => Debug.Log(SetupArtKit());

    public static string SetupArtKit()
    {
        Scene arena = SceneManager.GetActiveScene();
        if (arena.path != ArenaScenePath) return "Open SE417_OpenArena first.";
        var sb = new StringBuilder();
        foreach (string f in new[] { "Materials", "Textures", "Terrain", "Lighting", "VFX", "Audio", "Prefabs" })
            EnsureFolder(KitFolder + "/" + f);

        Terrain terrain = Object.FindObjectsOfType<Terrain>().FirstOrDefault(t => t.gameObject.scene == arena);
        CreateIfMissing<ArenaMaterialMap>(MaterialMapPath, null, sb);
        CreateIfMissing<ArenaTerrainSurface>(SurfacePath, s =>
        {
            // Başlangıç: terrain'in mevcut tek katmanı taban olarak (görünüm değişmez).
            if (terrain != null && terrain.terrainData.terrainLayers.Length > 0)
                s.layers.Add(new ArenaTerrainSurface.Layer { layer = terrain.terrainData.terrainLayers[0] });
            if (terrain != null) s.alphamapResolution = terrain.terrainData.alphamapResolution;
        }, sb);
        CreateIfMissing<ArenaEnvironmentProfile>(EnvironmentPath, null, sb);
        CreateIfMissing<PostProcessProfile>(PostProfilePath, null, sb);
        CreateIfMissing<ArenaAmbienceSet>(AmbiencePath, null, sb);
        AssetDatabase.SaveAssets();

        Light sceneSun = Object.FindObjectsOfType<Light>(true)
            .FirstOrDefault(l => l.type == LightType.Directional && l.gameObject.scene == arena && !PrefabUtility.IsPartOfAnyPrefab(l));
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            BuildPrefab(sceneSun);
            sb.AppendLine("Created " + PrefabPath + (sceneSun != null ? " (sun copied from the scene's " + sceneSun.name + ")" : ""));
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        bool installed = arena.GetRootGameObjects().Any(g => PrefabUtility.GetCorrespondingObjectFromSource(g) == prefab);
        if (!installed)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, arena);
            Undo.RegisterCreatedObjectUndo(inst, "Setup Art Kit");
            inst.transform.SetSiblingIndex(Mathf.Min(5, arena.rootCount - 1));
            if (sceneSun != null)
            {
                // Güneş artık prefab'da: sahnedeki eski ışık silinir (ayarları prefab'a kopyalandı).
                Undo.DestroyObjectImmediate(sceneSun.gameObject);
                sb.AppendLine("Moved the Directional Light into Arena_Art (scene copy removed).");
            }
            inst.GetComponent<ArenaEnvironment>().Apply();
            EditorSceneManager.MarkSceneDirty(arena);
            sb.AppendLine("Installed Arena_Art in SE417_OpenArena (save the scene).");
        }

        if (!File.Exists(SandboxScenePath))
        {
            CreateSandboxScene(prefab);
            sb.AppendLine("Created " + SandboxScenePath);
        }
        return sb.Length > 0 ? sb.ToString() : "Art Kit already set up.";
    }

    static void BuildPrefab(Light sceneSun)
    {
        var root = new GameObject(ArtRootName);
        var env = root.AddComponent<ArenaEnvironment>();
        env.profile = AssetDatabase.LoadAssetAtPath<ArenaEnvironmentProfile>(EnvironmentPath);

        var lighting = Child(root, "Lighting");
        var sunGo = Child(lighting, "Sun");
        Light sun = sunGo.AddComponent<Light>();
        if (sceneSun != null)
        {
            EditorUtility.CopySerialized(sceneSun, sun);
            sunGo.transform.SetPositionAndRotation(sceneSun.transform.position, sceneSun.transform.rotation);
            // Işıktaki diğer bileşenler (ör. SceneShadowRange) de taşınır.
            foreach (Component c in sceneSun.GetComponents<Component>())
            {
                if (c is Transform || c is Light || c == null) continue;
                Component copy = sunGo.AddComponent(c.GetType());
                if (copy != null) EditorUtility.CopySerialized(c, copy);
            }
        }
        else { sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sunGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f); }
        env.sun = sun;

        var post = Child(root, "PostFX");
        var vol = post.AddComponent<PostProcessVolume>();
        vol.isGlobal = true;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(PostProfilePath);

        Child(root, "Audio").AddComponent<ArenaAmbience>().set = AssetDatabase.LoadAssetAtPath<ArenaAmbienceSet>(AmbiencePath);
        Child(root, "VFX");
        Child(root, "ReflectionProbes");

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
    }

    static void CreateSandboxScene(GameObject prefab)
    {
        Scene active = SceneManager.GetActiveScene();
        Scene sandbox = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        Camera main = Camera.main;
        var camGo = new GameObject("Sandbox Camera");
        SceneManager.MoveGameObjectToScene(camGo, sandbox);
        var cam = camGo.AddComponent<Camera>();
        if (main != null)
        {
            EditorUtility.CopySerialized(main, cam);
            camGo.transform.SetPositionAndRotation(main.transform.position, main.transform.rotation);
            var srcLayer = main.GetComponent<PostProcessLayer>();
            if (srcLayer != null)
            {
                var layer = camGo.AddComponent<PostProcessLayer>();
                EditorUtility.CopySerialized(srcLayer, layer);
                layer.volumeTrigger = camGo.transform; // sahneler arası referans kalmasın
            }
        }
        camGo.tag = "MainCamera";
        camGo.AddComponent<AudioListener>();
        PrefabUtility.InstantiatePrefab(prefab, sandbox);
        var note = new GameObject("README — arena preview is rebuilt on open and never saved");
        SceneManager.MoveGameObjectToScene(note, sandbox);
        EditorSceneManager.SaveScene(sandbox, SandboxScenePath);
        EditorSceneManager.CloseScene(sandbox, true);
        SceneManager.SetActiveScene(active);
    }

    // ================================================================== sandbox önizlemesi

    static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.path != SandboxScenePath || mode != OpenSceneMode.Single || Application.isPlaying) return;
        EditorApplication.delayCall += () => Debug.Log(RefreshPreview());
    }

    [MenuItem("Temari/SE417/Art/Open Art Sandbox", false, 200)]
    static void OpenSandbox()
    {
        if (!File.Exists(SandboxScenePath)) { Debug.LogError("SE417: sandbox scene missing. The level owner runs Setup Art Kit once."); return; }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
    }

    /// <summary>Arenanın görsel bir kopyasını sandbox'a koyar (oynanış bileşenleri yok, kaydedilmez).
    /// Arena sahnesi yalnız okunur ve kaydedilmeden kapatılır.</summary>
    [MenuItem("Temari/SE417/Art/Refresh Arena Preview", false, 201)]
    public static string RefreshPreview()
    {
        Scene sandbox = SceneManager.GetSceneByPath(SandboxScenePath);
        if (!sandbox.IsValid() || !sandbox.isLoaded) return "SE417: open SE417_ArtSandbox first.";
        foreach (GameObject g in sandbox.GetRootGameObjects())
            if (g.name == PreviewRootName) Object.DestroyImmediate(g);

        Scene arena = SceneManager.GetSceneByPath(ArenaScenePath);
        bool openedHere = false;
        if (!arena.IsValid() || !arena.isLoaded)
        {
            arena = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Additive);
            openedHere = true;
        }
        SceneManager.SetActiveScene(sandbox);
        var preview = new GameObject(PreviewRootName);
        int copied = 0;
        foreach (GameObject g in arena.GetRootGameObjects())
        {
            if (NonVisualRoots.Contains(g.name) || g.GetComponent<Canvas>() != null) continue;
            if (g.GetComponentInChildren<Renderer>(true) == null && g.GetComponentInChildren<Terrain>(true) == null) continue;
            GameObject copy = Object.Instantiate(g, preview.transform);
            copy.name = g.name;
            StripGameplay(copy);
            copied++;
        }
        // Terrain kopyası kendi, kaydedilmeyen TerrainData'sını kullanır: önizlemede boyama arenanın TerrainData'sına yazmaz.
        string surfaceNote = "";
        foreach (Terrain t in preview.GetComponentsInChildren<Terrain>(true))
        {
            TerrainData clone = Object.Instantiate(t.terrainData);
            clone.name = t.terrainData.name + " (sandbox copy)";
            clone.hideFlags = HideFlags.DontSave;
            t.terrainData = clone;
            var tc = t.GetComponent<TerrainCollider>();
            if (tc != null) tc.terrainData = clone;
            var profile = AssetDatabase.LoadAssetAtPath<ArenaTerrainSurface>(SurfacePath);
            if (profile != null) surfaceNote = " " + ApplyTerrainSurface(profile, t);
        }
        foreach (Transform t in preview.GetComponentsInChildren<Transform>(true))
            t.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
        if (openedHere) EditorSceneManager.CloseScene(arena, true);
        return $"SE417: arena preview rebuilt ({copied} groups, not saved, read-only).{surfaceNote}";
    }

    static Terrain PreviewTerrain()
    {
        Scene sandbox = SceneManager.GetSceneByPath(SandboxScenePath);
        if (!sandbox.IsValid() || !sandbox.isLoaded) return null;
        GameObject root = sandbox.GetRootGameObjects().FirstOrDefault(g => g.name == PreviewRootName);
        return root != null ? root.GetComponentInChildren<Terrain>(true) : null;
    }

    static bool IsSandboxCopy(TerrainData td) => td != null && !EditorUtility.IsPersistent(td);

    static void StripGameplay(GameObject root)
    {
        // RequireComponent bağımlılıkları yüzünden birkaç turda, önce bağımlı olanlar silinir.
        for (int pass = 0; pass < 6; pass++)
        {
            bool any = false;
            foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null && !IsRequiredByOther(mb)) { Object.DestroyImmediate(mb); any = true; }
            if (!any) break;
        }
        foreach (var rb in root.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
        foreach (var a in root.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) Object.DestroyImmediate(a);
    }

    static bool IsRequiredByOther(Component c)
    {
        System.Type t = c.GetType();
        foreach (Component o in c.GetComponents<Component>())
        {
            if (o == null || o == c) continue;
            foreach (RequireComponent rc in o.GetType().GetCustomAttributes(typeof(RequireComponent), true))
                foreach (System.Type req in new[] { rc.m_Type0, rc.m_Type1, rc.m_Type2 })
                    if (req != null && req.IsAssignableFrom(t)) return true;
        }
        return false;
    }

    // ================================================================== terrain yüzeyi

    // Yüzey profilleri (ArenaTerrainSurface asset'leri) ve TerrainLayer'lar sanat tarafınındır (ArtKit/Terrain).
    // Arenanın TerrainData'sı (yükseklik + boya) yalnız seviye sahibinindir: sanat tarafı profili sandbox'taki
    // kaydedilmeyen terrain kopyasında önizler, seviye sahibi onaylanan profili arenaya uygular.
    // Seçili profil: Project penceresinde seçili ArenaTerrainSurface; yoksa varsayılan ArenaTerrainSurface.asset.

    static ArenaTerrainSurface SelectedProfile() =>
        Selection.activeObject as ArenaTerrainSurface ?? AssetDatabase.LoadAssetAtPath<ArenaTerrainSurface>(SurfacePath);

    [MenuItem("Temari/SE417/Art/Preview Surface Profile In Sandbox", false, 210)]
    static void PreviewSurfaceMenu()
    {
        Terrain t = PreviewTerrain();
        if (t == null) { Debug.LogError("SE417: open SE417_ArtSandbox first (Temari > SE417 > Art > Open Art Sandbox)."); return; }
        ArenaTerrainSurface s = SelectedProfile();
        if (s == null) { Debug.LogError("SE417: no terrain surface profile selected or found at " + SurfacePath); return; }
        Debug.Log($"SE417 sandbox preview ({s.name}): " + ApplyTerrainSurface(s, t));
    }

    [MenuItem("Temari/SE417/Art/Apply Surface Profile To Arena Terrain (level owner)", false, 211)]
    static void ApplySurfaceToArenaMenu()
    {
        if (!RequireLevelOwner("Apply Surface Profile To Arena Terrain")) return;
        Terrain t = Object.FindObjectsOfType<Terrain>().FirstOrDefault(x => x.terrainData != null &&
                        x.gameObject.scene.path == ArenaScenePath && EditorUtility.IsPersistent(x.terrainData));
        ArenaTerrainSurface s = SelectedProfile();
        if (s == null || t == null) { Debug.LogError("SE417: open SE417_OpenArena and select a terrain surface profile."); return; }
        if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Apply Surface Profile To Arena Terrain",
                $"Paint the arena TerrainData with {s.name}? (Undo can revert it.)", "Apply", "Cancel")) return;
        Debug.Log($"SE417 arena terrain ({s.name}): " + ApplyTerrainSurface(s, t));
    }

    /// <summary>Apply Blender Edits yükseklikleri değiştirince çağrılır (varsayılan profil).</summary>
    public static string ApplySurfaceAfterImport(Terrain t)
    {
        var s = AssetDatabase.LoadAssetAtPath<ArenaTerrainSurface>(SurfacePath);
        if (s == null || !s.applyAfterBlenderImport) return null;
        return ApplyTerrainSurface(s, t);
    }

    public static string ApplyTerrainSurface(ArenaTerrainSurface s, Terrain terrain)
    {
        // Kalıcı TerrainData'ya (arena) rol "Art" iken yazılmaz; sandbox kopyası serbesttir.
        if (!IsSandboxCopy(terrain.terrainData) && Role == "Art")
            return "Terrain surface: not applied. The arena TerrainData belongs to the level owner; preview in the sandbox.";
        var rules = s.layers.Where(l => l != null && l.layer != null).ToList();
        if (rules.Count == 0) return "Terrain surface: no layers, nothing applied.";
        TerrainData td = terrain.terrainData;
        var distinct = rules.Select(r => r.layer).Distinct().ToList();
        Undo.RegisterCompleteObjectUndo(td, "Apply Terrain Surface");
        int res = Mathf.ClosestPowerOfTwo(Mathf.Clamp(s.alphamapResolution, 16, 4096));
        if (td.alphamapResolution != res) td.alphamapResolution = res;
        if (!td.terrainLayers.SequenceEqual(distinct)) td.terrainLayers = distinct.ToArray();
        int[] index = rules.Select(r => distinct.IndexOf(r.layer)).ToArray();

        var map = new float[res, res, distinct.Count];
        float baseY = terrain.transform.position.y;
        Vector3 size = td.size, origin = terrain.transform.position;
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                float nx = x / (float)(res - 1), nz = z / (float)(res - 1);
                float h = baseY + td.GetInterpolatedHeight(nx, nz);
                float slope = td.GetSteepness(nx, nz);
                float wx = origin.x + nx * size.x, wz = origin.z + nz * size.z;
                float remaining = 1f;
                for (int i = rules.Count - 1; i >= 1; i--)
                {
                    var r = rules[i];
                    float w = r.strength * Band(h, r.height, r.blend) * Band(slope, r.slope, r.blend);
                    if (r.noiseScale > 0f && r.noiseAmount > 0f)
                        w *= 1f - r.noiseAmount + r.noiseAmount * Mathf.PerlinNoise(wx / r.noiseScale + i * 17.3f, wz / r.noiseScale + i * 5.1f);
                    float a = Mathf.Clamp01(w) * remaining;
                    map[z, x, index[i]] += a;
                    remaining -= a;
                }
                map[z, x, index[0]] += remaining;
            }
        td.SetAlphamaps(0, 0, map);
        EditorUtility.SetDirty(td);
        if (s.terrainMaterial != null && terrain.materialTemplate != s.terrainMaterial)
        {
            Undo.RecordObject(terrain, "Apply Terrain Surface");
            terrain.materialTemplate = s.terrainMaterial;
        }
        return $"Terrain surface: {rules.Count} rules, {distinct.Count} layers, {res}×{res} splat applied.";
    }

    static float Band(float v, Vector2 range, float blend)
    {
        float lo = Mathf.Min(range.x, range.y), hi = Mathf.Max(range.x, range.y);
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lo - blend, lo, v)) *
               (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hi, hi + blend, v)));
    }

    // ================================================================== wasabi görselleri

    public const string WasabiVisualFolder = KitFolder + "/Wasabi";

    /// <summary>Her Challenge varyantı için boş bir WasabiVisualProfile (ArtKit/Wasabi) oluşturur ve Arena_Art prefab'ına
    /// ArenaWasabiVisuals listesini ekler. Var olanın üzerine yazmaz; görünüm değişmez (boş profil = varsayılan).</summary>
    [MenuItem("Temari/SE417/Art/Setup Wasabi Visual Profiles (level owner, once)", false, 221)]
    public static void SetupWasabiVisualsMenu() => Debug.Log(SetupWasabiVisuals());

    public static string SetupWasabiVisuals()
    {
        EnsureFolder(WasabiVisualFolder);
        var sb = new StringBuilder();
        var variants = AssetDatabase.FindAssets("t:WasabiVariant", new[] { "Assets/Data/Arena/Wasabi" })
            .Select(g => AssetDatabase.LoadAssetAtPath<WasabiVariant>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(v => v != null).OrderBy(v => v.name).ToList();
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var set = root.GetComponent<ArenaWasabiVisuals>();
            bool changed = false;
            if (set == null) { set = root.AddComponent<ArenaWasabiVisuals>(); changed = true; sb.AppendLine("Added ArenaWasabiVisuals to Arena_Art"); }
            foreach (WasabiVariant v in variants)
            {
                string path = $"{WasabiVisualFolder}/WasabiVisual_{v.displayName}.asset";
                var profile = AssetDatabase.LoadAssetAtPath<WasabiVisualProfile>(path);
                if (profile == null)
                {
                    profile = ScriptableObject.CreateInstance<WasabiVisualProfile>();
                    AssetDatabase.CreateAsset(profile, path);
                    sb.AppendLine("Created " + path);
                }
                if (set.entries.Any(e => e != null && e.variant == v)) continue;
                set.entries.Add(new ArenaWasabiVisuals.Entry { variant = v, profile = profile });
                changed = true;
            }
            if (changed) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return sb.Length > 0 ? sb.ToString() : "Wasabi visual profiles already set up.";
    }

    // ================================================================== materyal eşlemesi

    public static ArenaMaterialMap LoadMaterialMap() => AssetDatabase.LoadAssetAtPath<ArenaMaterialMap>(MaterialMapPath);

    // ================================================================== proje denetimi

    /// <summary>Takım arkadaşının makinesinde ilk açılışta çalıştırılır: sürüm, paketler, Art Kit, eksik script/materyal.</summary>
    [MenuItem("Temari/SE417/Check Project Setup", false, 100)]
    public static void CheckProjectMenu()
    {
        string r = CheckProject(out int problems);
        if (problems > 0) Debug.LogWarning(r); else Debug.Log(r);
        if (!Application.isBatchMode) EditorUtility.DisplayDialog("SE417 project check", r, "OK");
    }

    public static string CheckProject(out int problems)
    {
        var sb = new StringBuilder();
        int p = 0;
        void Fail(string m) { p++; sb.AppendLine("✗ " + m); }
        void Ok(string m) => sb.AppendLine("✓ " + m);

        if (Application.unityVersion == "2022.3.49f1") Ok("Unity 2022.3.49f1");
        else Fail("Unity version is " + Application.unityVersion + " (the project uses 2022.3.49f1; do not upgrade).");
        if (typeof(PostProcessVolume) != null) Ok("Post Processing v2 package");
        Ok("Role on this machine: " + (Role == "" ? "not set (Temari > SE417 > Role)" : Role));
        // Unity MCP paketi git adresinden gelir: Package Manager PATH'te git.exe ister (GitHub Desktop'ınki PATH'e girmez).
        if (OnPath("git.exe") || OnPath("git")) Ok("Git on PATH (needed by the git-URL package)");
        else Fail("Git is not on PATH. Install Git for Windows (git-scm.com) with \"Git from the command line\", then restart Unity Hub.");
        if (OnPath("git-lfs.exe") || OnPath("git-lfs")) Ok("Git LFS installed");
        else Fail("Git LFS not found. Git for Windows includes it; in GitHub Desktop accept \"Initialize Git LFS\".");

        int before = p;
        foreach (string path in new[] { ArenaScenePath, SandboxScenePath, MaterialMapPath, SurfacePath, EnvironmentPath, PostProfilePath, AmbiencePath, PrefabPath })
            if (AssetDatabase.LoadMainAssetAtPath(path) == null) Fail("Missing " + path);
        if (p == before) Ok("Art Kit assets and scenes present");

        var sync = AssetDatabase.LoadAssetAtPath<ArenaBlenderSyncSettings>("Assets/Settings/Arena/ArenaBlenderSync.asset");
        if (sync != null && (Path.IsPathRooted(sync.blenderExportFolder) || Path.IsPathRooted(sync.unityExportFolder)))
            Fail("ArenaBlenderSync uses absolute folders; keep them relative to the project.");
        Ok(Directory.Exists(Path.GetFullPath("../Blender")) ? "Blender folder found (level owner machine)" :
            "No ../Blender folder: fine for the art owner (Blender is not needed)");

        int missingScripts = 0, emptySlots = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene sc = SceneManager.GetSceneAt(i);
            if (!sc.isLoaded) continue;
            foreach (GameObject g in sc.GetRootGameObjects())
            {
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled && !(r is ParticleSystemRenderer) && r.sharedMaterials.Any(m => m == null)) emptySlots++;
            }
        }
        if (missingScripts > 0) Fail(missingScripts + " missing script(s) in the open scene(s).");
        else Ok("No missing scripts in the open scene(s)");
        if (emptySlots > 0) Fail(emptySlots + " renderer(s) with an empty material slot in the open scene(s).");
        else Ok("No empty material slots in the open scene(s)");
        problems = p;
        return (p == 0 ? "SE417 setup OK\n" : $"SE417 setup: {p} problem(s)\n") + sb;
    }

    // ================================================================== yardımcılar

    static bool OnPath(string exe)
    {
        string path = System.Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (string dir in path.Split(Path.PathSeparator))
        {
            try { if (dir.Length > 0 && File.Exists(Path.Combine(dir.Trim('"'), exe))) return true; }
            catch (System.ArgumentException) { }
        }
        return false;
    }

    static GameObject Child(GameObject parent, string name)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent.transform, false);
        return g;
    }

    static void CreateIfMissing<T>(string path, System.Action<T> init, StringBuilder log) where T : ScriptableObject
    {
        if (AssetDatabase.LoadAssetAtPath<T>(path) != null) return;
        T a = ScriptableObject.CreateInstance<T>();
        init?.Invoke(a);
        AssetDatabase.CreateAsset(a, path);
        log.AppendLine("Created " + path);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
