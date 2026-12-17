using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static HudBuilder;
using static ReverieMenuBuilder;

/// <summary>
/// Sakura Reverie menü temeli (level owner):
/// 1. Görselleri üretir, skin ve buton stillerini kurar (Assets/Art/UI/Reverie, Assets/Settings/Ui/Reverie).
/// 2. Zorluk ekranı prefab'ını kurar: Assets/Prefabs/Arena/UI/DifficultyScreen.prefab.
/// 3. MainMenu.prefab ve SE417_MainMenu.prefab'ın ana kartını yeniden kurar; ayarlar ekranı, bileşenler ve
///    navigasyon aynı kalır. SE417 menüsünün eski zorluk paneli yerine zorluk ekranı gelir.
/// Tekrar çalıştırılabilir: yalnız bu araçla üretilen kart, görseller ve prefab yeniden yazılır; stil değerleri korunur.
/// Sahneler değişmez (MainMenu sahnesindeki ChallengeMenuEntry alanları ayrıca atanır).
/// </summary>
static class ReverieMenusSetup
{
    const string MainMenuPrefab = "Assets/Prefabs/UI/MainMenu.prefab";
    const string SE417MenuPrefab = "Assets/Prefabs/Arena/UI/SE417_MainMenu.prefab";
    public const string DifficultyPrefab = "Assets/Prefabs/Arena/UI/DifficultyScreen.prefab";
    const string ChallengePath = "Assets/Settings/Arena/Challenge.asset";

    [MenuItem("Temari/UI/Sakura Reverie/Build Menu Foundation (level owner)")]
    static void MenuItem() => Debug.Log(Build());

    public static string Build()
    {
        if (!ArenaArtTools.RequireLevelOwner("Build Menu Foundation")) return "Skipped (role is Art).";
        var challenge = AssetDatabase.LoadAssetAtPath<ChallengeSettings>(ChallengePath);
        if (challenge == null) return "Reverie: Challenge settings missing.";
        EnsureSkin();
        GameObject difficulty = BuildDifficultyPrefab(challenge);
        string log = "Skin and difficulty screen built. ";
        log += RestyleMainMenu() + " ";
        log += RestyleSE417Menu(difficulty);
        AssetDatabase.SaveAssets();
        return log;
    }

    // ------------------------------------------------------------------ ana menüler

    static string RestyleMainMenu()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefab);
        try
        {
            var view = root.GetComponent<MainMenuView>();
            if (view == null) return "MainMenu.prefab: MainMenuView missing.";
            RectTransform holder = ReplaceCard(root, out MenuPanel panel);
            RectTransform card = MainCard(holder, "Roll  ·  Gather  ·  Serve");
            InkButton play = PrimaryButton(card, "Play");
            InkButton settings = SecondaryButton(card, "Settings", skin.iconGear);
            InkButton quit = SecondaryButton(card, "Quit", skin.iconDoor);
            Assign(panel, ("content", card), ("firstSelected", play.gameObject));
            Assign(view, ("play", play), ("settings", settings), ("quit", quit));
            PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefab);
            return "MainMenu.prefab restyled.";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static string RestyleSE417Menu(GameObject difficultyPrefab)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(SE417MenuPrefab);
        try
        {
            var view = root.GetComponent<SE417MainMenuView>();
            if (view == null) return "SE417_MainMenu.prefab: SE417MainMenuView missing.";
            RectTransform holder = ReplaceCard(root, out MenuPanel panel);
            RectTransform card = MainCard(holder, "Challenge  ·  Open Arena");
            InkButton play = PrimaryButton(card, "Play");
            InkButton difficulty = SecondaryButton(card, "Difficulty", skin.iconFan);
            InkButton settings = SecondaryButton(card, "Settings", skin.iconGear);
            InkButton quit = SecondaryButton(card, "Quit", skin.iconDoor);
            Assign(panel, ("content", card), ("firstSelected", play.gameObject));
            Assign(view, ("play", play), ("difficulty", difficulty), ("settings", settings), ("quit", quit));

            // Eski zorluk paneli kalkar; yerine paylaşılan zorluk ekranı.
            Transform old = root.transform.Find("Difficulty");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform previous = root.transform.Find("DifficultyScreen");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var screenGo = (GameObject)PrefabUtility.InstantiatePrefab(difficultyPrefab, root.transform);
            screenGo.name = "DifficultyScreen";
            screenGo.transform.SetSiblingIndex(holder.GetSiblingIndex() + 1);
            Assign(view, ("difficultyScreen", screenGo.GetComponent<DifficultyScreenView>()), ("difficultyPanel", null),
                   ("difficultyDescription", null), ("difficultyBack", null));
            AssignArray(view, "difficultyButtons", new Object[4]);
            PrefabUtility.SaveAsPrefabAsset(root, SE417MenuPrefab);
            return "SE417_MainMenu.prefab restyled.";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>"Main" tutucusundaki eski kartı siler; tutucu ve MenuPanel'i aynen kalır.</summary>
    static RectTransform ReplaceCard(GameObject root, out MenuPanel panel)
    {
        var holder = (RectTransform)root.transform.Find("Main");
        panel = holder.GetComponent<MenuPanel>();
        for (int i = holder.childCount - 1; i >= 0; i--) Object.DestroyImmediate(holder.GetChild(i).gameObject);
        return holder;
    }

    // ------------------------------------------------------------------ zorluk ekranı

    static GameObject BuildDifficultyPrefab(ChallengeSettings challenge)
    {
        var root = new GameObject("DifficultyScreen", typeof(RectTransform));
        try
        {
            var rt = (RectTransform)root.transform;
            Stretch(rt, 0f);
            var group = root.AddComponent<CanvasGroup>();
            Image dim = root.AddComponent<Image>();
            dim.color = new Color(0.12f, 0.08f, 0.06f, 0.32f);              // arkadaki menü görünür, tıklanmaz

            RectTransform sheet = Paper("Sheet", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 760f));
            Hanko(sheet, new Vector2(-44f, -44f), 112f);
            Blossoms(sheet, new Vector2(0f, 1f), new Vector2(30f, -22f), 1f);

            // Başlık: torii + "Challenge Arena", alt satır ve fırça çizgisi.
            RectTransform header = Rect("Header", sheet, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 150f));
            var hl = header.gameObject.AddComponent<VerticalLayoutGroup>();
            hl.childAlignment = TextAnchor.UpperCenter; hl.spacing = 4f;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandHeight = false;
            RectTransform titleRow = Rect("TitleRow", header, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            titleRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 80f;
            var trl = titleRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            trl.childAlignment = TextAnchor.MiddleCenter; trl.spacing = 18f;
            trl.childControlWidth = true; trl.childControlHeight = true; trl.childForceExpandWidth = false;
            Image torii = Img("Torii", titleRow, skin.iconTorii, skin.vermilion);
            var tle = torii.gameObject.AddComponent<LayoutElement>(); tle.preferredWidth = 60f; tle.preferredHeight = 60f;
            TMP_Text title = Label("Title", titleRow, "Challenge Arena", 64f, skin.ink, true, TextAlignmentOptions.Center);
            title.characterSpacing = 1f;
            TMP_Text subtitle = Label("Subtitle", header, "Choose a difficulty", 26f, skin.inkSoft, false, TextAlignmentOptions.Center);
            subtitle.characterSpacing = 3f;
            subtitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
            Swoosh(header, 420f, 14f, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.35f), 18f);

            // Sol: zorluk butonları.
            RectTransform column = Rect("Difficulties", sheet, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -214f), new Vector2(560f, 396f));
            var cl = column.gameObject.AddComponent<VerticalLayoutGroup>();
            cl.spacing = 20f; cl.childControlWidth = true; cl.childControlHeight = true; cl.childForceExpandHeight = false;
            var buttons = new Object[4];
            var marks = new Object[4];
            InkButton firstButton = null;
            for (int i = 0; i < 4; i++)
            {
                var d = (ChallengeDifficulty)i;
                ChallengeDifficultyPreset p = challenge.Get(d);
                InkButton b = Button(column, p != null ? p.displayName : d.ToString(), skin.difficulty[i], skin.blossom, 78f, 36f,
                                     accent: skin.cordBow, accentSize: new Vector2(96f, 72f));
                b.name = d + "Button";
                // Kayıtlı zorluk işareti: küçük vermilyon etiket.
                Transform plate = b.transform.Find("Plate");
                TMP_Text mark = Label("Current", plate, "CURRENT", 15f, skin.vermilion, false, TextAlignmentOptions.MidlineRight);
                mark.characterSpacing = 5f;
                Place(mark.rectTransform, new Vector2(1f, 0.5f), new Vector2(-170f, 0f), new Vector2(130f, 30f));
                mark.gameObject.SetActive(i == (int)ChallengeDifficulty.Normal);
                buttons[i] = b; marks[i] = mark.gameObject;
                if (i == 1) firstButton = b;
            }

            // Sağ: istatistik kartı.
            RectTransform statsRt = Rect("Stats", sheet, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-96f, -206f), new Vector2(480f, 412f));
            Image statsImg = statsRt.gameObject.AddComponent<Image>();
            statsImg.sprite = skin.innerCard; statsImg.type = Image.Type.Sliced; statsImg.raycastTarget = false;
            var stats = statsRt.gameObject.AddComponent<CanvasGroup>();
            stats.interactable = false; stats.blocksRaycasts = false;
            var sl = statsRt.gameObject.AddComponent<VerticalLayoutGroup>();
            sl.padding = new RectOffset(48, 48, 34, 30); sl.spacing = 6f;
            sl.childControlWidth = true; sl.childControlHeight = true; sl.childForceExpandHeight = false;
            TMP_Text statName = Label("Name", statsRt, "Normal", 46f, skin.vermilion, true, TextAlignmentOptions.Center);
            statName.gameObject.AddComponent<LayoutElement>().preferredHeight = 58f;
            Swoosh(statsRt, 220f, 10f, new Color(skin.vermilion.r, skin.vermilion.g, skin.vermilion.b, 0.55f), 14f);
            TMP_Text time = StatRow(statsRt, "Time", skin.iconClock, skin.ink, out _);
            StatRow(statsRt, "Hearts", skin.blossom, Color.white, out RectTransform heartsValue, hearts: true);
            var hearts = new List<Object>();
            for (int i = 0; i < 6; i++)
            {
                Image h = Img("Heart", heartsValue, skin.blossom, Color.white);
                var hle = h.gameObject.AddComponent<LayoutElement>(); hle.preferredWidth = 32f; hle.preferredHeight = 32f;
                hearts.Add(h);
            }
            TMP_Text goal = StatRow(statsRt, "Goal", skin.iconCoin, Color.white, out _);
            TMP_Text wasabi = StatRow(statsRt, "Wasabi", null, Color.white, out _);
            TMP_Text desc = Label("Description", statsRt, "", 21f, skin.inkSoft, false, TextAlignmentOptions.Center);
            desc.enableWordWrapping = true;
            desc.fontStyle = FontStyles.Italic;
            var dle = desc.gameObject.AddComponent<LayoutElement>(); dle.preferredHeight = 74f; dle.flexibleHeight = 1f;

            // Alt: Back ve kısayol satırı.
            RectTransform backHolder = Rect("BackHolder", sheet, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f, 58f), new Vector2(240f, 66f));
            var bl = backHolder.gameObject.AddComponent<VerticalLayoutGroup>();
            bl.childControlWidth = true; bl.childControlHeight = true; bl.childForceExpandHeight = false;
            InkButton back = SecondaryButton(backHolder, "Back", skin.iconBack, 66f, 30f);
            TMP_Text footer = Label("Footer", sheet, "Enter  Start     ·     Esc  Back", 22f, skin.inkSoft, false, TextAlignmentOptions.Center);
            Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(120f, 92f), new Vector2(700f, 36f));
            footer.characterSpacing = 2f;

            var panel = root.AddComponent<MenuPanel>();
            Assign(panel, ("content", sheet), ("firstSelected", firstButton.gameObject));
            var view = root.AddComponent<DifficultyScreenView>();
            Assign(view, ("challenge", challenge), ("skin", skin), ("panel", panel), ("back", back), ("footer", footer),
                   ("stats", stats), ("statName", statName), ("statTime", time), ("statGoal", goal),
                   ("statWasabi", wasabi), ("statDescription", desc));
            AssignArray(view, "buttons", buttons);
            AssignArray(view, "currentMarks", marks);
            AssignArray(view, "hearts", hearts);

            group.alpha = 0f;
            root.SetActive(false);                       // MenuPanel ile aynı: kapalı kaydedilir, Show ile açılır
            HudSetupTool.EnsureFolder("Assets/Prefabs/Arena/UI");
            return PrefabUtility.SaveAsPrefabAsset(root, DifficultyPrefab);
        }
        finally { Object.DestroyImmediate(root); }
    }

    /// <summary>İkon, ad ve sağa yaslı değer: "[saat] Time ........ 3:20".</summary>
    static TMP_Text StatRow(Transform parent, string name, Sprite icon, Color iconColor, out RectTransform valueHolder, bool hearts = false)
    {
        RectTransform row = Rect(name + "Row", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 50f;
        var l = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        l.spacing = 14f; l.childAlignment = TextAnchor.MiddleLeft;
        l.childControlWidth = true; l.childControlHeight = true; l.childForceExpandWidth = false; l.childForceExpandHeight = false;

        RectTransform iconSlot = Rect("Icon", row, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        var ile = iconSlot.gameObject.AddComponent<LayoutElement>(); ile.preferredWidth = 36f; ile.preferredHeight = 36f;
        if (icon != null && !hearts)
        {
            Image img = Img("Glyph", iconSlot, icon, iconColor);
            Stretch(img.rectTransform, 0f);
        }
        TMP_Text label = Label("Label", row, name, 24f, skin.inkSoft, false, TextAlignmentOptions.MidlineLeft);
        var lle = label.gameObject.AddComponent<LayoutElement>(); lle.flexibleWidth = 1f; lle.preferredHeight = 40f;

        if (hearts)
        {
            valueHolder = Rect("Hearts", row, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var hl = valueHolder.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 2f; hl.childAlignment = TextAnchor.MiddleRight;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            var vle = valueHolder.gameObject.AddComponent<LayoutElement>(); vle.preferredHeight = 34f;
            return null;
        }
        valueHolder = null;
        TMP_Text value = Label("Value", row, "", 30f, skin.ink, false, TextAlignmentOptions.MidlineRight);
        value.fontStyle = FontStyles.Bold;
        var vl = value.gameObject.AddComponent<LayoutElement>(); vl.preferredWidth = 190f; vl.preferredHeight = 40f;
        return value;
    }
}
