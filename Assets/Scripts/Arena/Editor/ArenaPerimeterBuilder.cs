using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menü: Temari > SE417 > Build Arena Perimeter. Yalnız SE417_OpenArena sahnesinde çalışır.
/// Arenanın oynanmayan çevresini ArenaPerimeterSettings'ten (Assets/Settings/Arena/ArenaPerimeter.asset) kurar.
/// - Yalnız sahne kökündeki Arena_Perimeter grubunu silip yeniden kurar. Arena_Greybox (terrain, rotalar, köprüler,
///   nehir, süsleme, güvenlik duvarı) okunur ama değiştirilmez; Generate Arena Greybox da bu grubu silmez.
/// - Zemin yüksekliği mevcut terrain'den okunur (terrain yeniden üretilmez).
/// - Yeniden kullanılan modeller: Level01 tepeleri (KIT_Hill), uzak sakuralar ve Level01 taş/bambu/çimen materyalleri.
///   Uzak dağ, orman, köy, kaya, çalı, bambu ve duvar mesh'leri hafif greybox olarak burada üretilir
///   (Assets/Art/Arena/Greybox/Meshes/Perimeter_*).
/// - Sınır iki sıradır: ön sıra (≈108 m) aralıklı kaya/çalı/bambu kümeleri ve ara ara bahçe duvarı; arka sıra görünmez
///   güvenlik duvarının (118 m) üstündedir, top duvara değmeden bir objeye çarpar.
/// </summary>
public static partial class ArenaGreyboxTool
{
    const string PerimeterPath = "Assets/Settings/Arena/ArenaPerimeter.asset";
    const string PerimeterRootName = "Arena_Perimeter";

    static ArenaPerimeterSettings PS;
    static Terrain perimTerrain;
    static float terrainHalf;
    static System.Random rng;
    static readonly List<Vector3> occupied = new List<Vector3>();   // x, z ve yarıçap (y)
    static Material pmStone, pmBamboo, pmGrass, pmGround, pmShrubGreen, pmShrubPink, pmBambooLeaf, pmForestPink,
                    pmForestGreen, pmBark, pmWindow, pmPlaster, pmRoof, pmWood, pmVermilion;
    static int perimMeshCounter;

    [MenuItem("Temari/SE417/Build Arena Perimeter")]
    public static void BuildPerimeter()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != SceneName)
        {
            Debug.LogError($"ArenaGreyboxTool: yalnız {SceneName} sahnesinde çalışır (açık sahne: {scene.name}).");
            return;
        }
        // Arena Blender akışına alındıysa üretici kilitlidir (elle yapılan düzenlemeleri ezmesin).
        if (!ArenaBlenderBridge.GeneratorsAllowed("Build Arena Perimeter")) return;
        var terrainGo = GameObject.Find("Arena_Terrain");
        perimTerrain = terrainGo != null ? terrainGo.GetComponent<Terrain>() : null;
        if (perimTerrain == null) { Debug.LogError("ArenaGreyboxTool: Arena_Terrain bulunamadı; önce greybox üretilmeli."); return; }
        terrainHalf = perimTerrain.terrainData.size.x * 0.5f;

        EnsureFolder("Assets/Settings/Arena");
        PS = AssetDatabase.LoadAssetAtPath<ArenaPerimeterSettings>(PerimeterPath);
        if (PS == null)
        {
            PS = ScriptableObject.CreateInstance<ArenaPerimeterSettings>();
            PS.FillDefaults();
            AssetDatabase.CreateAsset(PS, PerimeterPath);
        }
        rng = new System.Random(PS.seed);
        perimMeshCounter = 0;
        fbxCache.Clear();
        PerimeterMaterials();

        var old = GameObject.Find(PerimeterRootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        var root = new GameObject(PerimeterRootName).transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Arena Perimeter");

        CollectOccupied();
        int counts = 0;
        BuildOuterGround(Group(root, "Ground"));
        BuildMountains(Group(root, "Mountains"));
        counts += BuildHills(Group(root, "Hills"));
        BuildVillages(Group(root, "Villages"));
        BuildForests(Group(root, "Forests"));
        counts += BuildSakuraBelt(Group(root, "SakuraBelt"));
        int barrier = BuildBoundary(Group(root, "Boundary"));

        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            var flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
                        StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
            if (t.name.EndsWith("_Cards") || t.name.EndsWith("_Shell") || t.name.EndsWith("_Leaves"))
                flags &= ~(StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }
        AssetDatabase.SaveAssets();
        int removed = RemoveUnusedPerimeterMeshes(root);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"ArenaGreyboxTool: çevre kuruldu ({counts} model kopyası, {barrier} sınır öğesi, {PS.villages.Count} köy; " +
                  $"{removed} eski Perimeter_ mesh'i silindi). " +
                  "Terrain ve rotalar değişmedi. Sahneyi kaydetmeyi unutma.", root);
    }

    /// <summary>Önceki kurulumlardan kalan ve yeni gruptan kullanılmayan Perimeter_* mesh asset'lerini siler (yalnız bu aracın ürettikleri).</summary>
    static int RemoveUnusedPerimeterMeshes(Transform root)
    {
        var used = new HashSet<string>();
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null) used.Add(AssetDatabase.GetAssetPath(mf.sharedMesh));
        foreach (var mc in root.GetComponentsInChildren<MeshCollider>(true))
            if (mc.sharedMesh != null) used.Add(AssetDatabase.GetAssetPath(mc.sharedMesh));
        int removed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { ArtFolder + "/Meshes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!System.IO.Path.GetFileName(path).StartsWith("Perimeter_") || used.Contains(path)) continue;
            if (AssetDatabase.DeleteAsset(path)) removed++;
        }
        return removed;
    }

    static Transform Group(Transform root, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(root, false);
        return t;
    }

    static void PerimeterMaterials()
    {
        pmStone = FbxMaterial("Nature:DEC_MossStones");
        pmBamboo = FbxMaterial("Nature:DEC_BambooGrove_Culms");
        pmGrass = FbxMaterial("Nature:KIT_Hill_01");
        pmBark = FbxMaterial("Nature:ART_Sakura_Far_0_Wood");
        pmGround = PerimeterMaterial("M_Perimeter_Ground", PS.groundColor, 0f, 0.1f);
        pmShrubGreen = PerimeterMaterial("M_Perimeter_ShrubGreen", PS.shrubGreen, 0f, 0.15f);
        pmShrubPink = PerimeterMaterial("M_Perimeter_ShrubPink", PS.shrubPink, 0.08f, 0.15f);
        pmBambooLeaf = PerimeterMaterial("M_Perimeter_BambooLeaf", PS.bambooLeaf, 0f, 0.2f);
        pmForestPink = PerimeterMaterial("M_Perimeter_ForestPink", PS.forestPink, 0.25f, 0.05f);
        pmForestGreen = PerimeterMaterial("M_Perimeter_ForestGreen", PS.forestGreen, 0.15f, 0.05f);
        pmWindow = PerimeterMaterial("M_Perimeter_WindowGlow", PS.windowGlow, 1.6f, 0f);
        pmPlaster = GreyboxMaterial("M_Greybox_Plaster", new Color(0.93f, 0.90f, 0.84f), null, false);
        pmRoof = GreyboxMaterial("M_Greybox_Roof", new Color(0.24f, 0.27f, 0.31f), null, false);
        pmWood = GreyboxMaterial("M_Greybox_Wood", new Color(0.86f, 0.62f, 0.40f), "T_Greybox_Wood", false);
        pmVermilion = GreyboxMaterial("M_Greybox_Vermilion", new Color(0.78f, 0.22f, 0.14f), null, false);
        if (pmStone == null) pmStone = GreyboxMaterial("M_Greybox_Rock", new Color(0.52f, 0.54f, 0.50f), null, false);
        if (pmBamboo == null) pmBamboo = pmBambooLeaf;
        if (pmGrass == null) pmGrass = pmGround;
        if (pmBark == null) pmBark = GreyboxMaterial("M_Greybox_Wood", new Color(0.86f, 0.62f, 0.40f), "T_Greybox_Wood", false);
    }

    static Material FbxMaterial(string spec)
    {
        Transform t = FbxChild(spec);
        var r = t != null ? t.GetComponent<Renderer>() : null;
        return r != null ? r.sharedMaterial : null;
    }

    /// <summary>Çevre materyali (Standard). Asset varsa olduğu gibi kullanılır: ekip arkadaşının ayarları korunur.
    /// emission: renk payı olarak ışıktan bağımsız parlama (uzaklık pusu ya da pencere ışığı).</summary>
    static Material PerimeterMaterial(string name, Color color, float emission, float gloss)
    {
        EnsureFolder("Assets/Art/Arena/Materials");
        string path = $"Assets/Art/Arena/Materials/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Standard")) { name = name, color = color };
        mat.SetFloat("_Glossiness", gloss);
        if (emission > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void CollectOccupied()
    {
        occupied.Clear();
        var greybox = GameObject.Find(RootName);
        if (greybox == null) return;
        foreach (string g in new[] { "Arena_Dressing", "Arena_Gameplay" })
        {
            Transform grp = greybox.transform.Find(g);
            if (grp == null) continue;
            foreach (Transform c in grp)
            {
                float r = c.name.StartsWith("SakuraFar") || c.name.StartsWith("SakuraWeeping") || c.name.StartsWith("BambooGrove") ? 4f : 0f;
                occupied.Add(new Vector3(c.position.x, r, c.position.z));
            }
        }
    }

    static bool Free(float x, float z, float radius)
    {
        foreach (Vector3 o in occupied)
        {
            float d = radius + o.y + PS.avoidRadius;
            if ((o.x - x) * (o.x - x) + (o.z - z) * (o.z - z) < d * d) return false;
        }
        return true;
    }

    static float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    // ------------------------------------------------------------------ yükseklik

    /// <summary>Terrain yüksekliği (dünya y); kare dışındaki noktalar kenara kırpılır.</summary>
    static float TerrainY(float x, float z)
    {
        float h = terrainHalf - 0.5f;
        var p = new Vector3(Mathf.Clamp(x, -h, h), 0f, Mathf.Clamp(z, -h, h));
        return perimTerrain.SampleHeight(p) + perimTerrain.transform.position.y;
    }

    /// <summary>Terrain'in dışında kenar yüksekliğinden yavaşça yükselen, yumuşak tepeli dış zemin. İçeride terrain'dir.</summary>
    static float GroundY(float x, float z)
    {
        float h = terrainHalf - 0.5f;
        float cx = Mathf.Clamp(x, -h, h), cz = Mathf.Clamp(z, -h, h);
        float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
        if (d <= 0f) return TerrainY(x, z);
        float n = Mathf.PerlinNoise(x * 0.011f + 37.1f, z * 0.011f + 11.4f) * 0.7f + Mathf.PerlinNoise(x * 0.031f + 3.3f, z * 0.031f + 91.7f) * 0.3f;
        return TerrainY(cx, cz) + d * PS.groundRise + PS.groundHills * (n - 0.3f) * Mathf.Clamp01(d / 60f);
    }

    // ------------------------------------------------------------------ dış zemin

    static void BuildOuterGround(Transform parent)
    {
        var mb = new MeshBuilder();
        var rings = new List<float> { 120f, 128f, 136f, 145f, 155f, 167f, 180f, 196f, 215f, 240f, 270f, 310f, 360f, 430f, 520f, 630f, 760f };
        rings.Add(PS.groundOuterRadius);
        const int seg = 160;
        var y = new float[rings.Count, seg];
        for (int i = 0; i < rings.Count; i++)
            for (int j = 0; j < seg; j++)
            {
                Vector3 p = Polar(j * 360f / seg, rings[i], 0f);
                float h = terrainHalf - 0.5f;
                bool inside = Mathf.Abs(p.x) < h && Mathf.Abs(p.z) < h;
                // Terrain'in altında kalan kısım: gizli, terrain kenarına kadar uzanır (aradan boşluk görünmez).
                y[i, j] = inside ? TerrainY(p.x, p.z) - 0.6f : GroundY(p.x, p.z);
            }
        for (int i = 0; i < rings.Count - 1; i++)
            for (int j = 0; j < seg; j++)
            {
                int k = (j + 1) % seg;
                Vector3 a = Polar(j * 360f / seg, rings[i], y[i, j]), b = Polar(k * 360f / seg, rings[i], y[i, k]);
                Vector3 c = Polar(k * 360f / seg, rings[i + 1], y[i + 1, k]), d = Polar(j * 360f / seg, rings[i + 1], y[i + 1, j]);
                QuadUp(mb, a, b, c, d);
            }
        var go = PerimeterMesh(parent, "Perimeter_Ground", mb, pmGround, false);
        if (go != null) go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ------------------------------------------------------------------ uzak dağlar

    static void BuildMountains(Transform parent)
    {
        int li = 0;
        foreach (var layer in PS.mountains)
        {
            li++;
            var mb = new MeshBuilder();
            float step = 360f / Mathf.Max(1, layer.count);
            float offset = Rand(0f, step);
            for (int i = 0; i < layer.count; i++)
            {
                float ang = offset + i * step + Rand(-0.35f, 0.35f) * step;
                float r = Rand(layer.radiusMin, layer.radiusMax);
                float h = Rand(layer.heightMin, layer.heightMax);
                Vector3 c = Polar(ang, r, 0f);
                c.y = GroundY(c.x, c.z) - 12f;
                Mountain(mb, c, h + 12f, h * Rand(1.5f, 2.3f), i * 7.3f + li * 31f);
            }
            Material mat = PerimeterMaterial($"M_Perimeter_Mountains_{li}", layer.color, layer.haze, 0.02f);
            var go = PerimeterMesh(parent, $"Perimeter_Mountains_{li}", mb, mat, false);
            if (go == null) continue;
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }

    /// <summary>Yumuşak sırtlı, asimetrik dağ: tepe merkezden kaydırılmış, yarıçap açıya göre dalgalı.</summary>
    static void Mountain(MeshBuilder mb, Vector3 baseCenter, float height, float baseRadius, float seed)
    {
        const int sides = 26, rings = 6;
        Vector2 peakShift = new Vector2(Rand(-0.2f, 0.2f), Rand(-0.2f, 0.2f)) * baseRadius;
        var pts = new Vector3[rings + 1, sides];
        for (int k = 0; k <= rings; k++)
        {
            float t = (float)k / rings;
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                float wobble = 1f + 0.35f * (Mathf.PerlinNoise(Mathf.Cos(a) * 1.3f + seed, Mathf.Sin(a) * 1.3f + seed * 0.7f) - 0.5f) * 2f * t;
                float rr = baseRadius * t * wobble;
                float yy = height * (1f - Mathf.Pow(t, 1.35f));
                if (k > 0 && k < rings) yy += height * 0.07f * (Mathf.PerlinNoise(s * 0.9f + seed, k * 1.1f) - 0.5f) * 2f;
                Vector2 shift = peakShift * (1f - t);
                pts[k, s] = baseCenter + new Vector3(Mathf.Cos(a) * rr + shift.x, yy, Mathf.Sin(a) * rr + shift.y);
            }
        }
        Vector3 inside = baseCenter - Vector3.up * baseRadius * 0.5f;
        for (int k = 0; k < rings; k++)
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                if (k == 0) TriOut(mb, pts[0, 0], pts[1, s], pts[1, n], inside);
                else QuadOut(mb, pts[k, s], pts[k, n], pts[k + 1, n], pts[k + 1, s], inside);
            }
    }

    // ------------------------------------------------------------------ orta mesafe tepeler (Level01 KIT_Hill)

    static int BuildHills(Transform parent)
    {
        int n = 0;
        for (int i = 0; i < PS.hillCount; i++)
        {
            float ang = i * 360f / PS.hillCount + Rand(-12f, 12f);
            Vector3 p = Polar(ang, Rand(PS.hillRadius.x, PS.hillRadius.y), 0f);
            if (NearVillage(p, 45f)) continue;
            float s = Rand(0.8f, 1.4f);
            var go = PlaceFbx(parent, "Hill", p, Rand(0f, 360f), s, 0.35f, false, $"Nature:KIT_Hill_0{rng.Next(1, 5)}");
            if (go != null) n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ köyler

    static bool NearVillage(Vector3 p, float margin)
    {
        foreach (var v in PS.villages)
        {
            Vector3 c = Polar(v.angle, v.radius, 0f);
            if ((new Vector2(c.x - p.x, c.z - p.z)).magnitude < 40f + margin) return true;
        }
        return false;
    }

    static void BuildVillages(Transform parent)
    {
        int vi = 0;
        foreach (var v in PS.villages)
        {
            vi++;
            var plaster = new MeshBuilder(); var wood = new MeshBuilder(); var roof = new MeshBuilder();
            var windows = new MeshBuilder(); var red = new MeshBuilder();
            Vector3 center = Polar(v.angle, v.radius, 0f);
            var placed = new List<Vector2>();
            if (v.pagoda)
            {
                placed.Add(new Vector2(center.x, center.z));
                Pagoda(red, roof, center);
            }
            int tries = 0;
            while (placed.Count < v.houses + (v.pagoda ? 1 : 0) && tries++ < 400)
            {
                float a = Rand(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Rand(0.05f, 1f)) * 38f;
                var p = new Vector2(center.x + Mathf.Cos(a) * r * 1.3f, center.z + Mathf.Sin(a) * r * 0.8f);
                bool ok = true;
                foreach (Vector2 q in placed) if ((q - p).magnitude < 10.5f) { ok = false; break; }
                if (!ok) continue;
                placed.Add(p);
                float facing = Mathf.Atan2(-p.x, -p.y) * Mathf.Rad2Deg + Rand(-25f, 25f);   // arenaya bakar
                House(rng.NextDouble() < 0.55 ? plaster : wood, roof, windows, new Vector3(p.x, 0f, p.y), facing);
            }
            var go = new GameObject($"Village_{vi:00}").transform;
            go.SetParent(parent, false);
            PerimeterMesh(go, $"Perimeter_Village{vi}_Plaster", plaster, pmPlaster, false);
            PerimeterMesh(go, $"Perimeter_Village{vi}_Wood", wood, pmWood, false);
            PerimeterMesh(go, $"Perimeter_Village{vi}_Roofs", roof, pmRoof, false);
            PerimeterMesh(go, $"Perimeter_Village{vi}_Windows", windows, pmWindow, false);
            if (v.pagoda) PerimeterMesh(go, $"Perimeter_Village{vi}_Pagoda", red, pmVermilion, false);
            // Köyün çevresinde birkaç ağaç kümesi.
            var pink = new MeshBuilder(); var green = new MeshBuilder(); var trunks = new MeshBuilder();
            for (int i = 0; i < 18; i++)
            {
                float a = Rand(0f, Mathf.PI * 2f), r = Rand(30f, 55f);
                ForestTree(pink, green, trunks, center.x + Mathf.Cos(a) * r * 1.2f, center.z + Mathf.Sin(a) * r * 0.8f, 0.85f);
            }
            PerimeterMesh(go, $"Perimeter_Village{vi}_TreesPink", pink, pmForestPink, false);
            PerimeterMesh(go, $"Perimeter_Village{vi}_TreesGreen", green, pmForestGreen, false);
            PerimeterMesh(go, $"Perimeter_Village{vi}_TreeTrunks", trunks, pmBark, false);
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    /// <summary>Kırma çatılı (beşik) ev; %30 iki katlı. Ön yüzünde sıcak ışıklı pencereler.</summary>
    static void House(MeshBuilder walls, MeshBuilder roof, MeshBuilder windows, Vector3 pos, float yaw)
    {
        float w = Rand(6f, 10f), d = Rand(5f, 7.5f), wh = Rand(3f, 4.2f);
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        float baseY = float.MaxValue, topGround = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector3 c = pos + q * new Vector3((i & 1) == 0 ? -w * 0.5f : w * 0.5f, 0f, (i & 2) == 0 ? -d * 0.5f : d * 0.5f);
            float g = GroundY(c.x, c.z);
            baseY = Mathf.Min(baseY, g); topGround = Mathf.Max(topGround, g);
        }
        var m = Matrix4x4.TRS(new Vector3(pos.x, baseY - 0.6f, pos.z), q, Vector3.one);
        float floor = topGround - baseY + 0.6f;
        BoxWorld(walls, m, Vector3.zero, w * 0.5f, d * 0.5f, floor + wh);
        float eave = floor + wh;
        Gable(roof, m, eave, w * 0.5f + 0.8f, d * 0.5f + 0.9f, d * 0.38f);
        if (rng.NextDouble() < 0.3)
        {
            float w2 = w * 0.6f, d2 = d * 0.7f, h2 = 2.6f;
            BoxWorld(walls, m, new Vector3(0f, eave + d * 0.1f, 0f), w2 * 0.5f, d2 * 0.5f, h2);
            Gable(roof, m, eave + d * 0.1f + h2, w2 * 0.5f + 0.6f, d2 * 0.5f + 0.7f, d2 * 0.4f);
        }
        int count = w > 8f ? 3 : 2;
        for (int i = 0; i < count; i++)
        {
            float x = (i - (count - 1) * 0.5f) * (w / count);
            if (rng.NextDouble() < 0.25) continue;   // bazı pencereler karanlık
            Vector3 a = m.MultiplyPoint3x4(new Vector3(x - 0.5f, floor + 1.1f, d * 0.5f + 0.04f));
            Vector3 b = m.MultiplyPoint3x4(new Vector3(x - 0.5f, floor + 1.9f, d * 0.5f + 0.04f));
            Vector3 c = m.MultiplyPoint3x4(new Vector3(x + 0.5f, floor + 1.9f, d * 0.5f + 0.04f));
            Vector3 e = m.MultiplyPoint3x4(new Vector3(x + 0.5f, floor + 1.1f, d * 0.5f + 0.04f));
            QuadOut(windows, a, b, c, e, m.MultiplyPoint3x4(new Vector3(x, floor + 1.5f, 0f)));
        }
    }

    /// <summary>Beş katlı pagoda: vermilyon gövde, kıvrık hissi veren geniş saçaklar ve tepe çubuğu.</summary>
    static void Pagoda(MeshBuilder body, MeshBuilder roof, Vector3 pos)
    {
        float g = GroundY(pos.x, pos.z) - 0.5f;
        var m = Matrix4x4.TRS(new Vector3(pos.x, g, pos.z), Quaternion.Euler(0f, Rand(0f, 90f), 0f), Vector3.one);
        float y = 0f;
        BoxWorld(body, m, Vector3.zero, 4.6f, 4.6f, 1.2f);   // taş kaide yerine geniş taban
        y = 1.2f;
        for (int i = 0; i < 5; i++)
        {
            float hw = 3.4f - i * 0.45f, h = i == 0 ? 3.2f : 2.4f;
            BoxWorld(body, m, new Vector3(0f, y, 0f), hw, hw, h);
            y += h;
            float over = hw + 1.9f - i * 0.15f;
            BlockWorld(roof, m, new Vector3(0f, y - 0.25f, 0f), over, over, 0.9f, hw * 0.55f, hw * 0.55f);
            y += 0.65f;
        }
        BoxWorld(roof, m, new Vector3(0f, y, 0f), 0.18f, 0.18f, 6f);
        for (int i = 0; i < 5; i++) BoxWorld(roof, m, new Vector3(0f, y + 1.4f + i * 0.8f, 0f), 0.5f - i * 0.06f, 0.5f - i * 0.06f, 0.14f);
    }

    // ------------------------------------------------------------------ uzak ormanlar

    static void BuildForests(Transform parent)
    {
        var pink = new MeshBuilder(); var green = new MeshBuilder(); var trunks = new MeshBuilder();
        for (int f = 0; f < PS.forestCount; f++)
        {
            Vector3 c = Polar(f * 360f / PS.forestCount + Rand(-14f, 14f), Rand(PS.forestRadius.x, PS.forestRadius.y), 0f);
            if (NearVillage(c, 10f)) continue;
            int n = rng.Next(14, 30);
            float spread = Rand(14f, 28f);
            for (int i = 0; i < n; i++) ForestTree(pink, green, trunks, c.x + Rand(-spread, spread), c.z + Rand(-spread, spread) * 0.7f, 1f);
        }
        if (PS.seamForest)
        {
            // Terrain'in kare kenarı boyunca: dış zeminle eki gizler. Güvenlik duvarının dışında, ulaşılamaz.
            float h = terrainHalf;
            for (float t = -h; t <= h; t += Rand(7f, 12f))
                foreach (Vector2 side in new[] { new Vector2(t, h), new Vector2(t, -h), new Vector2(h, t), new Vector2(-h, t) })
                {
                    float off = Rand(-4f, 6f);
                    float x = Mathf.Abs(side.x) >= h ? side.x + Mathf.Sign(side.x) * off : side.x;
                    float z = Mathf.Abs(side.y) >= h ? side.y + Mathf.Sign(side.y) * off : side.y;
                    if (new Vector2(x, z).magnitude < PS.barrierBackRadius + 8f) continue;
                    ForestTree(pink, green, trunks, x, z, 1.1f);
                }
        }
        PerimeterMesh(parent, "Perimeter_ForestPink", pink, pmForestPink, false);
        PerimeterMesh(parent, "Perimeter_ForestGreen", green, pmForestGreen, false);
        PerimeterMesh(parent, "Perimeter_ForestTrunks", trunks, pmBark, false);
        foreach (var mr in parent.GetComponentsInChildren<MeshRenderer>())
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>Uzak ağaç silueti: kısa gövde ve 2–3 yassı, üst üste binen taç kümesi (top gibi görünmesin).</summary>
    static void ForestTree(MeshBuilder pink, MeshBuilder green, MeshBuilder trunks, float x, float z, float scale)
    {
        float s = Rand(4f, 7f) * scale;
        float g = GroundY(x, z);
        float trunkH = s * Rand(0.45f, 0.65f);
        Vector3 lean = new Vector3(Rand(-0.4f, 0.4f), 0f, Rand(-0.4f, 0.4f)) * scale;
        Culm(trunks, new Vector3(x, g - 0.3f, z), trunkH + s * 0.3f, s * 0.06f, lean);
        MeshBuilder crown = rng.NextDouble() < PS.forestPinkShare ? pink : green;
        Vector3 top = new Vector3(x, g + trunkH, z) + lean;
        int n = rng.Next(2, 4);
        for (int i = 0; i < n; i++)
        {
            Vector3 o = new Vector3(Rand(-0.35f, 0.35f) * s, Rand(0.1f, 0.45f) * s, Rand(-0.35f, 0.35f) * s);
            float k = Rand(0.65f, 1f);
            Blob(crown, top + o, new Vector3(s * k * 1.1f, s * k * 0.62f, s * k), 0.22f, Quaternion.Euler(0f, Rand(0f, 360f), 0f));
        }
    }

    // ------------------------------------------------------------------ sakura kuşağı

    static int BuildSakuraBelt(Transform parent)
    {
        int n = 0;
        float step = 360f / Mathf.Max(1, PS.sakuraBeltCount);
        for (int i = 0; i < PS.sakuraBeltCount; i++)
        {
            float ang = i * step + Rand(-0.4f, 0.4f) * step;
            Vector3 p = Polar(ang, Rand(PS.sakuraBeltRadius.x, PS.sakuraBeltRadius.y), 0f);
            int v = rng.Next(0, 4);
            var go = PlaceFbx(parent, "SakuraFar", p, Rand(0f, 360f), Rand(PS.sakuraBeltScale.x, PS.sakuraBeltScale.y), 0f, true,
                              $"Nature:ART_Sakura_Far_{v}_Wood", $"Foliage:ART_Sakura_Far_{v}_Cards", $"Foliage:ART_Sakura_Far_{v}_Shell");
            if (go != null) n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ oynanabilir sınır

    enum Barrier { Rock, Shrub, Bamboo }

    static int BuildBoundary(Transform parent)
    {
        int count = 0;
        // Bahçe duvarları: ön sırada, eşit olmayan aralıklarla.
        var wallArcs = new List<Vector2>();
        float wstep = 360f / Mathf.Max(1, PS.wallSegments);
        for (int i = 0; i < PS.wallSegments; i++)
        {
            float a = i * wstep + Rand(0.2f, 0.8f) * wstep;
            float len = Rand(10f, 16f);
            float half = len * 0.5f / PS.barrierFrontRadius * Mathf.Rad2Deg;
            Vector3 c = Polar(a, PS.barrierFrontRadius, 0f);
            if (!Free(c.x, c.z, len * 0.5f)) continue;
            wallArcs.Add(new Vector2(a - half, a + half));
            GardenWall(parent, a - half, a + half, PS.barrierFrontRadius + Rand(-1.5f, 1.5f));
            occupied.Add(new Vector3(c.x, len * 0.5f, c.z));
            count++;
        }

        // Ön sıra: kümeler arasında boşluk (top ve görüş için açıklık).
        float ang = Rand(0f, 10f);
        while (ang < 360f)
        {
            float r = PS.barrierFrontRadius + Rand(-3f, 3f);
            float len = Rand(7f, 14f);
            float mid = ang + len * 0.5f / r * Mathf.Rad2Deg;
            bool inWall = false;
            foreach (Vector2 w in wallArcs) if (mid > w.x - 4f && mid < w.y + 4f) inWall = true;
            Vector3 c = Polar(mid, r, 0f);
            if (!inWall && Free(c.x, c.z, len * 0.5f))
            {
                BarrierCluster(parent, PickBarrier(), mid, r, len);
                count++;
            }
            ang += (len + Rand(5f, 16f)) / r * Mathf.Rad2Deg;
        }

        // Arka sıra: güvenlik duvarının üstünde, sık ama değişken (yükseklik ve tür karışık; düz bir duvar değil).
        ang = Rand(0f, 5f);
        while (ang < 360f)
        {
            float r = PS.barrierBackRadius + Rand(-1.5f, 2f);
            float len = Rand(6f, 10f);
            float mid = ang + len * 0.5f / r * Mathf.Rad2Deg;
            Vector3 c = Polar(mid, r, 0f);
            if (Free(c.x, c.z, 1f))
            {
                BarrierCluster(parent, PickBarrier(), mid, r, len);
                count++;
            }
            ang += (len - Rand(0.5f, 1.5f)) / r * Mathf.Rad2Deg;   // hafif örtüşme: top arasından görünmez duvara değmez
        }
        // Kalan aralıklar: top güvenlik duvarına bir objeden önce değiyorsa oraya küçük bir kaya ya da çalı kümesi konur.
        for (int pass = 0; pass < 3; pass++)
        {
            Physics.SyncTransforms();
            float last = -10f;
            int filled = 0;
            foreach (float gap in WallFirstAngles())
            {
                if (gap - last < 2.5f) continue;
                last = gap;
                BarrierCluster(parent, rng.NextDouble() < 0.5 ? Barrier.Rock : Barrier.Shrub, gap, PS.barrierBackRadius - 1f, 5f);
                filled++;
            }
            count += filled;
            if (filled == 0) break;
        }
        return count;
    }

    /// <summary>
    /// Merkezden dışa, zemini izleyerek top boyutunda (0.73 m) tarar; ilk değilen engel güvenlik duvarıysa açıyı döndürür.
    /// </summary>
    static List<float> WallFirstAngles()
    {
        var result = new List<float>();
        for (int i = 0; i < 720; i++)
        {
            float a = i * 0.5f;
            Vector3 d = Polar(a, 1f, 0f);
            for (float r = 95f; r <= PS.barrierBackRadius + 1f; r += 0.4f)
            {
                Vector3 p = d * r;
                p.y = TerrainY(p.x, p.z) + 0.8f;
                bool hit = false, wall = false;
                foreach (Collider c in Physics.OverlapSphere(p, 0.73f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (c is TerrainCollider) continue;
                    hit = true;
                    wall = c.name.Contains("SafetyWall");
                    if (!wall) break;
                }
                if (hit) { if (wall) result.Add(a); break; }
            }
        }
        return result;
    }

    static Barrier PickBarrier()
    {
        float t = (float)rng.NextDouble();
        if (t < PS.rockShare) return Barrier.Rock;
        if (t < PS.rockShare + PS.shrubShare) return Barrier.Shrub;
        return Barrier.Bamboo;
    }

    static void BarrierCluster(Transform parent, Barrier kind, float angle, float radius, float length)
    {
        Vector3 c = Polar(angle, radius, 0f);
        Vector3 tangent = new Vector3(-Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad));
        Vector3 outward = new Vector3(c.x, 0f, c.z).normalized;
        var go = new GameObject($"{kind}_{parent.childCount + 1:000}").transform;
        go.SetParent(parent, false);
        switch (kind)
        {
            case Barrier.Rock:
            {
                var mb = new MeshBuilder();
                int n = rng.Next(3, 7);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = c + tangent * Rand(-0.5f, 0.5f) * length + outward * Rand(-2f, 2.5f);
                    float sx = Rand(2.2f, 4.8f), sy = Rand(1.8f, 5.2f), sz = Rand(2f, 4f);
                    p.y = TerrainY(p.x, p.z) + sy * 0.25f;
                    Blob(mb, p, new Vector3(sx, sy, sz), 0.32f, Quaternion.Euler(Rand(-8f, 8f), Rand(0f, 360f), Rand(-8f, 8f)));
                }
                PerimeterMesh(go, $"Perimeter_Rocks_{perimMeshCounter + 1:000}", mb, pmStone, true);
                break;
            }
            case Barrier.Shrub:
            {
                var greenMb = new MeshBuilder(); var pinkMb = new MeshBuilder(); var colMb = new MeshBuilder();
                int n = rng.Next(3, 7);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = c + tangent * Rand(-0.5f, 0.5f) * length + outward * Rand(-1.5f, 1.5f);
                    float s = Rand(1.4f, 2.6f);
                    p.y = TerrainY(p.x, p.z) + s * 0.25f;
                    var size = new Vector3(s * Rand(1.1f, 1.6f), s * Rand(0.55f, 0.75f), s * Rand(1f, 1.3f)) * 2f;
                    var rot = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
                    Blob(rng.NextDouble() < 0.35 ? pinkMb : greenMb, p, size, 0.12f, rot);
                    Blob(colMb, p, size, 0f, rot);
                }
                PerimeterMesh(go, $"Perimeter_ShrubG_{perimMeshCounter + 1:000}", greenMb, pmShrubGreen, false);
                PerimeterMesh(go, $"Perimeter_ShrubP_{perimMeshCounter + 1:000}", pinkMb, pmShrubPink, false);
                var col = new GameObject("Shrubs_COL");
                col.transform.SetParent(go, false);
                if (colMb.Count > 0) col.AddComponent<MeshCollider>().sharedMesh = SaveMesh(colMb.ToMesh($"Perimeter_ShrubCol_{++perimMeshCounter:000}"));
                break;
            }
            case Barrier.Bamboo:
            {
                var culms = new MeshBuilder(); var leaves = new MeshBuilder();
                int n = rng.Next(8, 15);
                float top = 0f;
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = c + tangent * Rand(-0.5f, 0.5f) * length * 0.7f + outward * Rand(-1.6f, 1.6f);
                    float g = TerrainY(p.x, p.z) - 0.3f, h = Rand(7f, 11f), rad = Rand(0.11f, 0.17f);
                    Vector3 lean = new Vector3(Rand(-0.7f, 0.7f), 0f, Rand(-0.7f, 0.7f));
                    Culm(culms, new Vector3(p.x, g, p.z), h, rad, lean);
                    // Bambu yaprakları sapın üst yarısında, birbirine karışan kabarık kümeler.
                    for (int k = 0; k < 2; k++)
                    {
                        float f = k == 0 ? Rand(0.55f, 0.7f) : Rand(0.82f, 0.95f);
                        Vector3 at = new Vector3(p.x, g + h * f, p.z) + lean * f;
                        Blob(leaves, at, new Vector3(Rand(2.6f, 3.8f), Rand(3f, 4.4f), Rand(2.6f, 3.8f)), 0.3f,
                             Quaternion.Euler(0f, Rand(0f, 360f), 0f));
                    }
                    top = Mathf.Max(top, h);
                }
                PerimeterMesh(go, $"Perimeter_Bamboo_{perimMeshCounter + 1:000}", culms, pmBamboo, false);
                PerimeterMesh(go, $"Perimeter_BambooLeaves_{perimMeshCounter + 1:000}", leaves, pmBambooLeaf, false);
                // Sık sap kümesi: top araya giremez, bir kutu collider yeter.
                var col = new GameObject("Bamboo_COL");
                col.transform.SetParent(go, false);
                col.transform.SetPositionAndRotation(new Vector3(c.x, TerrainY(c.x, c.z), c.z), Quaternion.LookRotation(outward));
                var box = col.AddComponent<BoxCollider>();
                box.size = new Vector3(length * 0.75f, 6f, 3.6f);
                box.center = new Vector3(0f, 2.5f, 0f);
                break;
            }
        }
    }

    /// <summary>Altıgen kesitli bambu sapı; yukarı doğru hafif incelir, düğüm halkaları yoktur (uzaktan görülür).</summary>
    static void Culm(MeshBuilder mb, Vector3 bottom, float height, float radius, Vector3 lean)
    {
        const int sides = 6;
        Vector3 top = bottom + Vector3.up * height + lean;
        for (int s = 0; s < sides; s++)
        {
            float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
            Vector3 o0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), o1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            QuadOut(mb, bottom + o0 * radius, top + o0 * radius * 0.7f, top + o1 * radius * 0.7f, bottom + o1 * radius,
                    (bottom + top) * 0.5f);
        }
    }

    /// <summary>Tsuiji-bei: sıvalı bahçe duvarı, taş taban ve kiremit başlık. Eğimde 4 m'lik basamaklarla iner.</summary>
    static void GardenWall(Transform parent, float a0, float a1, float radius)
    {
        var go = new GameObject($"GardenWall_{parent.childCount + 1:000}").transform;
        go.SetParent(parent, false);
        var plaster = new MeshBuilder(); var roof = new MeshBuilder(); var stone = new MeshBuilder();
        float len = (a1 - a0) * Mathf.Deg2Rad * radius;
        int pieces = Mathf.Max(2, Mathf.RoundToInt(len / 4f));
        for (int i = 0; i < pieces; i++)
        {
            Vector3 p0 = Polar(Mathf.Lerp(a0, a1, (float)i / pieces), radius, 0f);
            Vector3 p1 = Polar(Mathf.Lerp(a0, a1, (float)(i + 1) / pieces), radius, 0f);
            float g0 = TerrainY(p0.x, p0.z), g1 = TerrainY(p1.x, p1.z);
            float baseY = Mathf.Min(g0, g1) - 0.6f, top = Mathf.Max(g0, g1) + 2.3f;
            Vector3 mid = (p0 + p1) * 0.5f;
            Vector3 dir = p1 - p0;
            var m = Matrix4x4.TRS(new Vector3(mid.x, baseY, mid.z), Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z)), Vector3.one);
            float hl = dir.magnitude * 0.5f + 0.02f;
            float stoneH = Mathf.Max(g0, g1) - baseY + 0.45f;
            BoxWorld(stone, m, Vector3.zero, 0.42f, hl, stoneH);
            BoxWorld(plaster, m, new Vector3(0f, stoneH, 0f), 0.32f, hl, top - baseY - stoneH);
            BlockWorld(roof, m, new Vector3(0f, top - baseY, 0f), 0.75f, hl + 0.12f, 0.42f, 0.1f, hl + 0.12f);
        }
        PerimeterMesh(go, $"Perimeter_Wall_{perimMeshCounter + 1:000}_Stone", stone, pmStone, true);
        PerimeterMesh(go, $"Perimeter_Wall_{perimMeshCounter + 1:000}_Plaster", plaster, pmPlaster, true);
        PerimeterMesh(go, $"Perimeter_Wall_{perimMeshCounter + 1:000}_Roof", roof, pmRoof, true);
    }

    // ------------------------------------------------------------------ Level01 modeli kopyalama

    /// <summary>FBX parçalarını kopyalar; ilk parçanın alt-ortası köke gelir. sink: yüksekliğin bu oranı zemine gömülür.</summary>
    static GameObject PlaceFbx(Transform parent, string label, Vector3 pos, float yaw, float scale, float sink, bool shadows, params string[] parts)
    {
        var go = new GameObject($"{label}_{parent.childCount + 1:00}");
        go.transform.SetParent(parent, false);
        Bounds b = default;
        bool first = true;
        var copies = new List<Transform>();
        foreach (string spec in parts)
        {
            Transform src = FbxChild(spec);
            if (src == null) { Debug.LogWarning($"ArenaGreyboxTool: {spec} bulunamadı."); continue; }
            var copy = Object.Instantiate(src.gameObject, go.transform, false).transform;
            copy.name = src.name;
            copies.Add(copy);
            if (first) { var r = copy.GetComponentInChildren<Renderer>(); if (r != null) { b = r.bounds; first = false; } }
        }
        if (copies.Count == 0) { Object.DestroyImmediate(go); return null; }
        Vector3 offset = new Vector3(-b.center.x, -b.min.y - b.size.y * sink, -b.center.z);
        foreach (var c in copies) c.localPosition += offset;
        go.transform.localScale = Vector3.one * scale;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        float ground = GroundY(pos.x, pos.z);
        Vector2 half = new Vector2(b.extents.x, b.extents.z) * scale * 0.2f;
        for (int i = 0; i < 4; i++)
        {
            float x = pos.x + ((i & 1) == 0 ? -half.x : half.x), z = pos.z + ((i & 2) == 0 ? -half.y : half.y);
            ground = Mathf.Min(ground, GroundY(x, z));
        }
        go.transform.position = new Vector3(pos.x, ground, pos.z);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // ------------------------------------------------------------------ mesh yardımcıları

    static GameObject PerimeterMesh(Transform parent, string name, MeshBuilder mb, Material mat, bool collider)
    {
        perimMeshCounter++;
        if (mb.Count == 0) return null;
        return CreateMeshObject(parent, name, mb, mat, collider);
    }

    /// <summary>Yüzü yukarı bakan dörtgen (zemin).</summary>
    static void QuadUp(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Vector3 center = (a + b + c + d) * 0.25f;
        QuadOut(mb, a, b, c, d, center - Vector3.up * 10f);
    }

    /// <summary>Normali 'inside' noktasından uzağa bakacak şekilde dörtgen ekler.</summary>
    static void QuadOut(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
    {
        Vector3 n = Vector3.Cross(b - a, d - a);
        if (Vector3.Dot(n, (a + b + c + d) * 0.25f - inside) < 0f) mb.Quad(a, d, c, b);
        else mb.Quad(a, b, c, d);
    }

    static void TriOut(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f) mb.Tri(a, c, b);
        else mb.Tri(a, b, c);
    }

    /// <summary>Dönmüş kutu (m: yerel → dünya). b: alt yüz merkezi (yerel), hx/hz yarı ölçüler, h yükseklik.</summary>
    static void BoxWorld(MeshBuilder mb, Matrix4x4 m, Vector3 b, float hx, float hz, float h) => BlockWorld(mb, m, b, hx, hz, h, hx, hz);

    /// <summary>Dönmüş kesik piramit (ArenaDressingBuilder.Block'un dünya uzayı karşılığı).</summary>
    static void BlockWorld(MeshBuilder mb, Matrix4x4 m, Vector3 b, float hbx, float hbz, float h, float htx, float htz)
    {
        Vector3 C(int sx, int sy, int sz) =>
            m.MultiplyPoint3x4(b + new Vector3(sx * (sy > 0 ? htx : hbx), sy > 0 ? h : 0f, sz * (sy > 0 ? htz : hbz)));
        Vector3 inside = m.MultiplyPoint3x4(b + Vector3.up * h * 0.5f);
        QuadOut(mb, C(-1, 1, -1), C(-1, 1, 1), C(1, 1, 1), C(1, 1, -1), inside);
        QuadOut(mb, C(-1, -1, -1), C(1, -1, -1), C(1, -1, 1), C(-1, -1, 1), inside);
        QuadOut(mb, C(1, -1, -1), C(1, 1, -1), C(1, 1, 1), C(1, -1, 1), inside);
        QuadOut(mb, C(-1, -1, -1), C(-1, -1, 1), C(-1, 1, 1), C(-1, 1, -1), inside);
        QuadOut(mb, C(-1, -1, 1), C(1, -1, 1), C(1, 1, 1), C(-1, 1, 1), inside);
        QuadOut(mb, C(-1, -1, -1), C(-1, 1, -1), C(1, 1, -1), C(1, -1, -1), inside);
    }

    /// <summary>Beşik çatı: mahya yerel x boyunca. y: saçak yüksekliği, hx/hz saçaklı yarı ölçüler, rise mahya yüksekliği.</summary>
    static void Gable(MeshBuilder mb, Matrix4x4 m, float y, float hx, float hz, float rise)
    {
        Vector3 P(float x, float yy, float z) => m.MultiplyPoint3x4(new Vector3(x, yy, z));
        Vector3 inside = P(0f, y - 1f, 0f);
        Vector3 r0 = P(-hx, y + rise, 0f), r1 = P(hx, y + rise, 0f);
        QuadOut(mb, P(-hx, y, -hz), r0, r1, P(hx, y, -hz), inside);
        QuadOut(mb, P(-hx, y, hz), P(hx, y, hz), r1, r0, inside);
        TriOut(mb, P(-hx, y, -hz), P(-hx, y, hz), r0, inside);
        TriOut(mb, P(hx, y, -hz), P(hx, y, hz), r1, inside);
        // Alt yüz (saçak altı görünür)
        QuadOut(mb, P(-hx, y, -hz), P(hx, y, -hz), P(hx, y, hz), P(-hx, y, hz), P(0f, y + 1f, 0f));
    }

    // Bir kez alt bölünmüş ikosahedron (42 köşe, 80 üçgen): kaya, çalı ve ağaç tepesi için hafif, yuvarlak taban şekil.
    static List<Vector3> icoVerts;
    static List<int> icoTris;

    static void EnsureIco()
    {
        if (icoVerts != null) return;
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        icoVerts = new List<Vector3>
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        for (int i = 0; i < icoVerts.Count; i++) icoVerts[i] = icoVerts[i].normalized;
        var faces = new List<int>
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
        };
        var cache = new Dictionary<long, int>();
        int Mid(int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int i)) return i;
            icoVerts.Add(((icoVerts[a] + icoVerts[b]) * 0.5f).normalized);
            cache[key] = icoVerts.Count - 1;
            return icoVerts.Count - 1;
        }
        icoTris = new List<int>();
        for (int f = 0; f < faces.Count; f += 3)
        {
            int a = faces[f], b = faces[f + 1], c = faces[f + 2];
            int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
            icoTris.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
        }
    }

    static void Blob(MeshBuilder mb, Vector3 center, Vector3 size, float noise) => Blob(mb, center, size, noise, Quaternion.identity);

    /// <summary>Gürültüyle bozulmuş elipsoit; size tam çaplar (m). noise 0 = düzgün.</summary>
    static void Blob(MeshBuilder mb, Vector3 center, Vector3 size, float noise, Quaternion rot)
    {
        EnsureIco();
        float seed = Rand(0f, 100f);
        var pts = new Vector3[icoVerts.Count];
        for (int i = 0; i < icoVerts.Count; i++)
        {
            Vector3 v = icoVerts[i];
            float n = Mathf.PerlinNoise(v.x * 1.7f + seed, v.y * 1.7f + v.z * 1.3f + seed * 0.37f);
            v *= 1f + noise * (n - 0.5f) * 2f;
            pts[i] = center + rot * Vector3.Scale(v, size * 0.5f);
        }
        for (int i = 0; i < icoTris.Count; i += 3)
            TriOut(mb, pts[icoTris[i]], pts[icoTris[i + 1]], pts[icoTris[i + 2]], center);
    }
}
