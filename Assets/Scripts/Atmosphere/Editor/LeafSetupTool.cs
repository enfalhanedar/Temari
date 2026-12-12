using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Menü: Temari > Setup Leaves
/// - Ana menü sahnesinde: kameranın önündeki "SakuraPetals" parçacıklarını 3D sakura yapraklarına çevirir.
/// - Level sahnesinde: her sakura ağacının tacından düşen yaprak yayıcıları kurar ("Atmosphere" objesi altında,
///   FallingLeaves prefab'ının kopyaları; sahneye yalnızca ağaca özgü değerler yazılır).
/// - İki sahnede de rüzgâr ekler (WindZone + WindGusts): yapraklar esintiyle sürüklenir.
/// Gerekli asset'leri ilk çalıştırmada üretir: Assets/Settings/LeafSettings.asset, yaprak mesh'leri ve dokusu,
/// materyal (Assets/Art/Leaves). Ayar değiştirilince araç tekrar çalıştırılır; yayıcılar baştan kurulur (Undo ile geri alınır).
/// </summary>
public static class LeafSetupTool
{
    const string SettingsPath = "Assets/Settings/LeafSettings.asset";
    const string Folder = "Assets/Art/Leaves";
    const string RootName = "Atmosphere";
    const string WindName = "Wind";

    [MenuItem("Temari/Setup Leaves")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool menu = Object.FindObjectOfType<MainMenuView>(true) != null;
        bool level = Object.FindObjectOfType<GameManager>(true) != null;
        if (!menu && !level)
        {
            Warn($"'{scene.name}' ne ana menü ne level sahnesi. Ana menü ya da level sahnesini açıp tekrar çalıştırın.");
            return;
        }

        LeafSettings settings = EnsureAssets();
        int count = menu ? SetupMenu(settings) : SetupLevel(settings);
        EnsureWind(settings);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Yapraklar kuruldu ({(menu ? "ana menü" : "level")}): {count} yayıcı. Ayarlar: {SettingsPath}", settings);
        if (!Application.isBatchMode &&
            EditorUtility.DisplayDialog("Setup Leaves", "Yapraklar ve rüzgâr sahneye eklendi. Sahne şimdi kaydedilsin mi?", "Kaydet", "Sonra"))
            EditorSceneManager.SaveScene(scene);
    }

    // ------------------------------------------------------------------ sahneler

    static int SetupMenu(LeafSettings s)
    {
        ParticleSystem petals = null;
        foreach (ParticleSystem ps in Object.FindObjectsOfType<ParticleSystem>(true))
            if (ps.name == "SakuraPetals") petals = ps;
        if (petals == null) { Warn("Ana menüde 'SakuraPetals' bulunamadı (Temari > Setup Main Menu kurar)."); return 0; }
        Undo.RecordObject(petals, "Setup Leaves");
        Undo.RecordObject(petals.transform, "Setup Leaves");
        Undo.RecordObject(petals.GetComponent<ParticleSystemRenderer>(), "Setup Leaves");
        ConfigureMenu(petals, s);
        return 1;
    }

    /// <summary>Setup Main Menu, sahneyi yeniden kurarken yaprakları da 3D yapsın diye (asset'leri gerekirse üretir).</summary>
    public static void ApplyToMenuPetals(ParticleSystem ps) => ConfigureMenu(ps, EnsureAssets());

    /// <summary>Ana menü yaprakları: kameranın önünde geniş bir kutudan, rüzgâr yönünde süzülerek düşer.</summary>
    public static void ConfigureMenu(ParticleSystem ps, LeafSettings s)
    {
        Configure(ps, s, s.menuLifetime, s.menuLeafSize, s.menuRate, 200, new Vector2(0.35f, 0.7f), ParticleSystemCullingMode.AlwaysSimulate, 0.25f);
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(14f, 1f, 6f);
        // Yayıcı kameranın biraz üstünde ve önünde: yapraklar görüş alanının içinden süzülerek geçer.
        ps.transform.localPosition = new Vector3(0f, 3f, 6f);
        var main = ps.main; main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
        // Menüde rüzgâr yönünde hafif bir akış: yapraklar ekranın bir yanından öbürüne süzülür.
        var v = ps.velocityOverLifetime;
        v.x = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        v.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
    }

    static int SetupLevel(LeafSettings s)
    {
        Transform root = FindRoot(RootName);
        if (root == null)
        {
            root = new GameObject(RootName).transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Setup Leaves");
        }
        // Artımlı: var olan yayıcılar korunur (LevelBuildLedger). Unity'de taşınan yayıcı yerinde kalır, silinen yeniden
        // kurulmaz; ağacı Blender'da kaldırılan yayıcı, elle düzenlenmediyse kaldırılır.
        var session = new LevelBuildSession(LevelBuildSession.EnsureLedger(root.gameObject, "Setup Leaves"), "Setup Leaves");

        // Bütün ayarlar tek bir prefab'da: sahneye yalnızca ağaca özgü konum, taç boyutu ve düşüş süresi yazılır
        // (parçacık sisteminin tamamı her ağaç için sahne dosyasına yazılsaydı dosya çok büyürdü).
        GameObject prefab = EnsureTreePrefab(s);
        int count = 0;
        var cardTrees = new HashSet<string>();
        foreach (var tree in FindTrees(cardTrees))
        {
            Bounds canopy = tree.Value;
            float groundY = canopy.min.y - 4f;
            if (Physics.Raycast(new Vector3(canopy.center.x, canopy.min.y - 0.1f, canopy.center.z), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore))
                groundY = hit.point.y;
            string name = "FallingLeaves_" + tree.Key;
            Transform existing = root.Find(name);
            GameObject go;
            if (existing != null) { go = existing.gameObject; session.Claim(name); }
            else
            {
                if (session.WasDeleted(name)) continue;   // Unity'de silinmiş
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.gameObject.scene);
                go.name = name;
                Undo.RegisterCreatedObjectUndo(go, "Setup Leaves");
                go.transform.SetParent(root, false);
                session.RegisterCreated(name);
            }
            // Yayıcı tacın alt yarısında: yapraklar dalların arasından düşüyormuş gibi.
            session.Place(go.transform, name, new Vector3(canopy.center.x, Mathf.Lerp(canopy.min.y, canopy.center.y, 0.6f), canopy.center.z),
                          go.transform.rotation);
            Undo.RecordObject(go.GetComponent<ParticleSystem>(), "Setup Leaves");
            float height = Mathf.Max(0.5f, go.transform.position.y - groundY);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(height / s.fallSpeed.y, height / s.fallSpeed.x);
            var shape = ps.shape;
            shape.scale = new Vector3(canopy.size.x * 0.75f, canopy.size.y * 0.35f, canopy.size.z * 0.75f);
            // Mutfak ağaçlarının (yaprak kartlı) tacı Momentum'dakinden çok daha geniş; ayarlar ~6x6 m taç içindir.
            // Yoğunluk taç alanıyla ölçeklenir, yoksa geniş tacın altında birkaç yaprak kaybolur. Momentum değişmez.
            if (cardTrees.Contains(tree.Key))
            {
                float area = shape.scale.x * shape.scale.z;
                float factor = Mathf.Clamp(area / s.cardTreeReferenceArea, 1f, s.cardTreeMaxDensity);
                var emission = ps.emission;
                emission.rateOverTime = s.leavesPerTreePerSecond * factor;
                main.maxParticles = Mathf.Min(s.cardTreeMaxLeaves, Mathf.CeilToInt(s.maxPerTree * factor));
                main.startSize = new ParticleSystem.MinMaxCurve(s.treeLeafSize.x * s.cardTreeLeafScale, s.treeLeafSize.y * s.cardTreeLeafScale);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(ps);
            count++;
        }
        if (count == 0) Warn("Sahnede sakura ağacı bulunamadı (M_Blossom materyalli taç).");
        session.Sweep(root);
        Debug.Log("Yaprak yayıcıları: " + session.Summary());
        return count;
    }

    /// <summary>
    /// Ağaç yaprak yayıcısının prefab'ı (Assets/Prefabs/Atmosphere/FallingLeaves.prefab). Her çalıştırmada ayarlardan
    /// yeniden kurulur: LeafSettings'teki değişiklikler bütün ağaçlara birlikte geçer.
    /// </summary>
    static GameObject EnsureTreePrefab(LeafSettings s)
    {
        const string folder = "Assets/Prefabs/Atmosphere";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Atmosphere");
        var go = new GameObject("FallingLeaves");
        try
        {
            var ps = go.AddComponent<ParticleSystem>();
            // Düşüş süresi ve taç boyutu her ağaçta ayrıca verilir; buradakiler yalnızca varsayılan.
            Configure(ps, s, new Vector2(6f, 10f), s.treeLeafSize, s.leavesPerTreePerSecond, s.maxPerTree, s.fallSpeed,
                      ParticleSystemCullingMode.Pause, s.windInfluence);
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(4f, 1f, 4f);
            return PrefabUtility.SaveAsPrefabAsset(go, $"{folder}/FallingLeaves.prefab");
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    /// <summary>
    /// Sakura taçları, adlarının ağaç kısmına göre gruplanır:
    /// - Momentum Arena: M_Blossom materyalli parçalar (DC_Sakura03_Blossom2 → DC_Sakura03).
    /// - Mutfak: AM_SakuraCards materyalli yaprak kartları (GP_SakuraTree_Cards → GP_SakuraTree).
    /// </summary>
    static Dictionary<string, Bounds> FindTrees(HashSet<string> cardTrees)
    {
        var trees = new Dictionary<string, Bounds>();
        foreach (MeshRenderer r in Object.FindObjectsOfType<MeshRenderer>())
        {
            if (r.sharedMaterial == null) continue;
            string mat = r.sharedMaterial.name;
            bool cards = mat.StartsWith("AM_SakuraCards");
            if (!cards && !mat.StartsWith("M_Blossom")) continue;
            string key = r.name;
            int cut = key.IndexOf(cards ? "_Cards" : "_Blossom");
            if (cut > 0) key = key.Substring(0, cut);
            if (cards) cardTrees.Add(key);
            if (trees.TryGetValue(key, out Bounds b)) { b.Encapsulate(r.bounds); trees[key] = b; }
            else trees[key] = r.bounds;
        }
        return trees;
    }

    static void EnsureWind(LeafSettings s)
    {
        Transform wind = FindRoot(WindName);
        if (wind == null)
        {
            wind = new GameObject(WindName).transform;
            Undo.RegisterCreatedObjectUndo(wind.gameObject, "Setup Leaves");
            Transform root = FindRoot(RootName);
            if (root != null) wind.SetParent(root, false);
        }
        WindZone zone = wind.GetComponent<WindZone>();
        if (zone == null) zone = Undo.AddComponent<WindZone>(wind.gameObject);
        zone.mode = WindZoneMode.Directional;
        zone.windMain = s.windBase;
        zone.windTurbulence = 0.3f;
        zone.windPulseMagnitude = 0f;
        WindGusts gusts = wind.GetComponent<WindGusts>();
        if (gusts == null) gusts = Undo.AddComponent<WindGusts>(wind.gameObject);
        // Rüzgâr shader'lara da geçer (Temari/Foliage, Cloth, Liquid). Ayar asset'i yoksa varsayılanlarla çalışır.
        ShaderWind shaderWind = wind.GetComponent<ShaderWind>();
        if (shaderWind == null) shaderWind = Undo.AddComponent<ShaderWind>(wind.gameObject);
        var ambience = AssetDatabase.LoadAssetAtPath<AmbienceSettings>("Assets/Settings/AmbienceSettings.asset");
        if (ambience != null)
        {
            var sw = new SerializedObject(shaderWind);
            sw.FindProperty("settings").objectReferenceValue = ambience;
            sw.ApplyModifiedProperties();
        }
        var so = new SerializedObject(gusts);
        so.FindProperty("settings").objectReferenceValue = s;
        so.ApplyModifiedProperties();
    }

    static Transform FindRoot(string name)
    {
        foreach (Transform t in Object.FindObjectsOfType<Transform>(true))
            if (t.name == name && t.gameObject.scene.IsValid()) return t;
        return null;
    }

    // ------------------------------------------------------------------ parçacık ayarları

    /// <summary>
    /// Ortak yaprak davranışı: 3D rastgele duruş ve dönüş, aşağı süzülme, gürültüyle salınma, rüzgârla sürüklenme,
    /// doğarken büyüme ve ömrünün sonunda küçülerek kaybolma (saydamlaşma yok). Mesh parçacık.
    /// </summary>
    static void Configure(ParticleSystem ps, LeafSettings s, Vector2 lifetime, Vector2 size, float rate, int max,
                          Vector2 fall, ParticleSystemCullingMode culling, float windInfluence)
    {
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(s.colors) { mode = ParticleSystemGradientMode.RandomColor };
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = max;
        main.cullingMode = culling;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = rate;

        // Hız eğrilerinin hepsi aynı modda olmalı (iki sabit arası).
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        velocity.y = new ParticleSystem.MinMaxCurve(-fall.y, -fall.x);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = s.flutterStrength;
        noise.frequency = s.flutterFrequency;
        noise.scrollSpeed = 0.4f;
        noise.damping = true;
        noise.quality = ParticleSystemNoiseQuality.Medium;

        var rotation = ps.rotationOverLifetime;
        rotation.enabled = true;
        rotation.separateAxes = true;
        rotation.x = new ParticleSystem.MinMaxCurve(-s.spin, s.spin);
        rotation.y = new ParticleSystem.MinMaxCurve(-s.spin, s.spin);
        rotation.z = new ParticleSystem.MinMaxCurve(-s.spin, s.spin);

        var forces = ps.externalForces;
        forces.enabled = true;
        forces.multiplier = windInfluence;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.3f), new Keyframe(0.08f, 1f), new Keyframe(0.88f, 1f), new Keyframe(1f, 0f)));

        var color = ps.colorOverLifetime;
        color.enabled = false;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.SetMeshes(s.meshes);
        renderer.sharedMaterial = s.material;
        renderer.alignment = ParticleSystemRenderSpace.World;
        // GPU instancing bu parçacık shader'ıyla (Built-in, mesh parçacık) hiçbir şey çizmiyor; yaprak sayısı az
        // olduğu için Unity'nin olağan parçacık toplu çizimi yeterli.
        renderer.enableGPUInstancing = false;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = true;
        renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal,
            ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
        });
    }

    // ------------------------------------------------------------------ asset'ler

    static LeafSettings EnsureAssets()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art", "Leaves");
        var s = AssetDatabase.LoadAssetAtPath<LeafSettings>(SettingsPath);
        if (s == null)
        {
            s = ScriptableObject.CreateInstance<LeafSettings>();
            AssetDatabase.CreateAsset(s, SettingsPath);
        }
        if (s.meshes == null || s.meshes.Length == 0 || System.Array.Exists(s.meshes, m => m == null))
            s.meshes = new[]
            {
                SaveMesh(PetalMesh("Leaf_Petal_A", curl: 0.10f, bend: 0.12f, notch: 0.09f)),
                SaveMesh(PetalMesh("Leaf_Petal_B", curl: 0.16f, bend: -0.08f, notch: 0.06f)),
                SaveMesh(PetalMesh("Leaf_Petal_C", curl: 0.06f, bend: 0.2f, notch: 0.11f)),
            };
        if (s.material == null) s.material = LeafMaterial();
        EditorUtility.SetDirty(s);
        AssetDatabase.SaveAssets();
        return s;
    }

    static Mesh SaveMesh(Mesh mesh)
    {
        string path = $"{Folder}/{mesh.name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    /// <summary>
    /// Sakura yaprağı: boyu 1, ucunda küçük bir çentik olan oval yaprak; enine hafif çanak (curl), boyuna hafif kavis
    /// (bend). İki yüzlü (arka yüz ayrı üçgenlerle), böylece iki taraftan da doğru aydınlanır. Merkezi ortadadır.
    /// </summary>
    static Mesh PetalMesh(string name, float curl, float bend, float notch)
    {
        const int rows = 10, cols = 6;
        var front = new List<Vector3>();
        var uv = new List<Vector2>();
        for (int r = 0; r <= rows; r++)
        {
            float v = r / (float)rows;
            float width = 0.36f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.04f, 0.94f, v)), 0.65f);
            for (int c = 0; c <= cols; c++)
            {
                float u = c / (float)cols * 2f - 1f;
                float x = u * width;
                float y = v - notch * (1f - Mathf.Abs(u)) * Mathf.Pow(v, 8f) - 0.5f;   // uçta ortası geride: çentik
                float z = curl * u * u * (width / 0.36f) + bend * (v - 0.5f) * (v - 0.5f);
                front.Add(new Vector3(x, y, z));
                uv.Add(new Vector2((u + 1f) * 0.5f, v));
            }
        }
        var tris = new List<int>();
        int stride = cols + 1;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                int a = r * stride + c, b = a + 1, d = a + stride, e = d + 1;
                tris.AddRange(new[] { a, d, b, b, d, e });
            }
        // Arka yüz: aynı köşeler, ters sırada üçgenler.
        int n = front.Count;
        var vertices = new List<Vector3>(front); vertices.AddRange(front);
        var uvs = new List<Vector2>(uv); uvs.AddRange(uv);
        int count = tris.Count;
        for (int i = 0; i < count; i += 3) tris.AddRange(new[] { tris[i] + n, tris[i + 2] + n, tris[i + 1] + n });
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Işık alan parçacık materyali; dokusu yaprağın tabanından ucuna hafif renk geçişi ve ince damar.</summary>
    static Material LeafMaterial()
    {
        string texPath = $"{Folder}/T_LeafPetal.png";
        const int w = 64, h = 128;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1), v = y / (float)(h - 1);
                Color baseColor = Color.Lerp(new Color(1f, 0.98f, 0.94f), new Color(1f, 0.9f, 0.93f), v);
                float vein = Mathf.Exp(-Mathf.Pow((u - 0.5f) * 40f, 2f)) * Mathf.Lerp(0.6f, 0.1f, v);
                float edge = Mathf.SmoothStep(0.75f, 1f, Mathf.Abs(u - 0.5f) * 2f);
                Color c = Color.Lerp(baseColor, new Color(0.95f, 0.8f, 0.86f), edge * 0.7f);
                c = Color.Lerp(c, new Color(0.93f, 0.82f, 0.86f), vein);
                tex.SetPixel(x, y, c);
            }
        File.WriteAllBytes(texPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        string matPath = $"{Folder}/M_Leaf.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m != null) return m;
        Shader shader = Shader.Find("Particles/Standard Surface");
        m = new Material(shader) { name = "M_Leaf", enableInstancing = true };
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.25f);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", (float)CullMode.Back);
        AssetDatabase.CreateAsset(m, matPath);
        return m;
    }

    static void Warn(string message)
    {
        Debug.LogWarning("Setup Leaves: " + message);
        if (!Application.isBatchMode) EditorUtility.DisplayDialog("Setup Leaves", message, "Tamam");
    }
}
