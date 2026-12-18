using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// SE417_OpenArena ↔ Blender düzenleme akışı. Yalnız SE417_OpenArena açıkken çalışır.
///
/// Unity → Blender (Temari > SE417 > Blender > Export Arena To Blender):
///   unityExportFolder altına manifest.json (hiyerarşi, dünya matrisleri, materyaller, collider bilgisi, kategori),
///   terrain_heights.f32 (terrain'in tam çözünürlüklü dünya yükseklikleri) ve meshes/*.tmsh (mesh başına ikili veri:
///   konum, normal, UV0/UV1, köşe rengi, submesh üçgenleri) yazar. Hepsi Unity koordinatlarındadır;
///   Blender script'i (../Blender/scripts/temari_se417_arena.py) Unity = (−x_b, z_b, −y_b) dönüşümünü uygular.
///   İlk dışa aktarmada üreticiler kilitlenir (ArenaBlenderSync.asset → generatorsLocked).
///
/// Blender → Unity (Check / Apply Blender Edits): Blender'ın blenderExportFolder'a yazdığı edits.json'u okur.
///   - Terrain: yükseklikler TerrainData'ya yazılır (TerrainCollider kendiliğinden güncellenir).
///   - Taşınan objeler: dünya matrisi uygulanır. Bileşenler, script'ler ve fizik değişmez.
///   - Düzenlenen mesh'ler: editedAssetFolder/Meshes altına kaydedilir; MeshFilter ve aynı mesh'i kullanan
///     MeshCollider birlikte güncellenir (NavMesh çalışma anında collider'lardan üretildiği için kendiliğinden uyar).
///   - Blender'da eklenen objeler newObjectsRoot altında adla eşlenir. Collider yalnız ilk oluşturmada eklenir
///     (format 2: exporter'ın collider kararı; bitki, su ve dekor otomatik collider almaz) ve hiç kaldırılmaz.
///   - Blender'da silinen objeler yalnız raporlanır. Kapatma yalnız açık "retire" kaydıyla olur; hiçbir obje silinmez.
///   - Değişmeyen hiçbir şey yazılmaz: tekrar senkron 0 değişiklik verir. Kısmi export kapsam dışına dokunmaz.
///   - Sandbox testi (Test Blender Edits In Sandbox) canlı arenayı değiştirmeden kopyalar üzerinde dener.
///   Ayrıntı: SE417_SYNC_PIPELINE.md.
///   - Korunan referanslar (oyuncu, spawn, malzemeler, oyun objeleri, güvenlik duvarı, kamera, ışık) hiç değiştirilmez.
/// Check yalnız rapor verir; Apply, Undo kaydıyla uygular ve sahneyi kirli işaretler (sahneyi kullanıcı kaydeder).
/// </summary>
public static class ArenaBlenderBridge
{
    const string SceneName = "SE417_OpenArena";
    const string SettingsPath = "Assets/Settings/Arena/ArenaBlenderSync.asset";
    const int FormatVersion = 1;      // Unity → Blender manifest
    const int SyncFormatMax = 4;      // okunabilen en yeni Blender → Unity çıktısı (edits.json); 3 = 2 + LOD, mesh referansı, doku, collider kapatma; 4 = 3 + mevcut anchor üzerinde LOD

    // Blender'a hiç gitmeyen kökler (yalnız script/UI).
    static readonly HashSet<string> SkipRoots = new HashSet<string>
        { "GameManager", "OrderManager", "Feedback", "EventSystem", "HUD", "GameMenus", "ArenaSession" };

    // ------------------------------------------------------------------ JSON modelleri

    [Serializable] public class Manifest
    {
        public int version = FormatVersion;
        public string scene, exportedAt, projectPath;
        public string axisNote = "Unity coordinates (left-handed, Y up). Blender = (-x_u, -z_u, y_u).";
        public TerrainInfo terrain;
        public List<MaterialInfo> materials = new List<MaterialInfo>();
        public List<MeshInfo> meshes = new List<MeshInfo>();
        public List<NodeInfo> nodes = new List<NodeInfo>();
    }

    [Serializable] public class TerrainInfo
    {
        public string id, name, terrainDataPath, heightsFile, layerTexture, layerName;
        public float[] position, size, layerTileSize, layerColor;
        public int resolution;
        public float minHeight, maxHeight;
    }

    [Serializable] public class MaterialInfo
    {
        public string id, name, assetPath, shader, mainTex;
        public float[] color, emission, tiling, offset;
        public float metallic, smoothness, cutoff;
        public int renderMode = -1;
        public bool transparent;
    }

    [Serializable] public class MeshInfo
    {
        public string id, name, assetPath, file;
        public int vertexCount;
        public int[] indexCounts;
        public bool normals, uv, uv1, colors;
    }

    [Serializable] public class NodeInfo
    {
        public string id, name, path, parent, collection, mesh, collider, colliderMesh, prefab, layer, tag;
        public bool active, isProtected, trigger, rendererEnabled, isStatic;
        public float[] world;   // Unity localToWorld, satır sırasıyla 16 değer
        public List<string> materials = new List<string>();
        public List<string> components = new List<string>();
        public float[] colliderCenter, colliderSize;   // Box/Sphere/Capsule için bilgi
    }

    [Serializable] public class Edits
    {
        public int version;
        public string source, exportedAt;
        public bool verifyAll;
        public TerrainEdit terrain;
        public List<MeshEdit> meshes = new List<MeshEdit>();
        public List<MaterialEdit> materials = new List<MaterialEdit>();
        public List<ObjectEdit> objects = new List<ObjectEdit>();
        public List<ObjectEdit> created = new List<ObjectEdit>();
        public List<string> missing = new List<string>();
        public List<string> protectedChanged = new List<string>();
        // format 2
        public PolicyInfo policy;
        public ScopeInfo scope;
        public List<RetireEdit> retire = new List<RetireEdit>();
        public List<ErrorEdit> errors = new List<ErrorEdit>();
        // format 3
        public string[] features;
        public List<LodGroupEdit> lodGroups = new List<LodGroupEdit>();
    }

    /// <summary>Format 3: bir Unity LODGroup'u. Üyeleri (created içinde lodGroup = name) bu kökün çocuklarıdır; üyeler
    /// hiçbir zaman ayrı, bağımsız obje olarak görünmez ve collider almaz.</summary>
    [Serializable] public class LodGroupEdit
    {
        public string name, collection, zone, catalogueId;
        public int levels;
        public float[] screen, world;
        public string[] members;
        // format 4: mevcut bir Unity objesine (anchor, ör. korunan V05 ağacı) eklenen LODGroup. LOD0 = anchor'ın mevcut
        // renderer'ları (kimlik, konum, materyal ve collider değişmez); yalnız LOD1+ yeni çocuk objelerdir.
        public string anchorId;
        public string[] lod0, lod0Names;
    }

    [Serializable] public class PolicyInfo { public string source, mode; }
    [Serializable] public class ScopeInfo { public bool partial, terrain; public string[] zones, assets; }
    [Serializable] public class RetireEdit { public string unityId, name, kind, reason; }   // kind: existing | created
    [Serializable] public class ErrorEdit { public string name, error; }

    [Serializable] public class TerrainEdit
    {
        public bool changed;
        public string file, method;
        public int resolution;
        public float maxDelta;
        public bool pendingChanged;   // format 2: Blender'da değişmiş ama bu export'a alınmamış
        public string skipped;
    }

    [Serializable] public class MeshEdit
    {
        public string name, unityMesh, file;
        public string unityMeshAsset;   // format 3: reference = true → mevcut Unity mesh'i kullanılır, dosya yok
        public bool reference;
        public int vertexCount;
        public int[] indexCounts;
        public bool normals, uv, uv1, colors;
        public List<string> materials = new List<string>();
    }

    [Serializable] public class MaterialEdit
    {
        public string key, unityMaterial, name;
        public float[] color;
        // format 3: Unity karşılığı olmayan dokulu materyal (yer tutucu yalnız ilk kez oluşturulur, sonra elle ayarlanır)
        public string baseMap, normalMap;
        public bool alphaClip;
        public float cutoff = 0.5f, metallic, smoothness = 0.2f;
        public float[] tiling, offset;
        // Tripo PBR (exporter 2.3.0): Standard'a dönüştürülmüş haritalar. metallicGlossMap R = metallic, A = smoothness;
        // occlusionMap gri (Standard G kanalını okur); emissionMap sRGB, emissionColor HDR (renk × güç).
        public string metallicGlossMap, occlusionMap, emissionMap;
        public float[] emissionColor;
        public float glossScale = 1f, occlusionStrength = 1f;
    }

    [Serializable] public class ObjectEdit
    {
        public string unityId, name, collection, mesh, role;   // role: "render", "collider", "colliderOnly", "nocollider"
        public bool moved, meshChanged, hidden;
        public float[] world;
        // format 2
        public string collider;       // yeni objeler: mesh | none | only (yalnız ilk oluşturmada uygulanır)
        public string colliderReason, colliderMode, zone, catalogueId, worldSource;   // colliderMode: follow | keep
        // format 3
        public string lodGroup;        // LOD üyesi: grubun adı
        public int lodLevel;
        public string colliderEnabled; // "off": mevcut objenin collider'ları kapatılır (silinmez)
        // format 4: anchor'lı LOD üyesi. Yerini aldığı LOD0 objesinin dünya konumuna (lodSource), yoksa anchor'a göre
        // yerel matrise (anchorLocal) konur; böylece anchor nerede olursa olsun hizalı kalır.
        public string lodSource;
        public float[] anchorLocal;
    }

    // ------------------------------------------------------------------ makineye özel durum

    /// <summary>
    /// Makineye özel senkron bilgisi (son dışa/içe aktarma, kaynak .blend yolu). Paylaşılan ArenaBlenderSync.asset'e
    /// yazılmaz: her senkron o asset'i değiştirmez, kişisel dosya yolları depoya girmez. UserSettings/ .gitignore'dadır.
    /// </summary>
    public static class LocalState
    {
        [Serializable] class Data { public string lastExport, lastImport; }
        static string FilePath => Path.Combine(ProjectRoot, "UserSettings", "Temari_SE417_BlenderSync.json");

        static Data Read()
        {
            try { if (File.Exists(FilePath)) return JsonUtility.FromJson<Data>(File.ReadAllText(FilePath)) ?? new Data(); }
            catch (Exception) { }
            return new Data();
        }

        public static string LastExport => Read().lastExport;
        public static string LastImport => Read().lastImport;

        public static void Write(string export, string import)
        {
            Data d = Read();
            if (export != null) d.lastExport = export;
            if (import != null) d.lastImport = import;
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, JsonUtility.ToJson(d, true), new UTF8Encoding(false));
        }
    }

    [MenuItem("Temari/SE417/Blender/Show Last Sync (this machine)")]
    static void ShowLastSync() => Debug.Log("SE417 sync on this machine. Last export: " + OrNone(LocalState.LastExport) +
                                            ". Last import: " + OrNone(LocalState.LastImport) + ".");
    static string OrNone(string v) => string.IsNullOrEmpty(v) ? "none" : v;

    // ------------------------------------------------------------------ menü

    [MenuItem("Temari/SE417/Blender/Export Arena To Blender")]
    public static void ExportMenu()
    {
        string report = Export();
        if (report != null) EditorUtility.DisplayDialog("Export Arena To Blender", report, "OK");
    }

    [MenuItem("Temari/SE417/Blender/Check Blender Edits (dry run)")]
    public static void CheckMenu() => Debug.Log(Import(null, false));

    [MenuItem("Temari/SE417/Blender/Apply Blender Edits")]
    public static void ApplyMenu()
    {
        string preview = Import(null, false);
        if (preview == null) return;
        if (!EditorUtility.DisplayDialog("Apply Blender Edits", preview + "\n\nUygulansın mı? (Undo ile geri alınabilir)", "Uygula", "Vazgeç"))
            return;
        Debug.Log(Import(null, true));
    }

    [MenuItem("Temari/SE417/Blender/Toggle Generator Lock")]
    public static void ToggleLock()
    {
        var s = LoadSettings(true);
        s.generatorsLocked = !s.generatorsLocked;
        EditorUtility.SetDirty(s);
        AssetDatabase.SaveAssets();
        Debug.Log($"ArenaBlenderBridge: üretici kilidi {(s.generatorsLocked ? "AÇIK (Generate/Build Perimeter çalışmaz)" : "KAPALI")}.");
    }

    /// <summary>Üreticiler çağırır: kilitliyse hata yazar ve false döner.</summary>
    public static bool GeneratorsAllowed(string tool)
    {
        var s = AssetDatabase.LoadAssetAtPath<ArenaBlenderSyncSettings>(SettingsPath);
        if (s == null || !s.generatorsLocked) return true;
        Debug.LogError($"{tool}: arena Blender akışına alındı; elle yapılan düzenlemeleri ezmemek için üretici kilitli. " +
                       "Gerekirse önce Temari > SE417 > Blender > Toggle Generator Lock (ve yedek).");
        return false;
    }

    static ArenaBlenderSyncSettings LoadSettings(bool create)
    {
        var s = AssetDatabase.LoadAssetAtPath<ArenaBlenderSyncSettings>(SettingsPath);
        if (s == null && create)
        {
            s = ScriptableObject.CreateInstance<ArenaBlenderSyncSettings>();
            AssetDatabase.CreateAsset(s, SettingsPath);
        }
        return s;
    }

    static bool InArena()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name == SceneName) return true;
        Debug.LogError($"ArenaBlenderBridge: yalnız {SceneName} sahnesinde çalışır (açık sahne: {scene.name}).");
        return false;
    }

    static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    static string Abs(string rel) => Path.GetFullPath(Path.Combine(ProjectRoot, rel));

    // ================================================================== Unity → Blender

    /// <summary>Arenayı dışa aktarır; outFolder boşsa ayardaki klasör. Rapor döner (hata varsa null).</summary>
    public static string Export(string outFolder = null)
    {
        if (!InArena()) return null;
        var s = LoadSettings(true);
        string dir = Abs(string.IsNullOrEmpty(outFolder) ? s.unityExportFolder : outFolder);
        string meshDir = Path.Combine(dir, "meshes");
        if (Directory.Exists(meshDir))
            foreach (string f in Directory.GetFiles(meshDir, "*.tmsh")) File.Delete(f);
        Directory.CreateDirectory(meshDir);

        var m = new Manifest
        {
            scene = SceneName,
            exportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            projectPath = ProjectRoot.Replace('\\', '/')
        };
        var meshIds = new Dictionary<Mesh, string>();
        var matIds = new Dictionary<Material, string>();
        var usedFileNames = new HashSet<string>();

        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (SkipRoots.Contains(root.name)) continue;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                var terrain = t.GetComponent<Terrain>();
                if (terrain != null) { m.terrain = ExportTerrain(terrain, dir); }
                m.nodes.Add(ExportNode(t, terrain != null, m, meshIds, matIds, meshDir, usedFileNames));
            }
        }

        File.WriteAllText(Path.Combine(dir, "manifest.json"), JsonUtility.ToJson(m, true), new UTF8Encoding(false));
        LocalState.Write(m.exportedAt, null);
        if (!s.generatorsLocked)
        {
            s.generatorsLocked = true;
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
        }

        int prot = m.nodes.Count(n => n.isProtected);
        return $"Dışa aktarıldı: {dir}\n{m.nodes.Count} obje ({prot} korunan referans), {m.meshes.Count} mesh, " +
               $"{m.materials.Count} materyal, terrain {(m.terrain != null ? m.terrain.resolution + "²" : "yok")}.\n" +
               "Üretici kilidi açık (Generate Arena Greybox ve Build Arena Perimeter çalışmaz).";
    }

    static string Collection(Transform t, out bool isProtected)
    {
        Transform root = t.root;
        string r = root.name;
        isProtected = false;
        // Kökün altındaki ilk grup (ör. Arena_Greybox/Arena_Dressing).
        Transform group = t == root ? null : t;
        while (group != null && group.parent != root) group = group.parent;
        string g = group != null ? group.name : null;

        switch (r)
        {
            case "Temari":
            case "SpawnPoint":
                isProtected = true; return "SE417_Protected_Refs/Player";
            case "ServingPlate":
                isProtected = true; return "SE417_Protected_Refs/Gameplay";
            case "Main Camera":
            case "Directional Light":
                isProtected = true; return "SE417_Protected_Refs/Scene";
        }
        if (r.StartsWith("Pickup_")) { isProtected = true; return "SE417_Protected_Refs/Ingredients"; }
        if (r == "Arena_Greybox")
        {
            if (g == null) return "SE417_Greybox";
            if (g == "Arena_Terrain") return "SE417_Terrain";
            if (g == "Arena_Gameplay") { isProtected = true; return "SE417_Protected_Refs/Gameplay"; }
            if (g == "Arena_SafetyWall") { isProtected = true; return "SE417_Protected_Refs/Boundary"; }
            return "SE417_Greybox/" + g.Replace("Arena_", "Greybox_");
        }
        if (r == "Arena_Perimeter") return g == null ? "SE417_Perimeter" : "SE417_Perimeter/Perimeter_" + g;
        if (r == LoadSettings(false)?.newObjectsRoot) return "SE417_New";
        return "SE417_Other/" + r;
    }

    static NodeInfo ExportNode(Transform t, bool isTerrain, Manifest m, Dictionary<Mesh, string> meshIds,
                               Dictionary<Material, string> matIds, string meshDir, HashSet<string> used)
    {
        var n = new NodeInfo
        {
            id = GlobalObjectId.GetGlobalObjectIdSlow(t.gameObject).ToString(),
            name = t.name,
            path = PathOf(t),
            parent = t.parent != null ? GlobalObjectId.GetGlobalObjectIdSlow(t.parent.gameObject).ToString() : "",
            active = t.gameObject.activeSelf,
            isStatic = GameObjectUtility.GetStaticEditorFlags(t.gameObject) != 0,
            layer = LayerMask.LayerToName(t.gameObject.layer),
            tag = t.tag,
            world = Rows(t.localToWorldMatrix),
            collider = "", colliderMesh = "", mesh = "", prefab = ""
        };
        n.collection = Collection(t, out n.isProtected);
        if (isTerrain) n.collection = "SE417_Terrain";

        var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
        if (src != null) n.prefab = AssetDatabase.GetAssetPath(src);
        foreach (Component c in t.GetComponents<Component>())
            if (c != null && !(c is Transform)) n.components.Add(c.GetType().Name);

        var mf = t.GetComponent<MeshFilter>();
        var mr = t.GetComponent<MeshRenderer>();
        if (mf != null && mf.sharedMesh != null)
        {
            n.mesh = MeshId(mf.sharedMesh, m, meshIds, meshDir, used);
            n.rendererEnabled = mr != null && mr.enabled;
            if (mr != null)
                foreach (Material mat in mr.sharedMaterials) n.materials.Add(MaterialId(mat, m, matIds));
        }

        var col = t.GetComponent<Collider>();
        if (col != null && !(col is TerrainCollider))
        {
            n.collider = col.GetType().Name;
            n.trigger = col.isTrigger;
            if (col is MeshCollider mc && mc.sharedMesh != null)
                n.colliderMesh = mf != null && mc.sharedMesh == mf.sharedMesh ? n.mesh : MeshId(mc.sharedMesh, m, meshIds, meshDir, used);
            else if (col is BoxCollider bc) { n.colliderCenter = V(bc.center); n.colliderSize = V(bc.size); }
            else if (col is SphereCollider sc) { n.colliderCenter = V(sc.center); n.colliderSize = new[] { sc.radius }; }
            else if (col is CapsuleCollider cc) { n.colliderCenter = V(cc.center); n.colliderSize = new[] { cc.radius, cc.height, cc.direction }; }
        }
        return n;
    }

    static TerrainInfo ExportTerrain(Terrain terrain, string dir)
    {
        TerrainData td = terrain.terrainData;
        int res = td.heightmapResolution;
        float[,] h = td.GetHeights(0, 0, res, res);   // [z, x], 0..1
        Vector3 pos = terrain.transform.position, size = td.size;
        float min = float.MaxValue, max = float.MinValue;
        using (var w = new BinaryWriter(File.Create(Path.Combine(dir, "terrain_heights.f32"))))
        {
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    float y = pos.y + h[z, x] * size.y;
                    w.Write(y);
                    if (y < min) min = y;
                    if (y > max) max = y;
                }
        }
        var info = new TerrainInfo
        {
            id = GlobalObjectId.GetGlobalObjectIdSlow(terrain.gameObject).ToString(),
            name = terrain.name,
            terrainDataPath = AssetDatabase.GetAssetPath(td),
            heightsFile = "terrain_heights.f32",
            position = V(pos), size = V(size),
            resolution = res, minHeight = min, maxHeight = max,
            layerTexture = "", layerName = ""
        };
        TerrainLayer layer = td.terrainLayers != null && td.terrainLayers.Length > 0 ? td.terrainLayers[0] : null;
        if (layer != null)
        {
            info.layerName = layer.name;
            if (layer.diffuseTexture != null) info.layerTexture = Path.GetFullPath(AssetDatabase.GetAssetPath(layer.diffuseTexture)).Replace('\\', '/');
            info.layerTileSize = new[] { layer.tileSize.x, layer.tileSize.y };
            info.layerColor = C(layer.diffuseRemapMax);
        }
        return info;
    }

    static string MeshId(Mesh mesh, Manifest m, Dictionary<Mesh, string> ids, string meshDir, HashSet<string> used)
    {
        if (ids.TryGetValue(mesh, out string id)) return id;
        string baseName = Sanitize(mesh.name);
        id = baseName;
        for (int i = 2; used.Contains(id); i++) id = baseName + "_" + i;
        used.Add(id);
        ids[mesh] = id;

        var info = new MeshInfo { id = id, name = mesh.name, assetPath = AssetDatabase.GetAssetPath(mesh), file = "meshes/" + id + ".tmsh" };
        WriteMesh(Path.Combine(meshDir, id + ".tmsh"), mesh, info);
        m.meshes.Add(info);
        return id;
    }

    static string MaterialId(Material mat, Manifest m, Dictionary<Material, string> ids)
    {
        if (mat == null) return "";
        if (ids.TryGetValue(mat, out string id)) return id;
        string path = AssetDatabase.GetAssetPath(mat);
        id = string.IsNullOrEmpty(path) ? "builtin:" + mat.name : path + (AssetDatabase.IsSubAsset(mat) ? "#" + mat.name : "");
        ids[mat] = id;
        var info = new MaterialInfo
        {
            id = id, name = mat.name, assetPath = path, shader = mat.shader.name, mainTex = "",
            color = C(mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white),
            emission = C(mat.HasProperty("_EmissionColor") && mat.IsKeywordEnabled("_EMISSION") ? mat.GetColor("_EmissionColor") : Color.black),
            tiling = new[] { 1f, 1f }, offset = new[] { 0f, 0f },
            metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f,
            smoothness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f,
            cutoff = mat.HasProperty("_Cutoff") ? mat.GetFloat("_Cutoff") : 0.5f,
            renderMode = mat.HasProperty("_Mode") ? Mathf.RoundToInt(mat.GetFloat("_Mode")) : -1,
            transparent = mat.renderQueue >= 2450
        };
        if (mat.HasProperty("_MainTex") && mat.mainTexture != null)
        {
            string tp = AssetDatabase.GetAssetPath(mat.mainTexture);
            if (!string.IsNullOrEmpty(tp)) info.mainTex = Path.GetFullPath(tp).Replace('\\', '/');
            info.tiling = new[] { mat.mainTextureScale.x, mat.mainTextureScale.y };
            info.offset = new[] { mat.mainTextureOffset.x, mat.mainTextureOffset.y };
        }
        m.materials.Add(info);
        return id;
    }

    // ------------------------------------------------------------------ ikili mesh biçimi (.tmsh)
    // "TMSH", int version, int vertexCount, int flags (1 normal, 2 uv0, 4 color, 8 uv1), int submeshCount,
    // int[submeshCount] indexCount; ardından float3 pos[], float3 normal[], float2 uv0[], float4 color[], float2 uv1[],
    // int index[] (submesh sırasıyla, üçgen listesi). Unity mesh-yerel koordinatları.

    static void WriteMesh(string file, Mesh mesh, MeshInfo info)
    {
        var verts = new List<Vector3>(); mesh.GetVertices(verts);
        var normals = new List<Vector3>(); mesh.GetNormals(normals);
        var uv = new List<Vector2>(); mesh.GetUVs(0, uv);
        var uv1 = new List<Vector2>(); mesh.GetUVs(1, uv1);
        var colors = new List<Color>(); mesh.GetColors(colors);
        int vc = verts.Count;
        info.vertexCount = vc;
        info.normals = normals.Count == vc;
        info.uv = uv.Count == vc;
        info.uv1 = uv1.Count == vc;
        info.colors = colors.Count == vc;
        var subs = new List<int[]>();
        for (int i = 0; i < mesh.subMeshCount; i++)
            subs.Add(mesh.GetTopology(i) == MeshTopology.Triangles ? mesh.GetTriangles(i) : new int[0]);
        info.indexCounts = subs.Select(a => a.Length).ToArray();

        using (var w = new BinaryWriter(File.Create(file)))
        {
            w.Write(Encoding.ASCII.GetBytes("TMSH"));
            w.Write(FormatVersion);
            w.Write(vc);
            w.Write((info.normals ? 1 : 0) | (info.uv ? 2 : 0) | (info.colors ? 4 : 0) | (info.uv1 ? 8 : 0));
            w.Write(subs.Count);
            foreach (int[] s in subs) w.Write(s.Length);
            foreach (Vector3 v in verts) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
            if (info.normals) foreach (Vector3 v in normals) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
            if (info.uv) foreach (Vector2 v in uv) { w.Write(v.x); w.Write(v.y); }
            if (info.colors) foreach (Color c in colors) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); }
            if (info.uv1) foreach (Vector2 v in uv1) { w.Write(v.x); w.Write(v.y); }
            foreach (int[] s in subs) foreach (int i in s) w.Write(i);
        }
    }

    static Mesh ReadMesh(string file, string name)
    {
        using (var r = new BinaryReader(File.OpenRead(file)))
        {
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "TMSH") throw new Exception("Geçersiz mesh dosyası: " + file);
            r.ReadInt32();
            int vc = r.ReadInt32(), flags = r.ReadInt32(), sc = r.ReadInt32();
            var counts = new int[sc];
            for (int i = 0; i < sc; i++) counts[i] = r.ReadInt32();
            var mesh = new Mesh { name = name };
            if (vc > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var v3 = new Vector3[vc];
            for (int i = 0; i < vc; i++) v3[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            mesh.vertices = v3;
            if ((flags & 1) != 0)
            {
                var n = new Vector3[vc];
                for (int i = 0; i < vc; i++) n[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                mesh.normals = n;
            }
            if ((flags & 2) != 0)
            {
                var uv = new Vector2[vc];
                for (int i = 0; i < vc; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                mesh.uv = uv;
            }
            if ((flags & 4) != 0)
            {
                var c = new Color[vc];
                for (int i = 0; i < vc; i++) c[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                mesh.colors = c;
            }
            if ((flags & 8) != 0)
            {
                var uv = new Vector2[vc];
                for (int i = 0; i < vc; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                mesh.uv2 = uv;
            }
            mesh.subMeshCount = sc;
            for (int s = 0; s < sc; s++)
            {
                var idx = new int[counts[s]];
                for (int i = 0; i < idx.Length; i++) idx[i] = r.ReadInt32();
                mesh.SetTriangles(idx, s, false);
            }
            mesh.RecalculateBounds();
            if ((flags & 1) == 0) mesh.RecalculateNormals();
            if ((flags & 2) != 0) mesh.RecalculateTangents();
            return mesh;
        }
    }

    // ================================================================== Blender → Unity

    /// <summary>
    /// Senkronun hedefi. Canlı: aktif SE417_OpenArena (asset'ler kaydedilir, Undo'lu). Sandbox: kaydedilmemiş ayrı bir
    /// test sahnesi; objeler unityId → klon sözlüğüyle bulunur, mesh/materyal asset'i yazılmaz, terrain'e dokunulmaz.
    /// </summary>
    public sealed class SyncTarget
    {
        public bool sandbox;
        public UnityEngine.SceneManagement.Scene scene;
        public Dictionary<string, GameObject> ids;   // yalnız sandbox
        public Transform createdRoot;                  // yalnız sandbox
        public ArenaMaterialMap materialMap;           // test: ArtKit eşlemesi yerine bu kullanılır (asset değişmez)
        internal readonly Dictionary<string, Material> placeholders = new Dictionary<string, Material>();
        internal readonly List<UnityEngine.Object> temporary = new List<UnityEngine.Object>();
        internal readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        internal bool Undoable => !sandbox;
    }

    /// <summary>Bir içe aktarmanın sayıları. Changes 0 ise sahne kirli işaretlenmez.</summary>
    public sealed class SyncResult
    {
        public int moved, meshAssigned, materialsChanged, created, createdUpdated, retired;
        public int retireBlocked, retireAlready, duplicateSkipped, notFound, missingReported, exportErrors;
        public int terrainPoints;
        public int collidersDisabled, lodGroupsCreated, lodGroupsUpdated, meshRefMissing;
        public int lodLoose;   // rapor: anchor altında hiçbir LOD seviyesinde olmayan etkin renderer (değişiklik sayılmaz)
        public string report;
        public int Changes => moved + meshAssigned + materialsChanged + created + createdUpdated + retired + terrainPoints +
                              collidersDisabled + lodGroupsCreated + lodGroupsUpdated;
    }

    /// <summary>
    /// Blender çıktısını okur. apply false: yalnız rapor (dry run). folder boşsa ayardaki klasör.
    /// verifyAll ile yazılmış bir çıktıda (Blender doğrulama modu) tüm mesh ve objeler Unity'dekiyle karşılaştırılır.
    /// </summary>
    public static string Import(string folder, bool apply)
    {
        if (!InArena()) return null;
        return ImportInto(null, folder, apply)?.report;
    }

    /// <summary>
    /// İçe aktarma (format 1 ve 2). Kurallar (SE417_SYNC_PIPELINE.md):
    ///   - Değişmeyen hiçbir şey yazılmaz; ikinci bir uygulama 0 değişiklik verir ve sahneyi kirletmez.
    ///   - Blender'da silinen objeler ("missing") yalnız raporlanır. Kapatma yalnız açık "retire" kaydıyla olur; obje
    ///     asla silinmez. Korunan objeler ve oynanış bileşeni (MonoBehaviour) taşıyanlar emekliye ayrılamaz.
    ///   - Yeni objeler newObjectsRoot altında adla eşlenir; aynı adlı birden çok obje varsa dokunulmaz.
    ///   - Collider yalnız ilk oluşturmada eklenir, hiçbir zaman kaldırılmaz.
    /// </summary>
    public static SyncResult ImportInto(SyncTarget target, string folder, bool apply)
    {
        s_mapOverride = target != null ? target.materialMap : null;
        try { return ImportIntoCore(target, folder, apply); }
        finally { s_mapOverride = null; }
    }

    // Test için geçici materyal eşlemesi (SyncTarget.materialMap). Boşken ArtKit/ArenaMaterialMap.asset kullanılır.
    static ArenaMaterialMap s_mapOverride;
    static ArenaMaterialMap CurrentMap() => s_mapOverride != null ? s_mapOverride : ArenaArtTools.LoadMaterialMap();

    static SyncResult ImportIntoCore(SyncTarget target, string folder, bool apply)
    {
        var res = new SyncResult();
        var s = LoadSettings(target == null);
        if (s == null) s = ScriptableObject.CreateInstance<ArenaBlenderSyncSettings>();
        string dir = Abs(string.IsNullOrEmpty(folder) ? s.blenderExportFolder : folder);
        string file = Path.Combine(dir, "edits.json");
        if (!File.Exists(file)) { Debug.LogError("ArenaBlenderBridge: Blender çıktısı yok: " + file); return null; }
        var e = JsonUtility.FromJson<Edits>(File.ReadAllText(file));
        if (e.version < 1 || e.version > SyncFormatMax)
        {
            Debug.LogError($"ArenaBlenderBridge: bilinmeyen çıktı sürümü {e.version} (desteklenen 1–{SyncFormatMax}). Exporter'ı güncelle.");
            return null;
        }
        bool sandbox = target != null && target.sandbox;
        var sb = new StringBuilder();
        sb.AppendLine($"Blender çıktısı v{e.version}: {e.source} ({e.exportedAt}){(e.verifyAll ? " [doğrulama modu]" : "")}" +
                      (sandbox ? " [SANDBOX: canlı arena değişmez]" : ""));
        if (e.policy != null && !string.IsNullOrEmpty(e.policy.mode))
            sb.AppendLine($"Policy: {e.policy.mode} ({e.policy.source}).");
        bool partial = e.scope != null && e.scope.partial;
        if (partial)
            sb.AppendLine($"Kısmi export: bölge [{string.Join(", ", e.scope.zones ?? new string[0])}], asset " +
                          $"[{string.Join(", ", e.scope.assets ?? new string[0])}]. Kapsam dışındaki hiçbir şeye dokunulmaz.");
        if (e.errors != null && e.errors.Count > 0)
        {
            res.exportErrors = e.errors.Count;
            sb.AppendLine($"UYARI: Blender {e.errors.Count} objeyi hatayla atladı: " +
                          string.Join("; ", e.errors.Take(6).Select(x => x.name + ": " + x.error)) + (e.errors.Count > 6 ? "…" : ""));
        }
        if (apply && !sandbox) Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();

        // ---- terrain (sandbox'ta yalnız rapor)
        if (e.terrain != null && (e.terrain.changed || e.verifyAll) && !string.IsNullOrEmpty(e.terrain.file))
            sb.AppendLine(ImportTerrain(Path.Combine(dir, e.terrain.file), e.terrain, apply && !sandbox, s, res));
        else if (e.terrain != null && e.terrain.pendingChanged)
            sb.AppendLine($"Terrain: Blender'da {e.terrain.maxDelta:F2} m'ye kadar değişmiş, bu export'a alınmadı ({e.terrain.skipped}).");
        else sb.AppendLine("Terrain: değişiklik yok.");

        // ---- mesh'ler
        var manifestMeshes = LoadManifestMeshes(s);
        var newMeshes = new Dictionary<string, Mesh>();
        var meshMats = new Dictionary<string, Material[]>();
        float worstMesh = 0f; string worstMeshName = "";
        int meshCompared = 0, meshAssetsWritten = 0;
        var refMissing = new List<string>();
        int meshRefs = 0;
        foreach (MeshEdit me in e.meshes)
        {
            if (me.reference)
            {
                // Format 3: Blender'da değişmemiş bir Unity mesh'i (ör. Level01 FBX ağacı) yeniden kullanılır; kopya yazılmaz.
                Mesh rm = FindOriginalMesh(me.unityMesh, manifestMeshes);
                if (rm == null) { res.meshRefMissing++; refMissing.Add(me.name); continue; }
                meshRefs++;
                if (apply) meshMats[me.name] = me.materials.Select(k => ResolveMaterial(k, e, s, target, dir)).ToArray();
                newMeshes[me.name] = rm;
                continue;
            }
            Mesh mesh = ReadMesh(Path.Combine(dir, me.file), me.name);
            Mesh original = FindOriginalMesh(me.unityMesh, manifestMeshes);
            if (original != null)
            {
                float d = MeshDistance(original, mesh, out string why);
                meshCompared++;
                if (d > worstMesh) { worstMesh = d; worstMeshName = me.name + (why != null ? " (" + why + ")" : ""); }
            }
            if (apply)
            {
                if (sandbox) target.temporary.Add(mesh);
                else
                {
                    Mesh saved = SaveMeshAsset(mesh, me.name, s, out bool written);
                    if (written) meshAssetsWritten++;
                    mesh = saved;
                }
                meshMats[me.name] = me.materials.Select(k => ResolveMaterial(k, e, s, target, dir)).ToArray();
            }
            newMeshes[me.name] = mesh;
        }
        if (meshRefs > 0) sb.AppendLine($"Mesh referansı: {meshRefs} mevcut Unity mesh'i yeniden kullanıldı (asset yazılmadı).");
        if (refMissing.Count > 0)
            sb.AppendLine($"UYARI: {refMissing.Count} mesh referansı Unity'de bulunamadı; bu mesh'i kullanan yeni objeler atlandı: " +
                          string.Join(", ", refMissing.Take(6)) + ".");
        if (e.meshes.Count > 0)
            sb.AppendLine($"Mesh: {e.meshes.Count} mesh geldi; {meshCompared} tanesi orijinalle karşılaştırıldı, " +
                          $"en büyük köşe farkı {worstMesh * 1000f:F2} mm {worstMeshName}." +
                          (apply && !sandbox ? $" {meshAssetsWritten} asset yazıldı (içeriği aynı olanlar atlandı)." : ""));
        else sb.AppendLine("Mesh: değişiklik yok.");

        // ---- mevcut objeler
        int compared = 0;
        float worstPos = 0f, worstRot = 0f, worstScale = 0f; string worstName = "";
        // Önce parent, sonra çocuk: dünya konumu parent'ın taşınmasıyla kaymasın (hedefler mutlak dünya matrisidir).
        Func<ObjectEdit, int> depthOf = o =>
        {
            GameObject g0 = Find(target, o.unityId);
            int d = 0;
            if (g0 != null) for (Transform p0 = g0.transform.parent; p0 != null; p0 = p0.parent) d++;
            return d;
        };
        foreach (ObjectEdit o in e.objects.OrderBy(depthOf).ToList())
        {
            GameObject go = Find(target, o.unityId);
            if (go == null) { res.notFound++; continue; }
            if (IsProtected(go)) continue;
            Transform t = go.transform;
            if (o.world != null && o.world.Length == 16 && o.role != "collider")
            {
                Matrix4x4 goal = FromRows(o.world);
                compared++;
                Compare(t.localToWorldMatrix, goal, out float dp, out float dr, out float ds);
                if (dp > worstPos) { worstPos = dp; worstName = t.name; }
                worstRot = Mathf.Max(worstRot, dr);
                worstScale = Mathf.Max(worstScale, ds);
                if (o.moved && (dp > s.positionTolerance || dr > 0.01f || ds > 0.0005f))
                {
                    res.moved++;
                    if (apply) { if (target == null || target.Undoable) Undo.RecordObject(t, "Apply Blender Edits"); SetWorld(t, goal); }
                }
            }
            if (o.colliderEnabled == "off")
            {
                // Açık collider kapatma (ör. ağacın ayrıntılı kabuk MeshCollider'ı yerine sade gövde proxy'si). Silinmez.
                foreach (Collider col in go.GetComponents<Collider>())
                {
                    if (!col.enabled) continue;
                    res.collidersDisabled++;
                    if (apply) { if (target == null || target.Undoable) Undo.RecordObject(col, "Apply Blender Edits"); col.enabled = false; }
                }
            }
            if (!string.IsNullOrEmpty(o.mesh) && o.meshChanged && newMeshes.TryGetValue(o.mesh, out Mesh nm))
            {
                if (!apply)
                {
                    var mf0 = go.GetComponent<MeshFilter>();
                    if (o.role == "collider" || mf0 == null || !MeshEqual(mf0.sharedMesh, nm)) res.meshAssigned++;
                }
                else
                {
                    int r = AssignMesh(go, nm, meshMats.TryGetValue(o.mesh, out var mats) ? mats : null, o.role,
                                       o.colliderMode, target);
                    if ((r & 1) != 0) res.meshAssigned++;
                    if ((r & 2) != 0) res.materialsChanged++;
                }
            }
        }
        sb.AppendLine($"Objeler: {e.objects.Count} kayıt, {compared} karşılaştırıldı, {res.moved} taşınacak/taşındı, " +
                      $"{res.meshAssigned} mesh ataması, {res.materialsChanged} materyal güncellemesi" +
                      (res.collidersDisabled > 0 ? $", {res.collidersDisabled} collider kapatılacak/kapatıldı" : "") +
                      (res.notFound > 0 ? $", {res.notFound} Unity'de bulunamadı" : "") + ".");
        sb.AppendLine($"  En büyük fark: konum {worstPos * 1000f:F3} mm ({worstName}), dönüş {worstRot:F4}°, ölçek {worstScale:F5}.");

        // ---- yeni objeler (adla eşlenir, çift kayıt engellenir)
        if (e.created.Count > 0)
        {
            Transform root = CreatedRoot(target, s, apply);
            var seen = new HashSet<string>();
            var dupNames = new List<string>();
            var updNames = new List<string>();
            var looseNames = new List<string>();
            // Format 3: LOD grupları önce kurulur; üyeler grubun çocuğu olur. Bir grup ya bütün olarak gelir ya hiç
            // (exporter), böylece LOD mesh'leri hiçbir zaman bağımsız, aynı anda görünen objeler olarak sahneye girmez.
            var lodRoots = new Dictionary<string, Transform>();
            var lodNew = new HashSet<string>();
            var anchoredLod0 = new Dictionary<string, Renderer[]>();
            foreach (LodGroupEdit lg in e.lodGroups ?? new List<LodGroupEdit>())
            {
                if (!string.IsNullOrEmpty(lg.anchorId))
                {
                    // Format 4: LODGroup mevcut anchor'a eklenir. Anchor ve LOD0 objeleri yeniden oluşturulmaz, taşınmaz,
                    // yeniden adlandırılmaz ve başka parent'a alınmaz: GlobalObjectId'leri, materyalleri ve collider'ları aynı kalır.
                    GameObject ag = Find(target, lg.anchorId);
                    if (ag == null) { res.notFound++; dupNames.Add(lg.name + " (LOD anchor'ı Unity'de yok)"); continue; }
                    if (IsProtected(ag)) { res.duplicateSkipped++; dupNames.Add(lg.name + " (korunan anchor)"); continue; }
                    if (ag.GetComponentsInChildren<LODGroup>(true).Any(x => x.gameObject != ag))
                    { res.duplicateSkipped++; dupNames.Add(lg.name + " (alt objede başka LODGroup var)"); continue; }
                    var l0 = (lg.lod0 ?? new string[0]).Select(id => Find(target, id)).ToList();
                    if (l0.Count == 0 || l0.Any(x => x == null || !x.transform.IsChildOf(ag.transform) || x.GetComponent<Renderer>() == null))
                    { res.notFound++; dupNames.Add(lg.name + " (LOD0 renderer'ı anchor altında bulunamadı)"); continue; }
                    if (ag.GetComponent<LODGroup>() == null)
                    {
                        res.lodGroupsCreated++;
                        lodNew.Add(lg.name);
                        if (apply)
                        {
                            var lgc = target == null || target.Undoable ? Undo.AddComponent<LODGroup>(ag) : ag.AddComponent<LODGroup>();
                            lgc.fadeMode = LODFadeMode.None;
                        }
                    }
                    lodRoots[lg.name] = ag.transform;
                    anchoredLod0[lg.name] = l0.Select(x => x.GetComponent<Renderer>()).ToArray();
                    continue;
                }
                var sameG = root != null ? ChildrenNamed(root, lg.name) : new List<Transform>();
                if (sameG.Count > 1) { res.duplicateSkipped++; dupNames.Add($"{lg.name} (LOD grubu, Unity'de {sameG.Count} kopya)"); continue; }
                Transform lr = sameG.Count == 1 ? sameG[0] : null;
                Matrix4x4 gw = FromRows(lg.world);
                if (lr == null)
                {
                    res.lodGroupsCreated++;
                    lodNew.Add(lg.name);
                    if (apply)
                    {
                        var go = new GameObject(lg.name);
                        if (target == null || target.Undoable) Undo.RegisterCreatedObjectUndo(go, "Apply Blender Edits");
                        go.transform.SetParent(root, false);
                        SetWorld(go.transform, gw);
                        go.AddComponent<LODGroup>().fadeMode = LODFadeMode.None;
                        lr = go.transform;
                    }
                }
                else
                {
                    Compare(lr.localToWorldMatrix, gw, out float gp, out float gr, out float gs);
                    bool needComp = lr.GetComponent<LODGroup>() == null;
                    if (gp > s.positionTolerance || gr > 0.01f || gs > 0.0005f || needComp)
                    {
                        res.lodGroupsUpdated++;
                        updNames.Add(lg.name + " (LOD grubu " + (needComp ? "bileşeni" : "konumu") + ")");
                        if (apply)
                        {
                            if (target == null || target.Undoable) Undo.RecordObject(lr, "Apply Blender Edits");
                            // Kök taşınırken üyeler dünya konumlarını korur; kendi kayıtlarıyla ayrıca yerleşirler.
                            var kids = lr.Cast<Transform>().Select(k => new KeyValuePair<Transform, Matrix4x4>(k, k.localToWorldMatrix)).ToList();
                            SetWorld(lr, gw);
                            foreach (var kv in kids) SetWorld(kv.Key, kv.Value);
                            if (needComp)
                            {
                                var lgc = target == null || target.Undoable ? Undo.AddComponent<LODGroup>(lr.gameObject) : lr.gameObject.AddComponent<LODGroup>();
                                lgc.fadeMode = LODFadeMode.None;
                            }
                        }
                    }
                }
                lodRoots[lg.name] = lr;
            }
            foreach (ObjectEdit c in e.created)
            {
                if (!seen.Add(c.name)) { res.duplicateSkipped++; dupNames.Add(c.name + " (export'ta iki kez)"); continue; }
                if (!string.IsNullOrEmpty(c.mesh) && !newMeshes.ContainsKey(c.mesh)) continue;   // eksik mesh referansı (raporlandı)
                Transform parent = root;
                if (!string.IsNullOrEmpty(c.lodGroup))
                {
                    if (!lodRoots.TryGetValue(c.lodGroup, out parent))
                    {
                        res.duplicateSkipped++; dupNames.Add(c.name + " (LOD grubu " + c.lodGroup + " kurulamadı)"); continue;
                    }
                    c.collider = "none";   // LOD üyesi collider almaz (grubun _COL proxy'si ayrı objedir)
                }
                Renderer lodSrc = null;
                if (!string.IsNullOrEmpty(c.lodGroup) && anchoredLod0.ContainsKey(c.lodGroup))
                {
                    GameObject sg = string.IsNullOrEmpty(c.lodSource) ? null : Find(target, c.lodSource);
                    if (sg != null && sg.transform.IsChildOf(parent)) { lodSrc = sg.GetComponent<Renderer>(); c.world = Rows(sg.transform.localToWorldMatrix); }
                    else if (c.anchorLocal != null && c.anchorLocal.Length == 16) c.world = Rows(parent.localToWorldMatrix * FromRows(c.anchorLocal));
                }
                var same = parent != null ? ChildrenNamed(parent, c.name) : new List<Transform>();
                if (same.Count == 0 && parent != root && root != null)
                    same = ChildrenNamed(root, c.name);   // gruba alınacak, daha önce bağımsız oluşturulmuş aynı obje (kimliği korunur)
                if (same.Count > 1) { res.duplicateSkipped++; dupNames.Add($"{c.name} (Unity'de {same.Count} kopya)"); continue; }
                int r = UpsertCreated(parent, same.Count == 1 ? same[0] : null, c, newMeshes, meshMats, apply, target, out string why);
                if (r == 2 && apply && lodSrc != null)
                {
                    // Yeni LOD seviyesi, yerini aldığı renderer'ın katmanını, statik bayraklarını ve gölge/probe ayarlarını alır (yalnız ilk oluşturmada).
                    var made = ChildrenNamed(parent, c.name).FirstOrDefault();
                    var mr = made != null ? made.GetComponent<MeshRenderer>() : null;
                    if (mr != null)
                    {
                        made.gameObject.layer = lodSrc.gameObject.layer;
                        GameObjectUtility.SetStaticEditorFlags(made.gameObject, GameObjectUtility.GetStaticEditorFlags(lodSrc.gameObject));
                        mr.shadowCastingMode = lodSrc.shadowCastingMode;
                        mr.receiveShadows = lodSrc.receiveShadows;
                        mr.lightProbeUsage = lodSrc.lightProbeUsage;
                        mr.reflectionProbeUsage = lodSrc.reflectionProbeUsage;
                    }
                }
                if (r == 2) res.created++;
                else if (r == 1) { res.createdUpdated++; updNames.Add(c.name + " (" + why + ")"); }
            }
            // LOD seviyeleri: değişmediyse yazılmaz (tekrar senkron 0). Grupta kaydı olmayan eski üyeler kapatılır, silinmez.
            foreach (LodGroupEdit lg in e.lodGroups ?? new List<LodGroupEdit>())
            {
                if (!lodRoots.TryGetValue(lg.name, out Transform lr) || lr == null) continue;
                var comp = lr.GetComponent<LODGroup>();
                if (comp == null) continue;
                var members = new HashSet<string>(lg.members ?? new string[0]);
                var lods = new LOD[lg.levels];
                for (int i = 0; i < lg.levels; i++)
                {
                    var rs = new List<Renderer>();
                    if (i == 0 && anchoredLod0.TryGetValue(lg.name, out Renderer[] a0)) rs.AddRange(a0);
                    foreach (ObjectEdit c in e.created)
                        if (c.lodGroup == lg.name && c.lodLevel == i)
                            foreach (Transform ch in ChildrenNamed(lr, c.name))
                            {
                                var rr = ch.GetComponent<Renderer>();
                                if (rr != null) rs.Add(rr);
                            }
                    float h = lg.screen != null && i < lg.screen.Length ? lg.screen[i] : Mathf.Pow(0.35f, i + 1);
                    lods[i] = new LOD(h, rs.ToArray());
                }
                bool anchored = anchoredLod0.ContainsKey(lg.name);
                // Anchor'lı grupta yalnız köprünün oluşturduğu <grup>_LOD* çocukları eski üye sayılabilir; mevcut objelere dokunulmaz.
                var orphans = lr.Cast<Transform>().Where(ch => !members.Contains(ch.name) && ch.gameObject.activeSelf &&
                                                               (!anchored || ch.name.StartsWith(lg.name + "_LOD")) &&
                                                               ch.GetComponentInChildren<Renderer>(true) != null).ToList();
                if (anchored)
                {
                    // Çift çizim denetimi: anchor altında etkin olup hiçbir LOD seviyesinde olmayan renderer her mesafede çizilir.
                    var inAny = new HashSet<Renderer>(lods.SelectMany(x => x.renderers).Where(x => x != null));
                    var loose = lr.GetComponentsInChildren<Renderer>(true).Where(x => x.enabled && !inAny.Contains(x) &&
                        !orphans.Any(o => x.transform.IsChildOf(o))).ToList();
                    if (loose.Count > 0) { res.lodLoose += loose.Count; looseNames.Add(lg.name + ": " + string.Join(", ", loose.Take(3).Select(x => x.name))); }
                }
                LOD[] cur = comp.GetLODs();
                bool same = cur.Length == lods.Length && comp.fadeMode == LODFadeMode.None;
                for (int i = 0; same && i < lods.Length; i++)
                    same = Mathf.Abs(cur[i].screenRelativeTransitionHeight - lods[i].screenRelativeTransitionHeight) < 1e-4f &&
                           new HashSet<Renderer>(cur[i].renderers.Where(x => x != null)).SetEquals(lods[i].renderers);
                if (same && orphans.Count == 0) continue;
                if (!lodNew.Contains(lg.name)) { res.lodGroupsUpdated++; updNames.Add(lg.name + " (LOD seviyeleri)"); }
                if (!apply) continue;
                if (target == null || target.Undoable) Undo.RecordObject(comp, "Apply Blender Edits");
                comp.fadeMode = LODFadeMode.None;
                comp.SetLODs(lods);
                comp.RecalculateBounds();
                foreach (Transform o in orphans)
                {
                    if (target == null || target.Undoable) Undo.RecordObject(o.gameObject, "Apply Blender Edits");
                    o.gameObject.SetActive(false);
                    updNames.Add(o.name + " (eski LOD üyesi kapatıldı)");
                }
            }
            if (e.lodGroups != null && e.lodGroups.Count > 0)
                sb.AppendLine($"LOD grupları: {e.lodGroups.Count} kayıt ({anchoredLod0.Count} mevcut anchor üzerinde) → {res.lodGroupsCreated} oluşturulacak/oluşturuldu, " +
                              $"{res.lodGroupsUpdated} güncellenecek/güncellendi.");
            if (looseNames.Count > 0)
                sb.AppendLine($"UYARI: anchor altında LOD dışında kalan {res.lodLoose} etkin renderer (her mesafede çizilir): " +
                              $"{string.Join("; ", looseNames.Take(6))}{(looseNames.Count > 6 ? "…" : "")}.");
            sb.AppendLine($"Yeni objeler: {e.created.Count} kayıt → {res.created} oluşturulacak/oluşturuldu, " +
                          $"{res.createdUpdated} güncellenecek/güncellendi, {e.created.Count - res.created - res.createdUpdated - res.duplicateSkipped} aynı.");
            if (updNames.Count > 0)
                sb.AppendLine($"  Güncellenen: {string.Join(", ", updNames.Take(8))}{(updNames.Count > 8 ? "…" : "")}.");
            if (dupNames.Count > 0)
                sb.AppendLine($"UYARI: çift kayıt, dokunulmadı: {string.Join(", ", dupNames.Take(8))}{(dupNames.Count > 8 ? "…" : "")}.");
        }

        // ---- açık emeklilik: kapatılır, silinmez
        if (e.retire != null && e.retire.Count > 0)
        {
            var blocked = new List<string>();
            var done = new List<string>();
            Transform root = CreatedRoot(target, s, false);
            foreach (RetireEdit rt in e.retire)
            {
                GameObject go = null;
                if (!string.IsNullOrEmpty(rt.unityId)) go = Find(target, rt.unityId);
                else if (root != null)
                {
                    var same = ChildrenNamed(root, rt.name);
                    if (same.Count > 1) { blocked.Add(rt.name + " (çift ad)"); res.retireBlocked++; continue; }
                    if (same.Count == 1) go = same[0].gameObject;
                }
                if (go == null) { res.notFound++; continue; }
                string why = RetireBlocker(go);
                if (why != null) { blocked.Add($"{go.name} ({why})"); res.retireBlocked++; continue; }
                if (!go.activeSelf) { res.retireAlready++; continue; }
                res.retired++;
                done.Add(go.name);
                if (apply)
                {
                    if (target == null || target.Undoable) Undo.RecordObject(go, "Apply Blender Edits");
                    go.SetActive(false);
                }
            }
            sb.AppendLine($"Emeklilik: {e.retire.Count} kayıt → {res.retired} kapatılacak/kapatıldı (silinmez), " +
                          $"{res.retireAlready} zaten kapalı, {res.retireBlocked} engellendi." +
                          (done.Count > 0 ? $" ({string.Join(", ", done.Take(8))})" : ""));
            if (blocked.Count > 0) sb.AppendLine($"  Engellenen: {string.Join(", ", blocked.Take(8))}{(blocked.Count > 8 ? "…" : "")}.");
        }

        // ---- Blender'da silinenler: yalnız rapor
        if (e.missing.Count > 0 && !partial)
        {
            var names = new List<string>();
            foreach (string id in e.missing)
            {
                GameObject go = Find(target, id);
                if (go == null || IsProtected(go)) continue;
                names.Add(go.name);
            }
            res.missingReported = names.Count;
            if (names.Count > 0)
                sb.AppendLine($"Blender'da yok, Unity'de dokunulmadı: {names.Count} ({string.Join(", ", names.Take(8))}). " +
                              "Kapatmak için Blender'da retire olarak işaretle.");
        }
        if (e.protectedChanged.Count > 0)
            sb.AppendLine($"UYARI: korunan referanslar Blender'da değişmiş, uygulanmadı: {string.Join(", ", e.protectedChanged)}.");

        if (!apply) sb.AppendLine($"(Dry run: hiçbir şey değişmedi. Uygulanacak değişiklik: {res.Changes}.)");
        else if (sandbox) sb.AppendLine($"Sandbox'ta uygulandı: {res.Changes} değişiklik.");
        else if (res.Changes == 0 && meshAssetsWritten == 0)
            sb.AppendLine("Uygulanacak değişiklik yok (0). Sahne kirli işaretlenmedi.");
        else
        {
            Undo.CollapseUndoOperations(undoGroup);
            LocalState.Write(null, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ← " + e.source);
            if (!s.generatorsLocked) { s.generatorsLocked = true; EditorUtility.SetDirty(s); }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            sb.AppendLine($"Uygulandı: {res.Changes} değişiklik. Sahneyi kaydetmeyi unutma. NavMesh çalışma anında collider'lardan üretilir.");
        }
        res.report = sb.ToString();
        return res;
    }

    static GameObject Find(SyncTarget target, string id)
    {
        if (target != null && target.sandbox)
            return !string.IsNullOrEmpty(id) && target.ids != null && target.ids.TryGetValue(id, out var g) ? g : null;
        return FindById(id);
    }

    static Transform CreatedRoot(SyncTarget target, ArenaBlenderSyncSettings s, bool create)
    {
        if (target != null && target.sandbox) return target.createdRoot;
        var scene = EditorSceneManager.GetActiveScene();
        var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == s.newObjectsRoot);
        if (root == null && create)
        {
            root = new GameObject(s.newObjectsRoot);
            Undo.RegisterCreatedObjectUndo(root, "Apply Blender Edits");
        }
        return root != null ? root.transform : null;
    }

    static List<Transform> ChildrenNamed(Transform root, string name)
    {
        var l = new List<Transform>();
        foreach (Transform ch in root) if (ch.name == name) l.Add(ch);
        return l;
    }

    /// <summary>Emekliliği engelleyen neden ya da null: korunan referans, oynanış/sanat bileşeni (ör. LiquidSurface →
    /// nehir boyaması), korunan alt obje.</summary>
    static string RetireBlocker(GameObject go)
    {
        if (IsProtected(go)) return "korunan referans";
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) return "eksik script";
            return "bileşen " + mb.GetType().Name;
        }
        foreach (Transform ch in go.GetComponentsInChildren<Transform>(true))
            if (ch != go.transform && IsProtected(ch.gameObject)) return "korunan alt obje " + ch.name;
        return null;
    }

    /// <summary>İki mesh'in içeriği aynı mı (köşe, normal, UV, renk, submesh üçgenleri; tam eşitlik).</summary>
    static bool MeshEqual(Mesh a, Mesh b)
    {
        if (a == b) return true;
        if (a == null || b == null) return false;
        if (a.vertexCount != b.vertexCount || a.subMeshCount != b.subMeshCount) return false;
        if (!a.vertices.SequenceEqual(b.vertices) || !a.uv.SequenceEqual(b.uv) || !a.uv2.SequenceEqual(b.uv2) ||
            !a.normals.SequenceEqual(b.normals) || !a.colors.SequenceEqual(b.colors)) return false;
        for (int i = 0; i < a.subMeshCount; i++)
            if (!a.GetTriangles(i).SequenceEqual(b.GetTriangles(i))) return false;
        return true;
    }

    static string ImportTerrain(string file, TerrainEdit te, bool apply, ArenaBlenderSyncSettings s, SyncResult result)
    {
        Terrain terrain = UnityEngine.Object.FindObjectsOfType<Terrain>().FirstOrDefault(x => x.gameObject.scene == EditorSceneManager.GetActiveScene());
        if (terrain == null) return "Terrain: sahnede terrain yok.";
        TerrainData td = terrain.terrainData;
        int res = td.heightmapResolution;
        if (te.resolution != res) return $"Terrain: çözünürlük farklı ({te.resolution} ≠ {res}); uygulanmadı.";
        // Blender tavanın üstüne çıktıysa aralık önce genişletilir (şekil değişmez), böylece tepe kırpılmaz.
        string rangeNote = "";
        float incomingTop = float.MinValue;
        using (var r = new BinaryReader(File.OpenRead(file)))
            for (long i = 0, n = (long)res * res; i < n; i++) incomingTop = Mathf.Max(incomingTop, r.ReadSingle());
        float ceiling = terrain.transform.position.y + td.size.y;
        if (incomingTop > ceiling + s.heightTolerance)
        {
            float need = Mathf.Ceil(incomingTop - terrain.transform.position.y + ArenaTerrainRange.Headroom);
            rangeNote = apply ? " " + ArenaTerrainRange.Extend(terrain, need)
                              : $" Not: en yüksek nokta {incomingTop:F2} m, tavan {ceiling:F1} m; Apply aralığı {need:F0} m'ye genişletir.";
        }
        float[,] h = td.GetHeights(0, 0, res, res);
        float baseY = terrain.transform.position.y, sy = td.size.y;
        var nh = new float[res, res];
        float maxDiff = 0f, sumDiff = 0f, worstOut = 0f; int changed = 0, clamped = 0;
        using (var r = new BinaryReader(File.OpenRead(file)))
        {
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    float y = r.ReadSingle();
                    float n = (y - baseY) / sy;
                    if (n < 0f || n > 1f)
                    {
                        clamped++;
                        worstOut = Mathf.Max(worstOut, n < 0f ? -n * sy : (n - 1f) * sy);
                        n = Mathf.Clamp01(n);
                    }
                    // Karşılaştırma terrain'in gösterebileceği (kırpılmış) değerle yapılır: aralık dışındaki bir nokta
                    // bir kez uygulandıktan sonra her dry run'da yeniden "değişti" görünmez.
                    float cur = baseY + h[z, x] * sy;
                    float d = Mathf.Abs(baseY + n * sy - cur);
                    sumDiff += d;
                    if (d > maxDiff) maxDiff = d;
                    if (d > s.heightTolerance) changed++;
                    nh[z, x] = d > s.heightTolerance ? n : h[z, x];
                }
        }
        if (result != null) result.terrainPoints = changed;
        string msg = $"Terrain ({te.method}): {changed} nokta değişmiş, en büyük fark {maxDiff * 1000f:F2} mm, ortalama {sumDiff / (res * res) * 1000f:F3} mm." +
                     (clamped > 0 ? $" UYARI: {clamped} nokta terrain yükseklik aralığının ({baseY:F1}..{baseY + sy:F1} m) " +
                                    $"{worstOut:F2} m'ye kadar dışında, kırpıldı." : "") + rangeNote;
        if (apply && changed > 0)
        {
            Undo.RegisterCompleteObjectUndo(td, "Apply Blender Edits");
            td.SetHeights(0, 0, nh);
            EditorUtility.SetDirty(td);
            var layout = AssetDatabase.LoadAssetAtPath<ArenaLayoutSettings>("Assets/Settings/Arena/ArenaLayout.asset");
            if (layout != null && !layout.lockTerrain) { layout.lockTerrain = true; EditorUtility.SetDirty(layout); }
            msg += " Uygulandı (TerrainCollider güncel).";
            // Yüzey boyaması (sanat tarafının kuralları) yeni şekle göre yenilenir; TerrainData'daki splat elle düzenlenmez.
            string surface = ArenaArtTools.ApplySurfaceAfterImport(terrain);
            if (surface != null) msg += " " + surface;
        }
        return msg;
    }

    /// <summary>Son Unity dışa aktarmasının mesh listesi (mesh kimliği → asset yolu ve adı).</summary>
    static Dictionary<string, MeshInfo> LoadManifestMeshes(ArenaBlenderSyncSettings s)
    {
        var d = new Dictionary<string, MeshInfo>();
        string file = Path.Combine(Abs(s.unityExportFolder), "manifest.json");
        if (!File.Exists(file)) return d;
        foreach (MeshInfo mi in JsonUtility.FromJson<Manifest>(File.ReadAllText(file)).meshes) d[mi.id] = mi;
        return d;
    }

    static Mesh FindOriginalMesh(string id, Dictionary<string, MeshInfo> manifest)
    {
        if (string.IsNullOrEmpty(id) || !manifest.TryGetValue(id, out MeshInfo mi)) return null;
        if (!string.IsNullOrEmpty(mi.assetPath))
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(mi.assetPath))
                if (o is Mesh m && m.name == mi.name) return m;
        foreach (MeshFilter mf in UnityEngine.Object.FindObjectsOfType<MeshFilter>(true))
            if (mf.sharedMesh != null && mf.sharedMesh.name == mi.name) return mf.sharedMesh;
        return null;
    }

    /// <summary>Her yeni köşenin orijinal mesh'teki en yakın köşeye uzaklığının en büyüğü (yaklaşık; ızgara ile).</summary>
    static float MeshDistance(Mesh a, Mesh b, out string why)
    {
        why = null;
        Vector3[] va = a.vertices, vb = b.vertices;
        if (va.Length == 0 || vb.Length == 0) { why = "boş"; return 0f; }
        const float cell = 0.05f;
        var grid = new Dictionary<Vector3Int, List<Vector3>>();
        foreach (Vector3 v in va)
        {
            var k = Vector3Int.FloorToInt(v / cell);
            if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<Vector3>();
            l.Add(v);
        }
        float worst = 0f;
        foreach (Vector3 v in vb)
        {
            var k = Vector3Int.FloorToInt(v / cell);
            float best = float.MaxValue;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                if (grid.TryGetValue(k + new Vector3Int(x, y, z), out var l))
                    foreach (Vector3 p in l) best = Mathf.Min(best, (p - v).sqrMagnitude);
            float d = best == float.MaxValue ? cell * 2f : Mathf.Sqrt(best);
            if (d > worst) worst = d;
        }
        int ta = 0, tb = 0;
        for (int i = 0; i < a.subMeshCount; i++) ta += (int)a.GetIndexCount(i);
        for (int i = 0; i < b.subMeshCount; i++) tb += (int)b.GetIndexCount(i);
        if (ta != tb) why = $"üçgen sayısı {ta / 3} → {tb / 3}";
        return worst;
    }

    static Mesh SaveMeshAsset(Mesh mesh, string name, ArenaBlenderSyncSettings s, out bool written)
    {
        written = true;
        string folder = s.editedAssetFolder + "/Meshes";
        EnsureFolder(folder);
        string path = $"{folder}/{Sanitize(name)}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
        // İçerik aynıysa dokunulmaz (tekrarlı senkron asset'i ve GUID'i değiştirmez, hiçbir şeyi kirletmez).
        if (MeshEqual(existing, mesh)) { written = false; UnityEngine.Object.DestroyImmediate(mesh); return existing; }
        // Var olan asset yerinde güncellenir: GUID ve başka objelerdeki referanslar korunur.
        Undo.RegisterCompleteObjectUndo(existing, "Apply Blender Edits");
        existing.Clear();
        existing.indexFormat = mesh.indexFormat;
        existing.vertices = mesh.vertices;
        if (mesh.normals.Length > 0) existing.normals = mesh.normals;
        if (mesh.uv.Length > 0) existing.uv = mesh.uv;
        if (mesh.uv2.Length > 0) existing.uv2 = mesh.uv2;
        if (mesh.colors.Length > 0) existing.colors = mesh.colors;
        if (mesh.tangents.Length > 0) existing.tangents = mesh.tangents;
        existing.subMeshCount = mesh.subMeshCount;
        for (int i = 0; i < mesh.subMeshCount; i++) existing.SetTriangles(mesh.GetTriangles(i), i, false);
        existing.RecalculateBounds();
        EditorUtility.SetDirty(existing);
        UnityEngine.Object.DestroyImmediate(mesh);
        return existing;
    }

    static Material ResolveMaterial(string key, Edits e, ArenaBlenderSyncSettings s, SyncTarget target, string dir)
    {
        MaterialEdit me = e.materials.FirstOrDefault(m => m.key == key);
        // Sanat tarafının eşlemesi (ArtKit/ArenaMaterialMap) her zaman önce gelir.
        ArenaMaterialMap map = CurrentMap();
        Material mapped = map != null ? map.Find(me != null ? me.name : null, key) : null;
        if (mapped != null) return mapped;
        if (me != null && !string.IsNullOrEmpty(me.unityMaterial))
        {
            string[] parts = me.unityMaterial.Split('#');
            if (parts.Length == 1)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(parts[0]);
                if (mat != null) return mat;
            }
            else
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(parts[0]))
                    if (o is Material m2 && m2.name == parts[1]) return m2;
        }
        // Blender'da yeni oluşturulan materyal: Standard, temel renkle (doku ve ince ayar Unity'de yapılır).
        string folder = s.editedAssetFolder + "/Materials";
        string name = Sanitize(me != null ? me.name : key);
        string path = $"{folder}/{name}.mat";
        var created = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (created != null) return created;
        bool sandbox = target != null && target.sandbox;
        if (sandbox && target.placeholders.TryGetValue(path, out var cached)) return cached;
        created = new Material(Shader.Find("Standard")) { name = name };
        if (me != null && me.color != null && me.color.Length >= 3)
            created.color = new Color(me.color[0], me.color[1], me.color[2], me.color.Length > 3 ? me.color[3] : 1f);
        if (me != null && (!string.IsNullOrEmpty(me.baseMap) || !string.IsNullOrEmpty(me.normalMap) ||
                           !string.IsNullOrEmpty(me.metallicGlossMap) || !string.IsNullOrEmpty(me.emissionMap)))
        {
            // Format 3: dokulu yer tutucu (yalnız ilk kez; sonra sanat tarafı ya da ArtKit eşlemesi devralır).
            Texture2D bt = LoadTexture(dir, me.baseMap, false, s, target);
            if (bt != null)
            {
                created.mainTexture = bt;
                if (me.tiling != null && me.tiling.Length >= 2) created.mainTextureScale = new Vector2(me.tiling[0], me.tiling[1]);
                if (me.offset != null && me.offset.Length >= 2) created.mainTextureOffset = new Vector2(me.offset[0], me.offset[1]);
            }
            Texture2D nt = LoadTexture(dir, me.normalMap, true, s, target);
            if (nt != null) { created.SetTexture("_BumpMap", nt); created.EnableKeyword("_NORMALMAP"); }
            if (me.alphaClip)
            {
                created.SetFloat("_Mode", 1f);
                created.SetOverrideTag("RenderType", "TransparentCutout");
                created.EnableKeyword("_ALPHATEST_ON");
                created.SetFloat("_Cutoff", me.cutoff);
                created.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            created.SetFloat("_Glossiness", Mathf.Clamp01(me.smoothness));
            created.SetFloat("_Metallic", Mathf.Clamp01(me.metallic));
            // Standard (Built-in) PBR haritaları: _MetallicGlossMap R metallic + A smoothness (_GlossMapScale çarpanı),
            // _OcclusionMap (G), _EmissionMap + HDR _EmissionColor. Doğrusal haritalar sRGB'siz içe aktarılır.
            Texture2D mg = LoadTexture(dir, me.metallicGlossMap, false, s, target, true);
            if (mg != null)
            {
                created.SetTexture("_MetallicGlossMap", mg);
                created.EnableKeyword("_METALLICGLOSSMAP");
                created.SetFloat("_SmoothnessTextureChannel", 0f);
                created.SetFloat("_GlossMapScale", Mathf.Clamp01(me.glossScale));
            }
            Texture2D oc = LoadTexture(dir, me.occlusionMap, false, s, target, true);
            if (oc != null)
            {
                created.SetTexture("_OcclusionMap", oc);
                created.SetFloat("_OcclusionStrength", Mathf.Clamp01(me.occlusionStrength));
            }
            Texture2D em = LoadTexture(dir, me.emissionMap, false, s, target);
            if (em != null || (me.emissionColor != null && me.emissionColor.Length >= 3 && me.emissionColor.Take(3).Any(x => x > 0f)))
            {
                var ec = me.emissionColor != null && me.emissionColor.Length >= 3
                    ? new Color(me.emissionColor[0], me.emissionColor[1], me.emissionColor[2]) : Color.white;
                if (em != null) created.SetTexture("_EmissionMap", em);
                created.SetColor("_EmissionColor", ec);
                created.EnableKeyword("_EMISSION");
                created.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
        }
        if (sandbox) { target.placeholders[path] = created; target.temporary.Add(created); return created; }
        EnsureFolder(folder);
        AssetDatabase.CreateAsset(created, path);
        return created;
    }

    /// <summary>Export klasöründeki doku. Sandbox: bellekte (geçici). Canlı: editedAssetFolder/Textures altına bir kez
    /// kopyalanır ve içe aktarılır (normal map tipiyle); var olan doku asset'inin üzerine yazılmaz.</summary>
    static Texture2D LoadTexture(string dir, string rel, bool normal, ArenaBlenderSyncSettings s, SyncTarget target,
                                 bool linear = false)
    {
        if (string.IsNullOrEmpty(rel)) return null;
        string src = Path.Combine(dir, rel);
        if (!File.Exists(src)) { Debug.LogWarning("ArenaBlenderBridge: doku yok: " + src); return null; }
        if (target != null && target.sandbox)
        {
            string k = "tex:" + src;
            if (target.textures.TryGetValue(k, out Texture2D c)) return c;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, normal || linear) { name = Path.GetFileNameWithoutExtension(rel) };
            t.LoadImage(File.ReadAllBytes(src));
            t.wrapMode = TextureWrapMode.Repeat;
            target.textures[k] = t;
            target.temporary.Add(t);
            return t;
        }
        string folder = s.editedAssetFolder + "/Textures";
        string path = folder + "/" + Path.GetFileName(rel);
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;
        EnsureFolder(folder);
        File.Copy(src, Abs(path), false);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        if (normal && AssetImporter.GetAtPath(path) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }
        if (linear && AssetImporter.GetAtPath(path) is TextureImporter tl && tl.sRGBTexture)
        {
            tl.sRGBTexture = false;   // metallic/smoothness ve occlusion veri haritasıdır, renk değil
            tl.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>Mevcut objeye yeni mesh. Dönüş: bit 0 mesh değişti, bit 1 materyal değişti. Collider yalnız görselle aynı
    /// mesh'i kullanıyorsa ve colliderMode "keep" değilse izler (Tripo görseli + bağımsız sade collider).</summary>
    static int AssignMesh(GameObject go, Mesh mesh, Material[] mats, string role, string colliderMode, SyncTarget target)
    {
        bool undo = target == null || target.Undoable;
        if (role == "collider")
        {
            var mc = go.GetComponent<MeshCollider>();
            if (mc == null || MeshEqual(mc.sharedMesh, mesh)) return 0;
            if (undo) Undo.RecordObject(mc, "Apply Blender Edits");
            mc.sharedMesh = mesh;
            return 1;
        }
        int r = 0;
        var mf = go.GetComponent<MeshFilter>();
        if (mf == null) return 0;
        Mesh old = mf.sharedMesh;
        if (!MeshEqual(old, mesh))
        {
            if (undo) Undo.RecordObject(mf, "Apply Blender Edits");
            mf.sharedMesh = mesh;
            r |= 1;
            // Görselle aynı mesh'i kullanan collider da güncellenir (fizik ve NavMesh görselle eşit kalır).
            var col = go.GetComponent<MeshCollider>();
            if (colliderMode != "keep" && col != null && (col.sharedMesh == old || col.sharedMesh == null))
            {
                if (undo) Undo.RecordObject(col, "Apply Blender Edits");
                col.sharedMesh = mesh;
            }
        }
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mats != null && mats.Length > 0)
        {
            Material[] merged = MergeMaterials(mr.sharedMaterials, mats);
            if (!merged.SequenceEqual(mr.sharedMaterials))
            {
                if (undo) Undo.RecordObject(mr, "Apply Blender Edits");
                mr.sharedMaterials = merged;
                r |= 2;
            }
        }
        return r;
    }

    /// <summary>
    /// Blender'da eklenen obje. Dönüş: 2 oluşturuldu, 1 güncellendi, 0 aynı. Var olan obje adla bulunur; yalnız fark varsa
    /// yazılır. Collider yalnız ilk oluşturmada eklenir (mesh: MeshCollider, only: yalnız collider, none: yok) ve hiçbir
    /// zaman kaldırılmaz; sonradan eklenen bileşenler, materyal atamaları ve statik bayraklar korunur.
    /// </summary>
    static int UpsertCreated(Transform root, Transform existing, ObjectEdit c, Dictionary<string, Mesh> meshes,
                             Dictionary<string, Material[]> mats, bool apply, SyncTarget target, out string why)
    {
        why = "";
        bool undo = target == null || target.Undoable;
        string mode = !string.IsNullOrEmpty(c.collider) ? c.collider
                    : c.role == "nocollider" ? "none" : c.role == "colliderOnly" ? "only" : "mesh";
        meshes.TryGetValue(c.mesh ?? "", out Mesh mesh);
        Matrix4x4 goal = FromRows(c.world);
        if (existing == null)
        {
            if (!apply) return 2;
            var go = new GameObject(c.name);
            if (undo) Undo.RegisterCreatedObjectUndo(go, "Apply Blender Edits");
            go.transform.SetParent(root, false);
            SetWorld(go.transform, goal);
            if (mesh == null) return 2;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mats.TryGetValue(c.mesh, out var m) && m.Length > 0) mr.sharedMaterials = m;
            mr.enabled = mode != "only";
            if (mode == "mesh" || mode == "only") go.AddComponent<MeshCollider>().sharedMesh = mesh;
            // Static/lightmap bayrakları yalnız ilk oluşturmada kurulur; sonra sanat tarafının ayarı korunur.
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            return 2;
        }

        GameObject g = existing.gameObject;
        bool changed = false;
        if (existing.parent != root)
        {
            // LOD grubuna alınan, önceden bağımsız oluşturulmuş obje: aynı GameObject taşınır (kimlik ve bileşenler korunur).
            changed = true;
            why += "LOD grubuna alındı ";
            if (apply && root != null)
            {
                if (undo) Undo.SetTransformParent(existing, root, "Apply Blender Edits");
                else existing.SetParent(root, true);
            }
        }
        Compare(existing.localToWorldMatrix, goal, out float dp, out float dr, out float ds);
        var sset = LoadSettings(false);
        float tol = sset != null ? sset.positionTolerance : 0.001f;
        if (dp > tol || dr > 0.01f || ds > 0.0005f)
        {
            changed = true;
            why += $"konum {dp * 1000f:F1} mm, dönüş {dr:F2}°, ölçek {ds:F4} ";
            if (apply) { if (undo) Undo.RecordObject(existing, "Apply Blender Edits"); SetWorld(existing, goal); }
        }
        if (mesh != null)
        {
            var mf = g.GetComponent<MeshFilter>();
            Mesh old = mf != null ? mf.sharedMesh : null;
            if (mf == null || !MeshEqual(old, mesh))
            {
                changed = true;
                why += mf == null ? "mesh yok " : $"mesh içeriği ({old?.vertexCount}→{mesh.vertexCount} köşe) ";
                if (apply)
                {
                    if (mf == null) { mf = undo ? Undo.AddComponent<MeshFilter>(g) : g.AddComponent<MeshFilter>(); }
                    else if (undo) Undo.RecordObject(mf, "Apply Blender Edits");
                    mf.sharedMesh = mesh;
                    var col = g.GetComponent<MeshCollider>();
                    if (col != null && (col.sharedMesh == old || col.sharedMesh == null))
                    {
                        if (undo) Undo.RecordObject(col, "Apply Blender Edits");
                        col.sharedMesh = mesh;
                    }
                }
            }
            var mr = g.GetComponent<MeshRenderer>();
            if (mr != null && mats.TryGetValue(c.mesh, out var m) && m.Length > 0)
            {
                Material[] merged = MergeMaterials(mr.sharedMaterials, m);
                if (!merged.SequenceEqual(mr.sharedMaterials))
                {
                    changed = true;
                    why += "materyal ";
                    if (apply) { if (undo) Undo.RecordObject(mr, "Apply Blender Edits"); mr.sharedMaterials = merged; }
                }
            }
        }
        why = why.Trim();
        return changed ? 1 : 0;
    }

    // ------------------------------------------------------------------ sandbox testi

    [MenuItem("Temari/SE417/Blender/Test Blender Edits In Sandbox (no changes)")]
    static void SandboxMenu()
    {
        if (!InArena()) return;
        Debug.Log(RunSandbox(null, 2));
    }

    /// <summary>
    /// Canlı arenayı değiştirmeden bir Blender çıktısını dener: kaydedilmemiş ek bir sahneye, çıktının dokunduğu
    /// objelerin ve newObjectsRoot'un kopyaları alınır, çıktı oraya passes kez uygulanır, sahne kaydedilmeden kapatılır.
    /// İlk geçiş canlı uygulamanın yapacağını, sonrakiler tekrar senkronun 0 değişiklik verdiğini gösterir.
    /// </summary>
    public static string RunSandbox(string folder, int passes, Action<SyncTarget, int> afterPass = null,
                                    ArenaMaterialMap materialMap = null)
    {
        var s = LoadSettings(false);
        if (s == null) return "ArenaBlenderBridge: ArenaBlenderSync.asset yok.";
        var live = EditorSceneManager.GetActiveScene();
        bool liveDirty = live.isDirty;
        string dir = Abs(string.IsNullOrEmpty(folder) ? s.blenderExportFolder : folder);
        string file = Path.Combine(dir, "edits.json");
        if (!File.Exists(file)) return "ArenaBlenderBridge: Blender çıktısı yok: " + file;
        var e = JsonUtility.FromJson<Edits>(File.ReadAllText(file));

        var ids = new List<string>();
        ids.AddRange(e.objects.Select(o => o.unityId));
        if (e.retire != null) ids.AddRange(e.retire.Select(r => r.unityId));
        ids.AddRange(e.missing);
        var anchoredGroups = (e.lodGroups ?? new List<LodGroupEdit>()).Where(g => !string.IsNullOrEmpty(g.anchorId)).ToList();
        ids.AddRange(anchoredGroups.Select(g => g.anchorId));
        var target = new SyncTarget { sandbox = true, ids = new Dictionary<string, GameObject>(), materialMap = materialMap };
        var sb = new StringBuilder();
        var sandbox = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        target.scene = sandbox;
        try
        {
            EditorSceneManager.SetActiveScene(sandbox);
            var clones = new Dictionary<GameObject, GameObject>();
            var holders = new Dictionary<string, Transform>();
            foreach (string id in ids.Where(i => !string.IsNullOrEmpty(i)).Distinct())
            {
                GameObject src = FindById(id);
                if (src == null || src.scene != live) continue;
                if (!clones.TryGetValue(src, out GameObject cl))
                {
                    // Kopya, korunan-obje kuralı aynı çalışsın diye canlıdaki kök ve ilk grup adlarıyla aynı yola konur.
                    cl = UnityEngine.Object.Instantiate(src);
                    cl.name = src.name;
                    cl.transform.SetParent(SandboxParent(holders, src.transform), false);
                    SetWorld(cl.transform, src.transform.localToWorldMatrix);
                    cl.SetActive(src.activeSelf);
                    clones[src] = cl;
                }
                target.ids[id] = cl;
            }
            // Hiyerarşi canlıdaki gibi kalsın: kopyalanan bir objenin altındaki kimlikler (ör. ağaç anchor'ının çocukları,
            // anchor'lı LOD0) en üstteki kopyanın aynı yoldaki çocuğuna eşlenir; ayrı kopyaları silinir. Böylece parent
            // taşınınca çocukları da canlı sahnedeki gibi birlikte hareket eder.
            foreach (string id in anchoredGroups.SelectMany(g => g.lod0 ?? new string[0]))
            {
                GameObject src = FindById(id);
                if (src != null && src.scene == live && !target.ids.ContainsKey(id)) target.ids[id] = null;
            }
            foreach (string id in target.ids.Keys.ToList())
            {
                GameObject src = FindById(id);
                if (src == null) continue;
                GameObject top = null;
                for (Transform t = src.transform.parent; t != null; t = t.parent)
                    if (clones.ContainsKey(t.gameObject)) top = t.gameObject;
                if (top == null) continue;
                var path = new List<int>();
                for (Transform t = src.transform; t != top.transform; t = t.parent) path.Insert(0, t.GetSiblingIndex());
                Transform m = clones[top].transform;
                foreach (int i in path) m = m.GetChild(i);
                target.ids[id] = m.gameObject;
            }
            foreach (var kv in clones.ToList())
            {
                bool nested = false;
                for (Transform t = kv.Key.transform.parent; t != null; t = t.parent) if (clones.ContainsKey(t.gameObject)) nested = true;
                if (nested && kv.Value != null) UnityEngine.Object.DestroyImmediate(kv.Value);
            }
            var liveRoot = live.GetRootGameObjects().FirstOrDefault(g => g.name == s.newObjectsRoot);
            GameObject root = liveRoot != null ? UnityEngine.Object.Instantiate(liveRoot) : new GameObject();
            root.name = s.newObjectsRoot;
            target.createdRoot = root.transform;
            sb.AppendLine($"SANDBOX: {target.ids.Count} obje ve {(liveRoot != null ? liveRoot.transform.childCount : 0)} " +
                          $"yeni-obje kopyası kaydedilmemiş test sahnesinde. Canlı arena değişmez.");
            for (int p = 1; p <= passes; p++)
            {
                SyncResult r = ImportInto(target, folder, true);
                if (r == null) { sb.AppendLine("İçe aktarma başarısız."); break; }
                sb.AppendLine($"--- geçiş {p}: {r.Changes} değişiklik (taşınan {r.moved}, mesh {r.meshAssigned}, materyal {r.materialsChanged}, " +
                              $"oluşturulan {r.created}, güncellenen {r.createdUpdated}, emekli {r.retired}, engellenen emeklilik " +
                              $"{r.retireBlocked}, çift kayıt {r.duplicateSkipped}, bulunamayan {r.notFound}, raporlanan silinmiş {r.missingReported})");
                if (p == 1) sb.Append(r.report);
                afterPass?.Invoke(target, p);
            }
            if (e.created.Count > 0) sb.Append(RenderStats(target.createdRoot != null ? new[] { target.createdRoot.gameObject } : new GameObject[0],
                                                           "Yeni objeler (" + s.newObjectsRoot + ")"));
            var touched = target.ids.Values.Distinct().ToArray();
            if (touched.Length > 0) sb.Append(RenderStats(touched, "Dokunulan mevcut objeler (kopyalar)"));
        }
        finally
        {
            if (live.IsValid()) EditorSceneManager.SetActiveScene(live);
            EditorSceneManager.CloseScene(sandbox, true);
            foreach (var o in target.temporary) if (o != null) UnityEngine.Object.DestroyImmediate(o);
        }
        sb.AppendLine($"Sandbox kapatıldı (kaydedilmedi). Canlı arena kirli: önce {liveDirty}, sonra {live.isDirty}.");
        return sb.ToString();
    }

    /// <summary>
    /// Görüntü ve bellek istatistikleri: etkin renderer'lar, LOD seviyesine göre üçgenler (LOD0 = en yakın görünüm; LOD
    /// grubu dışındaki renderer'lar her seviyeye eklenir), tekil mesh/materyal/doku, türüne göre etkin collider'lar ve
    /// Profiler.GetRuntimeMemorySizeLong ile tekil asset belleği (editör ölçümü; oyuncu build'inde farklı olabilir).
    /// </summary>
    public static string RenderStats(IEnumerable<GameObject> roots, string title)
    {
        var rends = new List<Renderer>();
        var cols = new List<Collider>();
        var groups = new List<LODGroup>();
        foreach (GameObject r in roots)
        {
            if (r == null) continue;
            rends.AddRange(r.GetComponentsInChildren<Renderer>(false).Where(x => x.enabled));
            cols.AddRange(r.GetComponentsInChildren<Collider>(false).Where(x => x.enabled));
            groups.AddRange(r.GetComponentsInChildren<LODGroup>(false));
        }
        rends = rends.Distinct().ToList(); cols = cols.Distinct().ToList(); groups = groups.Distinct().ToList();
        var inLod = new Dictionary<Renderer, int>();
        int maxLevels = 0, overlap = 0;
        foreach (LODGroup g in groups)
        {
            LOD[] lods = g.GetLODs();
            maxLevels = Mathf.Max(maxLevels, lods.Length);
            for (int i = 0; i < lods.Length; i++)
                foreach (Renderer x in lods[i].renderers)
                    if (x != null) { if (inLod.ContainsKey(x)) overlap++; else inLod[x] = i; }
        }
        Func<Renderer, long> tris = x =>
        {
            var mf = x.GetComponent<MeshFilter>();
            Mesh m = mf != null ? mf.sharedMesh : null;
            if (m == null) return 0;
            long t = 0;
            for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3;
            return t;
        };
        long free = rends.Where(x => !inLod.ContainsKey(x)).Sum(tris);
        var perLevel = new long[Mathf.Max(1, maxLevels)];
        foreach (var kv in inLod) perLevel[kv.Value] += tris(kv.Key);
        var meshes = new HashSet<Mesh>(rends.Select(x => x.GetComponent<MeshFilter>()).Where(x => x != null && x.sharedMesh != null).Select(x => x.sharedMesh));
        foreach (Collider c in cols) if (c is MeshCollider mc && mc.sharedMesh != null) meshes.Add(mc.sharedMesh);
        var mats = new HashSet<Material>(rends.SelectMany(x => x.sharedMaterials).Where(x => x != null));
        var texs = new HashSet<Texture>();
        foreach (Material m in mats)
            foreach (string p in m.GetTexturePropertyNames())
            {
                Texture t = m.GetTexture(p);
                if (t != null) texs.Add(t);
            }
        long memMesh = meshes.Sum(m => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m));
        long memTex = texs.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
        long memMat = mats.Sum(m => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m));
        var sb = new StringBuilder();
        sb.AppendLine($"İSTATİSTİK — {title}:");
        sb.AppendLine($"  Renderer: {rends.Count} etkin ({inLod.Count} LOD üyesi, {groups.Count} LODGroup, LOD dışı {rends.Count - inLod.Count}); " +
                      $"birden çok seviyede olan renderer: {overlap}.");
        string lv = string.Join(", ", perLevel.Select((t, i) => $"LOD{i} {t + free:N0}"));
        sb.AppendLine($"  Üçgen (görünen, LOD dışı dahil): {lv}; LOD dışı {free:N0}.");
        sb.AppendLine($"  Tekil: mesh {meshes.Count}, materyal {mats.Count} ({string.Join(", ", mats.Select(m => m.name).OrderBy(n => n).Take(10))}" +
                      $"{(mats.Count > 10 ? "…" : "")}), doku {texs.Count}.");
        sb.AppendLine($"  Collider (etkin): {cols.Count} — " +
                      string.Join(", ", cols.GroupBy(c => c.GetType().Name).Select(g => g.Key + " " + g.Count())) + ".");
        sb.AppendLine($"  Bellek (editör, tekil asset): mesh {memMesh / 1048576f:F2} MB, doku {memTex / 1048576f:F2} MB, materyal {memMat / 1024f:F1} KB.");
        return sb.ToString();
    }

    static Transform SandboxParent(Dictionary<string, Transform> holders, Transform src)
    {
        if (src.parent == null) return null;
        Transform root = src.root, group = src;
        while (group.parent != root) group = group.parent;
        string key = root.name;
        if (!holders.TryGetValue(key, out Transform h)) holders[key] = h = new GameObject(root.name).transform;
        if (group == src) return h;
        string gk = key + "/" + group.name;
        if (!holders.TryGetValue(gk, out Transform gh))
        {
            holders[gk] = gh = new GameObject(group.name).transform;
            gh.SetParent(h, false);
        }
        return gh;
    }

    /// <summary>
    /// Yeniden içe almada Unity'deki görünümü korur. Slot başına: (1) ArenaMaterialMap eşlemesi (incoming zaten onu
    /// içerir) ya da (2) Unity'de elle atanmış materyal korunur; yalnız boş slotlar ve köprünün ürettiği yer tutucu
    /// materyaller (editedAssetFolder/Materials) Blender'dan gelenle değiştirilir.
    /// </summary>
    static Material[] MergeMaterials(Material[] current, Material[] incoming)
    {
        var s = LoadSettings(false);
        string placeholderFolder = (s != null ? s.editedAssetFolder : "Assets/Art/Arena/BlenderEdits") + "/Materials/";
        ArenaMaterialMap map = CurrentMap();
        var result = new Material[incoming.Length];
        for (int i = 0; i < incoming.Length; i++)
        {
            Material cur = current != null && i < current.Length ? current[i] : null;
            Material inc = incoming[i];
            bool incomingMapped = map != null && map.IsTarget(inc);
            bool curIsPlaceholder = cur != null && AssetDatabase.GetAssetPath(cur).StartsWith(placeholderFolder);
            // Eşleme yalnız elle yapılmamış slotlara uygulanır (kaynak materyal ya da önceki bir eşleme hedefi).
            bool curFollowsMap = cur != null && map != null && (map.IsTarget(cur) || map.Find(cur.name) != null);
            result[i] = cur == null || curIsPlaceholder || (incomingMapped && curFollowsMap) ? inc : cur;
        }
        return result;
    }

    // ------------------------------------------------------------------ materyal eşlemesini sahneye uygula

    // Oynanış ve sanat prefab'ı kökleri: eşleme bunlara uygulanmaz.
    static readonly HashSet<string> MapSkipRoots = new HashSet<string> { "Arena_Art", "Arena_Challenge" };

    [MenuItem("Temari/SE417/Art/Apply Material Map To Arena (level owner)", false, 215)]
    static void ApplyMaterialMapMenu()
    {
        if (!ArenaArtTools.RequireLevelOwner("Apply Material Map To Arena")) return;
        string preview = ApplyMaterialMapToScene(false);
        if (preview == null) return;
        if (Application.isBatchMode ||
            EditorUtility.DisplayDialog("Apply Material Map To Arena", preview + "\n\nApply? (Undo can revert it.)", "Apply", "Cancel"))
            Debug.Log(ApplyMaterialMapToScene(true));
    }

    /// <summary>
    /// ArenaMaterialMap'i arena sahnesindeki tüm uygun renderer'lara uygular (senkronun dokunmadığı objeler dahil).
    /// Uygun slot: materyali bir eşleme anahtarıyla aynı adı taşıyan (kaynak/greybox materyali) ya da köprünün yer
    /// tutucusu. Elle atanmış materyaller, korunan referanslar, oynanış grubu, Arena_Art ve prefab örnekleri değişmez.
    /// apply false: yalnız rapor.
    /// </summary>
    public static string ApplyMaterialMapToScene(bool apply)
    {
        if (!InArena()) return null;
        ArenaMaterialMap map = ArenaArtTools.LoadMaterialMap();
        if (map == null || map.entries.Count(en => en != null && en.material != null && !string.IsNullOrEmpty(en.blenderMaterial)) == 0)
            return "Material map: no entries (Assets/Art/Arena/ArtKit/ArenaMaterialMap.asset).";
        var s = LoadSettings(false);
        string placeholderFolder = (s != null ? s.editedAssetFolder : "Assets/Art/Arena/BlenderEdits") + "/Materials/";
        if (apply) Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();

        int renderers = 0, slots = 0, manual = 0, prefabSkipped = 0;
        var perMaterial = new Dictionary<string, int>();
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (SkipRoots.Contains(root.name) || MapSkipRoots.Contains(root.name)) continue;
            foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (IsProtected(mr.gameObject)) continue;
                Material[] mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material cur = mats[i];
                    if (cur == null) continue;
                    string path = AssetDatabase.GetAssetPath(cur);
                    // Yer tutucunun adı Blender adının temizlenmiş halidir; kaynak materyalin adı Blender adıdır.
                    Material target = map.Find(cur.name);
                    if (target == null)
                    {
                        if (!map.IsTarget(cur) && !path.StartsWith(placeholderFolder)) manual++;
                        continue;
                    }
                    if (target == cur) continue;
                    if (PrefabUtility.IsPartOfPrefabInstance(mr)) { prefabSkipped++; continue; }
                    perMaterial[cur.name + " → " + target.name] = perMaterial.TryGetValue(cur.name + " → " + target.name, out int c) ? c + 1 : 1;
                    mats[i] = target;
                    changed = true;
                    slots++;
                }
                if (!changed) continue;
                renderers++;
                if (apply) { Undo.RecordObject(mr, "Apply Material Map To Arena"); mr.sharedMaterials = mats; }
            }
        }
        var sb = new StringBuilder();
        sb.AppendLine($"Material map → arena: {slots} slot(s) on {renderers} renderer(s){(apply ? " updated" : " would change")}.");
        foreach (var kv in perMaterial.OrderBy(k => k.Key)) sb.AppendLine($"  {kv.Key}: {kv.Value}");
        sb.AppendLine($"Kept: {manual} hand-assigned or unmapped slot(s). Skipped: {prefabSkipped} slot(s) in prefab instances.");
        if (apply && renderers > 0)
        {
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            sb.AppendLine("Applied. Save the scene.");
        }
        return sb.ToString();
    }

    static bool IsProtected(GameObject go)
    {
        Collection(go.transform, out bool p);
        return p;
    }

    static GameObject FindById(string id)
    {
        if (string.IsNullOrEmpty(id) || !GlobalObjectId.TryParse(id, out GlobalObjectId gid)) return null;
        return GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) as GameObject;
    }

    // ------------------------------------------------------------------ matris yardımcıları

    static float[] Rows(Matrix4x4 m)
    {
        var a = new float[16];
        for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) a[r * 4 + c] = m[r, c];
        return a;
    }

    static Matrix4x4 FromRows(float[] a)
    {
        var m = Matrix4x4.identity;
        if (a == null || a.Length != 16) return m;
        for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) m[r, c] = a[r * 4 + c];
        return m;
    }

    static void Decompose(Matrix4x4 m, out Vector3 pos, out Quaternion rot, out Vector3 scale)
    {
        pos = m.GetColumn(3);
        Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2);
        scale = new Vector3(x.magnitude, y.magnitude, z.magnitude);
        if (Vector3.Dot(Vector3.Cross(x, y), z) < 0f) { scale.x = -scale.x; x = -x; }
        rot = z.sqrMagnitude > 1e-12f && y.sqrMagnitude > 1e-12f ? Quaternion.LookRotation(z, y) : Quaternion.identity;
    }

    static void SetWorld(Transform t, Matrix4x4 world)
    {
        Matrix4x4 local = t.parent != null ? t.parent.worldToLocalMatrix * world : world;
        Decompose(local, out Vector3 p, out Quaternion r, out Vector3 s);
        t.localPosition = p;
        t.localRotation = r;
        t.localScale = s;
    }

    static void Compare(Matrix4x4 a, Matrix4x4 b, out float dPos, out float dRot, out float dScale)
    {
        Decompose(a, out Vector3 pa, out Quaternion ra, out Vector3 sa);
        Decompose(b, out Vector3 pb, out Quaternion rb, out Vector3 sb);
        dPos = (pa - pb).magnitude;
        dRot = Quaternion.Angle(ra, rb);
        dScale = (sa - sb).magnitude;
    }

    // ------------------------------------------------------------------ küçük yardımcılar

    static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
    static float[] C(Color c) => new[] { c.r, c.g, c.b, c.a };

    static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (; t != null; t = t.parent) parts.Insert(0, t.name);
        return string.Join("/", parts);
    }

    static string Sanitize(string s)
    {
        var sb = new StringBuilder();
        foreach (char ch in s) sb.Append(char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_');
        return sb.Length > 0 ? sb.ToString() : "Mesh";
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
