using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static HudBuilder;

/// <summary>
/// Menü: Temari > Setup Main Menu
/// Ana menüyü kurar (önce Temari > Setup HUD çalışmış olmalı: tema, fontlar ve görseller ondan gelir).
/// - Assets/Prefabs/UI/MainMenu.prefab: "Temari" başlığı, 手毬 mührü, Play / Settings / Quit, ayarlar ekranı.
/// - Assets/Scenes/MainMenu.unity yoksa oluşturur: Level 1 haritası arka planda, Level 1 ile aynı sıcak ışık,
///   haritanın çevresinde yavaşça dönen kamera, düşen sakura yaprakları, menü ve EventSystem.
///   Sahne varsa yalnızca menü prefab'ı yenilenir (sahnedeki düzenlemelere dokunulmaz).
/// - Build Settings'te ana menüyü ilk sıraya koyar; diğer sahneler sırasını korur.
/// Açık sahne değişeceği için önce kaydedilmemiş değişiklikleri kaydetmeyi sorar.
/// </summary>
public static class MainMenuSetupTool
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string PrefabPath = "Assets/Prefabs/UI/MainMenu.prefab";
    const string ThemePath = "Assets/Settings/UiTheme.asset";
    const string LevelListPath = "Assets/Data/LevelList.asset";
    const string MapPath = "Assets/Art/Blender/Level01/Level01_Map.fbx";
    const string PetalMaterialPath = "Assets/Art/UI/M_MenuPetal.mat";

    [MenuItem("Temari/Setup Main Menu")]
    public static void Setup()
    {
        var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
        if (theme == null || theme.paperPanel == null) { Debug.LogError("Önce Temari > Setup HUD çalıştır (tema ve görseller)."); return; }
        var levelList = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Var olan prefab sessizce yeniden yazılmaz (özelleştirmeler ve dünya haritası referansları kaybolurdu).
        PrefabChoice choice = Application.isBatchMode ? PrefabChoice.Keep : AskExistingPrefab(PrefabPath);
        if (choice == PrefabChoice.Cancel) { Debug.Log("Setup Main Menu iptal edildi; hiçbir şey değişmedi."); return; }
        GameObject prefab = PrepareMenuPrefab(theme, levelList, PrefabPath, choice);
        if (prefab == null) return;
        bool created = !System.IO.File.Exists(ScenePath);
        if (created) CreateScene(theme, prefab);
        AddToBuildSettings(levelList);
        Debug.Log(created ? $"Ana menü sahnesi oluşturuldu: {ScenePath}" : "Ana menü prefab'ı yenilendi (sahne zaten vardı).");
    }

    // ------------------------------------------------------------------ var olan prefab

    enum PrefabChoice { Keep, Rebuild, Cancel }

    /// <summary>Prefab varsa ne yapılacağını sorar. Varsayılan (Enter): var olanı koru.</summary>
    static PrefabChoice AskExistingPrefab(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return PrefabChoice.Rebuild;
        int answer = EditorUtility.DisplayDialogComplex("Setup Main Menu",
            $"{path} zaten var ve özelleştirilmiş olabilir (Sakura Reverie görünümü, ek butonlar, dünya haritası).\n\n" +
            "Yeniden kurmak bu düzenlemeleri siler; yalnız worldMap ve worldMapSkin referansları korunur. " +
            "Sahnedeki prefab override'ları da bozulabilir.\n\nVar olan prefab korunsun mu?",
            "Keep existing prefab", "Cancel", "Rebuild (discard edits)");
        return answer == 0 ? PrefabChoice.Keep : answer == 2 ? PrefabChoice.Rebuild : PrefabChoice.Cancel;
    }

    /// <summary>
    /// Keep: var olan prefab'ı olduğu gibi döndürür (yoksa kurar). Rebuild: yeniden kurar; var olanın worldMap ve
    /// worldMapSkin referanslarını yenisine taşır.
    /// </summary>
    static GameObject PrepareMenuPrefab(UiTheme theme, LevelList levelList, string path, PrefabChoice choice)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null && choice == PrefabChoice.Keep)
        {
            Debug.Log($"Ana menü prefab'ı korundu: {path}");
            return existing;
        }
        if (choice == PrefabChoice.Cancel) return null;

        Object worldMap = null, worldMapSkin = null;
        MainMenuView oldView = existing != null ? existing.GetComponent<MainMenuView>() : null;
        if (oldView != null)
        {
            var so = new SerializedObject(oldView);
            worldMap = so.FindProperty("worldMap")?.objectReferenceValue;
            worldMapSkin = so.FindProperty("worldMapSkin")?.objectReferenceValue;
        }
        return BuildMenuPrefab(theme, levelList, path, worldMap, worldMapSkin);
    }

    // ------------------------------------------------------------------ menü

    static GameObject BuildMenuPrefab(UiTheme t, LevelList levelList, string path, Object worldMap, Object worldMapSkin)
    {
        theme = t;
        var root = new GameObject("MainMenu", typeof(RectTransform));
        try
        {
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            SettingsView settings = MenuBuilder.BuildSettings(root.transform);

            // Ana kart: sol tarafta, harita sağda görünür kalsın diye karartma yok.
            RectTransform holder = Rect("Main", root.transform, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(holder, 0f);
            holder.gameObject.AddComponent<CanvasGroup>();
            RectTransform card = Rect("Card", holder, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(150f, 0f), new Vector2(560f, 0f));
            Image paper = card.gameObject.AddComponent<Image>(); paper.sprite = theme.paperPanel; paper.type = Image.Type.Sliced;
            var shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.08f, 0.05f, 0.03f, 0.35f); shadow.effectDistance = new Vector2(6f, -8f);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(56, 56, 52, 52); layout.spacing = 8f; layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false;
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_Text title = Text("Title", card, "Temari", 128, theme.ink, FontStyles.Normal, TextAlignmentOptions.Center);
            title.characterSpacing = 4f;
            TMP_Text tagline = Text("Tagline", card, "Roll.  Gather.  Serve.", 26, theme.inkFaded, FontStyles.Normal, TextAlignmentOptions.Center, body: true);
            tagline.characterSpacing = 6f;
            MenuBuilder.Divider(card);
            InkButton play = MenuBuilder.Button(card, "Play");
            InkButton settingsButton = MenuBuilder.Button(card, "Settings");
            InkButton quit = MenuBuilder.Button(card, "Quit");

            // 手毬 (temari) mührü: kartın sağ üst köşesine taşarak.
            RectTransform seal = Rect("Hanko", card, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-6f, -24f), new Vector2(132f, 132f));
            seal.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            seal.localRotation = Quaternion.Euler(0f, 0f, -8f);
            Image sealImage = seal.gameObject.AddComponent<Image>(); sealImage.sprite = theme.seal; sealImage.color = theme.vermilion;
            TMP_Text sealText = Text("Text", seal, "手毬", 44, theme.vermilion, FontStyles.Bold, TextAlignmentOptions.Center);
            sealText.enableAutoSizing = true; sealText.fontSizeMin = 16f; sealText.fontSizeMax = 44f;
            Stretch(sealText.rectTransform, 24f);

            // Sağ alt köşede ekip adı.
            TMP_Text credit = Text("Credit", root.transform, "Team Sushi", 20, new Color(theme.paper.r, theme.paper.g, theme.paper.b, 0.85f),
                                   FontStyles.Normal, TextAlignmentOptions.Right, body: true);
            RectTransform cr = credit.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 0f); cr.pivot = new Vector2(1f, 0f);
            cr.anchoredPosition = new Vector2(-40f, 28f); cr.sizeDelta = new Vector2(400f, 40f);

            var panel = holder.gameObject.AddComponent<MenuPanel>();
            Assign(panel, ("content", card), ("firstSelected", play.gameObject));
            Assign(root.AddComponent<MainMenuView>(), ("panel", panel), ("play", play), ("settings", settingsButton),
                   ("quit", quit), ("settingsView", settings), ("levelList", levelList),
                   ("worldMap", worldMap), ("worldMapSkin", worldMapSkin));
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ------------------------------------------------------------------ sahne

    static void CreateScene(UiTheme theme, GameObject menuPrefab)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Level 1 ile aynı ışık ve ortam: sıcak güneş, üç tonlu ortam ışığı.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.85f, 0.86f, 0.95f);
        RenderSettings.ambientEquatorColor = new Color(0.95f, 0.86f, 0.76f);
        RenderSettings.ambientGroundColor = new Color(0.5f, 0.38f, 0.3f);
        var sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.957f, 0.839f);
        sun.intensity = 1f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = new Quaternion(0.408f, -0.235f, 0.109f, 0.875f);
        RenderSettings.sun = sun;

        var mapAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MapPath);
        if (mapAsset != null) PrefabUtility.InstantiatePrefab(mapAsset, scene);
        else Debug.LogWarning($"Harita bulunamadı: {MapPath}; menü arka planı boş kalır.");

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 40f;
        cam.farClipPlane = 600f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<MenuCameraOrbit>();
        AddPetals(theme, camGo.transform);

        PrefabUtility.InstantiatePrefab(menuPrefab, scene);
        new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));

        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    /// <summary>Kameranın önünde yavaşça süzülerek düşen sakura yaprakları.</summary>
    static void AddPetals(UiTheme theme, Transform camera)
    {
        var go = new GameObject("SakuraPetals");
        go.transform.SetParent(camera, false);
        go.transform.localPosition = new Vector3(0f, 4f, 7f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(1f, 0.9f, 0.92f));
        main.gravityModifier = 0.03f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        var emission = ps.emission; emission.rateOverTime = 9f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(18f, 1f, 8f);
        var velocity = ps.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(0.4f, 1.1f); velocity.y = new ParticleSystem.MinMaxCurve(-0.7f, -0.35f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
        var rotation = ps.rotationOverLifetime; rotation.enabled = true; rotation.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.4f; noise.frequency = 0.3f;
        var color = ps.colorOverLifetime; color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = PetalMaterial(theme);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        // Yapraklar 3D: ayarlar ve mesh'ler Temari > Setup Leaves ile ortak.
        LeafSetupTool.ApplyToMenuPetals(ps);
    }

    /// <summary>Yerleşik parçacık materyalinin kopyası, dokusu sakura çiçeği.</summary>
    static Material PetalMaterial(UiTheme theme)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(PetalMaterialPath);
        if (material != null) return material;
        material = new Material(AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat"));
        material.mainTexture = theme.petalFull != null ? theme.petalFull.texture : null;
        AssetDatabase.CreateAsset(material, PetalMaterialPath);
        return material;
    }

    // ------------------------------------------------------------------ Build Settings

    static void AddToBuildSettings(LevelList levelList)
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();          // ProjectSettings/EditorBuildSettings.asset diske hemen yazılsın
        if (levelList != null && levelList.mainMenuScene != "MainMenu")
            Debug.LogWarning($"Level List'teki ana menü adı '{levelList.mainMenuScene}'; sahnenin adı MainMenu.");
    }
}
