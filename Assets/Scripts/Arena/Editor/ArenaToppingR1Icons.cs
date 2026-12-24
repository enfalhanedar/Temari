using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SE417 Challenge: HUD puan bildirimi için 15 küçük malzeme ikonu (saydam PNG, 128×128), R1 A varyantlarından otomatik üretilir.
/// Hepsi aynı ışık, aynı kamera açısı ve aynı çerçeveleme kuralıyla (sınır küresi karenin sabit oranını doldurur) çizilir;
/// 4× büyük çizilip ön çarpımlı alfa ile küçültülür (kenarda koyu hale yok). R1 geometrisi ve materyalleri değişmez.
/// İkonlar Art/Arena/Toppings/Icons altına yazılır ve ChallengeIngredientScores'ta boş ikon alanlarına atanır.
/// Var olan PNG'nin üzerine yalnız Run(force: true) yazar.
/// </summary>
public static class ArenaToppingR1Icons
{
    const string SetPath = "Assets/Settings/Arena/ToppingR1_Set.asset";
    const string ScoresPath = "Assets/Settings/Arena/ChallengeIngredientScores.asset";
    const string IconFolder = "Assets/Art/Arena/Toppings/Icons";
    const int Size = 128;
    const int Supersample = 4;
    const float Fill = 0.86f;          // çizimde sınır küresi çapı / kare kenarı (kırpmadan önce)
    const float Content = 0.9f;        // son ikonda görünen silüetin uzun kenarı / ikon kenarı (her ikonda aynı çerçeve)
    const float Elevation = 38f;       // kamera yüksekliği (derece)
    const float Azimuth = 0f;
    const float Fov = 18f;

    public static string IconPath(string key) => $"{IconFolder}/Icon_R1_{key}.png";

    [MenuItem("Temari/SE417/Toppings/Render R1 Ingredient Icons")]
    static void Menu() => Debug.Log(Run(false));

    public static string Run(bool force)
    {
        var set = AssetDatabase.LoadAssetAtPath<ToppingR1Set>(SetPath);
        if (set == null) return "R1 icons: ToppingR1_Set yok.";
        EnsureFolder(IconFolder);
        var log = new StringBuilder("R1 icons:\n");
        var pru = new PreviewRenderUtility();
        int big = Size * Supersample;
        var read = new Texture2D(big, big, TextureFormat.RGBA32, false, false);
        try
        {
            Camera cam = pru.camera;
            cam.fieldOfView = Fov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.allowHDR = false;
            cam.allowMSAA = false;
            pru.lights[0].type = LightType.Directional;
            pru.lights[0].color = new Color(1f, 0.96f, 0.9f);
            pru.lights[0].intensity = 1.15f;
            pru.lights[0].transform.rotation = Quaternion.Euler(42f, -38f, 0f);
            pru.lights[1].type = LightType.Directional;
            pru.lights[1].color = new Color(0.85f, 0.9f, 1f);
            pru.lights[1].intensity = 0.55f;
            pru.lights[1].transform.rotation = Quaternion.Euler(18f, 150f, 0f);
            pru.ambientColor = new Color(0.42f, 0.42f, 0.45f);

            foreach (ToppingR1Entry e in set.entries)
            {
                if (e == null || e.variants == null || e.variants.Length == 0 || e.variants[0] == null) continue;
                string path = IconPath(e.key);
                if (!force && File.Exists(path)) { log.AppendLine($"- {e.key}: zaten var"); continue; }

                GameObject go = pru.InstantiatePrefabInScene(e.variants[0]);
                go.transform.position = Vector3.zero;
                go.transform.rotation = Quaternion.identity;
                Bounds b = RendererBounds(go);
                float radius = b.extents.magnitude;
                float dist = radius / Mathf.Sin(Mathf.Deg2Rad * Fov * 0.5f * Fill);
                Quaternion view = Quaternion.Euler(Elevation, Azimuth + 180f, 0f);
                cam.transform.position = b.center - view * Vector3.forward * dist;
                cam.transform.rotation = view;
                cam.nearClipPlane = Mathf.Max(0.01f, dist - radius * 2f);
                cam.farClipPlane = dist + radius * 2f;

                // Önizleme kendi hedef dokusunu kurar (ekran ölçeğine göre); okunan kare big×big'e kırpılır.
                pru.BeginStaticPreview(new Rect(0, 0, big / EditorGUIUtility.pixelsPerPoint, big / EditorGUIUtility.pixelsPerPoint));
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.allowHDR = false;
                pru.Render(true, false);
                RenderTexture rt = cam.targetTexture;
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                int w = Mathf.Min(big, rt.width), h = Mathf.Min(big, rt.height);
                if (w != big || h != big) { read.Reinitialize(w, h); }
                read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                read.Apply(false);
                RenderTexture.active = prev;
                Object.DestroyImmediate(pru.EndStaticPreview());
                Object.DestroyImmediate(go);
                if (w != big || h != big) { log.AppendLine($"- {e.key}: önizleme dokusu {w}×{h}, atlandı"); read.Reinitialize(big, big); continue; }

                Texture2D icon = CropAndResample(read, Size, Content);
                File.WriteAllBytes(path, icon.EncodeToPNG());
                Object.DestroyImmediate(icon);
                log.AppendLine($"- {e.key}: {path}");
            }
        }
        catch
        {
            // Önizleme çizimi yarıda kalırsa editörün ışık ayarları önizlemeye bağlı kalmasın (yoksa editör RenderSettings'i kaybeder).
            Unsupported.RestoreOverrideLightingSettings();
            throw;
        }
        finally
        {
            pru.Cleanup();
            Object.DestroyImmediate(read);
        }

        AssetDatabase.Refresh();
        foreach (ToppingR1Entry e in set.entries) if (e != null) ConfigureImporter(IconPath(e.key));
        log.Append(AssignToScores(set));
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    /// <summary>
    /// Görünen silüete göre çerçeveleme: alfa sınır kutusunun uzun kenarı ikonun Content oranını doldurur, silüet ortalanır.
    /// Örnekleme ön çarpımlı alfayla ve hedef piksel başına 4×4 alt örnekle yapılır (saydam kenarda koyu hale yok).
    /// </summary>
    static Texture2D CropAndResample(Texture2D src, int size, float content)
    {
        int sw = src.width, sh = src.height;
        Color32[] s = src.GetPixels32();
        int minX = sw, minY = sh, maxX = -1, maxY = -1;
        for (int y = 0; y < sh; y++)
            for (int x = 0; x < sw; x++)
                if (s[y * sw + x].a > 8) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; }
        if (maxX < 0) return Downsample(src, sw / size);
        float side = Mathf.Max(maxX - minX + 1, maxY - minY + 1) / content;
        float cx = (minX + maxX + 1) * 0.5f, cy = (minY + maxY + 1) * 0.5f;
        float x0 = cx - side * 0.5f, y0 = cy - side * 0.5f, step = side / size;
        const int taps = 4;
        var outPx = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = 0, g = 0, b = 0, a = 0;
                for (int j = 0; j < taps; j++)
                    for (int i = 0; i < taps; i++)
                    {
                        float fx = x0 + (x + (i + 0.5f) / taps) * step - 0.5f, fy = y0 + (y + (j + 0.5f) / taps) * step - 0.5f;
                        Color c = Bilinear(s, sw, sh, fx, fy);
                        r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a;
                    }
                float n = taps * taps;
                outPx[y * size + x] = a > 1e-4f
                    ? (Color32)new Color(r / a, g / a, b / a, a / n)
                    : new Color32(0, 0, 0, 0);
            }
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.SetPixels32(outPx);
        t.Apply(false);
        return t;
    }

    /// <summary>Ön çarpımlı bilinear örnek (dışarısı saydam). Dönen renk ön çarpımsız; alfa ayrı.</summary>
    static Color Bilinear(Color32[] s, int w, int h, float fx, float fy)
    {
        int x = Mathf.FloorToInt(fx), y = Mathf.FloorToInt(fy);
        float tx = fx - x, ty = fy - y;
        float r = 0, g = 0, b = 0, a = 0;
        for (int j = 0; j < 2; j++)
            for (int i = 0; i < 2; i++)
            {
                int px = x + i, py = y + j;
                if (px < 0 || py < 0 || px >= w || py >= h) continue;
                float wgt = (i == 0 ? 1f - tx : tx) * (j == 0 ? 1f - ty : ty);
                Color32 c = s[py * w + px];
                float ca = c.a / 255f * wgt;
                r += c.r / 255f * ca; g += c.g / 255f * ca; b += c.b / 255f * ca; a += ca;
            }
        return a > 1e-6f ? new Color(r / a, g / a, b / a, a) : new Color(0, 0, 0, 0);
    }

    /// <summary>Ön çarpımlı alfa ile kutu süzgeci: saydam (siyah) arka plan kenarlara koyu hale bırakmaz.</summary>
    static Texture2D Downsample(Texture2D src, int k)
    {
        int w = src.width / k, h = src.height / k;
        Color32[] s = src.GetPixels32();
        var outPx = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float r = 0, g = 0, bl = 0, a = 0;
                for (int j = 0; j < k; j++)
                    for (int i = 0; i < k; i++)
                    {
                        Color32 c = s[(y * k + j) * src.width + x * k + i];
                        float ca = c.a / 255f;
                        r += c.r * ca; g += c.g * ca; bl += c.b * ca; a += ca;
                    }
                float n = k * k;
                byte A = (byte)Mathf.Clamp(Mathf.RoundToInt(a / n * 255f), 0, 255);
                outPx[y * w + x] = a > 1e-4f
                    ? new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(r / a), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(g / a), 0, 255),
                                  (byte)Mathf.Clamp(Mathf.RoundToInt(bl / a), 0, 255), A)
                    : new Color32(0, 0, 0, 0);
            }
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.SetPixels32(outPx);
        t.Apply(false);
        return t;
    }

    static Bounds RendererBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void ConfigureImporter(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        bool dirty = imp.textureType != TextureImporterType.Sprite || !imp.alphaIsTransparency || !imp.mipmapEnabled
                     || imp.textureCompression != TextureImporterCompression.Uncompressed;
        if (!dirty) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = true;
        imp.filterMode = FilterMode.Trilinear;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = Size;
        imp.SaveAndReimport();
    }

    static string AssignToScores(ToppingR1Set set)
    {
        var scores = AssetDatabase.LoadAssetAtPath<ChallengeIngredientScores>(ScoresPath);
        if (scores == null) return "ChallengeIngredientScores yok; ikonlar atanmadı.\n";
        int assigned = 0;
        foreach (ChallengeIngredientScores.Entry entry in scores.ingredients)
        {
            if (entry == null || entry.ingredient == null || entry.icon != null) continue;
            ToppingR1Entry r1 = set.Find(entry.ingredient);
            if (r1 == null) continue;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath(r1.key));
            if (sprite == null) continue;
            entry.icon = sprite;
            assigned++;
        }
        if (assigned > 0) { EditorUtility.SetDirty(scores); AssetDatabase.SaveAssetIfDirty(scores); }
        return $"ikon atandı: {assigned}\n";
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
