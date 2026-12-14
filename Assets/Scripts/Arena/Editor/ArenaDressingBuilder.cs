using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ArenaGreyboxTool'un süsleme ve oynanış objesi kısmı (ArenaLayoutSettings.props).
/// - Yeniden kullanılan modeller: Level01 FBX'lerindeki objelerin kopyaları (torii, sakura, bambu, fener, basamak taşı,
///   mochi). Model, sınırlarının alt-ortası objenin kökünde olacak şekilde ortalanır; zemine en alçak noktadan oturur.
/// - Greybox yapılar (zirve tapınağı, köşk, ahşap iskele, kaya, direk) araçta üretilir; materyalleri Assets/Art/Arena/Greybox.
/// - Mochi ve yemek çubukları Arena_Gameplay grubundadır (statik değil). Mochi, Level01'in MochiBounce bileşenini ve
///   PropSettings'i, çubuklar Hazard_ChopstickPair prefab'ını kullanır.
/// </summary>
public static partial class ArenaGreyboxTool
{
    const string KitchenFbx = "Assets/Art/Blender/Level01_Kitchen/Level01_Kitchen_";
    const string ChopstickPrefab = "Assets/Prefabs/Hazards/Hazard_ChopstickPair.prefab";
    const string PropSettingsPath = "Assets/Settings/PropSettings.asset";
    const string HazardSettingsPath = "Assets/Settings/HazardSettings.asset";
    const string AmbienceSettingsPath = "Assets/Settings/AmbienceSettings.asset";
    const string RiverMaterialPath = "Assets/Art/Arena/Materials/M_Arena_SakuraRiver.mat";

    static Material matWood, matVermilion, matRoof, matPlaster, matRock;
    static readonly Dictionary<string, GameObject> fbxCache = new Dictionary<string, GameObject>();
    static int meshCounter;

    static void BuildDressing(Transform root, Material wood)
    {
        matWood = wood;
        matVermilion = GreyboxMaterial("M_Greybox_Vermilion", new Color(0.78f, 0.22f, 0.14f), null, false);
        matRoof = GreyboxMaterial("M_Greybox_Roof", new Color(0.24f, 0.27f, 0.31f), null, false);
        matPlaster = GreyboxMaterial("M_Greybox_Plaster", new Color(0.93f, 0.90f, 0.84f), null, false);
        matRock = GreyboxMaterial("M_Greybox_Rock", new Color(0.52f, 0.54f, 0.50f), null, false);
        fbxCache.Clear();
        meshCounter = 0;

        var dressing = new GameObject("Arena_Dressing").transform;
        dressing.SetParent(root, false);
        var gameplay = new GameObject("Arena_Gameplay").transform;
        gameplay.SetParent(root, false);

        foreach (var p in L.props)
        {
            GameObject go = null;
            switch (p.kind)
            {
                case ArenaLayoutSettings.PropKind.Torii:
                    // Modelde geçiş yönü yerel +x'tir; yaw geçiş yönü olarak verilir.
                    var tp = new ArenaLayoutSettings.Prop { kind = p.kind, position = p.position, yaw = p.yaw - 90f, size = p.size, variant = p.variant };
                    go = Model(dressing, "Torii", tp, true, "Architecture:ART_Terrace_Torii"); break;
                case ArenaLayoutSettings.PropKind.SakuraWeeping:
                    go = Model(dressing, "SakuraWeeping", p, true, "Nature:ART_Sakura_Weeping",
                               "Foliage:ART_Sakura_Weeping_Cards", "Foliage:ART_Sakura_Weeping_Shell"); break;
                case ArenaLayoutSettings.PropKind.SakuraFar:
                    int v = Mathf.Clamp(p.variant, 0, 3);
                    go = Model(dressing, "SakuraFar", p, true, $"Nature:ART_Sakura_Far_{v}_Wood",
                               $"Foliage:ART_Sakura_Far_{v}_Cards", $"Foliage:ART_Sakura_Far_{v}_Shell"); break;
                case ArenaLayoutSettings.PropKind.BambooGrove:
                    go = Model(dressing, "BambooGrove", p, true, "Nature:DEC_BambooGrove_Culms", "Nature:DEC_BambooGrove_Leaves"); break;
                case ArenaLayoutSettings.PropKind.StoneLantern:
                    go = Model(dressing, "StoneLantern", p, true, "Decor:KIT_Lantern_Street_01"); break;
                case ArenaLayoutSettings.PropKind.SteppingStone:
                    go = Model(dressing, "SteppingStone", p, true, $"Nature:KIT_SteppingStone_0{Mathf.Clamp(p.variant, 0, 7) + 1}"); break;
                case ArenaLayoutSettings.PropKind.Rock: go = Rock(dressing, p); break;
                case ArenaLayoutSettings.PropKind.Pavilion: go = Pavilion(dressing, p, false); break;
                case ArenaLayoutSettings.PropKind.SummitShrine: go = Pavilion(dressing, p, true); break;
                case ArenaLayoutSettings.PropKind.Deck: go = Deck(dressing, p); break;
                case ArenaLayoutSettings.PropKind.MochiPost: go = MochiPost(dressing, gameplay, p); break;
                case ArenaLayoutSettings.PropKind.Chopsticks: go = Chopsticks(gameplay, p); break;
            }
            if (go == null) Debug.LogWarning($"ArenaGreyboxTool: {p.kind} ({p.position}) kurulamadı.");
        }
    }

    // ------------------------------------------------------------------ yeniden kullanılan modeller

    static Transform FbxChild(string spec)
    {
        int c = spec.IndexOf(':');
        string module = spec.Substring(0, c), child = spec.Substring(c + 1);
        if (!fbxCache.TryGetValue(module, out GameObject fbx))
        {
            fbx = AssetDatabase.LoadAssetAtPath<GameObject>(KitchenFbx + module + ".fbx");
            fbxCache[module] = fbx;
        }
        return fbx != null ? fbx.transform.Find(child) : null;
    }

    /// <summary>Level01 FBX parçalarının kopyası; ilk parçanın alt-ortası köke gelir, en alçak zemine oturur.</summary>
    static GameObject Model(Transform parent, string label, ArenaLayoutSettings.Prop p, bool collider, params string[] parts)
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
            if (first)
            {
                var r = copy.GetComponentInChildren<Renderer>();
                if (r != null) { b = r.bounds; first = false; }
            }
            if (collider && copies.Count == 1)
                foreach (var mf in copy.GetComponentsInChildren<MeshFilter>())
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        if (copies.Count == 0) { Object.DestroyImmediate(go); return null; }
        Vector3 offset = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        foreach (var c in copies) c.localPosition += offset;

        float s = Mathf.Max(0.01f, p.size.x);
        go.transform.localScale = Vector3.one * s;
        go.transform.rotation = Quaternion.Euler(0f, p.yaw, 0f);
        Vector2 half = new Vector2(b.extents.x, b.extents.z) * s * 0.35f;
        go.transform.position = new Vector3(p.position.x, GroundMin(p.position.x, p.position.z, half, p.yaw) + p.position.y, p.position.z);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return go;
    }

    /// <summary>Merkez ve dönmüş dört iç noktadan en alçak zemin (model havada kalmasın).</summary>
    static float GroundMin(float x, float z, Vector2 half, float yaw)
    {
        float h = Height(x, z);
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 o = q * new Vector3((i & 1) == 0 ? -half.x : half.x, 0f, (i & 2) == 0 ? -half.y : half.y);
            h = Mathf.Min(h, Height(x + o.x, z + o.z));
        }
        return h;
    }

    // ------------------------------------------------------------------ greybox yapılar

    static GameObject Rock(Transform parent, ArenaLayoutSettings.Prop p)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = $"Rock_{parent.childCount:00}";
        go.transform.SetParent(parent, false);
        Object.DestroyImmediate(go.GetComponent<SphereCollider>());
        var mesh = go.GetComponent<MeshFilter>().sharedMesh;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = matRock;
        Vector3 size = new Vector3(p.size.x, p.size.x * 0.62f, p.size.x * 0.8f) * Mathf.Max(0.1f, p.size.y);
        go.transform.localScale = size;
        go.transform.rotation = Quaternion.Euler(0f, p.yaw, 6f);
        go.transform.position = new Vector3(p.position.x, Height(p.position.x, p.position.z) + size.y * 0.2f + p.position.y, p.position.z);
        return go;
    }

    /// <summary>Ahşap iskele/platform: üst yüzü mutlak y'de (position.y), altında ayaklar zemine iner.</summary>
    static GameObject Deck(Transform parent, ArenaLayoutSettings.Prop p)
    {
        var go = new GameObject($"Deck_{parent.childCount + 1:00}");
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(new Vector3(p.position.x, 0f, p.position.z), Quaternion.Euler(0f, p.yaw, 0f));
        var mb = new MeshBuilder();
        float top = p.position.y, w = p.size.x, t = Mathf.Max(0.15f, p.size.y), d = p.size.z;
        Block(mb, new Vector3(0f, top - t, 0f), w * 0.5f, d * 0.5f, t, w * 0.5f, d * 0.5f);
        for (int i = 0; i < 4; i++)
        {
            float lx = ((i & 1) == 0 ? -1f : 1f) * (w * 0.5f - 0.3f), lz = ((i & 2) == 0 ? -1f : 1f) * (d * 0.5f - 0.3f);
            Vector3 wp = go.transform.TransformPoint(new Vector3(lx, 0f, lz));
            float ground = Mathf.Min(Height(wp.x, wp.z), L.riverBedY) - 0.3f;
            if (Height(wp.x, wp.z) > top - t) continue;
            Block(mb, new Vector3(lx, ground, lz), 0.16f, 0.16f, top - t - ground, 0.16f, 0.16f);
        }
        MeshChild(go.transform, "Deck", mb, matWood, true);
        return go;
    }

    /// <summary>
    /// Köşk (azumaya) ya da zirve tapınağı. Köşk: ahşap zemin, dört direk, kırma çatı. Tapınak: vermilyon direkler,
    /// iki katlı çatı, sıvalı üst kat ve uzun tepe çubuğu (uzaktan görülen yön işareti). Zemin tapınakta yoktur
    /// (tabak zeminde kalır).
    /// </summary>
    static GameObject Pavilion(Transform parent, ArenaLayoutSettings.Prop p, bool shrine)
    {
        var go = new GameObject(shrine ? "SummitShrine" : $"Pavilion_{parent.childCount + 1:00}");
        go.transform.SetParent(parent, false);
        float baseY = Height(p.position.x, p.position.z) + p.position.y;
        go.transform.SetPositionAndRotation(new Vector3(p.position.x, baseY, p.position.z), Quaternion.Euler(0f, p.yaw, 0f));
        float w = p.size.x * 0.5f, d = p.size.z * 0.5f;
        var posts = new MeshBuilder();
        var roof = new MeshBuilder();
        var floor = new MeshBuilder();
        var plaster = new MeshBuilder();
        float floorH = shrine ? 0f : Mathf.Max(0.1f, p.size.y);
        if (!shrine)
            Block(floor, new Vector3(0f, -1f, 0f), w, d, 1f + floorH, w, d);
        float postH = shrine ? 4.2f : 3f, post = shrine ? 0.24f : 0.16f;
        float px = w - (shrine ? 0.5f : 0.35f), pz = d - (shrine ? 0.5f : 0.35f);
        for (int i = 0; i < 4; i++)
        {
            float lx = (i & 1) == 0 ? -px : px, lz = (i & 2) == 0 ? -pz : pz;
            Block(posts, new Vector3(lx, floorH, lz), post, post, postH, post, post);
        }
        float beamY = floorH + postH - 0.35f;
        Block(posts, new Vector3(0f, beamY, -pz), px + post, 0.14f, 0.35f, px + post, 0.14f);
        Block(posts, new Vector3(0f, beamY, pz), px + post, 0.14f, 0.35f, px + post, 0.14f);
        Block(posts, new Vector3(-px, beamY, 0f), 0.14f, pz + post, 0.35f, 0.14f, pz + post);
        Block(posts, new Vector3(px, beamY, 0f), 0.14f, pz + post, 0.35f, 0.14f, pz + post);

        float roofY = floorH + postH, over = shrine ? 1.6f : 1.1f;
        float r1 = shrine ? 1.5f : 1.3f;
        Block(roof, new Vector3(0f, roofY, 0f), w + over, d + over, r1, w * 0.3f, d * 0.3f);
        if (shrine)
        {
            float y2 = roofY + r1;
            Block(plaster, new Vector3(0f, y2, 0f), w * 0.42f, d * 0.42f, 1.5f, w * 0.42f, d * 0.42f);
            Block(roof, new Vector3(0f, y2 + 1.5f, 0f), w * 0.42f + 1.3f, d * 0.42f + 1.3f, 1.3f, 0.5f, 0.5f);
            float y3 = y2 + 2.8f;
            Block(posts, new Vector3(0f, y3, 0f), 0.13f, 0.13f, 2.6f, 0.08f, 0.08f);
            for (int i = 0; i < 4; i++)
                Block(posts, new Vector3(0f, y3 + 0.45f + i * 0.5f, 0f), 0.42f - i * 0.06f, 0.42f - i * 0.06f, 0.1f,
                      0.42f - i * 0.06f, 0.42f - i * 0.06f);
        }
        MeshChild(go.transform, "Posts", posts, shrine ? matVermilion : matWood, true);
        MeshChild(go.transform, "Roof", roof, matRoof, true);
        if (!shrine) MeshChild(go.transform, "Floor", floor, matWood, true);
        if (shrine) MeshChild(go.transform, "UpperWalls", plaster, matPlaster, true);
        return go;
    }

    /// <summary>Mochi direği: ahşap direk ve başlık (üst yüzü position.y), üstünde Level01 mochi'si (MochiBounce).</summary>
    static GameObject MochiPost(Transform dressing, Transform gameplay, ArenaLayoutSettings.Prop p)
    {
        float top = p.position.y;
        float ground = Height(p.position.x, p.position.z);
        if (ground > top - 0.05f)
            Debug.LogWarning($"ArenaGreyboxTool: mochi direği ({p.position.x}, {p.position.z}) zeminin altında kalıyor " +
                             $"(zemin {ground:F2}, direk {top:F2}); mochi zemine konur.");
        top = Mathf.Max(top, ground);
        if (top - ground > 0.1f)
        {
            var postGo = new GameObject($"MochiPost_{dressing.childCount + 1:00}");
            postGo.transform.SetParent(dressing, false);
            postGo.transform.SetPositionAndRotation(new Vector3(p.position.x, 0f, p.position.z), Quaternion.Euler(0f, p.yaw, 0f));
            var mb = new MeshBuilder();
            Block(mb, new Vector3(0f, ground - 0.5f, 0f), 0.45f, 0.45f, top - ground + 0.3f, 0.45f, 0.45f);
            Block(mb, new Vector3(0f, top - 0.22f, 0f), 1.35f, 1.35f, 0.22f, 1.35f, 1.35f);
            MeshChild(postGo.transform, "Post", mb, matWood, true);
        }

        Transform src = FbxChild("Gameplay:GP_Mochi_0" + (p.variant % 2 + 1));
        if (src == null) return null;
        var mochi = new GameObject($"Mochi_{gameplay.childCount + 1:00}");
        mochi.transform.SetParent(gameplay, false);
        mochi.transform.SetPositionAndRotation(new Vector3(p.position.x, top, p.position.z), Quaternion.Euler(0f, p.yaw, 0f));
        var visual = Object.Instantiate(src.gameObject, mochi.transform, false).transform;
        visual.name = "Visual";
        visual.localRotation = src.localRotation;
        Bounds b = visual.GetComponentInChildren<Renderer>().bounds;
        visual.position += new Vector3(mochi.transform.position.x - b.center.x, top - b.min.y, mochi.transform.position.z - b.center.z);

        var col = new GameObject("Mochi_COL");
        col.transform.SetParent(mochi.transform, false);
        col.transform.SetPositionAndRotation(visual.position, visual.rotation);
        col.transform.localScale = visual.localScale;
        var mc = col.AddComponent<MeshCollider>();
        mc.sharedMesh = visual.GetComponentInChildren<MeshFilter>().sharedMesh;
        mc.convex = true;
        var bounce = col.AddComponent<MochiBounce>();
        var so = new SerializedObject(bounce);
        so.FindProperty("settings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PropSettings>(PropSettingsPath);
        so.FindProperty("visual").objectReferenceValue = visual;
        so.ApplyModifiedPropertiesWithoutUndo();
        return mochi;
    }

    /// <summary>Dönen yemek çubukları; dönme ekseni zeminin normali (rampa eğimine uyar).</summary>
    static GameObject Chopsticks(Transform gameplay, ArenaLayoutSettings.Prop p)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChopstickPrefab);
        if (prefab == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gameplay);
        go.name = $"Chopsticks_{gameplay.childCount:00}";
        float x = p.position.x, z = p.position.z;
        const float e = 0.5f;
        Vector3 n = new Vector3(Height(x - e, z) - Height(x + e, z), 2f * e, Height(x, z - e) - Height(x, z + e)).normalized;
        go.transform.SetPositionAndRotation(new Vector3(x, Height(x, z) + p.position.y, z),
                                            Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, p.yaw, 0f));
        var spin = go.GetComponent<SpinningChopsticks>();
        if (spin != null && spin.Settings == null)
        {
            var so = new SerializedObject(spin);
            so.FindProperty("settings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<HazardSettings>(HazardSettingsPath);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        if (p.size.x > 0f && spin != null && !Mathf.Approximately(p.size.x, 1f))
        {
            var so = new SerializedObject(spin);
            so.FindProperty("speedMultiplier").floatValue = p.size.x;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return go;
    }

    // ------------------------------------------------------------------ sakura nehri: materyal ve akan yapraklar

    /// <summary>
    /// Yumuşak, yarı saydam pembe su (Temari/Liquid). Asset varsa olduğu gibi kullanılır: ekip arkadaşının
    /// materyal ayarları korunur. Soya kaplaması yoktur; nehir yalnızca görseldir.
    /// </summary>
    static Material SakuraRiverMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(RiverMaterialPath);
        if (mat != null) return mat;
        EnsureFolder("Assets/Art/Arena/Materials");
        Shader sh = Shader.Find("Temari/Liquid");
        mat = new Material(sh != null ? sh : Shader.Find("Standard")) { name = "M_Arena_SakuraRiver" };
        mat.SetColor("_ShallowColor", new Color(1f, 0.80f, 0.88f, 0.42f));
        mat.SetColor("_DeepColor", new Color(0.93f, 0.55f, 0.72f, 0.86f));
        mat.SetFloat("_DepthRange", 0.9f);
        mat.SetColor("_EdgeColor", new Color(1f, 0.95f, 0.98f, 1f));
        mat.SetFloat("_EdgeWidth", 0.22f);
        mat.SetFloat("_Gloss", 0.95f);
        mat.SetColor("_SpecColor2", new Color(0.96f, 0.90f, 1f, 1f));   // inci gibi, hafif lavanta parlama
        mat.SetFloat("_Reflection", 0.55f);
        mat.SetFloat("_RippleScale", 0.7f);
        mat.SetFloat("_RippleSpeed", 0.25f);
        mat.SetFloat("_RippleStrength", 0.14f);
        AssetDatabase.CreateAsset(mat, RiverMaterialPath);
        return mat;
    }

    static void AddRiverContact(GameObject surface)
    {
        var ls = surface.AddComponent<LiquidSurface>();
        var so = new SerializedObject(ls);
        so.FindProperty("settings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AmbienceSettings>(AmbienceSettingsPath);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Her nehir parçasında suyun üstünde akıntı yönünde yavaşça süzülen sakura yaprakları (Level01 yaprak mesh'leri).</summary>
    static void BuildRiverPetals(Transform riverGroup)
    {
        var leafMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Leaves/M_Leaf.mat");
        var meshes = new List<Mesh>();
        foreach (string n in new[] { "A", "B", "C" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Art/Leaves/Leaf_Petal_{n}.asset");
            if (m != null) meshes.Add(m);
        }
        if (leafMat == null || meshes.Count == 0 || L.riverPetalRate <= 0f) return;
        var group = new GameObject("Arena_RiverPetals").transform;
        group.SetParent(riverGroup, false);
        var colors = new Gradient();
        colors.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.86f, 0.91f), 0f), new GradientColorKey(new Color(0.98f, 0.70f, 0.80f), 0.5f),
                               new GradientColorKey(new Color(1f, 0.95f, 0.96f), 1f) },
                       new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        // Spline sık örneklenmiştir: yayıcılar ~4.5 m'lik parçalara konur (parça kısa olduğundan viraj dışına taşmaz).
        int emitters = 0;
        for (int i = 0, j; i < river.Count - 1; i = j)
        {
            float acc = 0f;
            for (j = i + 1; j < river.Count - 1 && acc < 4.5f; j++)
                acc += Vector2.Distance(new Vector2(river[j - 1].x, river[j - 1].z), new Vector2(river[j].x, river[j].z));
            Vector2 a = new Vector2(river[i].x, river[i].z), b = new Vector2(river[j].x, river[j].z);
            float len = Vector2.Distance(a, b);
            if (len < 0.5f) continue;
            Vector2 mid = (a + b) * 0.5f;
            var go = new GameObject($"Petals_{++emitters:00}");
            go.transform.SetParent(group, false);
            go.transform.SetPositionAndRotation(new Vector3(mid.x, L.riverWaterY + 0.03f, mid.y),
                                                Quaternion.LookRotation(new Vector3(b.x - a.x, 0f, b.y - a.y)));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = len / Mathf.Max(0.05f, L.riverPetalSpeed);
            main.startSpeed = L.riverPetalSpeed;
            main.startSize = new ParticleSystem.MinMaxCurve(L.riverPetalSize.x, L.riverPetalSize.y);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(90f * Mathf.Deg2Rad);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 360f * Mathf.Deg2Rad);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f);
            main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            var emission = ps.emission;
            emission.rateOverTime = L.riverPetalRate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(RiverWaterHalf(mid) * 1.2f, 0f, 0.5f);
            shape.position = new Vector3(0f, 0f, -len * 0.5f);
            shape.randomDirectionAmount = 0f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            rot.y = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            rot.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.08f, 1f), new Keyframe(0.9f, 1f), new Keyframe(1f, 0f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, curve);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.SetMeshes(meshes.ToArray());
            r.sharedMaterial = leafMat;
            r.alignment = ParticleSystemRenderSpace.World;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            ps.Play();
        }
    }

    // ------------------------------------------------------------------ yardımcılar

    static void MeshChild(Transform parent, string name, MeshBuilder mb, Material mat, bool collider)
    {
        meshCounter++;
        var go = CreateMeshObject(parent, $"Arena_Prop_{meshCounter:000}_{name}", mb, mat, collider);
        go.name = name;
    }

    /// <summary>
    /// Kesik piramit blok (kutu: alt ve üst yarı ölçüler eşit). b: alt yüzün merkezi (yerel), h: yükseklik.
    /// Yüzler dışa bakar.
    /// </summary>
    static void Block(MeshBuilder mb, Vector3 b, float hbx, float hbz, float h, float htx, float htz)
    {
        Vector3 C(int sx, int sy, int sz) =>
            b + new Vector3(sx * (sy > 0 ? htx : hbx), sy > 0 ? h : 0f, sz * (sy > 0 ? htz : hbz));
        mb.Quad(C(-1, 1, -1), C(-1, 1, 1), C(1, 1, 1), C(1, 1, -1));         // üst
        mb.Quad(C(-1, -1, -1), C(1, -1, -1), C(1, -1, 1), C(-1, -1, 1));     // alt
        mb.Quad(C(1, -1, -1), C(1, 1, -1), C(1, 1, 1), C(1, -1, 1));         // +x
        mb.Quad(C(-1, -1, -1), C(-1, -1, 1), C(-1, 1, 1), C(-1, 1, -1));     // -x
        mb.Quad(C(-1, -1, 1), C(1, -1, 1), C(1, 1, 1), C(-1, 1, 1));         // +z
        mb.Quad(C(-1, -1, -1), C(-1, 1, -1), C(1, 1, -1), C(1, -1, -1));     // -z
    }

    static ArenaLayoutSettings.Prop P(ArenaLayoutSettings.PropKind k, float x, float z, float y = 0f, float yaw = 0f,
                                      float sx = 1f, float sy = 1f, float sz = 1f, int variant = 0) =>
        new ArenaLayoutSettings.Prop { kind = k, position = new Vector3(x, y, z), yaw = yaw, size = new Vector3(sx, sy, sz), variant = variant };

    /// <summary>Kutupsal nokta: açı derece (+x = 0, saat yönünün tersi, +z'ye doğru), yarıçap ve yükseklik.</summary>
    static Vector3 Polar(float deg, float r, float y)
    {
        float a = deg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
    }
}
