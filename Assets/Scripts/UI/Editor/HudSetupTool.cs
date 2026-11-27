using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menü: Temari > Setup HUD
/// Oyun içi arayüzü kurar (sanat yönü: washi kâğıdı, mürekkep, sakura, vermilyon mühür; sıcak ve sakin).
/// 1. TextMeshPro'nun temel dosyaları yoksa içe aktarır (o zaman butonu bir kez daha çalıştırmak gerekir).
/// 2. Assets/Settings/UiTheme.asset'i oluşturur; kâğıt, mühür, sakura, ensō rozeti, fırça darbesi, çentik
///    görsellerini koddan üretir (Assets/Art/UI).
/// 3. Her malzemenin modelinden ikon çeker (Assets/Art/UI/Icons) ve Ingredient.icon'a bağlar.
/// 4. Fontlardan (Assets/Art/UI/Fonts) TMP font asset'leri üretir: başlıklar Shippori Mincho, rakamlar ve küçük
///    yazılar Zen Maru Gothic.
/// 5. Assets/Prefabs/UI/HUD.prefab'ı her çalıştırmada koddan yeniden kurar (aynı dosyanın üstüne; sahnedeki
///    bağlantı kopmaz). Görünümü değiştirmek için prefab'ı değil UiTheme'i ya da bu kodu düzenle.
/// 6. Assets/Prefabs/UI/GameMenus.prefab: pause, ayarlar ve hazır/kazanma/kaybetme ekranları (MenuBuilder).
/// 7. Açık sahneye HUD, menüler ve EventSystem ekler; geçici GameStateTextUI ile script'i silinmiş (kopuk)
///    bileşenleri temizler; sahneyi kaydetmeyi sorar.
/// </summary>
public static class HudSetupTool
{
    const string ThemePath = "Assets/Settings/UiTheme.asset";
    const string ArtFolder = "Assets/Art/UI";
    const string IconFolder = "Assets/Art/UI/Icons";
    const string PrefabFolder = "Assets/Prefabs/UI";
    const string HudPath = PrefabFolder + "/HUD.prefab";
    const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

    [MenuItem("Temari/Setup HUD")]
    public static void Setup()
    {
        if (!File.Exists(TmpSettingsPath))
        {
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            Debug.Log("TextMeshPro temel dosyaları içe aktarılıyor. Bitince Temari > Setup HUD'u bir kez daha çalıştır.");
            return;
        }

        EnsureFolder(ArtFolder); EnsureFolder(IconFolder); EnsureFolder(PrefabFolder);
        var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<UiTheme>();
            AssetDatabase.CreateAsset(theme, ThemePath);
        }
        UiArt.Generate(theme, ArtFolder);
        EditorUtility.SetDirty(theme);
        IngredientIcons.Generate(IconFolder);
        AssetDatabase.SaveAssets();

        theme.headingFont = FontPair(theme, "ShipporiMincho-Regular", "ShipporiMincho-Bold");
        theme.bodyFont = FontPair(theme, "ZenMaruGothic-Medium", "ZenMaruGothic-Bold");
        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();

        GameObject hud = HudBuilder.Build(theme, HudPath);
        GameObject menus = MenuBuilder.Build(theme, MenusPath);
        AddToScene(hud, menus);
        Selection.activeObject = theme;
        Debug.Log("HUD ve menüler kuruldu. Renkler, fontlar ve süreler: " + ThemePath, theme);
    }

    const string MenusPath = PrefabFolder + "/GameMenus.prefab";

    // ------------------------------------------------------------------ fontlar

    const string FontFolder = ArtFolder + "/Fonts";
    /// <summary>SDF payı: gölge ve kalınlaştırma için yer. Daha düşük paylı eski asset'ler yeniden üretilir.</summary>
    const int FontPadding = 12;
    const int SamplingSize = 90;

    /// <summary>Normal ve kalın ağırlıktan font asset'leri üretir, kalını normalin 700 ağırlığına bağlar.</summary>
    static TMP_FontAsset FontPair(UiTheme theme, string regularName, string boldName)
    {
        TMP_FontAsset regular = FontAsset(theme, regularName);
        TMP_FontAsset bold = FontAsset(theme, boldName);
        if (regular == null) return null;
        if (bold != null) regular.fontWeightTable[7].regularTypeface = bold;     // 700 = Bold
        EditorUtility.SetDirty(regular);
        return regular;
    }

    static TMP_FontAsset FontAsset(UiTheme theme, string name)
    {
        string assetPath = $"{FontFolder}/{name} SDF.asset";
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (asset != null && asset.atlasPadding < FontPadding)
        {
            AssetDatabase.DeleteAsset(assetPath);                               // eski, dar paylı asset
            asset = null;
        }
        if (asset == null)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}/{name}.ttf");
            if (font == null) { Debug.LogWarning($"Font bulunamadı: {FontFolder}/{name}.ttf (varsayılan font kullanılır)."); return null; }
            asset = TMP_FontAsset.CreateFontAsset(font, SamplingSize, FontPadding, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                                                  1024, 1024, AtlasPopulationMode.Dynamic);
            asset.name = name + " SDF";
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.material.name = name + " Material";
            asset.atlasTextures[0].name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            if (TMP_Settings.defaultFontAsset != null)
                asset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
        }
        StyleMaterial(theme, asset.material);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    /// <summary>Hafif kalınlaştırma ve yumuşak mürekkep gölgesi: ince çizgiler açık zeminde kaybolmasın.</summary>
    static void StyleMaterial(UiTheme theme, Material m)
    {
        if (m.HasProperty(ShaderUtilities.ID_FaceDilate)) m.SetFloat(ShaderUtilities.ID_FaceDilate, theme.textDilate);
        if (theme.textShadow <= 0f) { m.DisableKeyword(ShaderUtilities.Keyword_Underlay); return; }
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(theme.ink.r, theme.ink.g, theme.ink.b, theme.textShadow));
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.4f);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.4f);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.35f);
        m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0f);
        EditorUtility.SetDirty(m);
    }

    // ------------------------------------------------------------------ sahne

    static void AddToScene(GameObject hudPrefab, GameObject menusPrefab)
    {
        Scene scene = SceneManager.GetActiveScene();
        // HUD ve oyun menüleri yalnızca level sahnelerine aittir (ana menü sahnesinde GameManager yoktur).
        if (Object.FindObjectOfType<GameManager>(true) == null)
        {
            Debug.LogWarning($"Setup HUD: '{scene.name}' bir level sahnesi değil (GameManager yok). Prefab'lar güncellendi, " +
                             "sahneye bir şey eklenmedi. Level sahnesini açıp tekrar çalıştırın.");
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("Setup HUD", $"'{scene.name}' bir level sahnesi değil. HUD prefab'ları güncellendi ama sahneye eklenmedi.\n\nLevel sahnesini açıp tekrar çalıştırın.", "Tamam");
            return;
        }
        if (Object.FindObjectOfType<OrderSlipView>(true) == null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            Undo.RegisterCreatedObjectUndo(instance, "Setup HUD");
        }
        if (Object.FindObjectOfType<PauseMenuView>(true) == null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(menusPrefab, scene);
            Undo.RegisterCreatedObjectUndo(instance, "Setup HUD");
        }
        // Menü butonları için EventSystem (proje eski Input Manager'ı kullanıyor).
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>(true) == null)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                                    typeof(UnityEngine.EventSystems.StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Setup HUD");
        }
        // Geçici yazı ekranının yerini menüler aldı. Adıyla aranır: script silindikten sonra da derlenir.
        foreach (MonoBehaviour b in Object.FindObjectsOfType<MonoBehaviour>(true))
            if (b != null && b.GetType().Name == "GameStateTextUI") Undo.DestroyObjectImmediate(b);
        // Script'i silinmiş bileşenler (ör. geçici TemariDebugHUD) "Missing Script" uyarısı verir: temizlenir.
        int removed = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                {
                    Undo.RegisterCompleteObjectUndo(t.gameObject, "Setup HUD");
                    removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                }
        if (removed > 0) Debug.Log($"Script'i silinmiş {removed} bileşen sahneden temizlendi.");
        EditorSceneManager.MarkSceneDirty(scene);

        // HUD sahneye eklendi ama sahne dosyası kaydedilmedikçe kalıcı değil: unutulmasın diye sorulur.
        if (!Application.isBatchMode &&
            EditorUtility.DisplayDialog("Setup HUD", "HUD ve menüler sahneye eklendi. Sahne şimdi kaydedilsin mi?", "Kaydet", "Sonra"))
            EditorSceneManager.SaveScene(scene);
    }

    public static void EnsureFolder(string path)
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

/// <summary>Arayüz görsellerini koddan üretir: el yapımı hissi için kenarlar ve dokular gürültüyle bozulur.</summary>
static class UiArt
{
    public static void Generate(UiTheme t, string folder)
    {
        t.paperPanel = Save(folder, "UI_Paper", 256, 256, (x, y) => Paper(t, x, y, 256, 256), border: 28);
        t.seal = Save(folder, "UI_Seal", 256, 256, Seal);
        t.petalFull = Save(folder, "UI_SakuraFull", 128, 128, (x, y) => Sakura(t, x, y, true));
        t.petalEmpty = Save(folder, "UI_SakuraEmpty", 128, 128, (x, y) => Sakura(t, x, y, false));
        t.badge = Save(folder, "UI_EnsoBadge", 256, 256, (x, y) => Enso(t, x, y));
        t.brushStroke = Save(folder, "UI_BrushStroke", 512, 48, Brush);
        t.tick = Save(folder, "UI_Tick", 64, 64, Tick);
        t.softCircle = Save(folder, "UI_SoftCircle", 64, 64, (x, y) =>
            new Color(1f, 1f, 1f, Smooth(30f, 27f, Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)))));
    }

    // ------------------------------------------------------------------ desenler

    static Color Paper(UiTheme t, int x, int y, int w, int h)
    {
        float edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(w - 1 - x, h - 1 - y));
        float along = (x < 12 || x > w - 13) ? y : x;                       // yırtık kenar: kenar boyunca gürültü
        float deckle = 4f + Fbm(along * 0.09f, edge < 16 ? 3.1f : 7.7f, 2) * 7f;
        float alpha = Smooth(deckle, deckle + 2.5f, edge);
        float tone = 0.95f + 0.07f * Fbm(x * 0.025f, y * 0.025f, 4);       // bulutlu washi
        float fibre = Fbm(x * 0.6f, y * 0.035f, 2);                           // uzun lifler
        tone -= Mathf.Max(0f, fibre - 0.62f) * 0.25f;
        tone *= Mathf.Lerp(0.9f, 1f, Smooth(0f, 34f, edge));                  // kenarlar hafif koyu
        Color c = t.paper * tone; c.a = alpha;
        return c;
    }

    static Color Seal(int x, int y)
    {
        Vector2 p = new Vector2(x - 127.5f, y - 127.5f);
        float rough = (Fbm(x * 0.07f, y * 0.07f, 3) - 0.5f) * 5f;
        float sd = RoundedBox(p, new Vector2(112f, 112f), 30f) + rough;
        float frame = Smooth(1.5f, -1.5f, sd) * Smooth(-17f, -14f, sd);      // kalın dış çerçeve
        float inner = Smooth(-21f, -23f, sd) * Smooth(-27f, -25f, sd);        // ince iç çizgi
        float ink = Mathf.Max(frame, inner);
        ink *= Smooth(0.22f, 0.32f, Fbm(x * 0.12f, y * 0.12f, 3));           // aşınmış mürekkep
        return new Color(1f, 1f, 1f, ink);                                    // rengi Image verir (vermilyon)
    }

    static Color Sakura(UiTheme t, int x, int y, bool full)
    {
        float mask = SakuraMask(x, y);
        float eroded = Mathf.Min(Mathf.Min(SakuraMask(x - 3, y), SakuraMask(x + 3, y)),
                                 Mathf.Min(SakuraMask(x, y - 3), SakuraMask(x, y + 3)));
        float outline = Mathf.Clamp01(mask - eroded);
        float r = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f));
        if (!full) return new Color(1f, 1f, 1f, Mathf.Max(outline, mask * 0.12f));
        Color fill = Color.Lerp(Color.Lerp(t.sakura, Color.white, 0.35f), t.sakura, Smooth(6f, 40f, r));
        fill = Color.Lerp(fill, t.wood, Smooth(9f, 6f, r));                   // çiçeğin göbeği
        Color c = Color.Lerp(fill, t.ink, outline * 0.85f);
        c.a = mask;
        return c;
    }

    static float SakuraMask(int x, int y)
    {
        Vector2 p = new Vector2(x - 63.5f, y - 63.5f);
        float best = 0f;
        for (int k = 0; k < 5; k++)
        {
            float a = (k * 72f + 90f) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 local = new Vector2(Vector2.Dot(p, dir) - 30f, Vector2.Dot(p, new Vector2(-dir.y, dir.x)));
            float e = (local.x * local.x) / (29f * 29f) + (local.y * local.y) / (17f * 17f);
            float petal = Smooth(1.08f, 0.92f, e);
            Vector2 notch = p - dir * 59f;                                    // uçtaki çentik
            petal *= Smooth(5f, 8f, notch.magnitude);
            best = Mathf.Max(best, petal);
        }
        return best;
    }

    static Color Enso(UiTheme t, int x, int y)
    {
        Vector2 p = new Vector2(x - 127.5f, y - 127.5f);
        float r = p.magnitude;
        float disc = Smooth(119f, 116f, r);
        Color paper = t.paper * (0.96f + 0.06f * Fbm(x * 0.03f, y * 0.03f, 3));
        // Ensō: fırçayla tek hamlede çizilmiş, ucu açık çember. Kalınlık açıyla değişir, uçlar incelir.
        float angle = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg + 360f - 70f, 360f);
        float stroke = Mathf.Clamp01(angle / 300f);
        float taper = Smooth(0f, 0.08f, stroke) * Smooth(1f, 0.7f, stroke);
        float thick = (4f + 7f * taper) * (0.85f + 0.3f * Fbm(angle * 0.05f, 1.7f, 2));
        float ring = angle < 318f ? Smooth(thick, thick - 1.5f, Mathf.Abs(r - 104f)) : 0f;
        ring *= Smooth(0.18f, 0.3f, Fbm(x * 0.15f, y * 0.15f, 2)) * 0.6f + 0.4f;  // kuru fırça
        Color c = Color.Lerp(paper, t.ink, ring);
        c.a = Mathf.Max(disc, ring);
        return c;
    }

    static Color Brush(int x, int y)
    {
        float u = x / 511f;
        float half = 19f * Smooth(0f, 0.07f, u) * Smooth(1f, 0.9f, u) * (0.85f + 0.2f * Fbm(x * 0.02f, 4.2f, 2));
        float a = Smooth(half, half - 2f, Mathf.Abs(y - 23.5f));
        a *= 0.55f + 0.45f * Smooth(0.25f, 0.4f, Fbm(x * 0.015f, y * 0.7f, 3));   // kıl izleri
        return new Color(1f, 1f, 1f, a);
    }

    static Color Tick(int x, int y)
    {
        Vector2 p = new Vector2(x, y);
        float d = Mathf.Min(Segment(p, new Vector2(10, 34), new Vector2(25, 18)), Segment(p, new Vector2(25, 18), new Vector2(55, 52)));
        float along = Mathf.InverseLerp(10f, 55f, x);
        float width = Mathf.Lerp(6.5f, 3f, along);                            // fırça incelerek biter
        return new Color(1f, 1f, 1f, Smooth(width, width - 1.5f, d));
    }

    // ------------------------------------------------------------------ yardımcılar

    static Sprite Save(string folder, string name, int w, int h, System.Func<int, int, Color> pixel, int border = 0)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var colors = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                colors[y * w + x] = pixel(x, y);
        tex.SetPixels(colors);
        string path = $"{folder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.spriteBorder = new Vector4(border, border, border, border);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static float Smooth(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    static float RoundedBox(Vector2 p, Vector2 half, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + new Vector2(r, r);
        return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
    }

    static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    static float Fbm(float x, float y, int octaves)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Mathf.PerlinNoise(x + i * 17.3f, y + i * 31.7f) * amp;
            norm += amp; amp *= 0.5f; x *= 2f; y *= 2f;
        }
        return sum / norm;
    }
}

/// <summary>Malzeme ikonlarını oyundaki modellerden çeker: sıcak ışık, saydam arka plan, ince mürekkep kontur.</summary>
static class IngredientIcons
{
    const int Size = 256;

    public static void Generate(string folder)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Pickups" }))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            var pickup = prefab.GetComponent<IngredientPickup>();
            if (pickup == null || pickup.Ingredient == null) continue;
            Texture2D tex = Render(prefab);
            if (tex == null) continue;
            string path = $"{folder}/Icon_{pickup.Ingredient.name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            pickup.Ingredient.icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            EditorUtility.SetDirty(pickup.Ingredient);
        }
    }

    static Texture2D Render(GameObject prefab)
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        RenderTexture rt = null;
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 25f, 0f));
            // Saydam parçalar (malzemeyi saran baloncuk gibi) ikonda çizilmez ve çerçeveye katılmaz.
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterials.All(m => m == null || m.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.AlphaTest + 50))
                    r.enabled = false;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            if (renderers.Length == 0) return null;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);

            AddLight(scene, new Color(1f, 0.9f, 0.76f), 1.25f, new Vector3(40f, -35f, 0f));   // sıcak ana ışık
            AddLight(scene, new Color(0.62f, 0.7f, 0.85f), 0.45f, new Vector3(20f, 150f, 0f)); // serin dolgu

            var camGo = new GameObject("Icon Camera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.scene = scene;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.fieldOfView = 22f;
            float radius = b.extents.magnitude;
            Vector3 dir = Quaternion.Euler(28f, -20f, 0f) * Vector3.back;
            cam.transform.position = b.center - dir * (radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f);
            cam.transform.LookAt(b.center);
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;

            rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            AddInkOutline(tex);
            return tex;
        }
        finally
        {
            if (rt != null) Object.DestroyImmediate(rt);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void AddLight(Scene scene, Color color, float intensity, Vector3 euler)
    {
        var go = new GameObject("Light");
        SceneManager.MoveGameObjectToScene(go, scene);
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        go.transform.rotation = Quaternion.Euler(euler);
    }

    /// <summary>Modelin çevresine ince, koyu kahve bir kontur: el çizimi illüstrasyon hissi.</summary>
    static void AddInkOutline(Texture2D tex)
    {
        Color[] src = tex.GetPixels();
        var dst = (Color[])src.Clone();
        var ink = new Color(0.17f, 0.14f, 0.12f);
        const int r = 3;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float a = src[y * Size + x].a;
                if (a >= 0.99f) continue;
                float near = 0f;
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= Size || ny >= Size || dx * dx + dy * dy > r * r) continue;
                        near = Mathf.Max(near, src[ny * Size + nx].a);
                    }
                Color c = src[y * Size + x];
                float outline = near * (1f - a);
                dst[y * Size + x] = new Color(Mathf.Lerp(c.r, ink.r, outline), Mathf.Lerp(c.g, ink.g, outline),
                                              Mathf.Lerp(c.b, ink.b, outline), Mathf.Max(a, near * 0.9f));
            }
        tex.SetPixels(dst);
        tex.Apply();
    }
}

/// <summary>HUD prefab'ını kurar: sipariş fişi (sol üst), süre (üst orta), kalpler (sağ üst), boost/dash (alt orta).</summary>
static class HudBuilder
{
    internal static UiTheme theme;

    public static GameObject Build(UiTheme t, string path)
    {
        theme = t;
        var root = new GameObject("HUD", typeof(RectTransform));
        try
        {
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BuildOrderSlip(root.transform);
            BuildTimer(root.transform);
            BuildHearts(root.transform);
            BuildAbilities(root.transform);
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static void BuildOrderSlip(Transform parent)
    {
        RectTransform slip = Rect("OrderSlip", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -32f), new Vector2(380f, 0f));
        Image paper = slip.gameObject.AddComponent<Image>();
        paper.sprite = theme.paperPanel; paper.type = Image.Type.Sliced;
        var shadow = slip.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.1f, 0.06f, 0.03f, 0.3f); shadow.effectDistance = new Vector2(4f, -5f);
        var layout = slip.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(30, 30, 24, 30); layout.spacing = 4f;
        layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false;
        slip.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Text("Title", slip, "ORDER", 18, theme.inkFaded, FontStyles.Bold, TextAlignmentOptions.Left).characterSpacing = 14f;
        TMP_Text dish = Text("DishName", slip, "Dish", 34, theme.ink, FontStyles.Normal, TextAlignmentOptions.Left);
        RectTransform divider = Rect("Divider", slip, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Image line = divider.gameObject.AddComponent<Image>(); line.sprite = theme.brushStroke; line.color = new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.55f);
        divider.gameObject.AddComponent<LayoutElement>().preferredHeight = 10f;

        RectTransform rows = Rect("Rows", slip, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        var rowsLayout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
        rowsLayout.spacing = 2f; rowsLayout.childControlWidth = true; rowsLayout.childControlHeight = true; rowsLayout.childForceExpandHeight = false;
        OrderRowView row = BuildRow(rows);

        // Hanko: düzenden bağımsız, fişin sağ üst köşesine kâğıdın kenarından taşarak vurulur (satırları kapatmaz).
        RectTransform seal = Rect("Hanko", slip, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(14f, -52f), new Vector2(128f, 128f));
        seal.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        CanvasGroup sealGroup = seal.gameObject.AddComponent<CanvasGroup>();
        Image sealImage = seal.gameObject.AddComponent<Image>(); sealImage.sprite = theme.seal; sealImage.color = theme.vermilion;
        TMP_Text sealText = Text("Text", seal, "ORDER\nREADY", 21, theme.vermilion, FontStyles.Bold, TextAlignmentOptions.Center);
        sealText.lineSpacing = -12f;
        sealText.enableAutoSizing = true; sealText.fontSizeMin = 12f; sealText.fontSizeMax = 21f;   // çerçeveden taşmaz
        Stretch(sealText.rectTransform, 22f);

        var view = slip.gameObject.AddComponent<OrderSlipView>();
        Assign(view, ("theme", theme), ("dishName", dish), ("rows", rows), ("rowTemplate", row), ("sealRoot", seal), ("sealGroup", sealGroup));
    }

    static OrderRowView BuildRow(Transform parent)
    {
        RectTransform row = Rect("RowTemplate", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 14f; layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = false;
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;

        RectTransform iconRect = Rect("Icon", row, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Image icon = iconRect.gameObject.AddComponent<Image>(); icon.preserveAspect = true; icon.sprite = theme.softCircle;
        var iconSize = iconRect.gameObject.AddComponent<LayoutElement>(); iconSize.preferredWidth = 52f; iconSize.preferredHeight = 52f;
        TMP_Text label = Text("Label", row, "Ingredient", 25, theme.ink, FontStyles.Normal, TextAlignmentOptions.Left, body: true);
        label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        TMP_Text count = Text("Count", row, "0/1", 22, theme.inkFaded, FontStyles.Bold, TextAlignmentOptions.Right, body: true);
        count.gameObject.AddComponent<LayoutElement>().preferredWidth = 48f;

        // Çentik satırın sonunda; yeri her zaman ayrılır, yalnızca tamamlanınca görünür (satırlar kaymaz).
        RectTransform tickRect = Rect("Tick", row, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Image tick = tickRect.gameObject.AddComponent<Image>(); tick.sprite = theme.tick; tick.color = theme.ink; tick.preserveAspect = true;
        var tickSize = tickRect.gameObject.AddComponent<LayoutElement>(); tickSize.preferredWidth = 30f; tickSize.preferredHeight = 30f;

        var view = row.gameObject.AddComponent<OrderRowView>();
        Assign(view, ("icon", icon), ("label", label), ("count", count), ("tick", tick));
        return view;
    }

    static void BuildTimer(Transform parent)
    {
        RectTransform timer = Rect("Timer", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(150f, 150f));
        Image badge = timer.gameObject.AddComponent<Image>(); badge.sprite = theme.badge;
        TMP_Text label = Text("Time", timer, "1:00", 40, theme.ink, FontStyles.Bold, TextAlignmentOptions.Center, body: true);
        Stretch(label.rectTransform, 0f);
        Assign(timer.gameObject.AddComponent<TimerView>(), ("theme", theme), ("label", label));
    }

    static void BuildHearts(Transform parent)
    {
        RectTransform hearts = Rect("Hearts", parent, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -40f), new Vector2(0f, 60f));
        var layout = hearts.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 4f; layout.childAlignment = TextAnchor.MiddleRight;
        layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = false;
        hearts.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        RectTransform flower = Rect("FlowerTemplate", hearts, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Image image = flower.gameObject.AddComponent<Image>(); image.sprite = theme.petalFull; image.preserveAspect = true;
        var size = flower.gameObject.AddComponent<LayoutElement>(); size.preferredWidth = 58f; size.preferredHeight = 58f;
        Assign(hearts.gameObject.AddComponent<HeartsView>(), ("theme", theme), ("flowerTemplate", image));
    }

    static void BuildAbilities(Transform parent)
    {
        // Sağ alt köşe: dash rozeti en sağda, boost fırça darbesi onun solunda (köşeden 40 px içeride).
        RectTransform root = Rect("Abilities", parent, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 36f), new Vector2(440f, 80f));

        RectTransform stamina = Rect("Boost", root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-88f, 0f), new Vector2(330f, 36f));
        CanvasGroup group = stamina.gameObject.AddComponent<CanvasGroup>();
        // Kâğıt renginde fırça darbesi zemin: ahşap ya da gökyüzü, her arka planda okunur.
        Image back = stamina.gameObject.AddComponent<Image>(); back.sprite = theme.brushStroke; back.color = new Color(theme.paper.r, theme.paper.g, theme.paper.b, 0.92f);
        var backShadow = stamina.gameObject.AddComponent<Shadow>(); backShadow.effectColor = new Color(0.1f, 0.06f, 0.03f, 0.35f); backShadow.effectDistance = new Vector2(2f, -3f);
        RectTransform fillRect = Rect("Fill", stamina, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(fillRect, 0f);
        Image fill = fillRect.gameObject.AddComponent<Image>(); fill.sprite = theme.brushStroke; fill.color = theme.moss;
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Right;                    // rozetin yanından sola doğru dolar

        // Dash: süre rozetinin küçüğü (kâğıt ve ensō); içi dolan daire hazır olunca yosun yeşili.
        RectTransform dash = Rect("Dash", root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(72f, 72f));
        Image dashBack = dash.gameObject.AddComponent<Image>(); dashBack.sprite = theme.badge;
        RectTransform dashFillRect = Rect("Fill", dash, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
        Image dashFill = dashFillRect.gameObject.AddComponent<Image>(); dashFill.sprite = theme.softCircle; dashFill.color = theme.moss;
        dashFill.type = Image.Type.Filled; dashFill.fillMethod = Image.FillMethod.Radial360; dashFill.fillOrigin = 2; dashFill.fillClockwise = true;

        // Pirinç topakları: dash rozetinin üstünde, sağa yaslı. Şablon bir topak; hak sayısı kadar oyunda kopyalanır.
        // Koyu mürekkep zemin üstünde krem topak: ahşapta da gökyüzünde de okunur.
        RectTransform pip = Rect("RicePip", root, new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(-8f, 10f), new Vector2(26f, 26f));
        Image pipBack = pip.gameObject.AddComponent<Image>(); pipBack.sprite = theme.softCircle;
        pipBack.color = new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.55f);
        var pipShadow = pip.gameObject.AddComponent<Shadow>(); pipShadow.effectColor = new Color(0.1f, 0.06f, 0.03f, 0.35f); pipShadow.effectDistance = new Vector2(1f, -2f);
        RectTransform pipFillRect = Rect("Fill", pip, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f));
        Image pipFill = pipFillRect.gameObject.AddComponent<Image>(); pipFill.sprite = theme.softCircle; pipFill.color = theme.paper;
        pipFill.type = Image.Type.Filled; pipFill.fillMethod = Image.FillMethod.Radial360; pipFill.fillOrigin = 2; pipFill.fillClockwise = true;

        Assign(root.gameObject.AddComponent<AbilityView>(), ("theme", theme), ("staminaFill", fill), ("staminaGroup", group),
               ("dashFill", dashFill), ("dashBackground", dashBack), ("ricePipTemplate", pipBack));
    }

    // ------------------------------------------------------------------ yardımcılar

    internal static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    internal static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    internal static TMP_Text Text(string name, Transform parent, string text, float size, Color color, FontStyles style, TextAlignmentOptions align, bool body = false)
    {
        RectTransform rt = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = body ? theme.bodyFont : theme.headingFont;      // başlık: Mincho, rakam ve küçük yazı: Zen Maru
        if (font != null) tmp.font = font;
        tmp.text = text; tmp.fontSize = size; tmp.color = color; tmp.fontStyle = style; tmp.alignment = align;
        tmp.enableWordWrapping = false; tmp.raycastTarget = false;
        return tmp;
    }

    internal static void Assign(Object component, params (string field, Object value)[] values)
    {
        var so = new SerializedObject(component);
        foreach (var (field, value) in values)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"{component.GetType().Name}: '{field}' alanı yok."); continue; }
            p.objectReferenceValue = value;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
