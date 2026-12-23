using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.SceneManagement;

/// <summary>
/// Menü: Temari > Kitchen > Build Level
/// Level 1 mutfak sahnesini kurar. Momentum Arena sahnesinin kopyası (adı Level01_Kitchen) açıkken çalıştırılır:
/// - Momentum'un haritası, engelleri, zemini ve yaprakları kapatılır (silinmez); mutfak FBX'leri yerleştirilir.
/// - Temari, malzemeler, Wasabi ve servis tabağı Blender'daki SPAWN_ noktalarına taşınır; doğuş noktası ve kamera kurulur.
/// - ZONE_ empty'lerinden bölgeler (karides tezgâhta, wasabi arenada kalır; tabak kaidesi wasabi'ye kapalı),
///   SPAWN_Checkpoint_NN işaretlerinden checkpoint'ler kurulur.
/// - Blender'daki HZ_Chop_ çubukları Hazard_ChopstickPair prefab'ıyla değiştirilir (hız Blender'daki speedMultiplier'dan).
/// - Kendi tarifi (ShrimpTemari_Kitchen, 150 s), materyaller (yaprak, sıvı, perde, ışıyan kâğıt, sır), kedi nefesi,
///   fener ışıkları, buhar, güneş, sis, yansıma ve post-processing kurulur.
/// - Level List ve Build Settings: MainMenu → Level01_Kitchen → Level02_MomentumArena.
/// - Mochi'lere zıplatma (MochiBounce), masu kutularına itme (PushableBox); ayarlar PropSettings'te.
///   Malzeme/tabak ölçeği ve düşme yüksekliği KitchenLayoutSettings'te.
/// Artımlıdır, sahneyi baştan kurmaz (LevelBuildSession + kökteki LevelBuildLedger):
/// - FBX modülleri ayrı prefab örnekleridir ve korunur; Unity'de silinen/taşınan FBX parçaları (override) kalır.
/// - Aracın kurduğu objeler (chopstick, bölge, checkpoint, kutu, ışık...) varsa yalnızca ayarları güncellenir. Unity'de
///   taşınan obje yerinde kalır, silinen yeniden kurulmaz; dokunulmamış olan Blender'daki yeni konumuna geçer.
/// - Unity düzenlemelerini Blender'a almak için: Temari > Kitchen > Export Scene Edits (KitchenSceneSync).
/// Materyal ayarları her AM_/KM_ materyale sürüm etiketiyle (PresetLabel) bir kez uygulanır; sonradan Unity'de yapılan
/// düzenlemeler korunur. Bütün sahne değişiklikleri Ctrl+Z ile geri alınabilir (asset'ler hariç).
/// </summary>
public static class KitchenSetupTool
{
    const string UndoName = "Build Kitchen Level";
    const string SceneName = "Level01_Kitchen";
    const string MomentumScene = "Level02_MomentumArena";
    public const string RootName = "Level01_Kitchen_Root";
    public const string HazardsName = "Level01_Kitchen_Hazards";
    public const string PropsName = "Level01_Kitchen_Props";
    const string PropSettingsPath = "Assets/Settings/PropSettings.asset";
    const string LayoutPath = "Assets/Settings/KitchenLayoutSettings.asset";
    const string TextureFolder = "Assets/Art/Blender/Textures";
    /// <summary>Materyal ayar sürümü: kurallar değişince artırılır, AM_/KM_ materyalleri bir kez yeniden ayarlanır.</summary>
    const string PresetLabel = "TemariKitchenPreset_v4";
    const string MochiPresetLabel = "TemariMochiPreset_v1";
    public const string ModelFolder = "Assets/Art/Blender/Level01_Kitchen";
    const string MaterialFolder = "Assets/Art/Materials/Blender";
    const string ChopstickPrefab = "Assets/Prefabs/Hazards/Hazard_ChopstickPair.prefab";
    const string BaseRecipe = "Assets/Data/ShrimpTemari.asset";
    const string KitchenRecipe = "Assets/Data/ShrimpTemari_Kitchen.asset";
    const string AmbiencePath = "Assets/Settings/AmbienceSettings.asset";
    const string ProfilePath = "Assets/Settings/Kitchen_PostProcess.asset";
    const string VfxFolder = "Assets/Art/VFX";
    const string PuffTexture = VfxFolder + "/T_SoftPuff.png";
    const string SteamMaterial = VfxFolder + "/M_Steam.mat";
    const string FlourMaterial = VfxFolder + "/M_FlourPuff.mat";
    const string CrumbMaterial = VfxFolder + "/M_SenbeiCrumb.mat";
    const float KitchenTime = 150f;

    /// <summary>
    /// Modüler FBX'ler (Blender'daki collection gruplarından, temari_kitchen_export.py). Her biri sahnede ayrı bir prefab
    /// örneğidir: birini yeniden export etmek diğerlerine ve onlardaki Unity düzenlemelerine dokunmaz. Eksik olan atlanır.
    /// </summary>
    public static readonly string[] Models =
    {
        "Level01_Kitchen_Architecture", "Level01_Kitchen_Counters", "Level01_Kitchen_Gameplay", "Level01_Kitchen_Props",
        "Level01_Kitchen_Decor", "Level01_Kitchen_Nature", "Level01_Kitchen_Markers", "Level01_Kitchen_Collision",
        "Level01_Kitchen_Foliage", "Level01_Kitchen_Cat", "Level01_Kitchen_SenbeiKit",
    };
    /// <summary>Modüllerden önceki tek parça FBX. Sahnede örneği varsa önce Migrate To Modular FBX çalıştırılır.</summary>
    public const string LegacyModel = "Level01_Kitchen";
    static readonly string[] OldObjects = { "Level01_Map", "Level01_Hazards", "Terrain_Ground" };

    /// <summary>Sahnedeki obje → Blender'daki işaret noktası.</summary>
    static readonly Dictionary<string, string> Spots = new Dictionary<string, string>
    {
        ["Temari"] = "SPAWN_Start",
        ["Pickup_Nori"] = "SPAWN_Ingredient_Nori",
        ["Pickup_Avocado"] = "SPAWN_Ingredient_Avocado",
        ["Pickup_Shrimp"] = "SPAWN_Shrimp",
        ["Wasabi"] = "SPAWN_Wasabi",
        ["ServingPlate"] = "SPAWN_ServingPlate",
    };

    [MenuItem("Temari/Kitchen/Build Level")]
    public static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != SceneName)
        {
            EditorUtility.DisplayDialog("Build Kitchen Level",
                $"Açık sahne '{scene.name}'. Bu araç yalnızca '{SceneName}' sahnesinde çalışır " +
                "(Level02_MomentumArena'nın kopyası). Momentum Arena'yı korumak için durduruldu.", "Tamam");
            return;
        }
        var models = new List<GameObject>();
        foreach (string m in Models)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{m}.fbx");
            if (asset != null) models.Add(asset);
        }
        if (models.Count == 0) { Debug.LogError($"{ModelFolder} altında mutfak FBX'i yok. Blender'da temari_kitchen_export.py çalıştır."); return; }

        Transform existingRoot = LevelBuildTools.FindInScene(scene, RootName);
        if (existingRoot != null && KitchenSceneSync.FindLegacyInstance(existingRoot) != null)
        {
            Debug.LogError("Sahnede eski tek parça Level01_Kitchen.fbx örneği var. Önce Temari > Kitchen > Export Scene Edits (Unity → Blender), " +
                           "Blender'da temari_apply_unity_edits.py ve export, ardından Temari > Kitchen > Migrate To Modular FBX.");
            return;
        }

        // Asset işleri (Undo kapsamı dışında): materyaller önce, çünkü remap FBX'leri yeniden içe aktarır.
        AmbienceSettings ambience = EnsureAmbience();
        PropSettings props = EnsureAsset<PropSettings>(PropSettingsPath);
        KitchenLayoutSettings layout = EnsureAsset<KitchenLayoutSettings>(LayoutPath);
        int configured = ExtractAndConfigureMaterials();
        Recipe recipe = EnsureRecipe();
        PostProcessProfile profile = EnsureProfile();
        Material steam = EnsureSteamMaterial();

        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();

        // 0) Artımlı kurulum: sahne baştan kurulmaz. Kökler ve önceki kurulumun objeleri yerinde kalır; kayıt defteri
        //    (LevelBuildLedger) neyin Unity'de elle değiştirildiğini ya da silindiğini bilir (LevelBuildSession).
        Transform root = LevelBuildSession.EnsureRoot(scene, RootName, UndoName);
        var session = new LevelBuildSession(LevelBuildSession.EnsureLedger(root.gameObject, UndoName), UndoName);

        // 1) Taşınacak objeler.
        var found = new Dictionary<string, Transform>();
        foreach (string n in Spots.Keys)
        {
            Transform t = LevelBuildTools.FindInScene(scene, n);
            if (t == null) { Debug.LogWarning($"Sahnede bulunamadı: {n}"); continue; }
            found[n] = t;
        }

        // Malzemeler ve servis tabağı oyuncuya göre ölçeklenir (ölçek standardı: KitchenLayoutSettings).
        foreach (string n in new[] { "Pickup_Nori", "Pickup_Avocado", "Pickup_Shrimp" })
            if (found.TryGetValue(n, out Transform p)) { Undo.RecordObject(p, UndoName); p.localScale = Vector3.one * layout.pickupScale; }
        if (found.TryGetValue("ServingPlate", out Transform plate)) { Undo.RecordObject(plate, UndoName); plate.localScale = Vector3.one * layout.plateScale; }
        if (found.TryGetValue("Temari", out Transform player)) SetupPlayerScale(player, layout);

        // 2) Momentum'a ait görselleri kapat (silinmez). Taşınacak objeler önce içlerinden çıkarılır.
        foreach (Transform t in found.Values)
            if (t.parent != null && !t.parent.IsChildOf(root)) Undo.SetTransformParent(t, null, UndoName);
        foreach (string old in OldObjects) LevelBuildTools.Deactivate(LevelBuildTools.FindInScene(scene, old), UndoName);
        foreach (GameObject r in scene.GetRootGameObjects())
            foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                // Momentum'un ağaçlarına ait yayıcılar kapanır; mutfağınkiler (FallingLeaves_ART_*, Setup Leaves) kalır.
                if (t.name.StartsWith("FallingLeaves_") && !t.name.StartsWith("FallingLeaves_ART_")) LevelBuildTools.Deactivate(t, UndoName);

        // 3) Mutfak modelleri: her FBX'in örneği varsa korunur (Unity'deki override'ları ile), yoksa eklenir.
        int newModels = 0, cleaned = 0;
        foreach (GameObject asset in models)
        {
            string key = "model:" + asset.name;
            Transform inst = FindModelInstance(root, asset);
            if (inst == null)
            {
                if (session.WasDeleted(key)) continue;           // modülün örneği Unity'de silinmiş
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
                Undo.RegisterCreatedObjectUndo(go, UndoName);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                inst = go.transform;
                session.RegisterCreated(key);
                newModels++;
            }
            else
            {
                session.Claim(key);
                cleaned += KitchenSceneSync.RemoveRedundantOverrides(inst.gameObject);
            }
            session.Place(inst, key, Vector3.zero, Quaternion.identity, Vector3.one);
        }
        Physics.SyncTransforms();

        // 4) Objeleri işaret noktalarına taşı: alt kenarları zemine (malzemeler biraz havada süzülür).
        //    Unity'de elle yerleştirilmiş obje (son kurulumdaki yerinde değil) yerinde kalır.
        foreach (var pair in Spots)
        {
            if (!found.TryGetValue(pair.Key, out Transform t)) continue;
            Transform marker = Find(root, pair.Value);
            if (marker == null) { Debug.LogWarning($"Mutfakta işaret yok: {pair.Value} ({pair.Key} yerinde kaldı)."); continue; }
            Vector3 p = marker.position;
            if (GroundAt(root, p, out float y))
            {
                float hover = pair.Key.StartsWith("Pickup_") ? layout.pickupHover : 0.02f;
                p.y = y + (t.position.y - BottomOf(t)) + hover;
            }
            session.Place(t, "spot:" + pair.Key, p, Quaternion.identity);
        }

        Transform hazards = LevelBuildSession.EnsureRoot(scene, HazardsName, UndoName);
        int chops = PlaceChopsticks(root, hazards, session);

        Transform propsRoot = LevelBuildSession.EnsureRoot(scene, PropsName, UndoName);
        int mochis = SetupMochi(root, propsRoot, props, session);
        int boxes = SetupBoxes(root, propsRoot, props, session);
        int senbeis = SetupSenbei(root, propsRoot, props, session);
        int vents = SetupSteamVents(root, propsRoot, props, steam, session);
        SetFallHeight(found, layout);

        if (found.TryGetValue("Temari", out Transform temari))
        {
            Transform look = Find(root, "SPAWN_Checkpoint_02");
            Vector3 dir = look != null ? look.position - temari.position : Vector3.forward;
            SetupSpawnAndCamera(hazards, temari, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, session);
        }
        int zones = SetupZones(root, hazards, found, session);
        int checkpoints = SetupCheckpoints(root, hazards, found, layout, session);

        // 5) Tarif, canlılık, ışık ve atmosfer.
        AssignRecipe(recipe);
        int liquids = SetupLiving(root, ambience);
        Transform lights = SetupLights(root, session, out int lightCount);
        int steams = SetupSteam(root, ambience, steam, session);
        SetupEnvironment(root, profile, ambience, session);
        SetupWind(scene, ambience);

        // Blender'da işareti kalkmış, Unity'de dokunulmamış eski objeler.
        int swept = session.Sweep(hazards) + session.Sweep(propsRoot) + session.Sweep(lights)
                  + session.Sweep(root, n => Models.Contains(n) ? "model:" + n : n);

        // 6) Level akışı.
        SetupFlow(scene);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root.gameObject;
        if (session.KeptNames.Count > 0) Debug.Log("Unity'de elle düzenlendiği için korunanlar: " + string.Join(", ", session.KeptNames));
        if (session.DeletedNames.Count > 0) Debug.Log("Unity'de silindiği için yeniden kurulmayanlar: " + string.Join(", ", session.DeletedNames) +
                                                      " (geri getirmek için Temari > Kitchen > Restore Deleted Objects).");
        Debug.Log($"Mutfak güncellendi ({session.Summary()}; {newModels} yeni FBX örneği, {cleaned} gereksiz override temizlendi, {swept} eski obje kaldırıldı): " +
                  $"{chops} chopstick, {zones} bölge, {checkpoints} checkpoint, {mochis} mochi, {boxes} itilebilir kutu, {senbeis} kırılan senbei, {vents} buhar sütunu, " +
                  $"{configured} materyal ayarlandı, {liquids} sıvı yüzeyi, {lightCount} ışık, {steams} buhar. Sahneyi kaydet (Ctrl+S).");
    }

    /// <summary>Kökün altında verilen FBX'in prefab örneği (adı değiştirilmiş olsa da kaynağından bulunur).</summary>
    public static Transform FindModelInstance(Transform root, GameObject asset)
    {
        foreach (Transform c in root)
            if (PrefabUtility.IsOutermostPrefabInstanceRoot(c.gameObject) &&
                PrefabUtility.GetCorrespondingObjectFromSource(c.gameObject) == asset) return c;
        return null;
    }

    /// <summary>Doğuş noktası (yeni kurulduğunda kamera da topun arkasına alınır; sonra kameraya dokunulmaz).</summary>
    static void SetupSpawnAndCamera(Transform parent, Transform temari, float cameraYaw, LevelBuildSession session)
    {
        GameObject spawn = session.GetOrCreate(parent, "SpawnPoint", out bool created);
        if (spawn == null) return;
        session.Place(spawn.transform, "SpawnPoint", temari.position, Quaternion.identity);
        TemariHealth health = temari.GetComponent<TemariHealth>();
        if (health != null) SetRef(health, "spawnPoint", spawn.transform);
        if (!created) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        Undo.RecordObject(cam.transform, UndoName);
        Quaternion rotation = Quaternion.Euler(25f, cameraYaw, 0f);
        cam.transform.SetPositionAndRotation(temari.position - rotation * Vector3.forward * 6f + Vector3.up, rotation);
    }

    /// <summary>Unity'de silinmiş (kayıtta olup sahnede olmayan) kurulum objelerini unutur: sonraki Build Level onları yeniden kurar.</summary>
    [MenuItem("Temari/Kitchen/Restore Deleted Objects")]
    static void RestoreDeleted()
    {
        Scene scene = SceneManager.GetActiveScene();
        Transform root = LevelBuildTools.FindInScene(scene, RootName);
        var ledger = root != null ? root.GetComponent<LevelBuildLedger>() : null;
        if (ledger == null) { Debug.Log("Kayıt defteri yok; silinmiş obje kaydı da yok."); return; }
        var present = new HashSet<string>();
        foreach (GameObject g in scene.GetRootGameObjects())
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) present.Add(t.name);
        var forgot = new List<string>();
        Undo.RecordObject(ledger, "Restore Deleted Objects");
        foreach (var e in ledger.Entries.ToList())
        {
            string name = e.key.StartsWith("model:") ? e.key.Substring(6) : e.key;
            if (e.key.StartsWith("spot:") || e.key.StartsWith("env")) continue;
            if (e.key.StartsWith("model:") ? FindModelInstance(root, AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{name}.fbx")) != null : present.Contains(name)) continue;
            ledger.Forget(e.key);
            forgot.Add(name);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log(forgot.Count == 0 ? "Silinmiş kurulum objesi yok." : "Build Level şunları yeniden kuracak: " + string.Join(", ", forgot));
    }

    /// <summary>Seçili kurulum objelerini Blender'daki haline döndürür: kaydı unutulur ve silinir, Build Level yeniden kurar.</summary>
    [MenuItem("Temari/Kitchen/Reset Selected To Blender")]
    static void ResetSelected()
    {
        Scene scene = SceneManager.GetActiveScene();
        Transform root = LevelBuildTools.FindInScene(scene, RootName);
        var ledger = root != null ? root.GetComponent<LevelBuildLedger>() : null;
        if (ledger == null) return;
        Undo.RecordObject(ledger, "Reset Selected To Blender");
        foreach (GameObject g in Selection.gameObjects)
        {
            if (ledger.Get(g.name) != null)
            {
                ledger.Forget(g.name);
                Undo.DestroyObjectImmediate(g);
            }
            else if (ledger.Get("spot:" + g.name) != null) ledger.Forget("spot:" + g.name);
            else if (PrefabUtility.IsPartOfPrefabInstance(g))
                PrefabUtility.RevertObjectOverride(g.transform, InteractionMode.UserAction);   // FBX parçası: konum override'ı geri alınır
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Seçilenler sıfırlandı. Temari > Kitchen > Build Level ile Blender'daki hallerine kurulur.");
    }

    // ------------------------------------------------------------------ etkileşimli objeler

    /// <summary>
    /// Temari bu sahnede layout.playerScale kadar büyük (sahne override'ı; prefab ve Level 2 değişmez).
    /// Kamera aynı kadrajı korumak için uzaklaşır.
    /// </summary>
    static void SetupPlayerScale(Transform temari, KitchenLayoutSettings layout)
    {
        Undo.RecordObject(temari, UndoName);
        temari.localScale = Vector3.one * layout.playerScale;
        var cam = Object.FindObjectOfType<TemariCamera>(true);
        if (cam == null) { Debug.LogWarning("TemariCamera bulunamadı; kamera uzaklığı ayarlanmadı."); return; }
        var so = new SerializedObject(cam);
        so.FindProperty("distance").floatValue = layout.cameraDistance;
        so.FindProperty("pivotHeight").floatValue = layout.cameraPivotHeight;
        so.ApplyModifiedProperties();
        Physics.SyncTransforms();
    }

    /// <summary>GP_Mochi_XX_COL collider'larına MochiBounce; ezilen görsel aynı adlı (sonekisiz) mesh; un bulutu parçacığı.</summary>
    static int SetupMochi(Transform root, Transform parent, PropSettings settings, LevelBuildSession session)
    {
        Material flour = EnsureParticleMaterial(FlourMaterial, new Color(0.5f, 0.5f, 0.5f, 0.45f));
        int count = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("GP_Mochi_") || !t.name.EndsWith("_COL") || t.GetComponent<Collider>() == null) continue;
            string puffName = "FlourPuff_" + t.name.Substring(3, t.name.Length - 7);
            GameObject puffGo = session.GetOrCreate(parent, puffName, out _);
            ParticleSystem puff = null;
            if (puffGo != null)
            {
                session.Follow(puffGo.transform, puffName, t.GetComponent<Collider>().bounds.center, Quaternion.identity);   // efekt mochiyi izler
                puff = Ensure<ParticleSystem>(puffGo);
                ConfigureBurst(puff, flour, new Color(1f, 0.99f, 0.96f, 0.85f), settings.mochiPuffLifetime,
                               settings.mochiPuffSize, settings.mochiPuffSpeed, -0.05f, 60, true);
            }

            var mochi = Ensure<MochiBounce>(t.gameObject);
            var so = new SerializedObject(mochi);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("visual").objectReferenceValue = Find(root, t.name.Substring(0, t.name.Length - 4));
            so.FindProperty("flourPuff").objectReferenceValue = puff;
            so.ApplyModifiedProperties();
            count++;
        }
        return count;
    }

    /// <summary>
    /// Blender'daki STEAM_Vent_X işaretlerinde (sepetin üstü) SteamVent ve görsel buhar sütunu. Başlangıç değerleri
    /// (yükseklik, genişlik, alt pay, akış) işaretin Blender özelliklerinden yalnızca ilk kurulumda aktarılır;
    /// sonrasında Inspector'da yapılan ayarlar korunur. Ortak ayarlar PropSettings'te (Buhar başlıkları).
    /// </summary>
    static int SetupSteamVents(Transform root, Transform parent, PropSettings settings, Material material, LevelBuildSession session)
    {
        const string Prefix = "STEAM_Vent_";
        int count = 0;
        foreach (Transform marker in root.GetComponentsInChildren<Transform>(true))
        {
            if (!marker.name.StartsWith(Prefix)) continue;
            string name = "SteamVent_" + marker.name.Substring(Prefix.Length);
            GameObject go = session.GetOrCreate(parent, name, out bool created);
            if (go == null) continue;
            session.Place(go.transform, name, marker.position, Quaternion.identity);
            var vent = Ensure<SteamVent>(go);

            Transform fx = go.transform.Find("Steam");
            ParticleSystem ps;
            if (fx == null)
            {
                var f = new GameObject("Steam");
                Undo.RegisterCreatedObjectUndo(f, UndoName);
                f.transform.SetParent(go.transform, false);
                f.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);    // koni ekseni yukarı
                ps = f.AddComponent<ParticleSystem>();
                ConfigureSteamColumn(ps, material);
            }
            else ps = fx.GetComponent<ParticleSystem>();

            var so = new SerializedObject(vent);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("steam").objectReferenceValue = ps;
            var props = marker.GetComponent<BlenderUserProperties>();
            if (created && props != null)
            {
                if (props.TryGet("steamHeight", out float h)) so.FindProperty("height").floatValue = h;
                if (props.TryGet("steamRadius", out float r)) so.FindProperty("widthMultiplier").floatValue = r / Mathf.Max(0.2f, settings.steamRadius);
                if (props.TryGet("steamSlack", out float slack)) so.FindProperty("slackBelow").floatValue = slack;
                props.TryGet("driftX", out float dx);
                props.TryGet("driftY", out float dy);
                so.FindProperty("drift").vector3Value = new Vector3(-dx, 0f, -dy);   // Blender (x, y) -> Unity (-x, -z)
            }
            so.ApplyModifiedProperties();
            count++;
        }
        return count;
    }

    /// <summary>Hacimli, yavaş dönen, yükseldikçe büyüyüp sönen buhar sütunu (boyu ve hızı SteamVent ayarlar).</summary>
    static void ConfigureSteamColumn(ParticleSystem ps, Material material)
    {
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = false;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 6f;
        shape.radius = 1f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.3f));

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.7f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.5f;
        noise.frequency = 0.25f;
        noise.scrollSpeed = 0.25f;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    /// <summary>
    /// GP_Senbei_XX_COL collider'larına BreakableSenbei. Kırık parçalar SenbeiKit FBX'indeki üç kırılma çeşidinden
    /// (SB_A/B/C_Piece_N) kopyalanır, senbei'nin boyuna ölçeklenip yerine konur; Rigidbody ve küçük collider alır.
    /// Kitin kendisi (sahnenin uzak bir köşesinde) kapatılır.
    /// </summary>
    static int SetupSenbei(Transform root, Transform parent, PropSettings settings, LevelBuildSession session)
    {
        var kits = new Dictionary<string, List<Transform>>();
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("SB_") || !t.name.Contains("_Piece_") || t.GetComponent<MeshRenderer>() == null) continue;
            string v = t.name.Substring(3, 1);
            if (!kits.TryGetValue(v, out var list)) kits[v] = list = new List<Transform>();
            list.Add(t);
        }
        if (kits.Count == 0) { Debug.LogWarning("SenbeiKit parçaları bulunamadı (SB_A_Piece_0 ...); senbei kırılmaz."); return 0; }
        Material crumbMat = EnsureParticleMaterial(CrumbMaterial, new Color(0.62f, 0.42f, 0.22f, 0.9f));

        int count = 0;
        var senbeis = root.GetComponentsInChildren<Transform>(true)
            .Where(t => t.name.StartsWith("GP_Senbei_") && t.name.EndsWith("_COL") && t.GetComponent<Collider>() != null)
            .OrderBy(t => t.name).ToList();
        foreach (Transform colT in senbeis)
        {
            Transform vis = Find(root, colT.name.Substring(0, colT.name.Length - 4));
            var vr = vis != null ? vis.GetComponent<MeshRenderer>() : null;
            if (vr == null) continue;
            // Çeşit: nori bantlı geniş modeller (çok üçgenli) B, diğerleri sırayla A ve C.
            int tris = vis.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
            string variant = tris > 2500 && kits.ContainsKey("B") ? "B" : (count % 2 == 0 ? "A" : "C");
            if (!kits.ContainsKey(variant)) variant = kits.Keys.First();
            List<Transform> kit = kits[variant];

            // Kit parçaları kapalı olabilir (önceki kurulum kapatır): sınırlar renderer'dan değil mesh'ten hesaplanır.
            Bounds kb = MeshBounds(kit[0]);
            foreach (Transform k in kit) kb.Encapsulate(MeshBounds(k));
            Bounds sb = MeshBounds(vis);
            float ratio = Mathf.Max(sb.size.x, sb.size.z) / Mathf.Max(kb.size.x, kb.size.z);
            var anchor = new Vector3(sb.center.x, sb.min.y, sb.center.z);

            // Parçalar senbei'nin alt merkezindeki tutucunun altında: senbei Blender'da taşınınca tutucu da taşınır.
            string holderName = "Pieces_" + vis.name.Substring(3);
            GameObject holderGo = session.GetOrCreate(parent, holderName, out bool created);
            var bodies = new List<Rigidbody>();
            if (holderGo != null)
            {
                Transform holder = holderGo.transform;
                if (created)
                {
                    holder.position = anchor;
                    foreach (Transform k in kit)
                    {
                        var piece = new GameObject(k.name);
                        piece.transform.SetParent(holder, false);
                        Vector3 offset = k.position - new Vector3(kb.center.x, kb.min.y, kb.center.z);
                        piece.transform.SetPositionAndRotation(anchor + offset * ratio, k.rotation);
                        piece.transform.localScale = k.lossyScale * ratio;
                        piece.AddComponent<MeshFilter>().sharedMesh = k.GetComponent<MeshFilter>().sharedMesh;
                        piece.AddComponent<MeshRenderer>().sharedMaterials = k.GetComponent<MeshRenderer>().sharedMaterials;
                        piece.AddComponent<BoxCollider>();
                        var rb = piece.AddComponent<Rigidbody>();
                        rb.mass = 0.1f;
                        rb.interpolation = RigidbodyInterpolation.Interpolate;
                        piece.SetActive(false);         // kırılana kadar gizli
                    }
                    session.Place(holder, holderName, anchor, Quaternion.identity);
                }
                else if (holder.position.sqrMagnitude > 0.0001f)   // eski kurulumda tutucu orijindeydi: o zaman taşınmaz
                    session.Place(holder, holderName, anchor, Quaternion.identity);
                else session.Claim(holderName);
                bodies.AddRange(holder.GetComponentsInChildren<Rigidbody>(true));
            }

            string crumbName = "Crumbs_" + vis.name.Substring(3);
            GameObject crumbGo = session.GetOrCreate(parent, crumbName, out _);
            ParticleSystem crumbs = null;
            if (crumbGo != null)
            {
                session.Follow(crumbGo.transform, crumbName, sb.center, Quaternion.identity);   // efekt senbei'yi izler
                crumbs = Ensure<ParticleSystem>(crumbGo);
                ConfigureBurst(crumbs, crumbMat, new Color(0.78f, 0.55f, 0.3f, 1f), 1.1f,
                               new Vector2(0.06f, 0.14f), 1.8f, 1.6f, 80, false);
            }

            var br = Ensure<BreakableSenbei>(colT.gameObject);
            var so = new SerializedObject(br);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("visual").objectReferenceValue = vis;
            so.FindProperty("crumbs").objectReferenceValue = crumbs;
            SerializedProperty arr = so.FindProperty("pieces");
            arr.arraySize = bodies.Count;
            for (int i = 0; i < bodies.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = bodies[i];
            so.ApplyModifiedProperties();
            count++;
        }
        foreach (var kit in kits.Values)
            foreach (Transform k in kit) LevelBuildTools.Deactivate(k, UndoName);
        return count;
    }

    /// <summary>Emisyonu kapalı, script'in Emit ile tetiklediği kısa ömürlü parçacık (un bulutu, kırıntı).</summary>
    static void ConfigureBurst(ParticleSystem ps, Material material, Color color, float lifetime, Vector2 size,
                               float speed, float gravity, int max, bool soft)
    {
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = max;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.shapeType = soft ? ParticleSystemShapeType.Hemisphere : ParticleSystemShapeType.Sphere;
        shape.radius = soft ? 0.25f : 0.4f;
        shape.rotation = soft ? new Vector3(-90f, 0f, 0f) : Vector3.zero;   // yarım küre yukarı bakar
        var sizeOver = ps.sizeOverLifetime;
        sizeOver.enabled = true;
        sizeOver.size = soft ? new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.6f))
                             : new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        var colorOver = ps.colorOverLifetime;
        colorOver.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(soft ? 0.6f : 1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        colorOver.color = g;
        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = soft;                 // un yavaşlayarak havada asılı kalır
        limit.limit = speed * 0.2f;
        limit.dampen = 0.15f;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static Material EnsureParticleMaterial(string path, Color tint)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        EnsureSteamMaterial();                // yumuşak nokta dokusunu da üretir
        m = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended"));
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(PuffTexture));
        m.SetColor("_TintColor", tint);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    /// <summary>
    /// GP_MasuBox_XX: FBX'teki sabit kopya kapatılır, yerine aynı mesh'le Rigidbody'li PushableBox kurulur
    /// (prefab örneğinin içindeki bir obje fizikle taşınamaz).
    /// </summary>
    static int SetupBoxes(Transform root, Transform parent, PropSettings settings, LevelBuildSession session)
    {
        int count = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("GP_MasuBox_") || t.name.EndsWith("_COL")) continue;
            var filter = t.GetComponent<MeshFilter>();
            var renderer = t.GetComponent<MeshRenderer>();
            if (filter == null || renderer == null) continue;
            Bounds b = MeshBounds(t);   // FBX kopyası kapalı olabilir: renderer sınırı sıfır döner

            string name = "Push_" + t.name.Substring("GP_".Length);
            GameObject box = session.GetOrCreate(parent, name, out bool created);
            if (box != null)
            {
                bool follow = created || session.Untouched(box.transform, name);
                session.Place(box.transform, name, b.center, Quaternion.identity);
                Transform visual = box.transform.Find("Visual");
                if (visual == null)
                {
                    visual = new GameObject("Visual").transform;
                    Undo.RegisterCreatedObjectUndo(visual.gameObject, UndoName);
                    visual.SetParent(box.transform, false);
                    follow = true;
                }
                // Görsel her zaman FBX'teki son mesh/materyal; yerleşimi ve collider boyu yalnızca kutu Unity'de
                // elle taşınmadıysa Blender'dan güncellenir.
                Ensure<MeshFilter>(visual.gameObject).sharedMesh = filter.sharedMesh;
                Ensure<MeshRenderer>(visual.gameObject).sharedMaterials = renderer.sharedMaterials;
                var col = Ensure<BoxCollider>(box);
                if (follow)
                {
                    visual.SetPositionAndRotation(t.position, t.rotation);
                    visual.localScale = t.lossyScale;
                    col.center = Vector3.zero;
                    col.size = b.size;
                }
                Ensure<Rigidbody>(box);
                SetRef(Ensure<PushableBox>(box), "settings", settings);
                count++;
            }

            LevelBuildTools.Deactivate(t, UndoName);
            LevelBuildTools.Deactivate(Find(root, t.name + "_COL"), UndoName);
        }
        return count;
    }

    /// <summary>Mesh'in dünya uzayındaki sınırı (obje kapalıyken de doğru; Renderer.bounds kapalı objede sıfırdır).</summary>
    static Bounds MeshBounds(Transform t)
    {
        var mf = t.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return new Bounds(t.position, Vector3.zero);
        Bounds lb = mf.sharedMesh.bounds;
        Matrix4x4 m = t.localToWorldMatrix;
        var b = new Bounds(m.MultiplyPoint3x4(lb.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
            b.Encapsulate(m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
        return b;
    }

    /// <summary>Objenin ve çocuklarının mesh sınırları (kapalıyken de).</summary>
    static Bounds MeshBoundsDeep(Transform t)
    {
        bool any = false; Bounds b = default;
        foreach (MeshFilter mf in t.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.GetComponent<MeshRenderer>() == null) continue;
            Bounds x = MeshBounds(mf.transform);
            if (!any) { b = x; any = true; } else b.Encapsulate(x);
        }
        return any ? b : new Bounds(t.position, Vector3.zero);
    }

    // ------------------------------------------------------------------ bölgeler ve checkpoint'ler

    /// <summary>
    /// Blender'daki zoneShape özelliği olan ZONE_ empty'leri için Zone_ objeleri (LevelZone) kurar: aynı konum, dönüş
    /// ve ölçek (ölçek = yarı boyutlar). Karides ana tezgâha (ZONE_ShrimpFlee), wasabi arenaya (ZONE_Wasabi) bağlanır;
    /// tabak kaidesi (ZONE_PlateDais) wasabi'ye kapalıdır ve yol ağından çıkar (blocksNav).
    /// </summary>
    static int SetupZones(Transform root, Transform parent, Dictionary<string, Transform> found, LevelBuildSession session)
    {
        var zones = new Dictionary<string, LevelZone>();
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("ZONE_")) continue;
            var props = t.GetComponent<BlenderUserProperties>();
            if (props == null || !props.TryGet("zoneShape", out float shape)) continue;   // eski, bilgi amaçlı işaretler
            props.TryGet("blocksNav", out float blocks);

            string name = "Zone_" + t.name.Substring("ZONE_".Length);
            GameObject go = session.GetOrCreate(parent, name, out _);
            if (go == null) continue;
            session.Place(go.transform, name, t.position, t.rotation, t.lossyScale);
            var zone = Ensure<LevelZone>(go);
            var so = new SerializedObject(zone);
            so.FindProperty("shape").enumValueIndex = shape >= 0.5f ? (int)LevelZone.Shape.Cylinder : (int)LevelZone.Shape.Box;
            so.FindProperty("blocksNavigation").boolValue = blocks >= 0.5f;
            so.ApplyModifiedProperties();
            zones[t.name] = zone;
        }

        ConstrainTo(found, "Pickup_Shrimp", zones, "ZONE_ShrimpFlee", "ZONE_ShrimpRamp");
        ConstrainTo(found, "Wasabi", zones, "ZONE_Wasabi", "ZONE_PlateDais");
        return zones.Count;
    }

    static void ConstrainTo(Dictionary<string, Transform> found, string objectName, Dictionary<string, LevelZone> zones,
                            string allowed, params string[] forbidden)
    {
        if (!found.TryGetValue(objectName, out Transform t)) return;
        zones.TryGetValue(allowed, out LevelZone allowedZone);
        if (allowedZone == null) Debug.LogWarning($"{allowed} bulunamadı; {objectName} bölgesiz kalır.");
        var constraint = Ensure<ZoneConstraint>(t.gameObject);
        var so = new SerializedObject(constraint);
        so.FindProperty("allowedZone").objectReferenceValue = allowedZone;
        SerializedProperty list = so.FindProperty("forbiddenZones");
        var forbiddenZones = forbidden.Where(zones.ContainsKey).Select(n => zones[n]).ToArray();
        list.arraySize = forbiddenZones.Length;
        for (int i = 0; i < forbiddenZones.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = forbiddenZones[i];
        so.ApplyModifiedProperties();
    }

    /// <summary>
    /// SPAWN_Checkpoint_NN işaretlerinden Checkpoint_NN objeleri: zemine oturtulmuş dönüş noktası (topun merkezi) ve
    /// etkinleşme silindiri (KitchenLayoutSettings.checkpointRadius / checkpointHalfHeight).
    /// </summary>
    static int SetupCheckpoints(Transform root, Transform parent, Dictionary<string, Transform> found, KitchenLayoutSettings layout, LevelBuildSession session)
    {
        found.TryGetValue("Temari", out Transform temari);
        TemariHealth health = temari != null ? temari.GetComponent<TemariHealth>() : null;
        float centerHeight = temari != null ? temari.position.y - BottomOf(temari) : 0.6f;
        int count = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("SPAWN_Checkpoint_")).OrderBy(x => x.name))
        {
            Vector3 p = t.position;
            if (GroundAt(root, p, out float y)) p.y = y + centerHeight + 0.02f;
            string name = "Checkpoint_" + t.name.Substring("SPAWN_Checkpoint_".Length);
            GameObject go = session.GetOrCreate(parent, name, out _);
            if (go == null) continue;
            session.Place(go.transform, name, p, Quaternion.identity);
            // Boyut ayar asset'inden (KitchenLayoutSettings): her kurulumda uygulanır.
            Undo.RecordObject(go.transform, UndoName);
            go.transform.localScale = new Vector3(layout.checkpointRadius, layout.checkpointHalfHeight, layout.checkpointRadius);
            var zone = Ensure<LevelZone>(go);
            var zso = new SerializedObject(zone);
            zso.FindProperty("shape").enumValueIndex = (int)LevelZone.Shape.Cylinder;
            zso.ApplyModifiedProperties();
            var checkpoint = Ensure<Checkpoint>(go);
            SetRef(checkpoint, "temari", health);
            count++;
        }
        return count;
    }

    /// <summary>Tezgâhtan yere düşen top kalp kaybeder; engawa'ya düşen kaybetmez (KitchenLayoutSettings.fallY).</summary>
    static void SetFallHeight(Dictionary<string, Transform> found, KitchenLayoutSettings layout)
    {
        if (!found.TryGetValue("Temari", out Transform temari)) return;
        var health = temari.GetComponent<TemariHealth>();
        if (health == null) return;
        var so = new SerializedObject(health);
        SerializedProperty p = so.FindProperty("fallY");
        if (p != null) { p.floatValue = layout.fallY; so.ApplyModifiedProperties(); }
    }

    /// <summary>Objenin collider'larının (yoksa renderer'larının) en alt noktası.</summary>
    static float BottomOf(Transform t)
    {
        float min = float.MaxValue;
        foreach (Collider c in t.GetComponentsInChildren<Collider>()) min = Mathf.Min(min, c.bounds.min.y);
        if (min == float.MaxValue)
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) min = Mathf.Min(min, r.bounds.min.y);
        return min == float.MaxValue ? t.position.y : min;
    }

    static T EnsureAsset<T>(string path) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a != null) return a;
        a = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(a, path);
        return a;
    }

    // ------------------------------------------------------------------ yerleşim

    static int PlaceChopsticks(Transform root, Transform parent, LevelBuildSession session)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChopstickPrefab);
        if (prefab == null) { Debug.LogWarning($"Bulunamadı: {ChopstickPrefab}; çubuklar yalnızca görsel kalır."); return 0; }
        int count = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            // Kök empty'ler: HZ_Chop_C1 (çubuk parçaları HZ_Chop_C1_Stick1 vb.).
            if (!t.name.StartsWith("HZ_Chop_") || t.name.Contains("_Stick")) continue;
            string name = "Chop_" + t.name.Substring("HZ_Chop_".Length);
            LevelBuildTools.Deactivate(t, UndoName);   // FBX'teki görsel kopya (collider'ları dahil)
            Transform c = parent.Find(name);
            bool isNew = false;
            if (c == null)
            {
                if (session.WasDeleted(name)) continue;    // Unity'de silinmiş: yeniden kurulmaz
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                Undo.RegisterCreatedObjectUndo(go, UndoName);
                go.name = name;
                c = go.transform;
                session.RegisterCreated(name);
                isNew = true;
            }
            else session.Claim(name);

            // Yalnızca yatay dönüş: çubuk kendi Y ekseninde döner, FBX empty'sinin eksen çevrimi alınmaz.
            if (session.Place(c, name, t.position, Quaternion.Euler(0f, t.eulerAngles.y, 0f)) && isNew)
            {
                // Boyut yalnızca kurulurken: Blender'daki çubukla aynı uzunluk (FBX kopyası kapalı, mesh sınırından).
                // Sonradan Unity'de verilen ölçek korunur.
                Bounds tb = MeshBoundsDeep(t);
                float target = Mathf.Max(tb.size.x, tb.size.z), current = HorizontalSize(c);
                if (target > 0.01f && current > 0.01f && Mathf.Abs(target / current - 1f) > 0.01f)
                {
                    Undo.RecordObject(c, UndoName);
                    c.localScale *= target / current;
                }
            }

            var spin = c.GetComponent<SpinningChopsticks>();
            var props = t.GetComponent<BlenderUserProperties>();
            if (spin != null && props != null && props.TryGet("speedMultiplier", out float speed))
            {
                var so = new SerializedObject(spin);
                so.FindProperty("speedMultiplier").floatValue = speed;
                so.ApplyModifiedProperties();
            }
            count++;
        }
        return count;
    }

    static float HorizontalSize(Transform t)
    {
        Renderer[] rs = t.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return 0f;
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return Mathf.Max(b.size.x, b.size.z);
    }

    static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static bool GroundAt(Transform root, Vector3 p, out float y)
    {
        y = 0f; float best = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(root) || hit.distance >= best) continue;
            best = hit.distance; y = hit.point.y;
        }
        return best < float.MaxValue;
    }

    static void AssignRecipe(Recipe recipe)
    {
        OrderManager orders = Object.FindObjectOfType<OrderManager>(true);
        if (orders == null || recipe == null) { Debug.LogWarning("OrderManager ya da tarif bulunamadı."); return; }
        var so = new SerializedObject(orders);
        so.FindProperty("recipe").objectReferenceValue = recipe;
        so.ApplyModifiedProperties();
    }

    // ------------------------------------------------------------------ canlılık: sıvı, kedi, rüzgâr

    static int SetupLiving(Transform root, AmbienceSettings ambience)
    {
        int liquids = 0;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r.sharedMaterial == null) continue;
            // Faz 4: soya sosu kendi shader'ını ve dalga simülasyonunu kullanır (LiquidSurface derinlik dokusunu açar).
            if (r.sharedMaterial.shader.name == "Temari/SoySauce")
            {
                SetRef(Ensure<LiquidSurface>(r.gameObject), "settings", ambience);
                var soy = Ensure<SoySauceSurface>(r.gameObject);
                var soySettings = AssetDatabase.LoadAssetAtPath<SoySauceSettings>("Assets/Settings/SoySauceSettings.asset");
                if (soySettings != null) SetRef(soy, "settings", soySettings);
                r.shadowCastingMode = ShadowCastingMode.Off;
                liquids++;
                continue;
            }
            if (r.sharedMaterial.shader.name != "Temari/Liquid") continue;
            var surface = Ensure<LiquidSurface>(r.gameObject);
            SetRef(surface, "settings", ambience);
            r.shadowCastingMode = ShadowCastingMode.Off;
            liquids++;
        }
        Transform cat = Find(root, "ART_Cat");
        if (cat != null)
        {
            var breathing = Ensure<Breathing>(cat.gameObject);
            SetRef(breathing, "settings", ambience);
        }
        else Debug.LogWarning("ART_Cat bulunamadı; kedi nefesi eklenmedi.");
        return liquids;
    }

    static void SetupWind(Scene scene, AmbienceSettings ambience)
    {
        Transform wind = LevelBuildTools.FindInScene(scene, "Wind");
        if (wind == null || wind.GetComponent<WindZone>() == null) return;   // Setup Leaves kurar ve ShaderWind'i ekler
        var sw = Ensure<ShaderWind>(wind.gameObject);
        SetRef(sw, "settings", ambience);
    }

    /// <summary>Bileşen varsa onu, yoksa Undo'lu yeni bir tane (Unity'nin sahte null'u yüzünden ?? kullanılmaz).</summary>
    static T Ensure<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }

    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null || p.propertyType != SerializedPropertyType.ObjectReference)
        {
            // Sessizce geçme: referans boş kalırsa hata ancak oyunda çıkar.
            Debug.LogError($"Build Level: {target.GetType().Name} üzerinde '{field}' adlı nesne referansı alanı bulunamadı; " +
                           $"'{(value != null ? value.name : "null")}' atanamadı ({target.name}). Alan adı değiştiyse KitchenSetupTool güncellenmeli.", target);
            return;
        }
        p.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }

    // ------------------------------------------------------------------ ışık ve atmosfer

    static readonly Color LanternColor = new Color(1f, 0.70f, 0.42f);
    static readonly Color AndonColor = new Color(1f, 0.79f, 0.55f);       // kâğıt andon: krem-bal
    static readonly Color StreetLanternColor = new Color(1f, 0.56f, 0.36f); // kırmızı chōchin: kehribar
    static readonly Color FireColor = new Color(1f, 0.45f, 0.18f);

    static Transform SetupLights(Transform root, LevelBuildSession session, out int count)
    {
        count = 0;
        GameObject parentGo = session.GetOrCreate(root, "Kitchen_Lights", out _);
        if (parentGo == null) return null;
        Transform parent = parentGo.transform;
        session.Place(parent, "Kitchen_Lights", root.position, root.rotation);
        // Menziller oyun ölçeğinde (dünya 0.5 ile küçültüldü, v3).
        // Blender'da KIT_Lantern_ ile başlayan her fener ışığını alır: tavan fenerleri, andonlar (_Andon_), sokak chōchin'leri (_Street_).
        var lanterns = root.GetComponentsInChildren<MeshFilter>(true).Select(f => f.transform)
                           .Where(t => t.name.StartsWith("KIT_Lantern_")).Select(t => t.name).Distinct().OrderBy(n => n);
        foreach (string n in lanterns)
        {
            // v2 (loş, fener ışıklı iç mekân): fenerler biraz daha güçlü ve geniş; eski varsayılanda duranlar yükseltilir.
            if (n.Contains("_Andon_")) { count += AddLight(root, parent, n, AndonColor, 1.5f, 6.5f, 0.1f, session); RetuneLight(parent, "Light_" + n, 1.2f, 5.5f, 1.5f, 6.5f); }
            else if (n.Contains("_Street_")) { count += AddLight(root, parent, n, StreetLanternColor, 1.8f, 8f, 0f, session); RetuneLight(parent, "Light_" + n, 1.5f, 7f, 1.8f, 8f); }
            else { count += AddLight(root, parent, n, LanternColor, 2.0f, 10f, -0.3f, session); RetuneLight(parent, "Light_" + n, 1.6f, 8f, 2.0f, 10f); }
        }
        for (int i = 1; i <= 2; i++)
        {
            string lamp = $"KIT_LanternPost_Lamp_{i:00}";
            count += AddLight(root, parent, lamp, LanternColor, 1.7f, 8.5f, 0f, session);
            RetuneLight(parent, "Light_" + lamp, 1.4f, 7f, 1.7f, 8.5f);
        }
        // Kamado ateşi: ocağın ön ağzına yakın, alçakta.
        count += AddLight(root, parent, "KIT_Kamado", FireColor, 2.5f, 7f, -0.35f, session);
        RetuneLight(parent, "Light_KIT_Kamado", 2.2f, 6f, 2.5f, 7f);
        // Buhar istasyonunun ateş ağızları (engawanın güneyi): közlerin önünde, yere sıcak ışık.
        foreach (string fire in new[] { "KIT_SteamHearth_Fire_A", "KIT_SteamHearth_Fire_B", "KIT_SteamHearth_Fire_C" })
            if (Find(root, fire) != null) count += AddLight(root, parent, fire, FireColor, 1.8f, 6f, 0.2f, session);
        return parent;
    }

    /// <summary>
    /// Işık değerini yalnızca araç vermiş olduğu eski değerde duruyorsa yeniler (Unity'de elle ayarlanan ışıklar korunur).
    /// </summary>
    static void RetuneLight(Transform lights, string name, float oldIntensity, float oldRange, float intensity, float range, Color? color = null)
    {
        Transform t = lights != null ? lights.Find(name) : null;
        Light l = t != null ? t.GetComponent<Light>() : null;
        if (l == null || !Mathf.Approximately(l.intensity, oldIntensity) || !Mathf.Approximately(l.range, oldRange)) return;
        Undo.RecordObject(l, UndoName);
        l.intensity = intensity;
        l.range = range;
        if (color.HasValue) l.color = color.Value;
    }

    /// <summary>
    /// Objenin ortasına (yOffset: yüksekliğin oranı kadar aşağı/yukarı) gölgesiz noktasal ışık. Işık değerleri yalnızca
    /// kurulurken verilir; Unity'de ayarlanan renk, şiddet ve menzil korunur. Konum fenerle birlikte güncellenir.
    /// </summary>
    static int AddLight(Transform root, Transform parent, string target, Color color, float intensity, float range, float yOffset,
                        LevelBuildSession session)
    {
        Transform t = Find(root, target);
        if (t == null || t.GetComponent<MeshFilter>() == null) { Debug.LogWarning($"Işık için obje yok: {target}"); return 0; }
        Bounds b = MeshBounds(t);
        string name = "Light_" + target;
        GameObject go = session.GetOrCreate(parent, name, out bool created);
        if (go == null) return 0;
        session.Place(go.transform, name, b.center + Vector3.up * b.size.y * yOffset, Quaternion.identity);
        var l = Ensure<Light>(go);
        if (created)
        {
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;      // performans: gölgeyi yalnızca güneş verir
            l.renderMode = LightRenderMode.Auto;
        }
        return 1;
    }

    static int SetupSteam(Transform root, AmbienceSettings s, Material material, LevelBuildSession session)
    {
        int count = 0;
        foreach (string n in new[] { "KIT_Kamado_Kettle", "KIT_Kamado_Pot", "DEC_Tetsubin" })
        {
            Transform t = Find(root, n);
            if (t == null || t.GetComponent<MeshFilter>() == null) { Debug.LogWarning($"Buhar için obje yok: {n}"); continue; }
            Bounds b = MeshBounds(t);
            string name = "Steam_" + n;
            GameObject go = session.GetOrCreate(root, name, out _);
            if (go == null) continue;
            session.Place(go.transform, name, new Vector3(b.center.x, b.max.y, b.center.z), Quaternion.Euler(-90f, 0f, 0f));
            ConfigureSteam(Ensure<ParticleSystem>(go), s, material);   // değerler AmbienceSettings'ten
            count++;
        }
        return count;
    }

    /// <summary>Yumuşak, yavaş yükselen, büyüyerek kaybolan buhar. Değerler AmbienceSettings'te; oyun duraklayınca durur.</summary>
    static void ConfigureSteam(ParticleSystem ps, AmbienceSettings s, Material material)
    {
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(s.steamLifetime.x, s.steamLifetime.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(s.steamRiseSpeed * 0.7f, s.steamRiseSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(s.steamSize.x * 0.5f, s.steamSize.y * 0.5f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = s.steamColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;
        main.useUnscaledTime = false;

        var emission = ps.emission;
        emission.rateOverTime = s.steamRate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = 0.25f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(2f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1f));

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.25f;
        noise.frequency = 0.4f;
        noise.scrollSpeed = 0.3f;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    /// <summary>Ortam ayarlarının sürümü: değişince güneş/ortam/sis bir kez yeniden uygulanır, arada Unity'de yapılan ayarlar korunur.</summary>
    const string EnvironmentVersion = "env:v1";
    /// <summary>v2: loş, fener ışıklı iç mekân (daha zayıf ve sıcak güneş, sıcak ortam ışığı, daha az pus).</summary>
    const string EnvironmentVersion2 = "env:v2";

    static readonly Color SunColorV1 = new Color(1f, 0.89f, 0.76f), SunColorV2 = new Color(1f, 0.86f, 0.68f);
    const float SunIntensityV1 = 1.15f, SunIntensityV2 = 0.85f;
    static readonly Color AmbientSkyV1 = new Color(0.62f, 0.66f, 0.74f), AmbientSkyV2 = new Color(0.58f, 0.55f, 0.52f);
    static readonly Color AmbientEquatorV1 = new Color(0.60f, 0.52f, 0.45f), AmbientEquatorV2 = new Color(0.52f, 0.42f, 0.33f);
    static readonly Color AmbientGroundV1 = new Color(0.28f, 0.22f, 0.18f), AmbientGroundV2 = new Color(0.22f, 0.16f, 0.12f);
    static readonly Color FogColorV1 = new Color(0.88f, 0.79f, 0.70f), FogColorV2 = new Color(0.80f, 0.70f, 0.58f);
    const float FogDensityV1 = 0.012f, FogDensityV2 = 0.009f;

    static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f && Mathf.Abs(a.b - b.b) < 0.002f;

    static void SetupEnvironment(Transform root, PostProcessProfile profile, AmbienceSettings ambience, LevelBuildSession session)
    {
        Light sun = Object.FindObjectsOfType<Light>(true).FirstOrDefault(l => l.type == LightType.Directional);
        bool firstTime = session.Ledger.Get(EnvironmentVersion) == null;
        // v1 kurulmuş sahnede v2 bir kez uygulanır: yalnızca hâlâ v1 değerinde duran ayarlar değişir (elle ayarlananlar korunur).
        bool upgrade = !firstTime && session.Ledger.Get(EnvironmentVersion2) == null;
        if (sun != null)
        {
            if (firstTime)
            {
                // Güneş: alçak, sıcak öğleden sonra ışığı; yumuşak gölge. İçerisi fenerlerle aydınlanır.
                Undo.RecordObject(sun, UndoName);
                Undo.RecordObject(sun.transform, UndoName);
                sun.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
                sun.color = SunColorV2;
                sun.intensity = SunIntensityV2;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.75f;
                sun.shadowBias = 0.03f;
                sun.shadowNormalBias = 0.3f;
            }
            else if (upgrade)
            {
                Undo.RecordObject(sun, UndoName);
                if (Same(sun.color, SunColorV1)) sun.color = SunColorV2;
                if (Mathf.Approximately(sun.intensity, SunIntensityV1)) sun.intensity = SunIntensityV2;
            }
            RenderSettings.sun = sun;
            // Gölge menzili yalnızca bu sahnede kısalır (Quality ayarı diğer sahneler için korunur).
            SetRef(Ensure<SceneShadowRange>(sun.gameObject), "settings", ambience);
        }

        if (firstTime)
        {
            // Ortam ışığı ve sis sahneye aittir (Momentum etkilenmez).
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AmbientSkyV2;
            RenderSettings.ambientEquatorColor = AmbientEquatorV2;
            RenderSettings.ambientGroundColor = AmbientGroundV2;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColorV2;
            RenderSettings.fogDensity = FogDensityV2;   // oyun ölçeğinde: mutfağın arka duvarı hafifçe pusa girer
            session.Ledger.Record(EnvironmentVersion, Vector3.zero, Quaternion.identity, Vector3.one);
            session.Ledger.Record(EnvironmentVersion2, Vector3.zero, Quaternion.identity, Vector3.one);
        }
        else if (upgrade)
        {
            if (Same(RenderSettings.ambientSkyColor, AmbientSkyV1)) RenderSettings.ambientSkyColor = AmbientSkyV2;
            if (Same(RenderSettings.ambientEquatorColor, AmbientEquatorV1)) RenderSettings.ambientEquatorColor = AmbientEquatorV2;
            if (Same(RenderSettings.ambientGroundColor, AmbientGroundV1)) RenderSettings.ambientGroundColor = AmbientGroundV2;
            if (Same(RenderSettings.fogColor, FogColorV1)) RenderSettings.fogColor = FogColorV2;
            if (Mathf.Approximately(RenderSettings.fogDensity, FogDensityV1)) RenderSettings.fogDensity = FogDensityV2;
            UpgradeProfile(profile);
            session.Ledger.Record(EnvironmentVersion2, Vector3.zero, Quaternion.identity, Vector3.one);
        }

        // Yansıma: sıvılar, sır ve cila için mutfağı kaplayan tek bir prob (açılışta bir kez çekilir).
        GameObject probeGo = session.GetOrCreate(root, "Kitchen_ReflectionProbe", out bool probeCreated);
        if (probeGo != null)
        {
            Bounds b = WorldBounds(root);
            var target = new Vector3(b.center.x, b.min.y + 12f, b.center.z);   // tezgâh hizası
            bool follow = probeCreated || session.Untouched(probeGo.transform, "Kitchen_ReflectionProbe");
            session.Place(probeGo.transform, "Kitchen_ReflectionProbe", target, Quaternion.identity);
            var probe = Ensure<ReflectionProbe>(probeGo);
            if (probeCreated)
            {
                probe.mode = ReflectionProbeMode.Realtime;
                probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                probe.resolution = 128;
                probe.boxProjection = true;
            }
            if (follow)
            {
                Undo.RecordObject(probe, UndoName);
                probe.size = b.size + Vector3.one * 2f;
                probe.center = b.center - probeGo.transform.position;
            }
        }

        // Post-processing: kamerada katman, sahnede global hacim.
        Camera cam = Camera.main;
        if (cam != null)
        {
            Undo.RecordObject(cam, UndoName);
            cam.allowHDR = true;
            cam.allowMSAA = false;   // kenarları SMAA yumuşatır; MSAA üstüne ölçülebilir fark katmadan GPU harcıyordu
            var layer = Ensure<PostProcessLayer>(cam.gameObject);
            string resPath = AssetDatabase.FindAssets("t:PostProcessResources").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            if (resPath != null) layer.Init(AssetDatabase.LoadAssetAtPath<PostProcessResources>(resPath));
            layer.volumeTrigger = cam.transform;
            layer.volumeLayer = 1 << 0;   // Default
            layer.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
            EditorUtility.SetDirty(layer);
        }
        GameObject volumeGo = session.GetOrCreate(root, "Kitchen_PostProcess", out _);
        if (volumeGo != null)
        {
            session.Place(volumeGo.transform, "Kitchen_PostProcess", root.position, root.rotation);
            var volume = Ensure<PostProcessVolume>(volumeGo);
            Undo.RecordObject(volume, UndoName);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }
    }

    static Bounds WorldBounds(Transform root)
    {
        Renderer[] rs = root.GetComponentsInChildren<Renderer>();
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(Vector3.zero, Vector3.one * 100f);
        foreach (Renderer r in rs) if (r.enabled) b.Encapsulate(r.bounds);
        return b;
    }

    // ------------------------------------------------------------------ level akışı

    static void SetupFlow(Scene scene)
    {
        LevelBuildTools.SetupLevelList(scene, UndoName);   // listeyi oluşturur ve GameManager'a bağlar
        var list = AssetDatabase.LoadAssetAtPath<LevelList>("Assets/Data/LevelList.asset");
        if (list != null)
        {
            list.scenes = new List<string> { SceneName, MomentumScene };
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
        }

        var paths = new List<string>();
        foreach (string n in new[] { "MainMenu", SceneName, MomentumScene })
        {
            string path = AssetDatabase.FindAssets($"t:Scene {n}").Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == n);
            if (path == null) { Debug.LogWarning($"Sahne bulunamadı: {n}. Momentum sahnesinin adını '{MomentumScene}' yaptın mı?"); continue; }
            paths.Add(path);
        }
        // Listede olmayan diğer sahneler sonda, kapalı olarak korunur.
        var scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            if (!paths.Contains(s.path) && File.Exists(s.path)) scenes.Add(new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("Level akışı: " + string.Join(" → ", paths.Select(Path.GetFileNameWithoutExtension)));
    }

    // ------------------------------------------------------------------ asset'ler

    static AmbienceSettings EnsureAmbience()
    {
        var s = AssetDatabase.LoadAssetAtPath<AmbienceSettings>(AmbiencePath);
        if (s != null) return s;
        s = ScriptableObject.CreateInstance<AmbienceSettings>();
        AssetDatabase.CreateAsset(s, AmbiencePath);
        return s;
    }

    static Recipe EnsureRecipe()
    {
        var r = AssetDatabase.LoadAssetAtPath<Recipe>(KitchenRecipe);
        if (r != null) return r;
        if (!AssetDatabase.CopyAsset(BaseRecipe, KitchenRecipe)) { Debug.LogWarning($"Kopyalanamadı: {BaseRecipe}"); return null; }
        r = AssetDatabase.LoadAssetAtPath<Recipe>(KitchenRecipe);
        r.timeLimit = KitchenTime;
        EditorUtility.SetDirty(r);
        AssetDatabase.SaveAssets();
        return r;
    }

    /// <summary>Sıcak, yumuşak V2 görünümü: hafif bloom, sıcak renk düzeni, temas gölgesi (AO) ve hafif vinyet.</summary>
    static PostProcessProfile EnsureProfile()
    {
        var p = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(ProfilePath);
        if (p != null) return p;
        p = ScriptableObject.CreateInstance<PostProcessProfile>();
        AssetDatabase.CreateAsset(p, ProfilePath);

        var bloom = p.AddSettings<Bloom>();
        bloom.intensity.Override(1.4f);     // fener kâğıtları hafifçe parlar
        bloom.threshold.Override(0.95f);
        bloom.softKnee.Override(0.6f);
        bloom.diffusion.Override(7f);
        bloom.fastMode.Override(true);     // tümleşik GPU'da ~1 ms kazanç, görünüm farkı çok az

        var grading = p.AddSettings<ColorGrading>();
        grading.gradingMode.Override(GradingMode.HighDefinitionRange);
        grading.tonemapper.Override(Tonemapper.Neutral);
        grading.temperature.Override(10f);
        grading.tint.Override(2f);
        grading.postExposure.Override(0.05f);
        grading.saturation.Override(6f);
        grading.contrast.Override(10f);

        var ao = p.AddSettings<AmbientOcclusion>();
        ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
        ao.intensity.Override(0.75f);
        ao.thicknessModifier.Override(1.5f);
        ao.ambientOnly.Override(false);    // forward rendering
        ao.color.Override(new Color(0.18f, 0.08f, 0.04f));

        var vignette = p.AddSettings<Vignette>();
        vignette.intensity.Override(0.22f);
        vignette.smoothness.Override(0.45f);

        foreach (PostProcessEffectSettings e in p.settings) AssetDatabase.AddObjectToAsset(e, p);
        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
        return p;
    }

    /// <summary>env:v2 ile bir kez: profilde hâlâ v1 varsayılanında duran değerleri v2'ye taşır (elle ayarlananlar korunur).</summary>
    static void UpgradeProfile(PostProcessProfile p)
    {
        if (p == null) return;
        bool changed = false;
        void Up(UnityEngine.Rendering.PostProcessing.FloatParameter f, float oldValue, float newValue)
        {
            if (f == null || !Mathf.Approximately(f.value, oldValue)) return;
            f.value = newValue;
            changed = true;
        }
        if (p.TryGetSettings(out Bloom bloom)) { Up(bloom.intensity, 1.1f, 1.4f); Up(bloom.threshold, 1.05f, 0.95f); }
        if (p.TryGetSettings(out ColorGrading g)) { Up(g.temperature, 8f, 10f); Up(g.postExposure, 0.15f, 0.05f); Up(g.contrast, 8f, 10f); }
        if (p.TryGetSettings(out AmbientOcclusion ao)) Up(ao.intensity, 0.6f, 0.75f);
        if (!changed) return;
        foreach (PostProcessEffectSettings e in p.settings) EditorUtility.SetDirty(e);
        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
    }

    static Material EnsureSteamMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(SteamMaterial);
        if (m != null) return m;
        EnsureFolder(VfxFolder);
        if (!File.Exists(PuffTexture))
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            File.WriteAllBytes(PuffTexture, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(PuffTexture);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PuffTexture);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        m = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended"));
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(PuffTexture));
        m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        AssetDatabase.CreateAsset(m, SteamMaterial);
        return m;
    }

    // ------------------------------------------------------------------ materyaller

    /// <summary>
    /// Blender materyallerini düzenlenebilir .mat'lara çıkarır ve mutfağa ait (AM_/KM_) materyalleri ayarlar.
    /// Her materyal PresetLabel etiketini alır; etiketli olanlar bir daha ayarlanmaz (elle yapılan düzenlemeler korunur).
    /// Momentum Arena'nın M_ materyallerine dokunulmaz.
    /// </summary>
    static int ExtractAndConfigureMaterials()
    {
        BlenderMaterialTool.Extract();
        int count = 0;
        foreach (string path in AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder }).Select(AssetDatabase.GUIDToAssetPath))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (!name.StartsWith("AM_") && !name.StartsWith("KM_")) continue;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) continue;
            string[] labels = AssetDatabase.GetLabels(m);
            // Faz 2 mochi materyalleri kendi etiketiyle bir kez daha kurulur (eski hali TemariKitchenPreset ile etiketli).
            bool mochi = IsMochiMaterial(name);
            if (labels.Contains(mochi ? MochiPresetLabel : PresetLabel)) continue;
            Configure(m, name);
            EditorUtility.SetDirty(m);
            var newLabels = labels.Where(l => !l.StartsWith("TemariKitchenPreset")).Append(PresetLabel);
            if (mochi) newLabels = newLabels.Where(l => l != MochiPresetLabel).Append(MochiPresetLabel);
            AssetDatabase.SetLabels(m, newLabels.ToArray());
            count++;
        }
        AssetDatabase.SaveAssets();
        return count;
    }

    /// <summary>
    /// Yaprak kartlarının dokusu. Blender'da Base Color, doku → Mix (renk) → Mix (vertex AO) zinciriyle bağlı olduğundan
    /// FBX exporter dokuyu taşıyamaz ve _MainTex boş gelir: kartlar alfa kesimi olmadan düz dörtgen ya da görünmez olur.
    /// Doku burada adından bulunur (AM_SakuraCards → T_SakuraCards.png).
    /// </summary>
    static Texture CardTexture(string name)
    {
        string file = name switch
        {
            "AM_AzaleaCards_White" => "T_AzaleaCards",
            "AM_AzaleaCards_Pink" => "T_AzaleaCards_Pink",
            "AM_FlowerCards_Yellow" => "T_FlowerCards_Yellow",
            "AM_PineCards" => "T_LeafCards",
            _ => "T_" + name.Substring(name.IndexOf('_') + 1),
        };
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{file}.png");
        if (tex == null) Debug.LogWarning($"Yaprak dokusu bulunamadı: {TextureFolder}/{file}.png ({name})");
        else EnsureAlphaTexture($"{TextureFolder}/{file}.png");
        return tex;
    }

    /// <summary>Alfa kesimli kart dokusu: alfa saydamlık olarak okunur, mip'lerde kenar incelmesin.</summary>
    static void EnsureAlphaTexture(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return;
        if (ti.alphaIsTransparency && ti.mipMapsPreserveCoverage && ti.alphaSource == TextureImporterAlphaSource.FromInput) return;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.alphaIsTransparency = true;
        ti.mipMapsPreserveCoverage = true;
        ti.alphaTestReferenceValue = 0.5f;
        ti.SaveAndReimport();
    }

    static void Configure(Material m, string name)
    {
        Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
        if (tex == null && name.Contains("Cards")) tex = CardTexture(name);
        Color color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;

        if (name.Contains("Cards") || name.EndsWith("Shell")) { Foliage(m, name, tex, color); return; }
        if (name == "AM_SoySauce") { Liquid(m, false); return; }
        if (name == "KM_PondWater" || name == "AM_BasinWater") { Liquid(m, true); return; }
        if (name == "AM_NorenSakura")
        {
            m.shader = Shader.Find("Temari/Cloth");
            m.SetTexture("_MainTex", tex); m.SetColor("_Color", color);
            return;
        }

        // Standard: varsayılan olarak mat (FBX'ten gelen 0.5 parlaklık plastik gösterir).
        float smooth = 0.12f, metal = 0f;
        if (name.Contains("Glaze") || name.Contains("Ceramic") || name.Contains("Sometsuke")) smooth = 0.72f;
        else if (name.Contains("Lacquer")) smooth = 0.8f;
        else if (name.Contains("Brass") || name.Contains("GoldTrim")) { metal = 0.9f; smooth = 0.6f; }
        else if (name.Contains("Copper")) { metal = 0.85f; smooth = 0.5f; }
        else if (name.StartsWith("KM_Mochi")) smooth = 0.04f;                         // pirinç unu: tamamen mat
        else if (name.StartsWith("KM_Counter") || name == "KM_PaleBoard") smooth = 0.28f;   // yağlanmış ahşap levha
        else if (name == "KM_IronPot") { metal = 0.6f; smooth = 0.35f; }
        else if (name == "AM_Ink") smooth = 0.75f;           // kedinin gözleri (kapalı, ıslak çizgi)
        else if (name == "AM_CatNose" || name == "AM_RiceBall" || name == "KM_Mochi") smooth = 0.3f;
        else if (name == "KM_CatV2" || name.Contains("Linen") || name.Contains("Straw")) smooth = 0.06f;
        Set(m, "_Glossiness", smooth);
        Set(m, "_Metallic", metal);

        if (name == "AM_Glass") StandardTransparent(m, 0.3f, 0.95f);
        if (name.StartsWith("KM_Mochi")) MochiStarch(m, name);
        if (name == "KM_FlourDust") FlourDust(m);

        switch (name)
        {
            case "KM_LanternPaper": Emit(m, tex, color * 1.4f); break;
            case "KM_LanternRed": Emit(m, tex, color * 1.0f); break;
            case "AM_ToroPaper": Emit(m, tex, color * 1.2f); break;
            case "KM_Shoji": Emit(m, tex, new Color(1f, 0.85f, 0.65f) * 0.35f); break;
            case "AM_Coal": Emit(m, null, new Color(1f, 0.35f, 0.1f) * 2.5f); break;
        }
    }

    static void Foliage(Material m, string name, Texture tex, Color color)
    {
        bool shell = name.EndsWith("Shell");
        bool pink = name.Contains("Sakura") || name.Contains("Azalea");
        float wind = name.Contains("Sakura") ? 0.6f : name.Contains("Pine") ? 0.2f : name.Contains("Flower") ? 0.15f : 0.35f;
        m.shader = Shader.Find("Temari/Foliage");
        m.SetTexture("_MainTex", shell ? null : tex);
        // Çam, genel yaprak atlasını koyu yeşille boyar.
        Color tint = name.Contains("Pine") ? new Color(0.45f, 0.62f, 0.42f) : Color.white;
        m.SetColor("_Color", shell ? color : tint);
        m.SetFloat("_Cutoff", 0.45f);
        m.SetColor("_TransColor", pink ? new Color(1f, 0.72f, 0.8f) : new Color(0.75f, 0.9f, 0.45f));
        m.SetFloat("_Translucency", pink ? 0.7f : 0.45f);
        m.SetFloat("_WindStrength", wind);
        m.SetFloat("_FlutterStrength", shell ? 0f : 0.06f);
        m.enableInstancing = true;
    }

    static void Liquid(Material m, bool water)
    {
        m.shader = Shader.Find("Temari/Liquid");
        if (!water) return;   // varsayılan değerler soya sosudur
        m.SetColor("_ShallowColor", new Color(0.38f, 0.56f, 0.50f, 0.35f));
        m.SetColor("_DeepColor", new Color(0.05f, 0.17f, 0.18f, 0.9f));
        m.SetFloat("_DepthRange", 2f);
        m.SetFloat("_RippleScale", 0.4f);
        m.SetFloat("_Reflection", 0.5f);
    }

    static void Emit(Material m, Texture map, Color c)
    {
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetColor("_EmissionColor", c);
        if (map != null) m.SetTexture("_EmissionMap", map);
    }

    /// <summary>Standard shader'ı Transparent moduna alır (Inspector'daki Rendering Mode ile aynı ayarlar).</summary>
    static void StandardTransparent(Material m, float alpha, float smooth)
    {
        m.SetFloat("_Mode", 3f);
        m.SetInt("_SrcBlend", (int)BlendMode.One);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHABLEND_ON");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        Color c = m.GetColor("_Color"); c.a = alpha; m.SetColor("_Color", c);
        Set(m, "_Glossiness", smooth);
    }

    // ------------------------------------------------------------------ Faz 2: mochi nişastası ve un izleri

    static bool IsMochiMaterial(string name) => name.StartsWith("KM_Mochi") || name == "KM_FlourDust";

    /// <summary>
    /// Mochi (Standard, Metallic): renk + MetallicSmoothness (R 0, A smoothness) + normal haritası.
    /// Blender UV'leri dünya metresinde olduğundan tiling 1/1. Değerler LEVEL01_ROADMAP.md Faz 2 tablosundan.
    /// </summary>
    static void MochiStarch(Material m, string name)
    {
        string albedo = name == "KM_MochiSakura" ? "T_MochiStarch_Sakura"
                      : name == "KM_MochiYomogi" ? "T_MochiStarch_Yomogi"
                      : "T_MochiStarch_White";
        Texture2D main = MochiTexture(albedo, MochiTex.Albedo);
        Texture2D gloss = MochiTexture("T_MochiStarch_MetallicSmoothness", MochiTex.Data);
        Texture2D normal = MochiTexture("T_MochiStarch_Normal", MochiTex.Normal);
        if (main == null || gloss == null || normal == null) return;

        m.shader = Shader.Find("Standard");
        m.SetTexture("_MainTex", main);
        m.SetTextureScale("_MainTex", Vector2.one);
        m.SetTextureOffset("_MainTex", Vector2.zero);
        m.SetColor("_Color", Color.white);                // renk dokudan gelir; FBX'in taban rengi ikinci kez boyamasın
        m.SetTexture("_MetallicGlossMap", gloss);
        m.EnableKeyword("_METALLICGLOSSMAP");
        Set(m, "_SmoothnessTextureChannel", 0f);           // Metallic Alpha
        Set(m, "_GlossMapScale", 1f);
        m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        m.SetTexture("_BumpMap", normal);
        Set(m, "_BumpScale", 0.7f);
        m.EnableKeyword("_NORMALMAP");
    }

    /// <summary>Wagashi tabağı ve tepsideki un izleri: Fade, neredeyse mat, gölge atmaz.</summary>
    static void FlourDust(Material m)
    {
        Texture2D tex = MochiTexture("T_FlourDust", MochiTex.Decal);
        m.shader = Shader.Find("Standard");
        if (tex != null) m.SetTexture("_MainTex", tex);
        m.SetTextureScale("_MainTex", Vector2.one);
        m.SetColor("_Color", Color.white);
        m.SetFloat("_Mode", 2f);                           // Fade
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        Set(m, "_Glossiness", 0.05f);
        Set(m, "_Metallic", 0f);
        // İzler KIT_Wagashi_Set mesh'inin alt parçası: gölge renderer'da değil, materyalde kapatılır.
        m.SetShaderPassEnabled("ShadowCaster", false);
    }

    enum MochiTex { Albedo, Data, Normal, Decal }

    /// <summary>Faz 2 dokusunu yükler ve import ayarlarını roadmap'e göre bir kez düzeltir.</summary>
    static Texture2D MochiTexture(string file, MochiTex kind)
    {
        string path = $"{TextureFolder}/{file}.png";
        if (AssetImporter.GetAtPath(path) is TextureImporter ti)
        {
            bool normal = kind == MochiTex.Normal;
            bool srgb = kind == MochiTex.Albedo || kind == MochiTex.Decal;
            int size = kind == MochiTex.Decal ? 512 : 1024;
            var wrap = kind == MochiTex.Decal ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            bool dirty = ti.textureType != type || ti.sRGBTexture != srgb || ti.maxTextureSize != size
                      || ti.wrapMode != wrap || !ti.mipmapEnabled || ti.anisoLevel != 4;
            if (kind == MochiTex.Data || kind == MochiTex.Decal)
                dirty |= ti.alphaSource != TextureImporterAlphaSource.FromInput;
            if (kind == MochiTex.Decal) dirty |= !ti.alphaIsTransparency;
            if (dirty)
            {
                ti.textureType = type;
                if (!normal) ti.sRGBTexture = srgb;
                ti.maxTextureSize = size;
                ti.wrapMode = wrap;
                ti.mipmapEnabled = true;
                ti.anisoLevel = 4;
                if (kind == MochiTex.Data || kind == MochiTex.Decal) ti.alphaSource = TextureImporterAlphaSource.FromInput;
                if (kind == MochiTex.Decal) ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null) Debug.LogWarning($"Mochi dokusu bulunamadı: {path}");
        return tex;
    }

    static void Set(Material m, string prop, float v)
    {
        if (m.HasProperty(prop)) m.SetFloat(prop, v);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
