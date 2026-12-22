using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// SE417: doğal arena sınırı. Senkron hattına ve Blender kaynaklı objelere dokunmaz.
/// - Build Bamboo Clump Prefabs: P3_Grove_01 korusundan doğal boyutlu bambu kümeleri keser (LOD0-2 + dışbükey collider). Var olanın üzerine yazmaz.
/// - Rebuild Boundary Dressing: SE417_ManualDressing/Boundary altını ayar asset'inden yeniden kurar (yalnız bu aracın ürettiği objeler silinir),
///   eski prosedürel bambuları kapatır (silmez) ve yerlerine bambu kümesi koyar.
/// - Validate Boundary: top boyutunda radyal tarama, görünmez duvar ve havada kalan obje raporu + kuşbakışı harita.
/// </summary>
public static class ArenaBoundaryDressingTool
{
    const string SettingsPath = "Assets/Settings/Arena/ArenaBoundaryDressing.asset";
    const string MeshFolder = "Assets/Art/Arena/ManualEdits/Meshes/Boundary";
    const string PrefabFolder = "Assets/Prefabs/Arena/Boundary";
    const string GroupName = "Boundary";
    const string ReportFolder = "Library/ClaudeCaptures";

    static bool InArena() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SE417_OpenArena" && !EditorApplication.isPlaying;

    // ---------------------------------------------------------------- Bambu kümeleri
    [MenuItem("Temari/SE417/Boundary/Build Bamboo Clump Prefabs")]
    static void BuildClumpsMenu() => Debug.Log(BuildClumps());
    [MenuItem("Temari/SE417/Boundary/Build Bamboo Clump Prefabs", true)] static bool V1() => InArena();

    static readonly (string name, Vector2 center, float radius)[] Clumps =
    {
        ("BambooA", new Vector2(-56.5f, -83f), 3.6f),
        ("BambooB", new Vector2(-50f, -92f), 3.4f),
        ("BambooC", new Vector2(-59.5f, -79.5f), 2.8f),
    };

    public static string BuildClumps() => BuildClumps(false);

    /// <summary>force: bu aracın daha önce ürettiği küme asset'lerinin üzerine yazar (yalnız BambooA/B/C).</summary>
    public static string BuildClumps(bool force)
    {
        var grove = GameObject.Find("Arena_BlenderEdits/P3_Grove_01")?.transform;
        if (grove == null) return "Bambu: P3_Grove_01 bulunamadı.";
        Directory.CreateDirectory(MeshFolder); Directory.CreateDirectory(PrefabFolder);
        var src = grove.GetComponent<LODGroup>().GetLODs();
        var sb = new StringBuilder("Bambu kümeleri:\n");
        foreach (var c in Clumps)
        {
            string prefabPath = $"{PrefabFolder}/{c.name}.prefab";
            if (!force && AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null) { sb.AppendLine($"  {c.name}: zaten var."); continue; }

            // Zemin: kesilen LOD0 gövdelerinin en alt noktası
            var culm0 = grove.Find("P3_Grove_01_LOD0_Culms");
            float baseY = float.MaxValue;
            foreach (var v in culm0.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                var w = culm0.TransformPoint(v);
                if (new Vector2(w.x - c.center.x, w.z - c.center.y).magnitude <= c.radius) baseY = Mathf.Min(baseY, w.y);
            }
            var origin = new Vector3(c.center.x, baseY, c.center.y);

            var root = new GameObject(c.name);
            var lods = new LOD[3];
            Mesh colMesh = null;
            for (int l = 0; l < 3; l++)
            {
                var rs = new List<Renderer>();
                foreach (var kind in new[] { "Culms", "Leaves" })
                {
                    var t = grove.Find($"P3_Grove_01_LOD{l}_{kind}");
                    float r = kind == "Culms" ? c.radius : c.radius * 1.35f;
                    var mesh = Crop(t, origin, c.center, r, $"{c.name}_LOD{l}_{kind}");
                    if (mesh == null) continue;
                    AssetDatabase.CreateAsset(mesh, $"{MeshFolder}/{mesh.name}.asset");
                    var go = new GameObject(mesh.name);
                    go.transform.SetParent(root.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    var srcR = t.GetComponent<MeshRenderer>();
                    mr.sharedMaterials = srcR.sharedMaterials;
                    mr.shadowCastingMode = srcR.shadowCastingMode;
                    mr.receiveShadows = srcR.receiveShadows;
                    GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(t.gameObject));
                    rs.Add(mr);
                    if (l == 1 && kind == "Culms") colMesh = mesh;
                }
                lods[l] = new LOD(src[l].screenRelativeTransitionHeight, rs.ToArray());
            }
            // Dışbükey gövde: kümenin tamamını katı tutar (top aradan geçip arkaya sızmaz)
            var col = new GameObject(c.name + "_COL");
            col.transform.SetParent(root.transform, false);
            var mc = col.AddComponent<MeshCollider>();
            mc.sharedMesh = colMesh;
            mc.convex = true;
            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(lods);
            lg.RecalculateBounds();
            // Geçiş mesafeleri koruyla aynı kalsın: ekran oranı boyutla ölçeklenir
            float k = lg.size / Mathf.Max(1f, grove.GetComponent<LODGroup>().size);
            for (int l = 0; l < 3; l++) lods[l].screenRelativeTransitionHeight = src[l].screenRelativeTransitionHeight * k;
            lg.SetLODs(lods);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            sb.AppendLine($"  {c.name}: oluşturuldu (yarıçap {c.radius} m).");
        }
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    static readonly (float yaw, float scale)[] Copies = { (0f, 1f), (137f, 0.92f) };

    static Mesh Crop(Transform t, Vector3 origin, Vector2 center, float radius, string name)
    {
        var src = t.GetComponent<MeshFilter>().sharedMesh;
        var v = src.vertices; var n = src.normals; var tg = src.tangents; var col = src.colors;
        var uvs = new List<Vector4>[4];
        for (int ch = 0; ch < 4; ch++) { uvs[ch] = new List<Vector4>(); src.GetUVs(ch, uvs[ch]); }
        var tri = src.triangles;
        var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>(); var nc = new List<Color>();
        var nuv = new List<Vector4>[4]; for (int ch = 0; ch < 4; ch++) nuv[ch] = new List<Vector4>();
        var ntri = new List<int>();
        // Kümeyi yoğunlaştırmak için kesit, döndürülmüş ikinci bir kopyayla birleştirilir
        foreach (var (yawDeg, sc) in Copies)
        {
        var q = Quaternion.Euler(0f, yawDeg, 0f);
        var map = new Dictionary<int, int>();
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector3 cw = (t.TransformPoint(v[tri[i]]) + t.TransformPoint(v[tri[i + 1]]) + t.TransformPoint(v[tri[i + 2]])) / 3f;
            if (new Vector2(cw.x - center.x, cw.z - center.y).magnitude > radius) continue;
            for (int k = 0; k < 3; k++)
            {
                int s = tri[i + k];
                if (!map.TryGetValue(s, out int d))
                {
                    d = nv.Count; map[s] = d;
                    nv.Add(q * ((t.TransformPoint(v[s]) - origin) * sc));
                    if (n.Length > 0) nn.Add(q * t.TransformDirection(n[s]).normalized);
                    if (tg.Length > 0) { var td = q * t.TransformDirection(tg[s]).normalized; nt.Add(new Vector4(td.x, td.y, td.z, tg[s].w)); }
                    if (col.Length > 0) nc.Add(col[s]);
                    for (int ch = 0; ch < 4; ch++) if (uvs[ch].Count > 0) nuv[ch].Add(uvs[ch][s]);
                }
                ntri.Add(d);
            }
        }
        }
        if (ntri.Count == 0) return null;
        var m = new Mesh { name = name };
        if (nv.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(nv);
        if (nn.Count == nv.Count) m.SetNormals(nn);
        if (nt.Count == nv.Count) m.SetTangents(nt);
        if (nc.Count == nv.Count) m.SetColors(nc);
        for (int ch = 0; ch < 4; ch++) if (nuv[ch].Count == nv.Count) m.SetUVs(ch, nuv[ch]);
        m.SetTriangles(ntri, 0);
        m.RecalculateBounds();
        return m;
    }

    // ---------------------------------------------------------------- Kurulum
    [MenuItem("Temari/SE417/Boundary/Rebuild Boundary Dressing")]
    static void RebuildMenu() => Debug.Log(Rebuild());
    [MenuItem("Temari/SE417/Boundary/Rebuild Boundary Dressing", true)] static bool V2() => InArena();

    public static string Rebuild()
    {
        var s = AssetDatabase.LoadAssetAtPath<ArenaBoundaryDressingSettings>(SettingsPath);
        var terrain = Terrain.activeTerrain;
        var blender = GameObject.Find("Arena_BlenderEdits")?.transform;
        if (s == null || terrain == null || blender == null) return "Sınır: ayar, terrain ya da Arena_BlenderEdits yok.";

        var dressing = GameObject.Find(ArenaInteractivePropsSetup.DressingRoot);
        if (dressing == null) { dressing = new GameObject(ArenaInteractivePropsSetup.DressingRoot); Undo.RegisterCreatedObjectUndo(dressing, "Boundary"); }
        var group = dressing.transform.Find(GroupName);
        if (group != null) Undo.DestroyObjectImmediate(group.gameObject);
        var g = new GameObject(GroupName);
        Undo.RegisterCreatedObjectUndo(g, "Boundary");
        g.transform.SetParent(dressing.transform, false);
        group = g.transform;

        var kits = new Dictionary<string, ArenaBoundaryDressingSettings.Kit>();
        foreach (var k in s.kits) kits[k.name] = k;

        var all = new List<ArenaBoundaryDressingSettings.Entry>(s.entries);
        int disabled = 0;
        if (s.replaceProceduralBamboo)
        {
            var b = GameObject.Find("Arena_Perimeter/Boundary");
            if (b != null)
            {
                var rng = new System.Random(417);
                foreach (Transform t in b.transform)
                {
                    if (!t.name.StartsWith("Bamboo_")) continue;
                    var r = t.GetComponentInChildren<Renderer>(true);
                    if (r == null) continue;
                    Vector3 c = r.bounds.center;
                    if (t.gameObject.activeSelf) { Undo.RecordObject(t.gameObject, "Boundary"); t.gameObject.SetActive(false); disabled++; }
                    all.Add(new ArenaBoundaryDressingSettings.Entry
                    {
                        kit = s.bambooKits[rng.Next(s.bambooKits.Length)],
                        angle = Mathf.Repeat(Mathf.Atan2(c.x, c.z) * Mathf.Rad2Deg, 360f),
                        radius = new Vector2(c.x, c.z).magnitude,
                        scale = Mathf.Lerp(s.bambooScale.x, s.bambooScale.y, (float)rng.NextDouble()),
                        yaw = (float)rng.NextDouble() * 360f,
                        note = "replaces " + t.name,
                    });
                }
            }
        }

        int placed = 0; var warn = new StringBuilder();
        for (int i = 0; i < all.Count; i++)
        {
            var e = all[i];
            if (!kits.TryGetValue(e.kit, out var kit)) { warn.AppendLine($"  kit yok: {e.kit}"); continue; }
            var go = Spawn(kit, blender);
            if (go == null) { warn.AppendLine($"  kaynak yok: {e.kit}"); continue; }
            go.name = $"BND_{i:000}_{e.kit}";
            float a = e.angle * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * e.radius;
            var t = go.transform;
            t.localScale = t.localScale * e.scale;
            t.rotation = Quaternion.Euler(0f, e.angle + 180f + e.yaw, 0f) * t.rotation;
            t.position = p;
            Physics.SyncTransforms();
            Bounds vb = VisualBounds(go);
            // Zemine oturt: ayak izindeki en alçak noktaya göre, görsel yüksekliğin "sink" kadarı gömülü
            float minH = float.MaxValue;
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
            {
                var q = vb.center + new Vector3(vb.extents.x * 0.7f * x, 0f, vb.extents.z * 0.7f * z);
                minH = Mathf.Min(minH, terrain.SampleHeight(q) + terrain.transform.position.y);
            }
            t.position += Vector3.up * (minH - vb.min.y - kit.sink * vb.size.y);
            t.SetParent(group, true);
            foreach (var lg in go.GetComponentsInChildren<LODGroup>()) lg.RecalculateBounds();
            placed++;
        }
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(group.gameObject.scene);
        return $"Sınır: {placed} obje kuruldu ({s.entries.Length} kompozisyon + {all.Count - s.entries.Length} bambu değişimi), {disabled} eski bambu kapatıldı.\n{warn}";
    }

    static GameObject Spawn(ArenaBoundaryDressingSettings.Kit kit, Transform blender)
    {
        if (kit.prefab != null)
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(kit.prefab);
            Undo.RegisterCreatedObjectUndo(p, "Boundary");
            return p;
        }
        var src = blender.Find(kit.sceneSource);
        if (src == null) return null;
        var go = Object.Instantiate(src.gameObject);
        Undo.RegisterCreatedObjectUndo(go, "Boundary");
        go.SetActive(true);
        // Collider'lar: kaynağın _COL ve __U##_COL kardeşleri, aynı göreli dönüşümle çocuk olarak
        foreach (Transform s in blender)
        {
            bool mine = s.name == kit.sceneSource + "_COL" || (s.name.StartsWith(kit.sceneSource + "__U") && s.name.EndsWith("_COL"));
            if (!mine || !s.gameObject.activeSelf) continue;
            var c = Object.Instantiate(s.gameObject);
            c.name = s.name;
            c.transform.SetParent(go.transform, true);
        }
        return go;
    }

    static Bounds VisualBounds(GameObject go)
    {
        Bounds b = default; bool has = false;
        var lg = go.GetComponent<LODGroup>();
        var list = new List<Renderer>();
        if (lg != null && lg.GetLODs().Length > 0) list.AddRange(lg.GetLODs()[0].renderers);
        else list.AddRange(go.GetComponentsInChildren<Renderer>());
        foreach (var r in list)
        {
            if (r == null || !r.enabled) continue;
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        return has ? b : new Bounds(go.transform.position, Vector3.one);
    }

    // ---------------------------------------------------------------- Doğrulama
    [MenuItem("Temari/SE417/Boundary/Validate Boundary")]
    static void ValidateMenu() => Debug.Log(Validate(true));
    [MenuItem("Temari/SE417/Boundary/Validate Boundary", true)] static bool V3() => InArena();

    public static string Validate(bool writeMap)
    {
        var s = AssetDatabase.LoadAssetAtPath<ArenaBoundaryDressingSettings>(SettingsPath);
        var terrain = Terrain.activeTerrain;
        visibleCache = null;
        Physics.SyncTransforms();
        var sb = new StringBuilder("Sınır doğrulaması\n");
        int n = Mathf.RoundToInt(360f / s.scanAngleStep);
        var firstR = new float[n]; var firstName = new string[n];
        var bndGroup = GameObject.Find(ArenaInteractivePropsSetup.DressingRoot + "/" + GroupName)?.transform;
        foreach (float probe in s.probeRadii)
        {
            int leaks = 0, invisible = 0; var sectors = new List<string>(); int start = -1;
            var invNames = new Dictionary<string, int>();
            for (int i = 0; i <= n; i++)
            {
                bool leak = false;
                if (i < n)
                {
                    float a = i * s.scanAngleStep * Mathf.Deg2Rad;
                    var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    firstR[i] = -1f; firstName[i] = "";
                    for (float r = s.scanFrom; r <= s.scanTo; r += 0.4f)
                    {
                        var p = d * r;
                        float g0 = terrain.SampleHeight(p) + terrain.transform.position.y + probe + 0.07f;
                        // Top herhangi bir yükseklikte (yuvarlanan ya da zıplayan) ilerleyebiliyorsa engel sayılmaz; hepsi kapalıysa engel.
                        Collider hit = null; bool wall = false; bool allBlocked = true;
                        foreach (float hh in s.probeHeights)
                        {
                            p.y = g0 + hh; Collider hh_hit = null; bool hh_wall = false;
                            foreach (var c in Physics.OverlapSphere(p, probe, ~(1 << 2), QueryTriggerInteraction.Ignore))
                            {
                                if (c is TerrainCollider) continue;
                                if (c.name.Contains("SafetyWall")) { hh_wall = true; continue; }
                                hh_hit = c; break;
                            }
                            if (hh_hit != null) { if (hit == null) hit = hh_hit; }
                            else { allBlocked = false; if (hh_wall) wall = true; }
                        }
                        p.y = g0;
                        if (!allBlocked) hit = null;
                        if (hit != null)
                        {
                            firstR[i] = r; firstName[i] = (bndGroup != null && hit.transform.IsChildOf(bndGroup) ? "BND:" : "") + hit.name;
                            if (!LooksVisible(hit, p)) { invisible++; invNames[hit.name] = invNames.TryGetValue(hit.name, out int q) ? q + 1 : 1; }
                            break;
                        }
                        if (wall) { firstR[i] = r; firstName[i] = "WALL"; leak = true; break; }
                    }
                    if (leak) leaks++;
                }
                if (leak && start < 0) start = i;
                if (!leak && start >= 0) { sectors.Add($"{start * s.scanAngleStep:F2}-{(i - 1) * s.scanAngleStep:F2}°"); start = -1; }
            }
            sb.AppendLine($"  top yarıçapı {probe:F2} m: görünmez duvara ulaşan açı {leaks}/{n}" + (sectors.Count > 0 ? " → " + string.Join(", ", sectors) : ""));
            sb.AppendLine($"    ilk değilen engelin görseli yok: {invisible} açı" + (invNames.Count > 0 ? " (" + string.Join(", ", Summ(invNames)) + ")" : ""));
            if (writeMap && probe == s.probeRadii[0]) WriteMap(firstR, firstName, s.scanAngleStep);
            sb.AppendLine("    bağlantı testi (çapraz yollar dahil): " + FloodLeaks(s, terrain, probe));
        }
        // Havada kalan ya da oyun alanına taşan sınır objeleri
        var group = GameObject.Find(ArenaInteractivePropsSetup.DressingRoot + "/" + GroupName);
        if (group != null)
        {
            int floating = 0, inside = 0;
            foreach (Transform t in group.transform)
            {
                var vb = VisualBounds(t.gameObject);
                float h = terrain.SampleHeight(vb.center) + terrain.transform.position.y;
                if (vb.min.y > h + 0.25f) { floating++; sb.AppendLine($"    havada: {t.name} ({vb.min.y - h:F2} m)"); }
                float rin = new Vector2(vb.center.x, vb.center.z).magnitude - Mathf.Max(vb.extents.x, vb.extents.z);
                if (rin < 92f) { inside++; sb.AppendLine($"    oyun alanına yakın (r {rin:F1}): {t.name}"); }
            }
            sb.AppendLine($"  sınır objeleri: {group.transform.childCount}, havada {floating}, r<92'ye uzanan {inside}");
        }
        return sb.ToString();
    }

    // Kutupsal ızgarada taşma testi: top, scanFrom halkasından başlayıp geçilebilir hücrelere yayılır
    // (herhangi bir probeHeights yüksekliğinde boşsa geçilebilir). Güvenlik duvarına değen hücreye ulaşılırsa sızıntıdır.
    static string FloodLeaks(ArenaBoundaryDressingSettings s, Terrain terrain, float probe)
    {
        float da = s.scanAngleStep, dr = 0.5f;
        int na = Mathf.RoundToInt(360f / da), nr = Mathf.FloorToInt((s.scanTo - s.scanFrom) / dr) + 1;
        var state = new byte[na, nr]; // 0 bilinmiyor, 1 geçilebilir, 2 kapalı, 3 duvar
        System.Func<int, int, byte> Get = (ai, ri) =>
        {
            if (state[ai, ri] != 0) return state[ai, ri];
            float a = ai * da * Mathf.Deg2Rad, r = s.scanFrom + ri * dr;
            var p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
            float g0 = terrain.SampleHeight(p) + terrain.transform.position.y + probe + 0.07f;
            byte res = 2;
            foreach (float hh in s.probeHeights)
            {
                p.y = g0 + hh; bool blocked = false, wall = false;
                foreach (var c in Physics.OverlapSphere(p, probe, ~(1 << 2), QueryTriggerInteraction.Ignore))
                {
                    if (c is TerrainCollider) continue;
                    if (c.name.Contains("SafetyWall")) { wall = true; continue; }
                    blocked = true; break;
                }
                if (!blocked) { res = wall ? (byte)3 : (byte)1; if (wall) break; }
            }
            state[ai, ri] = res; return res;
        };
        var seen = new bool[na, nr]; var q = new Queue<(int, int)>();
        for (int ai = 0; ai < na; ai++) if (Get(ai, 0) != 2) { seen[ai, 0] = true; q.Enqueue((ai, 0)); }
        var leakAngles = new SortedSet<int>(); var leakR = new Dictionary<int, float>();
        while (q.Count > 0)
        {
            var (ai, ri) = q.Dequeue();
            if (state[ai, ri] == 3) { leakAngles.Add(ai); continue; }
            foreach (var (oa, or) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int na2 = (ai + oa + na) % na, nr2 = ri + or;
                if (nr2 < 0 || nr2 >= nr || seen[na2, nr2]) continue;
                if (Get(na2, nr2) == 2) continue;
                seen[na2, nr2] = true; q.Enqueue((na2, nr2));
            }
        }
        if (leakAngles.Count == 0) return "duvara ulaşan yol yok";
        var parts = new List<string>(); int st = -1, prev = -1;
        foreach (int a in leakAngles) { if (st < 0) st = a; else if (a - prev > 2) { parts.Add($"{st * da:F1}-{prev * da:F1}°"); st = a; } prev = a; }
        parts.Add($"{st * da:F1}-{prev * da:F1}°");
        return $"duvara ulaşan {leakAngles.Count} hücre açısı → " + string.Join(", ", parts);
    }

    static IEnumerable<string> Summ(Dictionary<string, int> d) { foreach (var kv in d) yield return kv.Key + "×" + kv.Value; }

    // Collider'ın kendisinde, ebeveyninde ya da aynı adlı (_COL'suz) objede, temas noktasına yakın görünür renderer var mı?
    static List<Bounds> visibleCache;
    static bool LooksVisible(Collider c, Vector3 p)
    {
        if (visibleCache == null)
        {
            visibleCache = new List<Bounds>();
            foreach (var r in Object.FindObjectsOfType<Renderer>())
                if (r.enabled && r.bounds.size.magnitude < 80f) { var b = r.bounds; b.Expand(1.5f); visibleCache.Add(b); }
        }
        foreach (var b in visibleCache) if (b.Contains(p)) return true;
        var candidates = new List<Renderer>();
        var self = c.GetComponent<Renderer>(); if (self != null && self.enabled) return true;
        if (c.transform.parent != null) candidates.AddRange(c.transform.parent.GetComponentsInChildren<Renderer>());
        string baseName = c.name.Replace("_COL", "");
        int u = baseName.IndexOf("__U"); if (u > 0) baseName = baseName.Substring(0, u);
        var anchor = c.transform.parent != null ? c.transform.parent.Find(baseName) : null;
        if (anchor != null) candidates.AddRange(anchor.GetComponentsInChildren<Renderer>());
        foreach (var r in candidates)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            var b = r.bounds; b.Expand(2f);
            if (b.Contains(p)) return true;
        }
        return false;
    }

    static void WriteMap(float[] firstR, string[] firstName, float step)
    {
        int S = 1400; float half = 128f;
        var go = new GameObject("__mapcam") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = half;
        cam.transform.SetPositionAndRotation(new Vector3(0, 220, 0), Quaternion.Euler(90, 0, 0));
        cam.nearClipPlane = 1; cam.farClipPlane = 400;
        var rt = new RenderTexture(S, S, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tx = new Texture2D(S, S, TextureFormat.RGB24, false);
        tx.ReadPixels(new Rect(0, 0, S, S), 0, 0);
        RenderTexture.active = null; cam.targetTexture = null;
        Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        Vector2 W(float x, float z) => new Vector2((x + half) / (2 * half) * S, (z + half) / (2 * half) * S);
        void Dot(Vector2 p, int r, Color c)
        {
            for (int dx = -r; dx <= r; dx++) for (int dy = -r; dy <= r; dy++)
                if (dx * dx + dy * dy <= r * r) { int X = (int)p.x + dx, Y = (int)p.y + dy; if (X >= 0 && Y >= 0 && X < S && Y < S) tx.SetPixel(X, Y, c); }
        }
        for (float a = 0; a < 360; a += 0.05f) { float ar = a * Mathf.Deg2Rad; Dot(W(Mathf.Sin(ar) * 118f, Mathf.Cos(ar) * 118f), 2, Color.magenta); }
        for (int i = 0; i < firstR.Length; i++)
        {
            if (firstR[i] < 0) continue;
            float a = i * step * Mathf.Deg2Rad; string nm = firstName[i];
            Color c = nm == "WALL" ? Color.red : nm.StartsWith("BND:") ? new Color(0.2f, 1f, 0.3f) : new Color(0.85f, 0.85f, 0.9f);
            Dot(W(Mathf.Sin(a) * firstR[i], Mathf.Cos(a) * firstR[i]), nm == "WALL" ? 4 : 2, c);
        }
        tx.Apply();
        Directory.CreateDirectory(ReportFolder);
        File.WriteAllBytes(Path.Combine(ReportFolder, "boundary_validate.png"), tx.EncodeToPNG());
        Object.DestroyImmediate(tx);
    }
}
