using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menü: Temari > Setup Terrain (level sahnesi açıkken; ana menüde çalıştırılırsa Level 1'in terrain'ini paylaşır)
/// Ahşap platform ve rampaların dışındaki zemini (ağaçların olduğu alanlar) doğal bir Unity Terrain ile kaplar.
/// - Katmanlar: çimen (taban), toprak (ağaç dipleri, yapı kenarları, rastgele lekeler), yaprak örtüsü (ağaç altları).
///   Her katmanın kendi doku boyutu (tiling) vardır ve gürültüyle karıştırılır: tek dokunun tekrar ettiği görülmez.
/// - Yükseklik: oynanış alanında zemin şu anki hizadadır (-0.3 m); platform, rampa ve direklerin altı ve çevresi
///   tam düz kalır. Ağaç diplerinde hafif tümsekler, açık alanlarda çok hafif dalgalanma vardır. Sınır çitinin dışı,
///   ufka doğru yumuşak tepelere yükselir.
/// - Eski ahşap zemin düzleminin (Ground_Festival) görseli ve eski zemin collider'ı (Ground_COL) kapatılır;
///   collider görevini terrain üstlenir (Wasabi'nin yol ağı terrain'i kendiliğinden kullanır).
/// - Terrain collider'ına "Soil" fizik materyali verilir: Temari bu yüzeyi toprak olarak tanır.
/// Tekrar çalıştırılırsa aynı terrain'i yeniden hesaplar (Undo ile geri alınabilir) ve sahneyi kaydetmeyi sorar.
/// Değerler bu dosyanın başındaki sabitlerdedir; terrain kurulduktan sonra Unity'nin terrain fırçalarıyla elle de düzenlenebilir
/// (araç tekrar çalıştırılırsa elle yapılan düzenlemelerin üzerine yazar).
/// </summary>
public static class TerrainSetupTool
{
    const string TextureFolder = "Assets/Art/Textures/Terrain";
    const string AssetFolder = "Assets/Art/Terrain";
    const string SoilMaterialPath = "Assets/Settings/Soil.physicMaterial";
    const string TerrainName = "Terrain_Ground";

    const float GroundLevel = -0.3f;      // oynanış zemininin hizası (eski Ground_COL ile aynı)
    const float Depth = 1f;               // zeminin altına inebilecek derinlik
    const float Height = 20f;             // terrain'in toplam yükseklik aralığı
    const float Margin = 110f;            // sınır çitinin dışında ufka kadar uzanan pay (kenar görünmesin)
    const int HeightRes = 513;
    const int SplatRes = 512;

    const float StructureClear = 1.6f;    // yapıların çevresinde düz ve toprak kalan şerit (m)
    const float TreeMoundRadius = 3.6f;
    const float TreeMoundHeight = 0.45f;
    const float InsideWave = 0.06f;       // oynanış alanındaki hafif dalgalanma (m)
    const float OutsideHills = 4f;        // çitin dışındaki yakın tepelerin yüksekliği (m)
    const float HorizonRidge = 14f;       // terrain'in kenarında ufku kapatan sırtın yüksekliği (m)

    [MenuItem("Temari/Setup Terrain")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (Object.FindObjectOfType<GameManager>(true) == null)
        {
            // Ana menü, arka planında aynı haritayı gösterir: Level 1'in terrain'i paylaşılır.
            if (Object.FindObjectOfType<MainMenuView>(true) != null) { SetupMenuTerrain(scene); return; }
            Warn($"'{scene.name}' bir level ya da ana menü sahnesi değil.");
            return;
        }

        // Terrain zaten varsa elle yapılan boyama ve şekillendirme silinecek: önce sorulur.
        if (FindTerrain() != null && !Application.isBatchMode &&
            !EditorUtility.DisplayDialog("Setup Terrain",
                "Sahnede terrain zaten var. Araç yükseklikleri ve boyamayı baştan hesaplar; fırçayla elle yaptığın " +
                "değişiklikler silinir (Ctrl+Z ile geri alınabilir). Devam edilsin mi?", "Baştan kur", "Vazgeç"))
            return;

        Transform groundVisual = FindInScene("Ground_Festival");
        Transform groundCol = FindInScene("Ground_COL");
        Transform boundary = FindInScene("Boundary_COL");
        Bounds play = boundary != null && boundary.GetComponent<Collider>() != null
            ? boundary.GetComponent<Collider>().bounds
            : groundVisual != null ? groundVisual.GetComponent<Renderer>().bounds : new Bounds(Vector3.zero, new Vector3(80f, 1f, 80f));

        // Terrain alanı: oynanış alanı + ufka doğru pay. Kare tutulur (yükseklik haritası kare).
        float size = Mathf.Max(play.size.x, play.size.z) + Margin * 2f;
        Vector3 origin = new Vector3(play.center.x - size * 0.5f, GroundLevel - Depth, play.center.z - size * 0.5f);

        TerrainLayer[] layers = EnsureLayers();
        PhysicMaterial soil = EnsureSoilMaterial();
        if (layers == null) return;

        // Mevcut zemin kapatılır ki terrain'in yerine geçsin (raycast'ler de bu yüzden önce kapatılır).
        if (groundVisual != null && groundVisual.TryGetComponent(out MeshRenderer gr) && gr.enabled)
        {
            Undo.RecordObject(gr, "Setup Terrain"); gr.enabled = false;
        }
        if (groundCol != null && groundCol.TryGetComponent(out Collider gc) && gc.enabled)
        {
            Undo.RecordObject(gc, "Setup Terrain"); gc.enabled = false;
        }

        Terrain terrain = FindTerrain();
        TerrainData data = terrain != null ? terrain.terrainData : null;
        if (data == null)
        {
            EnsureFolder(AssetFolder);
            data = new TerrainData();
            AssetDatabase.CreateAsset(data, $"{AssetFolder}/{scene.name}_TerrainData.asset");
        }
        else Undo.RegisterCompleteObjectUndo(data, "Setup Terrain");

        data.heightmapResolution = HeightRes;
        data.alphamapResolution = SplatRes;
        data.baseMapResolution = 512;
        data.size = new Vector3(size, Height, size);
        data.terrainLayers = layers;

        Physics.SyncTransforms();
        bool[,] structure = StructureMask(origin, size, HeightRes);
        float[,] structureDistance = DistanceField(structure, size / (HeightRes - 1));
        List<Vector3> trees = FindTrees();

        data.SetHeights(0, 0, Heights(origin, size, play, structureDistance, trees));
        data.SetAlphamaps(0, 0, Splat(origin, size, play, structureDistance, trees, layers.Length));
        EditorUtility.SetDirty(data);

        terrain = PlaceTerrain(terrain, data, origin, soil);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Terrain kuruldu: {size:0} m kare, {trees.Count} ağaç tümseği, katmanlar: çimen, toprak, yaprak. " +
                  $"Eski zemin ({(groundVisual ? groundVisual.name : "-")}, {(groundCol ? groundCol.name : "-")}) kapatıldı.", terrain);
        if (!Application.isBatchMode &&
            EditorUtility.DisplayDialog("Setup Terrain", "Terrain sahneye eklendi. Sahne şimdi kaydedilsin mi?", "Kaydet", "Sonra"))
            EditorSceneManager.SaveScene(scene);
    }

    /// <summary>Terrain objesini (yoksa kurarak) verilen veriyle ve konumla hazırlar.</summary>
    static Terrain PlaceTerrain(Terrain terrain, TerrainData data, Vector3 origin, PhysicMaterial soil)
    {
        if (terrain == null)
        {
            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = TerrainName;
            Undo.RegisterCreatedObjectUndo(go, "Setup Terrain");
            terrain = go.GetComponent<Terrain>();
        }
        Undo.RecordObject(terrain.transform, "Setup Terrain");
        terrain.transform.position = origin;
        Undo.RecordObject(terrain, "Setup Terrain");
        terrain.terrainData = data;
        terrain.drawInstanced = true;
        terrain.basemapDistance = 120f;
        terrain.heightmapPixelError = 4f;
        terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        if (terrain.TryGetComponent(out TerrainCollider tc))
        {
            Undo.RecordObject(tc, "Setup Terrain");
            tc.terrainData = data;
            tc.sharedMaterial = soil;
        }
        GameObjectUtility.SetStaticEditorFlags(terrain.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        return terrain;
    }

    /// <summary>
    /// Ana menü: yeni terrain hesaplanmaz, Level 1'in terrain verisi aynen kullanılır (aynı harita, aynı yer).
    /// Level 1'de fırçayla yapılan boyama ve şekillendirme menüde de kendiliğinden görünür.
    /// </summary>
    static void SetupMenuTerrain(Scene scene)
    {
        TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>($"{AssetFolder}/Level01_MomentumArena_TerrainData.asset");
        if (data == null)
            foreach (string guid in AssetDatabase.FindAssets("t:TerrainData", new[] { AssetFolder }))
            {
                data = AssetDatabase.LoadAssetAtPath<TerrainData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data != null) break;
            }
        if (data == null) { Warn("Terrain verisi bulunamadı. Önce Level 1 sahnesinde Temari > Setup Terrain çalıştırılmalı."); return; }

        Transform groundVisual = FindInScene("Ground_Festival");
        Transform groundCol = FindInScene("Ground_COL");
        Transform boundary = FindInScene("Boundary_COL");
        if (boundary == null || boundary.GetComponent<Collider>() == null)
        {
            Warn("Ana menüde haritanın sınırı (Boundary_COL) bulunamadı; terrain konumlanamıyor.");
            return;
        }
        // Level 1'deki konumun aynısı: haritanın oynanış alanına göre ortalanmış kare.
        Bounds play = boundary.GetComponent<Collider>().bounds;
        Vector3 origin = new Vector3(play.center.x - data.size.x * 0.5f, GroundLevel - Depth, play.center.z - data.size.z * 0.5f);

        if (groundVisual != null && groundVisual.TryGetComponent(out MeshRenderer gr) && gr.enabled)
        {
            Undo.RecordObject(gr, "Setup Terrain"); gr.enabled = false;
        }
        if (groundCol != null && groundCol.TryGetComponent(out Collider gc) && gc.enabled)
        {
            Undo.RecordObject(gc, "Setup Terrain"); gc.enabled = false;
        }

        Terrain terrain = PlaceTerrain(FindTerrain(), data, origin, EnsureSoilMaterial());
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Ana menüye Level 1'in terrain'i eklendi ({AssetDatabase.GetAssetPath(data)}).", terrain);
        if (!Application.isBatchMode &&
            EditorUtility.DisplayDialog("Setup Terrain", "Terrain ana menüye eklendi. Sahne şimdi kaydedilsin mi?", "Kaydet", "Sonra"))
            EditorSceneManager.SaveScene(scene);
    }

    // ------------------------------------------------------------------ yükseklik

    static float[,] Heights(Vector3 origin, float size, Bounds play, float[,] structureDistance, List<Vector3> trees)
    {
        var h = new float[HeightRes, HeightRes];
        float step = size / (HeightRes - 1);
        for (int z = 0; z < HeightRes; z++)
            for (int x = 0; x < HeightRes; x++)
            {
                float wx = origin.x + x * step, wz = origin.z + z * step;
                float offset = 0f;
                // Yapılardan uzaklaştıkça doğal şekiller devreye girer; yapı çevresi tam düz.
                float free = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(StructureClear, StructureClear + 2.5f, structureDistance[z, x]));

                offset += (Mathf.PerlinNoise(wx * 0.08f + 13.1f, wz * 0.08f + 7.7f) - 0.5f) * 2f * InsideWave;
                foreach (Vector3 t in trees)
                {
                    float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(t.x, t.z));
                    if (d < TreeMoundRadius)
                    {
                        float k = 1f - d / TreeMoundRadius;
                        offset = Mathf.Max(offset, TreeMoundHeight * k * k * (3f - 2f * k));
                    }
                }
                offset *= free;

                // Çitin dışı ufka doğru tepelere yükselir.
                float outside = OutsideDistance(play, wx, wz);
                if (outside > 0f)
                {
                    float hills = Mathf.PerlinNoise(wx * 0.03f + 3.3f, wz * 0.03f + 9.1f);
                    float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 30f, outside));
                    offset += near * OutsideHills * (0.35f + 0.65f * hills);
                    // Kenara yaklaştıkça yükselen sırt: terrain'in bittiği yer hiçbir açıdan görünmez.
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Margin * 0.45f, Margin * 0.95f, outside));
                    float ridge = Mathf.PerlinNoise(wx * 0.015f + 21f, wz * 0.015f + 4f);
                    offset += edge * HorizonRidge * (0.55f + 0.45f * ridge);
                }
                h[z, x] = Mathf.Clamp01((Depth + offset) / Height);
            }
        return h;
    }

    static float OutsideDistance(Bounds b, float x, float z)
    {
        float dx = Mathf.Max(b.min.x - x, 0f, x - b.max.x);
        float dz = Mathf.Max(b.min.z - z, 0f, z - b.max.z);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // ------------------------------------------------------------------ katman boyama

    static float[,,] Splat(Vector3 origin, float size, Bounds play, float[,] structureDistance, List<Vector3> trees, int layerCount)
    {
        var a = new float[SplatRes, SplatRes, layerCount];
        float step = size / (SplatRes - 1);
        float hStep = (HeightRes - 1) / (float)(SplatRes - 1);
        for (int z = 0; z < SplatRes; z++)
            for (int x = 0; x < SplatRes; x++)
            {
                float wx = origin.x + x * step, wz = origin.z + z * step;
                float sd = structureDistance[Mathf.RoundToInt(z * hStep), Mathf.RoundToInt(x * hStep)];
                float nearTree = float.MaxValue;
                foreach (Vector3 t in trees) nearTree = Mathf.Min(nearTree, Vector2.Distance(new Vector2(wx, wz), new Vector2(t.x, t.z)));

                // Gürültüler: orta ölçekli küçük lekeler ve kenarları bozan ince ayrıntı (iki oktav: düzenli desen oluşmaz).
                float patch = Mathf.PerlinNoise(wx * 0.13f + 41f, wz * 0.13f + 17f) * 0.65f +
                              Mathf.PerlinNoise(wx * 0.31f + 9f, wz * 0.31f + 3f) * 0.35f;
                float detail = Mathf.PerlinNoise(wx * 0.45f + 5f, wz * 0.45f + 23f);

                // Toprak: yapı kenarlarında (top buradan geçiyor), ağaç diplerinde ve seyrek, yumuşak lekelerde.
                float soil = Mathf.Clamp01(1f - (sd - 0.3f) / 2.2f);
                soil = Mathf.Max(soil, Mathf.Clamp01(1f - (nearTree - 1.2f) / 2.5f));
                // Lekeler yalnızca oynanış alanının yakınında; uzak tepeler sade kalır (uzaktan benek gibi görünmesin).
                float nearPlay = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 25f, OutsideDistance(play, wx, wz)));
                soil = Mathf.Max(soil, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.78f, patch)) * 0.5f * nearPlay);
                // Yaprak örtüsü: yalnızca ağaç taçlarının altında, kenarı ince gürültüyle dağılarak.
                float leaves = Mathf.Clamp01(1f - (nearTree - 1.8f) / 3f) * Mathf.Lerp(0.55f, 1.1f, detail);
                soil *= Mathf.Lerp(0.75f, 1.15f, detail);

                float grass = 1f;
                float total = grass + soil * 2.2f + leaves * 2.6f;
                a[z, x, 0] = grass / total;
                a[z, x, 1] = soil * 2.2f / total;
                a[z, x, 2] = leaves * 2.6f / total;
            }
        return a;
    }

    // ------------------------------------------------------------------ sahne analizi

    /// <summary>Yukarıdan bakınca zeminden yüksekte bir collider (platform, rampa, duvar, direk) olan noktalar.</summary>
    static bool[,] StructureMask(Vector3 origin, float size, int res)
    {
        var mask = new bool[res, res];
        float step = size / (res - 1);
        var hits = new RaycastHit[8];
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                Vector3 top = new Vector3(origin.x + x * step, 60f, origin.z + z * step);
                int n = Physics.RaycastNonAlloc(top, Vector3.down, hits, 80f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    if (hits[i].collider is TerrainCollider) continue;
                    if (hits[i].point.y > GroundLevel + 0.05f) { mask[z, x] = true; break; }
                }
            }
        return mask;
    }

    /// <summary>Her noktanın en yakın yapı noktasına uzaklığı (m); iki geçişli yaklaşık mesafe alanı.</summary>
    static float[,] DistanceField(bool[,] mask, float cell)
    {
        int res = mask.GetLength(0);
        var d = new float[res, res];
        const float Far = 1e6f;
        for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) d[z, x] = mask[z, x] ? 0f : Far;
        float diag = cell * 1.4142f;
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                float v = d[z, x];
                if (x > 0) v = Mathf.Min(v, d[z, x - 1] + cell);
                if (z > 0) v = Mathf.Min(v, d[z - 1, x] + cell);
                if (x > 0 && z > 0) v = Mathf.Min(v, d[z - 1, x - 1] + diag);
                if (x < res - 1 && z > 0) v = Mathf.Min(v, d[z - 1, x + 1] + diag);
                d[z, x] = v;
            }
        for (int z = res - 1; z >= 0; z--)
            for (int x = res - 1; x >= 0; x--)
            {
                float v = d[z, x];
                if (x < res - 1) v = Mathf.Min(v, d[z, x + 1] + cell);
                if (z < res - 1) v = Mathf.Min(v, d[z + 1, x] + cell);
                if (x < res - 1 && z < res - 1) v = Mathf.Min(v, d[z + 1, x + 1] + diag);
                if (x > 0 && z < res - 1) v = Mathf.Min(v, d[z + 1, x - 1] + diag);
                d[z, x] = v;
            }
        return d;
    }

    /// <summary>Zemindeki ağaç ve bambu gövdeleri (gövde materyali M_Bark / M_Bamboo olan, alttan zemine değen parçalar).</summary>
    static List<Vector3> FindTrees()
    {
        var found = new List<Vector3>();
        foreach (MeshRenderer r in Object.FindObjectsOfType<MeshRenderer>())
        {
            Material m = r.sharedMaterial;
            if (m == null || !(m.name.StartsWith("M_Bark") || m.name.StartsWith("M_Bamboo")) || m.name.StartsWith("M_BambooWall")) continue;
            if (IsInside(r.transform, "Fence")) continue;               // bambu çit ağaç değil
            Bounds b = r.bounds;
            if (b.min.y > GroundLevel + 0.6f) continue;                 // dal ya da havadaki parça
            Vector3 p = new Vector3(b.center.x, GroundLevel, b.center.z);
            bool near = false;
            for (int i = 0; i < found.Count; i++)
                if (Vector2.Distance(new Vector2(found[i].x, found[i].z), new Vector2(p.x, p.z)) < 1.5f) { near = true; break; }
            if (!near) found.Add(p);
        }
        return found;
    }

    static bool IsInside(Transform t, string namePart)
    {
        for (; t != null; t = t.parent)
            if (t.name.Contains(namePart)) return true;
        return false;
    }

    static Terrain FindTerrain()
    {
        foreach (Terrain t in Object.FindObjectsOfType<Terrain>(true))
            if (t.name == TerrainName) return t;
        return null;
    }

    static Transform FindInScene(string name)
    {
        foreach (Transform t in Object.FindObjectsOfType<Transform>(true))
            if (t.name == name && t.gameObject.scene.IsValid()) return t;
        return null;
    }

    // ------------------------------------------------------------------ asset'ler

    static TerrainLayer[] EnsureLayers()
    {
        EnsureFolder(AssetFolder);
        var specs = new (string name, string tex, float tile, float smooth)[]
        {
            // Taban: açık yeşil, çimenli orman zemini. Toprak: koyu, kahverengi seyrek çimen (yollar ve yapı çevreleri).
            ("TL_Grass", "forrest_ground_01", 4.5f, 0.05f),
            ("TL_Soil", "sparse_grass", 3f, 0.08f),
            ("TL_Leaves", "forest_leaves_02", 2.6f, 0.1f),
        };
        var layers = new TerrainLayer[specs.Length];
        for (int i = 0; i < specs.Length; i++)
        {
            var (name, tex, tile, smooth) = specs[i];
            Texture2D diffuse = LoadTexture($"{TextureFolder}/{tex}_diff_2k.jpg", false);
            Texture2D normal = LoadTexture($"{TextureFolder}/{tex}_nor_gl_2k.jpg", true);
            if (diffuse == null) { Warn($"Doku bulunamadı: {TextureFolder}/{tex}_diff_2k.jpg"); return null; }
            string path = $"{AssetFolder}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }
            layer.diffuseTexture = diffuse;
            layer.normalMapTexture = normal;
            layer.normalScale = 0.6f;
            layer.tileSize = new Vector2(tile, tile);
            layer.smoothness = smooth;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);
            layers[i] = layer;
        }
        return layers;
    }

    static Texture2D LoadTexture(string path, bool normalMap)
    {
        if (AssetImporter.GetAtPath(path) is TextureImporter importer)
        {
            bool dirty = false;
            if (normalMap && importer.textureType != TextureImporterType.NormalMap) { importer.textureType = TextureImporterType.NormalMap; dirty = true; }
            if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; dirty = true; }
            if (importer.anisoLevel < 4) { importer.anisoLevel = 4; dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static PhysicMaterial EnsureSoilMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(SoilMaterialPath);
        if (m != null) return m;
        // Sürtünme Unity varsayılanıyla aynı: toprağın etkisi Temari'nin hareket kodunda (yüzey ayarları) verilir.
        m = new PhysicMaterial("Soil") { dynamicFriction = 0.6f, staticFriction = 0.6f, bounciness = 0f };
        AssetDatabase.CreateAsset(m, SoilMaterialPath);
        return m;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    static void Warn(string message)
    {
        Debug.LogWarning("Setup Terrain: " + message);
        if (!Application.isBatchMode) EditorUtility.DisplayDialog("Setup Terrain", message, "Tamam");
    }
}
