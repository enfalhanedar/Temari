using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static HudBuilder;

/// <summary>
/// SE417 teslim kurulumu ve build'i (yalnız seviye sahibi). Hepsi bir kez çalışır, var olanın üzerine yazmaz.
/// - Setup SE417 Main Menu: Assets/Prefabs/Arena/UI/SE417_MainMenu.prefab ve Assets/Scenes/SE417_MainMenu.unity
///   (MainMenu.unity'nin kopyası; arka plan, ışık ve yapraklar aynı, menü SE417 menüsüyle değişir). MainMenu.unity değişmez.
/// - Setup SE417 Integration: oynanış efekti ayarı, arena ses/VFX ayar kopyaları (ArtKit/Feedback), LevelList_SE417 ana menüsü.
/// - Build: yalnız SE417_MainMenu + SE417_OpenArena ile Windows build'i. EditorBuildSettings (Adventure) değişmez.
/// </summary>
public static class SE417Setup
{
    const string MenuScenePath = "Assets/Scenes/SE417_MainMenu.unity";
    const string SourceMenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string MenuPrefabPath = "Assets/Prefabs/Arena/UI/SE417_MainMenu.prefab";
    const string ThemePath = "Assets/Settings/UiTheme.asset";
    const string ChallengePath = "Assets/Settings/Arena/Challenge.asset";
    const string PlayerSettingsPath = "Assets/Settings/Arena/ArenaPlayer.asset";
    const string EffectsPath = "Assets/Settings/Arena/GameplayEffects_Arena.asset";
    const string LevelListPath = "Assets/Data/Arena/LevelList_SE417.asset";
    const string SharedFeedbackPath = "Assets/Settings/FeedbackSettings.asset";
    const string ArtFeedbackFolder = "Assets/Art/Arena/ArtKit/Feedback";
    const string ArenaFeedbackPath = ArtFeedbackFolder + "/FeedbackSettings_Arena.asset";
    const string ChallengeFeedbackPath = ArtFeedbackFolder + "/ChallengeFeedback.asset";
    const string BuildFolder = "../Builds/SE417_Windows";        // proje dışında: git'e girmez
    const string ExeName = "Temari_SE417.exe";

    static readonly string[] BuildScenes = { MenuScenePath, ArenaArtTools.ArenaScenePath };

    // ------------------------------------------------------------------ ana menü

    [MenuItem("Temari/SE417/Setup SE417 Main Menu (level owner, once)")]
    static void SetupMenuItem() => Debug.Log(SetupMainMenu());

    public static string SetupMainMenu()
    {
        if (!ArenaArtTools.RequireLevelOwner("Setup SE417 Main Menu")) return "Skipped (role is Art).";
        var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
        var challenge = AssetDatabase.LoadAssetAtPath<ChallengeSettings>(ChallengePath);
        if (theme == null || challenge == null) return "SE417 menu: UiTheme or Challenge settings missing.";
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "Cancelled.";

        string log = "";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MenuPrefabPath);
        if (prefab == null)
        {
            HudSetupTool.EnsureFolder(Path.GetDirectoryName(MenuPrefabPath).Replace('\\', '/'));
            prefab = BuildMenuPrefab(theme, challenge);
            log += "Prefab created. ";
        }
        else log += "Prefab exists (kept). ";

        if (File.Exists(MenuScenePath)) return log + "Scene exists (kept).";
        if (!AssetDatabase.CopyAsset(SourceMenuScenePath, MenuScenePath)) return log + "Could not copy MainMenu.unity.";
        Scene scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        foreach (var go in scene.GetRootGameObjects())
            if (go.GetComponentInChildren<MainMenuView>(true) != null) Object.DestroyImmediate(go);
        PrefabUtility.InstantiatePrefab(prefab, scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return log + "Scene created: " + MenuScenePath;
    }

    static GameObject BuildMenuPrefab(UiTheme t, ChallengeSettings challenge)
    {
        theme = t;
        var root = new GameObject("SE417_MainMenu", typeof(RectTransform));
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

            // Ana kart: Temari ana menüsüyle aynı yerleşim.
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
            TMP_Text tagline = Text("Tagline", card, "Challenge  ·  Open Arena", 26, theme.inkFaded, FontStyles.Normal, TextAlignmentOptions.Center, body: true);
            tagline.characterSpacing = 4f;
            MenuBuilder.Divider(card);
            InkButton play = MenuBuilder.Button(card, "Play");
            InkButton difficulty = MenuBuilder.Button(card, "Difficulty");
            InkButton settingsButton = MenuBuilder.Button(card, "Settings");
            InkButton quit = MenuBuilder.Button(card, "Quit");

            RectTransform seal = Rect("Hanko", card, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-6f, -24f), new Vector2(132f, 132f));
            seal.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            seal.localRotation = Quaternion.Euler(0f, 0f, -8f);
            Image sealImage = seal.gameObject.AddComponent<Image>(); sealImage.sprite = theme.seal; sealImage.color = theme.vermilion;
            TMP_Text sealText = Text("Text", seal, "手毬", 44, theme.vermilion, FontStyles.Bold, TextAlignmentOptions.Center);
            sealText.enableAutoSizing = true; sealText.fontSizeMin = 16f; sealText.fontSizeMax = 44f;
            Stretch(sealText.rectTransform, 24f);

            TMP_Text credit = Text("Credit", root.transform, "Team Sushi  ·  SE417", 20, new Color(theme.paper.r, theme.paper.g, theme.paper.b, 0.85f),
                                   FontStyles.Normal, TextAlignmentOptions.Right, body: true);
            RectTransform cr = credit.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 0f); cr.pivot = new Vector2(1f, 0f);
            cr.anchoredPosition = new Vector2(-40f, 28f); cr.sizeDelta = new Vector2(400f, 40f);

            var panel = holder.gameObject.AddComponent<MenuPanel>();
            Assign(panel, ("content", card), ("firstSelected", play.gameObject));

            // Zorluk ekranı: oyun içi menülerle aynı karartmalı kart.
            MenuPanel diffPanel = MenuBuilder.Panel("Difficulty", root.transform, out RectTransform diffCard);
            Text("Title", diffCard, "Difficulty", 52, theme.ink, FontStyles.Normal, TextAlignmentOptions.Center);
            MenuBuilder.Divider(diffCard);
            InkButton easy = MenuBuilder.Button(diffCard, "Easy");
            InkButton normal = MenuBuilder.Button(diffCard, "Normal");
            InkButton hard = MenuBuilder.Button(diffCard, "Hard");
            InkButton impossible = MenuBuilder.Button(diffCard, "Impossible");
            TMP_Text description = Text("Description", diffCard, "", 22, theme.inkFaded, FontStyles.Normal, TextAlignmentOptions.Center, body: true);
            description.enableWordWrapping = true;
            var descSize = description.gameObject.AddComponent<LayoutElement>(); descSize.preferredWidth = 480f; descSize.minHeight = 64f;
            MenuBuilder.Divider(diffCard);
            InkButton back = MenuBuilder.Button(diffCard, "Back");
            Assign(diffPanel, ("firstSelected", normal.gameObject));

            var view = root.AddComponent<SE417MainMenuView>();
            Assign(view, ("theme", theme), ("challenge", challenge), ("panel", panel), ("play", play), ("difficulty", difficulty),
                   ("settings", settingsButton), ("quit", quit), ("settingsView", settings), ("difficultyPanel", diffPanel),
                   ("difficultyDescription", description), ("difficultyBack", back));
            var so = new SerializedObject(view);
            var arr = so.FindProperty("difficultyButtons");
            arr.arraySize = 4;
            InkButton[] buttons = { easy, normal, hard, impossible };
            for (int i = 0; i < 4; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, MenuPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ------------------------------------------------------------------ entegrasyon

    [MenuItem("Temari/SE417/Setup SE417 Integration (level owner, once)")]
    static void SetupIntegrationItem() => Debug.Log(SetupIntegration());

    public static string SetupIntegration()
    {
        if (!ArenaArtTools.RequireLevelOwner("Setup SE417 Integration")) return "Skipped (role is Art).";
        string log = "";

        // Oynanış efektleri: boş temel (nehir efekti atanmamış; efekt yok).
        var player = AssetDatabase.LoadAssetAtPath<ArenaPlayerSettings>(PlayerSettingsPath);
        var effects = AssetDatabase.LoadAssetAtPath<GameplayEffectSettings>(EffectsPath);
        if (effects == null)
        {
            effects = ScriptableObject.CreateInstance<GameplayEffectSettings>();
            AssetDatabase.CreateAsset(effects, EffectsPath);
            log += "GameplayEffects_Arena created. ";
        }
        if (player != null && player.gameplayEffects == null)
        {
            player.gameplayEffects = effects;
            EditorUtility.SetDirty(player);
            log += "ArenaPlayer.gameplayEffects assigned. ";
        }

        // Ses/VFX: arena kopyaları ArtKit'te (takım arkadaşı doldurur). Paylaşılan FeedbackSettings değişmez.
        HudSetupTool.EnsureFolder(ArtFeedbackFolder);
        if (AssetDatabase.LoadAssetAtPath<FeedbackSettings>(ArenaFeedbackPath) == null && AssetDatabase.CopyAsset(SharedFeedbackPath, ArenaFeedbackPath))
            log += "FeedbackSettings_Arena copied. ";
        var challengeFeedback = AssetDatabase.LoadAssetAtPath<ChallengeFeedbackSettings>(ChallengeFeedbackPath);
        if (challengeFeedback == null)
        {
            challengeFeedback = ScriptableObject.CreateInstance<ChallengeFeedbackSettings>();
            AssetDatabase.CreateAsset(challengeFeedback, ChallengeFeedbackPath);
            log += "ChallengeFeedback created. ";
        }
        var challenge = AssetDatabase.LoadAssetAtPath<ChallengeSettings>(ChallengePath);
        if (challenge != null && challenge.feedback == null)
        {
            challenge.feedback = challengeFeedback;
            EditorUtility.SetDirty(challenge);
            log += "Challenge.feedback assigned. ";
        }

        var levelList = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
        if (levelList != null && levelList.mainMenuScene != "SE417_MainMenu")
        {
            levelList.mainMenuScene = "SE417_MainMenu";
            EditorUtility.SetDirty(levelList);
            log += "LevelList_SE417.mainMenuScene = SE417_MainMenu. ";
        }
        AssetDatabase.SaveAssets();

        // Arena sahnesindeki FeedbackPlayer arena kopyasını kullanır (sahne açıksa; kayıt editörden).
        Scene active = SceneManager.GetActiveScene();
        var arenaFeedback = AssetDatabase.LoadAssetAtPath<FeedbackSettings>(ArenaFeedbackPath);
        if (active.path == ArenaArtTools.ArenaScenePath && arenaFeedback != null)
        {
            var fp = Object.FindObjectOfType<FeedbackPlayer>(true);
            if (fp != null && fp.Settings != arenaFeedback)
            {
                var so = new SerializedObject(fp);
                so.FindProperty("settings").objectReferenceValue = arenaFeedback;
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(active);
                log += "Arena FeedbackPlayer -> FeedbackSettings_Arena (save the scene). ";
            }
        }
        else log += "Open SE417_OpenArena and run again to switch its FeedbackPlayer. ";
        return log.Length > 0 ? log : "Nothing to do.";
    }

    // ------------------------------------------------------------------ build

    [MenuItem("Temari/SE417/Build/Windows Development Build")]
    static void BuildDev() => Debug.Log(Build(true));

    [MenuItem("Temari/SE417/Build/Windows Release Build")]
    static void BuildRelease() => Debug.Log(Build(false));

    /// <summary>Yalnız SE417 sahneleriyle Windows build'i. EditorBuildSettings'e dokunmaz.</summary>
    public static string Build(bool development)
    {
        foreach (var s in BuildScenes)
            if (!File.Exists(s)) return "SE417 build: missing scene " + s + " (run Setup SE417 Main Menu).";
        string folder = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), BuildFolder + (development ? "_Dev" : "")));
        var options = new BuildPlayerOptions
        {
            scenes = BuildScenes,
            locationPathName = Path.Combine(folder, ExeName),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = development ? BuildOptions.Development : BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var sum = report.summary;
        return $"SE417 build {sum.result}: {options.locationPathName} · {sum.totalSize / (1024 * 1024)} MB · " +
               $"{sum.totalErrors} errors · {sum.totalTime.TotalSeconds:F0} s. Scenes: {string.Join(", ", BuildScenes.Select(Path.GetFileNameWithoutExtension))}";
    }
}
