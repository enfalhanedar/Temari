using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menü: Temari > SE417 > Generate Arena Greybox. Yalnız SE417_OpenArena sahnesi açıkken çalışır.
/// Greybox'ı ArenaLayoutSettings'ten (Assets/Settings/Arena/ArenaLayout.asset) üretir. Asset yoksa ya da
/// layoutVersion eskiyse, varsayılan yerleşimle yenilenir.
/// - Arena_Terrain: kendi TerrainData'sını kullanır (Assets/Art/Arena/Greybox); başka levelin terrain'ine dokunmaz.
///   lockTerrain açıkken yükseklikler yeniden yazılmaz.
/// - Arena_Bridges, Arena_River (greybox yüzey, collider'sız) ve Arena_SafetyWall (görünmez) her çalıştırmada
///   silinip yeniden üretilir. Elle eklenecek objeler bu grupların dışına konmalıdır. Kicker'lar terrain'in parçasıdır.
/// - Mesh'ler ve materyaller Assets/Art/Arena/Greybox altına kaydedilir. Sahneyi kullanıcı kaydeder.
/// - Objeler ışık bake'i ve light probe'lar için statik işaretlenir.
/// </summary>
public static partial class ArenaGreyboxTool
{
    const string SceneName = "SE417_OpenArena";
    const string LayoutPath = "Assets/Settings/Arena/ArenaLayout.asset";
    const string ArtFolder = "Assets/Art/Arena/Greybox";
    const string RootName = "Arena_Greybox";
    const int LayoutVersion = 15;
    const float CurvatureForFullBank = 1f / 14f;
    static readonly string[] GeneratedGroups = { "Arena_Bridges", "Arena_Kickers", "Arena_River", "Arena_SafetyWall", "Arena_Dressing", "Arena_Gameplay" };
    // Statik işaretlenmeyen gruplar: hareket eden ya da ezilen objeler ve parçacıklar.
    static readonly string[] DynamicGroups = { "Arena_SafetyWall", "Arena_Gameplay", "Arena_RiverPetals" };

    static ArenaLayoutSettings L;
    static Polyline river;
    static readonly List<Polyline> routeLines = new List<Polyline>();
    static readonly List<Polyline> channelLines = new List<Polyline>();
    static float nx, nz;

    [MenuItem("Temari/SE417/Generate Arena Greybox")]
    public static void Generate()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != SceneName)
        {
            Debug.LogError($"ArenaGreyboxTool: yalnız {SceneName} sahnesinde çalışır (açık sahne: {scene.name}).");
            return;
        }
        // Arena Blender akışına alındıysa üretici kilitlidir (elle yapılan düzenlemeleri ezmesin).
        if (!ArenaBlenderBridge.GeneratorsAllowed("Generate Arena Greybox")) return;
        EnsureFolder("Assets/Settings/Arena");
        EnsureFolder(ArtFolder);
        L = AssetDatabase.LoadAssetAtPath<ArenaLayoutSettings>(LayoutPath);
        if (L == null)
        {
            L = ScriptableObject.CreateInstance<ArenaLayoutSettings>();
            FillDefaults(L);
            AssetDatabase.CreateAsset(L, LayoutPath);
        }
        else if (L.layoutVersion < LayoutVersion)
        {
            var fresh = ScriptableObject.CreateInstance<ArenaLayoutSettings>();
            FillDefaults(fresh);
            EditorUtility.CopySerialized(fresh, L);
            L.name = Path.GetFileNameWithoutExtension(LayoutPath);
            Object.DestroyImmediate(fresh);
            Debug.Log($"ArenaGreyboxTool: ArenaLayout v{LayoutVersion} varsayılanlarıyla yenilendi.");
        }
        Prepare();

        Material wood = GreyboxMaterial("M_Greybox_Wood", new Color(0.86f, 0.62f, 0.40f), "T_Greybox_Wood", false);
        Material water = SakuraRiverMaterial();

        var root = GameObject.Find(RootName) ?? new GameObject(RootName);
        Undo.RegisterFullObjectHierarchyUndo(root, "Generate Arena Greybox");
        Terrain terrain = BuildTerrain(root.transform);
        foreach (string g in GeneratedGroups)
        {
            Transform old = root.transform.Find(g);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        int bridges = BuildBridges(root.transform, wood);
        BuildRiverSurface(root.transform, water);
        BuildSafetyWall(root.transform);
        BuildDressing(root.transform, wood);

        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (InGroup(t, DynamicGroups)) continue;
            var flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
                        StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
            // Rüzgârla sallanan yapraklar (Temari/Foliage, köşe rengiyle) birleştirilmez.
            if (t.name.EndsWith("_Cards") || t.name.EndsWith("_Shell") || t.name.EndsWith("_Leaves"))
                flags &= ~(StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }
        EditorUtility.SetDirty(L);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"ArenaGreyboxTool: terrain {(L.lockTerrain ? "kilitli (yükseklik yazılmadı)" : "üretildi")}, " +
                  $"{bridges} köprü, {L.kickers.Count} kicker (terrain), {L.routes.Count} rota, {L.channels.Count} kanal. " +
                  "Sahneyi kaydetmeyi unutma.", terrain);
    }

    static bool InGroup(Transform t, string[] names)
    {
        for (; t != null; t = t.parent)
            if (System.Array.IndexOf(names, t.name) >= 0) return true;
        return false;
    }

    static void Prepare()
    {
        nx = L.seed * 13.71f;
        nz = L.seed * 7.33f;
        var rp = new List<Vector3>();
        foreach (var p in L.riverPoints) rp.Add(new Vector3(p.x, 0f, p.y));
        river = new Polyline(rp, 0f);
        routeLines.Clear();
        foreach (var r in L.routes) routeLines.Add(new Polyline(r.points, r.halfWidth + r.shoulder));
        channelLines.Clear();
        foreach (var c in L.channels)
        {
            var cp = new List<Vector3>();
            foreach (var p in c.points) cp.Add(new Vector3(p.x, 0f, p.y));
            channelLines.Add(new Polyline(cp, c.halfWidth));
        }
    }

    // ------------------------------------------------------------------ yükseklik fonksiyonu (dünya metresi)

    static float Noise(float x, float z, float scale, float ox, float oz) =>
        Mathf.PerlinNoise(x * scale + ox, z * scale + oz) * 2f - 1f;

    /// <summary>Greybox zemininin (x, z) noktasındaki yüksekliği.</summary>
    public static float Height(float x, float z)
    {
        // Organik görünüm için bükülmüş koordinatlar (tepe, gürültü ve düzlük için).
        float wx = x + L.warpAmount * Noise(x, z, L.warpScale, nx + 31.1f, nz + 5.7f);
        float wz = z + L.warpAmount * Noise(x, z, L.warpScale, nx + 11.9f, nz + 47.3f);

        float h = L.noiseAmplitude * (Noise(wx, wz, L.noiseScale, nx, nz) + 0.4f * Noise(wx, wz, L.noiseScale * 2.4f, nz, nx));

        foreach (var hill in L.hills)
        {
            float a = hill.angle * Mathf.Deg2Rad;
            Vector2 d = new Vector2(wx, wz) - hill.position;
            float u = d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a);           // uzama yönü
            float v = d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a);
            float r = Mathf.Max(0.1f, hill.radius);
            float st = Mathf.Max(0.1f, hill.stretch);
            float d2 = (u * u) / (r * r * st * st) + (v * v) / (r * r);
            if (d2 < 9f) h += hill.height * Mathf.Exp(-d2);
        }

        // Tabak düzlüğü: bükülmüş yarıçapla organik kenar.
        float pr = new Vector2(wx * 0.6f + x * 0.4f, wz * 0.6f + z * 0.4f).magnitude;
        h = Mathf.Lerp(L.plateauHeight, h, Smooth(L.plateauRadius, L.plateauRadius + L.plateauSkirt, pr));

        for (int i = 0; i < L.channels.Count; i++) h = ApplyChannel(h, x, z, L.channels[i], channelLines[i]);
        for (int i = 0; i < L.routes.Count; i++) h = ApplyRoute(h, x, z, L.routes[i], routeLines[i]);
        foreach (var k in L.kickers) h += KickerBump(x, z, k);

        h += Boundary(x, z);

        if (river.Count > 1) h = ApplyRiver(h, x, z);
        return h;
    }

    /// <summary>
    /// Nehir yatağı: her parça için ayrı hesaplanır ve en düşüğü alınır (virajın iç tarafında süreklilik için).
    /// Uçlardaki gölcükler yuvarlak çukurdur.
    /// </summary>
    static float ApplyRiver(float h, float x, float z)
    {
        var p = new Vector2(x, z);
        float maxBank = L.riverBankHalfWidth * (1f + L.riverWidthVariation * 0.6f);
        float res = h;
        for (int i = 0; i < river.Segments; i++)
        {
            if (!river.SegmentWithin(i, p, maxBank)) continue;
            var q = river.Segment(i, p);
            float mul = RiverWidthMul(q.along);
            float bed = L.riverBedHalfWidth * mul, bank = L.riverBankHalfWidth * Mathf.Lerp(1f, mul, 0.6f);
            if (q.distance >= bank) continue;
            float bedY = L.riverBedY + 0.25f * Noise(q.along, 0f, 0.05f, nx, nz);
            res = Mathf.Min(res, Mathf.Lerp(bedY, h, Smooth(bed, bank, q.distance)));
        }
        Vector2[] ends = { river.Start, river.End };
        float[] radii = { L.riverPondRadius, L.riverEndPondRadius };
        for (int e = 0; e < 2; e++)
        {
            float bed = radii[e], bank = radii[e] + (L.riverBankHalfWidth - L.riverBedHalfWidth);
            float d = Vector2.Distance(p, ends[e]);
            if (d < bank) res = Mathf.Min(res, Mathf.Lerp(L.riverBedY, h, Smooth(bed, bank, d)));
        }
        return res;
    }

    static float RiverWidthMul(float along) =>
        1f + L.riverWidthVariation * Mathf.Clamp(Noise(along, 0f, 0.045f, nz + 3.3f, nx + 9.1f) * 1.4f, -1f, 1f);

    /// <summary>Yarım boru kanalı: kesit kosinüs, viraj dışı yükseltilir, uçlarda yavaşça kaybolur.</summary>
    static float ApplyChannel(float h, float x, float z, ArenaLayoutSettings.Channel c, Polyline line)
    {
        if (!line.Near(x, z)) return h;
        var q = line.Nearest(x, z);
        if (q.distance >= c.halfWidth) return h;
        float ends = Smooth(0f, 0.15f, q.alongFraction) * (1f - Smooth(0.85f, 1f, q.alongFraction));
        float profile = 0.5f * (1f + Mathf.Cos(Mathf.PI * q.distance / c.halfWidth));
        float carve = c.depth * profile;
        float lift = -c.bank * Mathf.Clamp(q.curvature / CurvatureForFullBank, -1f, 1f) * (q.signedDistance / c.halfWidth)
                     * Mathf.Sin(Mathf.PI * Mathf.Clamp01(q.distance / c.halfWidth));
        return h + ends * (lift - carve);
    }

    /// <summary>
    /// Rota: yol bandı hedef yüksekliğe çekilir, omuzlar araziye yumuşakça bağlanır. Her parça ayrı hesaplanıp
    /// birleştirilir (sırt: en yüksek, bank: ağırlıklı ortalama); böylece virajın iç tarafında basamak oluşmaz.
    /// </summary>
    static float ApplyRoute(float h, float x, float z, ArenaLayoutSettings.Route r, Polyline line)
    {
        if (!line.Near(x, z)) return h;
        var p = new Vector2(x, z);
        float reach = r.halfWidth + r.shoulder;
        float raised = h, sumW = 0f, sumWT = 0f, maxW = 0f;
        for (int i = 0; i < line.Segments; i++)
        {
            if (!line.SegmentWithin(i, p, reach)) continue;
            var q = line.Segment(i, p);
            if (q.distance >= reach) continue;
            float side = Mathf.Clamp(q.signedDistance / r.halfWidth, -1f, 1f);
            float target = q.y - r.bank * 0.5f * Mathf.Clamp(q.curvature / CurvatureForFullBank, -1f, 1f) * side;
            float w = (1f - Smooth(r.halfWidth, reach, q.distance)) * Smooth(0f, Mathf.Max(0.001f, r.fadeIn), q.alongFraction);
            if (w <= 0f) continue;
            if (r.raiseOnly) raised = Mathf.Max(raised, Mathf.Lerp(h, Mathf.Max(h, target), w));
            else
            {
                float ww = w * w * w * w;
                sumW += ww; sumWT += ww * target; maxW = Mathf.Max(maxW, w);
            }
        }
        if (r.raiseOnly) return raised;
        return sumW > 0f ? Mathf.Lerp(h, sumWT / sumW, maxW) : h;
    }

    static float KickerBump(float x, float z, ArenaLayoutSettings.Kicker k)
    {
        float a = k.yaw * Mathf.Deg2Rad;
        Vector2 f = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        Vector2 d = new Vector2(x, z) - k.position;
        float u = Vector2.Dot(d, f);
        if (u <= 0f || u >= k.length + k.runout) return 0f;
        float v = Mathf.Abs(d.x * f.y - d.y * f.x);
        float half = k.width * 0.5f;
        if (v >= half + k.shoulder) return 0f;
        float along = u <= k.length ? k.height * (u / k.length) * (u / k.length)
                                    : k.height * (1f - Smooth(k.length, k.length + k.runout, u));
        return along * (1f - Smooth(half, half + k.shoulder, v));
    }

    /// <summary>Asimetrik doğal sınır: uzaklık, yükseklik ve genişlik yöne göre değişir.</summary>
    static float Boundary(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        if (r < (L.boundaryRadius - L.boundaryRadiusVariation) * (1f - L.boundaryEllipse) - 1f) return 0f;
        float th = Mathf.Atan2(z, x);
        float cx = Mathf.Cos(th), cz = Mathf.Sin(th);
        float n1 = Noise(cx, cz, 1.1f, nx + 71f, nz + 13f);
        float n2 = Noise(cx, cz, 0.9f, nz + 29f, nx + 3f) * 0.5f + 0.5f;
        float n3 = Noise(cx, cz, 1.3f, nx + 5f, nz + 91f) * 0.5f + 0.5f;
        float ell = 1f + L.boundaryEllipse * Mathf.Cos(2f * (th - L.boundaryEllipseAngle * Mathf.Deg2Rad));
        float start = L.boundaryRadius * ell + L.boundaryRadiusVariation * Mathf.Clamp(n1 * 1.4f, -1f, 1f);
        float height = Mathf.Lerp(L.boundaryMinHeight, L.boundaryMaxHeight, Mathf.Clamp01(n2 * 1.4f - 0.2f));
        float width = Mathf.Lerp(L.boundaryMinWidth, L.boundaryMaxWidth, n3);
        float rise = height * Smooth(start, start + width, r);
        return rise + Mathf.Max(0f, r - start - width) * 0.25f;
    }

    static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    // ------------------------------------------------------------------ spline yol (Catmull-Rom, sık örneklenmiş)

    struct Query
    {
        public float distance, signedDistance, along, alongFraction, y, curvature;
    }

    class Polyline
    {
        readonly List<Vector3> pts = new List<Vector3>();
        readonly List<float> len = new List<float>();
        readonly List<float> curv = new List<float>();
        readonly Vector2 min, max;

        public int Count => pts.Count;
        public float Length => len.Count > 0 ? len[len.Count - 1] : 0f;
        public Vector2 Start => new Vector2(pts[0].x, pts[0].z);
        public Vector2 End => new Vector2(pts[pts.Count - 1].x, pts[pts.Count - 1].z);
        public Vector3 this[int i] => pts[i];

        public Polyline(List<Vector3> p, float reach)
        {
            if (p.Count >= 2)
            {
                for (int i = 0; i < p.Count - 1; i++)
                {
                    Vector3 p0 = p[Mathf.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(p.Count - 1, i + 2)];
                    int steps = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.5f));
                    for (int s = 0; s < steps; s++)
                    {
                        float t = s / (float)steps;
                        pts.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t +
                                        (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t));
                    }
                }
                pts.Add(p[p.Count - 1]);
            }
            float acc = 0f;
            Vector2 mn = new Vector2(float.MaxValue, float.MaxValue), mx = new Vector2(float.MinValue, float.MinValue);
            var raw = new float[pts.Count];
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) acc += Flat(pts[i] - pts[i - 1]).magnitude;
                len.Add(acc);
                mn = Vector2.Min(mn, Flat(pts[i]));
                mx = Vector2.Max(mx, Flat(pts[i]));
                if (i > 0 && i < pts.Count - 1)
                {
                    Vector2 d1 = Flat(pts[i] - pts[i - 1]), d2 = Flat(pts[i + 1] - pts[i]);
                    float ang = Mathf.Atan2(d1.x * d2.y - d1.y * d2.x, Vector2.Dot(d1, d2));
                    raw[i] = ang / Mathf.Max(0.01f, 0.5f * (d1.magnitude + d2.magnitude));
                }
            }
            for (int i = 0; i < pts.Count; i++)
            {
                float sum = 0f; int n = 0;
                for (int j = Mathf.Max(0, i - 8); j <= Mathf.Min(pts.Count - 1, i + 8); j++) { sum += raw[j]; n++; }
                curv.Add(n > 0 ? sum / n : 0f);
            }
            min = mn - Vector2.one * (reach + 1f);
            max = mx + Vector2.one * (reach + 1f);
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        public bool Near(float x, float z) => x >= min.x && x <= max.x && z >= min.y && z <= max.y;

        public int Segments => Mathf.Max(0, pts.Count - 1);

        /// <summary>Hızlı ön eleme: noktanın i. parçaya uzaklığı reach'ten büyük olabilir mi.</summary>
        public bool SegmentWithin(int i, Vector2 p, float reach)
        {
            Vector2 a = Flat(pts[i]), b = Flat(pts[i + 1]);
            float r = reach + (a - b).magnitude;
            return (p - a).sqrMagnitude < r * r;
        }

        /// <summary>Noktanın yalnız i. parçaya göre sorgusu.</summary>
        public Query Segment(int i, Vector2 p)
        {
            Vector2 a = Flat(pts[i]), dir = Flat(pts[i + 1]) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, dir) / Mathf.Max(1e-5f, dir.sqrMagnitude));
            Vector2 c = a + dir * t;
            var q = new Query();
            q.distance = (p - c).magnitude;
            q.signedDistance = Mathf.Sign(dir.x * (p.y - c.y) - dir.y * (p.x - c.x)) * q.distance;
            q.along = Mathf.Lerp(len[i], len[i + 1], t);
            q.alongFraction = Length > 0f ? q.along / Length : 0f;
            q.y = Mathf.Lerp(pts[i].y, pts[i + 1].y, t);
            q.curvature = Mathf.Lerp(curv[i], curv[i + 1], t);
            return q;
        }

        public Query Nearest(float x, float z)
        {
            var q = new Query { distance = float.MaxValue };
            if (pts.Count < 2) return q;
            var p = new Vector2(x, z);
            int bi = 0; float bt = 0f, best = float.MaxValue;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = Flat(pts[i]), ab = Flat(pts[i + 1]) - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
                float d = (p - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; bi = i; bt = t; }
            }
            Vector2 a0 = Flat(pts[bi]), dir = Flat(pts[bi + 1]) - a0;
            Vector2 c = a0 + dir * bt;
            q.distance = Mathf.Sqrt(best);
            q.signedDistance = Mathf.Sign(dir.x * (p.y - c.y) - dir.y * (p.x - c.x)) * q.distance;
            q.along = Mathf.Lerp(len[bi], len[bi + 1], bt);
            q.alongFraction = Length > 0f ? q.along / Length : 0f;
            q.y = Mathf.Lerp(pts[bi].y, pts[bi + 1].y, bt);
            q.curvature = Mathf.Lerp(curv[bi], curv[bi + 1], bt);
            return q;
        }
    }

    // ------------------------------------------------------------------ terrain

    static Terrain BuildTerrain(Transform root)
    {
        string dataPath = ArtFolder + "/SE417_Arena_TerrainData.asset";
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
        bool created = data == null;
        if (created)
        {
            data = new TerrainData();
            AssetDatabase.CreateAsset(data, dataPath);
        }

        Transform existing = root.Find("Arena_Terrain");
        Terrain terrain = existing != null ? existing.GetComponent<Terrain>() : null;
        if (terrain == null)
        {
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Arena_Terrain";
            go.transform.SetParent(root, false);
            terrain = go.GetComponent<Terrain>();
        }
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.transform.position = new Vector3(-L.terrainSize * 0.5f, -L.groundOffset, -L.terrainSize * 0.5f);
        terrain.heightmapPixelError = 1f;   // sığ nehir yatağı uzakta suyun üstüne çıkmasın
        terrain.basemapDistance = 250f;
        terrain.drawInstanced = true;

        if (created || !L.lockTerrain)
        {
            int res = Mathf.ClosestPowerOfTwo(Mathf.Max(33, L.heightmapResolution) - 1) + 1;
            data.heightmapResolution = res;
            data.size = new Vector3(L.terrainSize, L.terrainHeight, L.terrainSize);
            var heights = new float[res, res];
            for (int zi = 0; zi < res; zi++)
            {
                float z = -L.terrainSize * 0.5f + zi / (float)(res - 1) * L.terrainSize;
                for (int xi = 0; xi < res; xi++)
                {
                    float x = -L.terrainSize * 0.5f + xi / (float)(res - 1) * L.terrainSize;
                    heights[zi, xi] = Mathf.Clamp01((Height(x, z) + L.groundOffset) / L.terrainHeight);
                }
            }
            data.SetHeights(0, 0, heights);
        }

        if (data.terrainLayers == null || data.terrainLayers.Length == 0)
        {
            string layerPath = ArtFolder + "/TL_Greybox_Ground.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (layer == null)
            {
                layer = new TerrainLayer
                {
                    diffuseTexture = GridTexture("T_Greybox_Ground", new Color(0.62f, 0.70f, 0.50f), new Color(0.47f, 0.55f, 0.38f)),
                    tileSize = new Vector2(4f, 4f),
                    smoothness = 0.1f,
                };
                AssetDatabase.CreateAsset(layer, layerPath);
            }
            data.terrainLayers = new[] { layer };
        }
        EditorUtility.SetDirty(data);
        return terrain;
    }

    // ------------------------------------------------------------------ köprüler

    static float RiverBankHalf(Vector2 p)
    {
        float mul = RiverWidthMul(river.Nearest(p.x, p.y).along);
        return L.riverBankHalfWidth * Mathf.Lerp(1f, mul, 0.6f);
    }

    static float RiverWaterHalf(Vector2 p)
    {
        float mul = RiverWidthMul(river.Nearest(p.x, p.y).along);
        return Mathf.Lerp(L.riverBedHalfWidth * mul, L.riverBankHalfWidth * Mathf.Lerp(1f, mul, 0.6f), 0.6f);
    }

    static float BridgeReach(Vector2 c, Vector2 dir, float maxHalf)
    {
        for (float d = 1f; d < maxHalf; d += 0.25f)
        {
            Vector2 p = c + dir * d;
            if (Height(p.x, p.y) >= L.riverWaterY + 0.4f) return Mathf.Min(d + 1f, maxHalf);
        }
        return maxHalf;
    }

    static int BuildBridges(Transform root, Material mat)
    {
        var group = new GameObject("Arena_Bridges").transform;
        group.SetParent(root, false);
        int n = 0;
        if (river.Count < 3) return 0;
        foreach (var b in L.bridges)
        {
            int best = 1;
            float bestD = float.MaxValue;
            for (int i = 1; i < river.Count - 1; i++)
            {
                float d = (new Vector2(river[i].x, river[i].z) - b.near).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            Vector2 c = new Vector2(river[best].x, river[best].z);
            Vector2 tangent = new Vector2(river[best + 1].x - river[best - 1].x, river[best + 1].z - river[best - 1].z).normalized;
            Vector2 across = new Vector2(-tangent.y, tangent.x);
            // Köprü, suyun iki yanında kıyı su seviyesinin belirgin üstüne çıktığı yere kadar uzanır (+1 m oturma payı).
            float maxHalf = RiverBankHalf(c) + 1.5f;
            Vector2 a2 = c - across * BridgeReach(c, -across, maxHalf), b2 = c + across * BridgeReach(c, across, maxHalf);
            float ya = Height(a2.x, a2.y) - 0.02f, yb = Height(b2.x, b2.y) - 0.02f;

            const int seg = 28;
            var top = new Vector3[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float s = i / (float)seg;
                Vector2 p = Vector2.Lerp(a2, b2, s);
                top[i] = new Vector3(p.x, Mathf.Lerp(ya, yb, s) + b.arch * Mathf.Sin(Mathf.PI * s), p.y);
            }
            var mb = new MeshBuilder();
            mb.Sweep(top, 0f, b.width, 0.35f, null);
            if (b.rails)
            {
                mb.Sweep(top, -(b.width * 0.5f - 0.09f), 0.18f, 0.35f, 0.4f);
                mb.Sweep(top, +(b.width * 0.5f - 0.09f), 0.18f, 0.35f, 0.4f);
            }
            n++;
            CreateMeshObject(group, $"Arena_Bridge_{n:00}", mb, mat, true);
        }
        return n;
    }

    // ------------------------------------------------------------------ nehir yüzeyi ve güvenlik duvarı

    static Vector2 RiverEdge(int i, float sign)
    {
        int a = Mathf.Max(i - 1, 0), b = Mathf.Min(i + 1, river.Count - 1);
        Vector2 t = new Vector2(river[b].x - river[a].x, river[b].z - river[a].z).normalized;
        Vector2 c = new Vector2(river[i].x, river[i].z);
        return c + new Vector2(-t.y, t.x) * RiverWaterHalf(c) * sign;
    }

    static void BuildRiverSurface(Transform root, Material mat)
    {
        var group = new GameObject("Arena_River").transform;
        group.SetParent(root, false);
        if (river.Count < 2) return;
        var mb = new MeshBuilder();
        for (int i = 0; i < river.Count - 1; i++)
            mb.Quad(V(RiverEdge(i, -1f)), V(RiverEdge(i, 1f)), V(RiverEdge(i + 1, 1f)), V(RiverEdge(i + 1, -1f)));
        AddPond(mb, river.Start, L.riverPondRadius);
        AddPond(mb, river.End, L.riverEndPondRadius);
        var go = CreateMeshObject(group, "Arena_River_Surface", mb, mat, false);
        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        AddRiverContact(go);
        BuildRiverPetals(group);
    }

    static void AddPond(MeshBuilder mb, Vector2 c, float radius)
    {
        const int seg = 32;
        float rad = radius - L.riverBedHalfWidth + RiverWaterHalf(c) - 0.3f;
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            mb.Tri(V(c), V(c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * rad), V(c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * rad));
        }
    }

    static Vector3 V(Vector2 p) => new Vector3(p.x, L.riverWaterY, p.y);

    static void BuildSafetyWall(Transform root)
    {
        var group = new GameObject("Arena_SafetyWall").transform;
        group.SetParent(root, false);
        var mb = new MeshBuilder();
        const int seg = 64;
        float r = L.safetyWallRadius, y0 = -L.groundOffset, y1 = L.terrainHeight - L.groundOffset;
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * r, 0f, Mathf.Sin(a0) * r), p1 = new Vector3(Mathf.Cos(a1) * r, 0f, Mathf.Sin(a1) * r);
            mb.Quad(p1 + Vector3.up * y0, p1 + Vector3.up * y1, p0 + Vector3.up * y1, p0 + Vector3.up * y0);   // içe bakar
        }
        var go = new GameObject("Arena_SafetyWall_COL");
        go.transform.SetParent(group, false);
        go.AddComponent<MeshCollider>().sharedMesh = SaveMesh(mb.ToMesh("Arena_SafetyWall_COL"));
    }

    // ------------------------------------------------------------------ yardımcılar

    static GameObject CreateMeshObject(Transform parent, string name, MeshBuilder mb, Material mat, bool collider)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Mesh mesh = SaveMesh(mb.ToMesh(name));
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    static Mesh SaveMesh(Mesh mesh)
    {
        EnsureFolder(ArtFolder + "/Meshes");
        string path = $"{ArtFolder}/Meshes/{mesh.name}.asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
        // CopySerialized, köşe sayısı değişince GPU tamponlarını yenilemiyordu (v5'te nehir görünmez kaldı).
        // Veriyi Mesh API'siyle kopyala: asset ve GUID aynı kalır, GPU tamponu yenilenir.
        old.Clear();
        old.indexFormat = mesh.indexFormat;
        old.SetVertices(mesh.vertices);
        old.SetNormals(mesh.normals);
        old.SetUVs(0, mesh.uv);
        old.subMeshCount = mesh.subMeshCount;
        for (int i = 0; i < mesh.subMeshCount; i++) old.SetTriangles(mesh.GetTriangles(i), i);
        old.RecalculateBounds();
        old.name = mesh.name;
        EditorUtility.SetDirty(old);
        Object.DestroyImmediate(mesh);
        return old;
    }

    static Material GreyboxMaterial(string name, Color color, string texture, bool transparent)
    {
        string path = $"{ArtFolder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Standard")) { name = name, color = color };
        if (texture != null)
        {
            mat.mainTexture = GridTexture(texture, color, color * 0.78f);
            mat.color = Color.white;
            mat.mainTextureScale = new Vector2(0.5f, 0.5f);
        }
        mat.SetFloat("_Glossiness", transparent ? 0.9f : 0.15f);
        if (transparent)
        {
            mat.SetFloat("_Mode", 3f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    /// <summary>1 m çizgili, 2 m'de bir koyu çizgili ölçek dokusu (bir döşeme = 2 m).</summary>
    static Texture2D GridTexture(string name, Color baseColor, Color lineColor)
    {
        string path = $"{ArtFolder}/{name}.png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex != null) return tex;
        const int size = 256;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool major = x < 3 || y < 3;
                bool minor = Mathf.Abs(x - size / 2) < 1 || Mathf.Abs(y - size / 2) < 1;
                Color c = major ? lineColor : minor ? Color.Lerp(baseColor, lineColor, 0.55f) : baseColor;
                c.a = 1f;
                t.SetPixel(x, y, c);
            }
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static ArenaLayoutSettings.Hill Hl(float x, float z, float h, float r, float stretch = 1f, float angle = 0f) =>
        new ArenaLayoutSettings.Hill { position = new Vector2(x, z), height = h, radius = r, stretch = stretch, angle = angle };

    /// <summary>Varsayılan yerleşim (v4, geçici; level tasarımıyla ayarlanır).</summary>
    static void FillDefaults(ArenaLayoutSettings s)
    {
        s.layoutVersion = LayoutVersion;
        // v5: oynanabilir alan ~150×150 m (sınır yarıçapı en dar yerde ~75 m). Merkez tepe, rotaları ve zirve v4'le aynı;
        // dış objeler, nehir, köprüler ve alçak tepeler K kat dışarı açıldı. Geniş, birbirine bağlı düz çimen alanları.
        const float K = 1.75f;
        s.terrainSize = 270f;
        s.heightmapResolution = 1025;
        s.noiseAmplitude = 0.3f;
        s.warpAmount = 4f;
        s.boundaryRadius = 88f;
        s.boundaryRadiusVariation = 4f;
        s.safetyWallRadius = 118f;
        // Merkez tepe: dik yamaçlı (ortalama ~45°, yoldan başka yerden çıkılmaz), tepesi düz. Taban yarıçapı ~16.5 m.
        s.plateauHeight = 10.5f;
        s.plateauRadius = 6.5f;
        s.plateauSkirt = 10f;
        s.riverBedY = -1.6f;   // gerçek yatak ~-1.4 m: su (-0.55) ~0.85 m derin, arazi LOD'unda bile görünür
        s.riverBedHalfWidth = 3.2f;
        s.riverBankHalfWidth = 9f;
        s.riverPondRadius = 9f;
        s.riverEndPondRadius = 7.5f;
        s.boundaryMinHeight = 3f;
        s.boundaryMaxHeight = 10f;
        s.boundaryMinWidth = 12f;
        s.boundaryMaxWidth = 22f;
        s.hills = new List<ArenaLayoutSettings.Hill>
        {
            // Geniş, alçak, yumuşak tepeler (aralarında geniş düzlükler)
            Hl(-22f * K, 20f * K, 1.4f, 15f, 1.4f, 30f), Hl(30f * K, -12f * K, 1.2f, 14f, 1.5f, 60f), Hl(-4f * K, 34f * K, 1f, 13f, 1.8f, 90f),
            // Sınır tepeleri (arena dışında; aralarındaki boşluklar alçak kalır)
            Hl(85f, 72f, 6f, 16f, 1.3f, 135f), Hl(-84f, -44f, 5f, 15f, 1.2f, 30f), Hl(-55f, 86f, 7f, 17f, 1.4f, 60f),
        };
        s.routes = new List<ArenaLayoutSettings.Route>
        {
            new ArenaLayoutSettings.Route   // güvenli uzun yol: tepenin doğusundan başlayıp kuzeyden batıya dolanır (~47 m, ~12°)
            {
                name = "Safe path", halfWidth = 2.4f, shoulder = 5f, bank = 0.3f, fadeIn = 0.1f,
                points = new List<Vector3> { Polar(-30f, 19f, 0.3f), Polar(0f, 16f, 1.6f), Polar(30f, 14.2f, 3.1f), Polar(60f, 12.8f, 4.6f),
                                             Polar(90f, 11.5f, 6.1f), Polar(120f, 10.2f, 7.6f), Polar(150f, 8.8f, 9f), Polar(175f, 7.2f, 10.2f),
                                             Polar(185f, 5f, 10.5f) },
            },
            new ArenaLayoutSettings.Route   // riskli kestirme: güneyden dar, dik (~27°) rampa; boost ve dönen çubuklar
            {
                name = "Momentum shortcut", halfWidth = 1.9f, shoulder = 2.5f, bank = 0f, fadeIn = 0.2f, raiseOnly = true,
                points = new List<Vector3> { Polar(-75f, 28f, 0.3f), Polar(-75f, 22f, 3.2f), Polar(-75f, 16f, 6.3f), Polar(-75f, 10f, 9.4f),
                                             Polar(-75f, 5.5f, 10.5f) },
            },
        };
        s.channels = new List<ArenaLayoutSettings.Channel>();
        s.riverPoints = new List<Vector2>();
        foreach (Vector2 p in new[]
        {
            new Vector2(-39f, 30f), new Vector2(-34f, 22f), new Vector2(-38f, 12f), new Vector2(-41f, 2f), new Vector2(-37f, -10f),
            new Vector2(-30f, -20f), new Vector2(-20f, -29f), new Vector2(-8f, -35f), new Vector2(4f, -38f), new Vector2(16f, -35f),
            new Vector2(27f, -38f), new Vector2(35f, -33f),
        }) s.riverPoints.Add(p * K);
        s.bridges = new List<ArenaLayoutSettings.Bridge>
        {
            new ArenaLayoutSettings.Bridge { near = new Vector2(-38f, 12f) * K, width = 3.2f, arch = 1.4f, rails = true },
            new ArenaLayoutSettings.Bridge { near = new Vector2(-39f, -5f) * K, width = 1.4f, arch = 0.4f, rails = false },
            new ArenaLayoutSettings.Bridge { near = new Vector2(-14f, -32f) * K, width = 4f, arch = 1.1f, rails = true },
            new ArenaLayoutSettings.Bridge { near = new Vector2(4f, -38f) * K, width = 3.4f, arch = 1.3f, rails = true },
            new ArenaLayoutSettings.Bridge { near = new Vector2(22f, -36f) * K, width = 3f, arch = 2.2f, rails = true },
        };
        s.kickers = new List<ArenaLayoutSettings.Kicker>
        {
            new ArenaLayoutSettings.Kicker { position = new Vector2(-26f, 3f) * K, yaw = 270f },
            new ArenaLayoutSettings.Kicker { position = new Vector2(-12f, 29f) * K, yaw = 80f, height = 1.3f, length = 5f },
        };

        const ArenaLayoutSettings.PropKind Torii = ArenaLayoutSettings.PropKind.Torii, Mochi = ArenaLayoutSettings.PropKind.MochiPost,
            Lantern = ArenaLayoutSettings.PropKind.StoneLantern, Stone = ArenaLayoutSettings.PropKind.SteppingStone,
            Rock = ArenaLayoutSettings.PropKind.Rock, Weeping = ArenaLayoutSettings.PropKind.SakuraWeeping,
            Far = ArenaLayoutSettings.PropKind.SakuraFar, Bamboo = ArenaLayoutSettings.PropKind.BambooGrove,
            Pavilion = ArenaLayoutSettings.PropKind.Pavilion, Deck = ArenaLayoutSettings.PropKind.Deck;
        Vector3 m1 = Polar(245f, 23f, 0f), m2 = Polar(245f, 19.5f, 0f), m3 = Polar(245f, 16f, 0f), m4 = Polar(245f, 12.5f, 0f), m5 = Polar(245f, 9.5f, 0f);
        Vector3 c1 = Polar(-75f, 19f, 0f), c2 = Polar(-75f, 13f, 0f);
        Vector3 tBase = Polar(-36f, 19.6f, 0f), tTop = Polar(178f, 6.4f, 0f), tMochi = Polar(245f, 25.5f, 0f), tShort = Polar(-75f, 29f, 0f);
        // Spawn (8, 62) → kuzeydoğu köşkü: basamak taşları; spawn'ın güneyinde torii tüneli (karides sonunda)
        Vector2 spawn = new Vector2(8f, 62f), nori = new Vector2(24f, 20f) * K;
        Vector2 toNori = (nori - spawn).normalized;
        float stoneYaw = Mathf.Atan2(toNori.x, toNori.y) * Mathf.Rad2Deg;
        s.props = new List<ArenaLayoutSettings.Prop>
        {
            // --- Merkez tepe (v4'le aynı) ---
            // Zirve: iki katlı vermilyon tapınak (tabak altında) ve güvenli yolun varışındaki torii
            P(ArenaLayoutSettings.PropKind.SummitShrine, 0f, 0f, 0f, 45f, 8f, 0f, 8f),
            P(Torii, tTop.x, tTop.z, 0f, 116f),
            // Rotaların girişleri: torii ile işaretli
            P(Torii, tBase.x, tBase.z, 0f, 357f), P(Torii, tMochi.x, tMochi.z, 0f, 25f), P(Torii, tShort.x, tShort.z, 0f, 345f),
            // Mochi rotası: beş mochi, direk tepeleri 2.3 m arayla (Space basılı tutulmalı)
            P(Mochi, m1.x, m1.z, 0f, 25f), P(Mochi, m2.x, m2.z, 2.3f, 40f, variant: 1), P(Mochi, m3.x, m3.z, 4.6f, 10f),
            P(Mochi, m4.x, m4.z, 6.9f, 60f, variant: 1), P(Mochi, m5.x, m5.z, 9.2f, 30f),
            // Kestirme: rampa üstünde dönen iki çubuk çifti
            P(ArenaLayoutSettings.PropKind.Chopsticks, c1.x, c1.z, 0.05f, 0f), P(ArenaLayoutSettings.PropKind.Chopsticks, c2.x, c2.z, 0.05f, 90f, 1.2f),
            // Rota girişlerini çerçeveleyen fenerler
            P(Lantern, 12.8f, -11.3f, 0f, 0f), P(Lantern, 20.4f, -11.7f, 0f, 0f),

            // --- Dış alan (K kat açıldı) ---
            // Karides: spawn'ın güneyindeki torii tünelinin sonunda (x 12, z 51..43.5)
            P(Torii, 12f, 51f, 0f, 180f), P(Torii, 12f, 48.5f, 0f, 180f), P(Torii, 12f, 46f, 0f, 180f), P(Torii, 12f, 43.5f, 0f, 180f),
            // Nori: kuzeydoğu köşkünde; batıda dinlenme köşkü
            P(Pavilion, nori.x, nori.y, 0f, 20f, 7f, 0.3f, 7f), P(Pavilion, -24f * K, 18f * K, 0f, -10f, 6.5f, 0.3f, 6.5f),
            // Avokado: nehre uzanan iskelenin ucunda; doğu göletinde seyir iskelesi
            P(Deck, -29.6f * K, -12.3f * K, 0.25f, 55f, 2.6f, 0.3f, 8f), P(Deck, 33f * K, -25f * K, 0.3f, 20f, 5f, 0.3f, 4f),
            // Sakura kümeleri: beş ağlayan sakura, sınırda beş büyük sakura
            P(Weeping, -30f * K, 30f * K, -0.2f, 30f), P(Weeping, 36f * K, 10f * K, -0.2f, 160f), P(Weeping, 31f * K, -16f * K, -0.2f, 250f),
            P(Weeping, -26f, 64f, -0.2f, 100f), P(Weeping, 50f, 50f, -0.2f, 200f),
            P(Far, -74f, 70f, -0.3f, 0f, 0.85f), P(Far, 77f, -52f, -0.3f, 90f, 0.8f, variant: 1),
            P(Far, 63f, 73f, -0.3f, 200f, 0.75f, variant: 2), P(Far, -88f, -21f, -0.3f, 300f, 0.8f, variant: 3), P(Far, 15f, -86f, -0.3f, 140f, 0.8f),
            // Bambu: doğu ve kuzey sınırında
            P(Bamboo, 92f, 6f, -0.3f, 0f), P(Bamboo, -8f, 92f, -0.3f, 90f),
            // Fenerler
            P(Lantern, 19f * K, 25f * K, 0f, 20f), P(Lantern, 29.5f * K, 15f * K, 0f, 20f), P(Lantern, -26f * K, -8f * K, 0f, 55f),
            P(Lantern, 30f * K, -22.5f * K, 0f, 20f), P(Lantern, 16f, 58f, 0f, 0f), P(Lantern, 4f, 58f, 0f, 0f),
            // Spawn'dan köşke basamak taşları
            P(Stone, spawn.x + toNori.x * 6f, spawn.y + toNori.y * 6f, -0.35f, stoneYaw, variant: 0),
            P(Stone, spawn.x + toNori.x * 10f, spawn.y + toNori.y * 10f, -0.35f, stoneYaw + 45f, variant: 1),
            P(Stone, spawn.x + toNori.x * 14f, spawn.y + toNori.y * 14f, -0.35f, stoneYaw + 90f, variant: 2),
            P(Stone, spawn.x + toNori.x * 18f, spawn.y + toNori.y * 18f, -0.35f, stoneYaw + 130f, variant: 3),
            // Kayalar: kümeler halinde, açık alanların kenarında
            P(Rock, -31f * K, -25f * K, 0f, 30f, 1.8f), P(Rock, 12f * K, -31f * K, 0f, 80f, 2.4f), P(Rock, 27f * K, -27f * K, 0f, 140f, 2f),
            P(Rock, -18f * K, 7f * K, 0f, 200f, 1.6f), P(Rock, 26f * K, 4f * K, 0f, 250f, 1.8f), P(Rock, 38f * K, -4f * K, 0f, 310f, 2.4f),
            P(Rock, 2f * K, -30f * K, 0f, 10f, 1.6f),
        };
    }

    // ------------------------------------------------------------------ mesh kurucu (düz gölgeli greybox)

    class MeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        public int Count => verts.Count;

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            Vector3 n = Vector3.Cross(b - a, d - a).normalized;
            foreach (Vector3 p in new[] { a, b, c, d }) uvs.Add(Planar(p, n));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            uvs.Add(Planar(a, n)); uvs.Add(Planar(b, n)); uvs.Add(Planar(c, n));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        static Vector2 Planar(Vector3 p, Vector3 n)
        {
            n = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            if (n.y >= n.x && n.y >= n.z) return new Vector2(p.x, p.z);
            return n.x >= n.z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
        }

        /// <summary>
        /// Yol boyunca dikdörtgen kesitli şerit: 'top' üst yüzün merkez yolu, 'offset' yana kaydırma, 'width' genişlik.
        /// raise verilirse kesit yolun raise kadar üstünden başlar (korkuluk); verilmezse alt yüz thickness kadar aşağıdadır.
        /// </summary>
        public void Sweep(Vector3[] top, float offset, float width, float thickness, float? raise)
        {
            int n = top.Length;
            var Lf = new Vector3[n]; var R = new Vector3[n]; var BL = new Vector3[n]; var BR = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 dir = top[Mathf.Min(i + 1, n - 1)] - top[Mathf.Max(i - 1, 0)];
                Vector3 right = Vector3.Cross(Vector3.up, new Vector3(dir.x, 0f, dir.z)).normalized;
                Vector3 c = top[i] + right * offset;
                float upY = raise.HasValue ? c.y + raise.Value : c.y;
                float lowY = raise.HasValue ? c.y - 0.05f : c.y - thickness;
                Vector3 hw = right * (width * 0.5f);
                Lf[i] = new Vector3(c.x, upY, c.z) - hw; R[i] = new Vector3(c.x, upY, c.z) + hw;
                BL[i] = new Vector3(c.x, lowY, c.z) - hw; BR[i] = new Vector3(c.x, lowY, c.z) + hw;
            }
            for (int i = 0; i < n - 1; i++)
            {
                Quad(Lf[i], Lf[i + 1], R[i + 1], R[i]);        // üst
                Quad(BR[i], BR[i + 1], BL[i + 1], BL[i]);      // alt
                Quad(BL[i], BL[i + 1], Lf[i + 1], Lf[i]);      // sol
                Quad(R[i], R[i + 1], BR[i + 1], BR[i]);        // sağ
            }
            Quad(BL[0], Lf[0], R[0], BR[0]);
            Quad(BR[n - 1], R[n - 1], Lf[n - 1], BL[n - 1]);
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
