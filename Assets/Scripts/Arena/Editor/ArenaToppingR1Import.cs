using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Temari > SE417 > Toppings > Import R1 Package: Temari 15 Production R1 paketini projeye kopyalar ve kurar
/// (Aşama 3, deneysel). Kaynak paket yalnız okunur; FBX geometrisi değiştirilmez (decimate ya da kalıcı düzenleme yok).
/// - FBX → Assets/Art/Arena/Toppings/R1/FBX: Read/Write açık, tanjantlar MikkTSpace, mesh sıkıştırma kapalı, animasyon yok.
/// - Dokular → R1/Textures, R1/Standard (paket yolları korunur); normal haritaları NormalMap, MetalSmooth ve Height doğrusal.
/// - Materyaller → R1/Materials (Built-in Standard, R1_UnityManifest.json'daki standard_maps); FBX materyalleri ada göre eşlenir.
/// - Prefab'lar → R1/Prefabs: her varyant ve birleşik kök için kökte ToppingPart (pirinç tespitinden dışlanır).
/// - Settings/Arena/ToppingR1_Set.asset girdileri (var olan Ingredient asset'leri ada göre bağlanır).
/// R1_UnityManifest.json, Placement.json'dan ../Blender/scripts/temari15_r1_unity_manifest.js ile üretilir.
/// Tekrar çalıştırılabilir: var olan materyal ve prefab'lar güncellenir.
/// </summary>
public static class ArenaToppingR1Import
{
    public const string Root = "Assets/Art/Arena/Toppings/R1";
    public const string ManifestPath = Root + "/R1_UnityManifest.json";
    public const string SetPath = "Assets/Settings/Arena/ToppingR1_Set.asset";
    const string SourcePref = "Temari.SE417.R1Source";

    [Serializable] class Manifest { public string source; public List<Mat> materials; public List<Var> variants; public List<Var> joins; }
    [Serializable] class Mat { public string name, albedo, normal, metalSmooth, emission; public float metallic, smoothness, emissionStrength; public float[] color; public bool hasColor; }
    [Serializable] class Var { public string id, asset, node, fbx, label, layer; public string[] compatible; public float polarCap, minRadius, maxRadius; public int splitVertices, triangles; }

    [MenuItem("Temari/SE417/Toppings/Import R1 Package")]
    static void Menu()
    {
        string src = EditorPrefs.GetString(SourcePref, "");
        if (!File.Exists(Path.Combine(src, "Placement.json")))
            src = EditorUtility.OpenFolderPanel("Temari_15_Production_R1 klasörü (Placement.json)", src, "");
        if (string.IsNullOrEmpty(src) || !File.Exists(Path.Combine(src, "Placement.json"))) return;
        EditorPrefs.SetString(SourcePref, src);
        Debug.Log(Import(src, null));
    }

    /// <summary>assets null ise paketteki her şey; aksi halde yalnız bu R1 malzemeleri (+ EquatorJoins her zaman).</summary>
    public static string Import(string source, string[] assets)
    {
        var log = new System.Text.StringBuilder();
        var man = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
        var want = new HashSet<string>(assets ?? man.variants.Select(v => v.asset).Distinct().ToArray());
        var vars = man.variants.Where(v => want.Contains(v.asset)).ToList();
        var fbxFiles = vars.Select(v => v.fbx).Concat(man.joins.Select(j => j.fbx)).Distinct().ToList();

        foreach (string sub in new[] { "FBX", "Textures", "Standard", "Materials", "Prefabs" }) EnsureFolder(Root + "/" + sub);

        // 1) Kopyalama (kaynak değişmez).
        int copied = 0;
        var texFiles = new HashSet<string>();
        foreach (Mat m in man.materials)
            foreach (string t in new[] { m.albedo, m.normal, m.metalSmooth, m.emission })
                if (!string.IsNullOrEmpty(t)) texFiles.Add(t);
        foreach (string rel in fbxFiles.Concat(texFiles)) copied += Copy(source, rel) ? 1 : 0;
        AssetDatabase.Refresh();
        log.AppendLine($"R1 import: {copied} dosya kopyalandı ({fbxFiles.Count} FBX, {texFiles.Count} doku).");

        // 2) Doku ayarları.
        foreach (Mat m in man.materials)
        {
            Tex(m.albedo, true, false);
            Tex(m.normal, false, true);
            Tex(m.metalSmooth, false, false);
            Tex(m.emission, true, false);
        }

        // 3) Materyaller.
        var mats = new Dictionary<string, Material>();
        foreach (Mat m in man.materials) mats[m.name] = BuildMaterial(m);
        AssetDatabase.SaveAssets();

        // 4) FBX ayarları ve ada göre materyal eşlemesi.
        foreach (string rel in fbxFiles)
        {
            string path = Root + "/" + rel;
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            mi.isReadable = true;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.importNormals = ModelImporterNormals.Import;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
            mi.weldVertices = false;
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.SaveAndReimport();
            int mapped = 0;
            var missing = new List<string>();
            foreach (Material em in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
            {
                if (mats.TryGetValue(em.name, out Material ours)) { mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), em.name), ours); mapped++; }
                else missing.Add(em.name);
            }
            mi.SaveAndReimport();
            log.AppendLine($"  {rel}: {mapped} materyal eşlendi" + (missing.Count > 0 ? ", eşlenmeyen: " + string.Join(", ", missing) : "."));
        }

        // 5) Prefab'lar ve set.
        var set = AssetDatabase.LoadAssetAtPath<ToppingR1Set>(SetPath);
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<ToppingR1Set>();
            AssetDatabase.CreateAsset(set, SetPath);
        }
        set.sourceVersion = man.source;
        var ingredients = AssetDatabase.FindAssets("t:Ingredient").Select(g => AssetDatabase.LoadAssetAtPath<Ingredient>(AssetDatabase.GUIDToAssetPath(g))).Where(i => i != null).ToList();
        foreach (IGrouping<string, Var> g in vars.GroupBy(v => v.asset))
        {
            ToppingR1Entry e = set.Find(g.Key);
            if (e == null) { e = new ToppingR1Entry { key = g.Key }; set.entries.Add(e); }
            if (e.ingredient == null) e.ingredient = ingredients.FirstOrDefault(i => i.name == g.Key);
            Var a = g.OrderBy(v => v.id, StringComparer.Ordinal).First();
            e.layer = Layer(a.layer);
            e.polarCapDegrees = a.polarCap; e.maxRadius = a.maxRadius; e.splitVertices = a.splitVertices;
            e.variants = g.OrderBy(v => v.id, StringComparer.Ordinal).Select(v => BuildPrefab(v, e.ingredient)).ToArray();
            if (e.restsOn == null || e.restsOn.Length == 0) e.restsOn = DefaultRestsOn(g.Key);
        }
        foreach (Var j in man.joins)
        {
            ToppingR1Join tj = set.joins.FirstOrDefault(x => x.key == j.id);
            if (tj == null) { tj = new ToppingR1Join { key = j.id }; set.joins.Add(tj); }
            tj.members = JoinMembers(j.id);
            tj.prefab = BuildPrefab(j, null);
        }
        BuildDeformMaterials(set, mats.Values);
        set.entries.Sort((x, y) => string.CompareOrdinal(x.key, y.key));
        set.joins.Sort((x, y) => string.CompareOrdinal(x.key, y.key));
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        log.AppendLine($"  {set.entries.Count} malzeme, {set.joins.Count} birleşik kök → {SetPath}");
        return log.ToString();
    }

    public const string DeformShaderName = "Temari/ToppingDeform";

    [MenuItem("Temari/SE417/Toppings/Rebuild R1 Deform Materials")]
    static void MenuDeform()
    {
        var set = AssetDatabase.LoadAssetAtPath<ToppingR1Set>(SetPath);
        if (set == null) { Debug.LogWarning("R1 set yok: önce Import R1 Package."); return; }
        var mats = AssetDatabase.FindAssets("t:Material", new[] { Root + "/Materials" })
            .Select(g => AssetDatabase.GUIDToAssetPath(g)).Where(pth => !pth.Contains("/Deform/"))
            .Select(pth => AssetDatabase.LoadAssetAtPath<Material>(pth)).ToList();
        BuildDeformMaterials(set, mats);
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        Debug.Log("R1 deform materyalleri: " + set.deformMaterials.Length);
    }

    /// <summary>Seçenek D2: her R1 materyalinin Temari/ToppingDeform kopyası (aynı haritalar ve anahtar kelimeler).</summary>
    public static void BuildDeformMaterials(ToppingR1Set set, IEnumerable<Material> sources)
    {
        Shader shader = Shader.Find(DeformShaderName);
        if (shader == null) { Debug.LogWarning("R1 import: " + DeformShaderName + " bulunamadı."); return; }
        EnsureFolder(Root + "/Materials/Deform");
        var src = sources.Where(m => m != null).OrderBy(m => m.name, StringComparer.Ordinal).ToList();
        var dst = new List<Material>();
        foreach (Material s in src)
        {
            string path = Root + "/Materials/Deform/" + Safe(s.name) + "_Deform.mat";
            var d = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (d == null) { d = new Material(shader); AssetDatabase.CreateAsset(d, path); }
            d.shader = shader;
            d.CopyPropertiesFromMaterial(s);
            d.shaderKeywords = s.shaderKeywords;
            d.globalIlluminationFlags = s.globalIlluminationFlags;
            d.enableInstancing = false;
            SoftCartoonSetupTool.Convert(d);
            EditorUtility.SetDirty(d);
            dst.Add(d);
        }
        set.deformSourceMaterials = src.ToArray();
        set.deformMaterials = dst.ToArray();
    }

    /// <summary>
    /// R1 "layering" notlarından katman eşleri (tercih sırasıyla). Avocado: "beneath ebi" → Shrimp Avocado'nun üstünde.
    /// Shiso: kendi 'compatible' listesi (Maguro, Salmon, Shrimp), sonra "rest above leaf"/"over shiso" diyenler.
    /// Ikura: Salmon ("seat roe along the overlap"), Tamago, Shiso. Kinpaku: Maguro ("fit foil to upper cut"), Otoro, Salmon.
    /// Uni: Shiso (Nori şerit olduğu için kullanılmaz). Asset'te dolu bir liste korunur.
    /// </summary>
    public static string[] DefaultRestsOn(string key)
    {
        switch (key)
        {
            case "Shrimp": return new[] { "Avocado" };
            case "Shiso": return new[] { "Maguro", "Salmon", "Shrimp", "Unagi", "Otoro", "Avocado", "Octopus" };
            case "Ikura": return new[] { "Salmon", "Tamago", "Shiso" };
            case "Kinpaku": return new[] { "Maguro", "Otoro", "Salmon" };
            case "Uni": return new[] { "Shiso" };
            default: return new string[0];
        }
    }

    static string[] JoinMembers(string id)
    {
        // EQ_nc, EQ_nm, EQ_cm, EQ_ncm: n = Nori, c = Cucumber, m = Narutomaki.
        var list = new List<string>();
        string code = id.StartsWith("EQ_") ? id.Substring(3) : id;
        if (code.Contains('n')) list.Add("Nori");
        if (code.Contains('c')) list.Add("Cucumber");
        if (code.Contains('m')) list.Add("Narutomaki");
        return list.ToArray();
    }

    static ToppingR1Layer Layer(string s)
    {
        switch (s)
        {
            case "ribbon": return ToppingR1Layer.Ribbon;
            case "garnish": return ToppingR1Layer.Garnish;
            case "underlay": return ToppingR1Layer.Underlay;
            default: return ToppingR1Layer.Main;
        }
    }

    static GameObject BuildPrefab(Var v, Ingredient ingredient)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/" + v.fbx);
        Transform node = model != null ? model.transform.Find(v.node) : null;
        if (node == null) { Debug.LogWarning("R1 import: düğüm bulunamadı: " + v.fbx + " / " + v.node); return null; }
        var wrapper = new GameObject("R1_" + v.node);
        try
        {
            var child = (GameObject)UnityEngine.Object.Instantiate(node.gameObject, wrapper.transform);
            child.name = v.node;
            child.transform.localPosition = node.localPosition;
            child.transform.localRotation = node.localRotation;
            child.transform.localScale = node.localScale;
            foreach (Collider c in child.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            ToppingPart part = wrapper.AddComponent<ToppingPart>();
            var so = new SerializedObject(part);
            so.FindProperty("ingredient").objectReferenceValue = ingredient;
            so.ApplyModifiedPropertiesWithoutUndo();
            string path = Root + "/Prefabs/R1_" + v.node + ".prefab";
            return PrefabUtility.SaveAsPrefabAsset(wrapper, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(wrapper); }
    }

    static Material BuildMaterial(Mat m)
    {
        string path = Root + "/Materials/" + Safe(m.name) + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard")) { name = m.name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = Shader.Find("Standard");
        Color baseColor = m.hasColor && m.color != null && m.color.Length >= 4 ? new Color(m.color[0], m.color[1], m.color[2], m.color[3]).gamma : Color.white;
        mat.color = baseColor;
        mat.SetTexture("_MainTex", LoadTex(m.albedo));
        Texture2D n = LoadTex(m.normal);
        mat.SetTexture("_BumpMap", n);
        mat.SetFloat("_BumpScale", 1f);
        SetKeyword(mat, "_NORMALMAP", n != null);
        Texture2D ms = LoadTex(m.metalSmooth);
        mat.SetTexture("_MetallicGlossMap", ms);
        SetKeyword(mat, "_METALLICGLOSSMAP", ms != null);
        mat.SetFloat("_SmoothnessTextureChannel", 0f);
        mat.SetFloat("_GlossMapScale", 1f);
        mat.SetFloat("_Metallic", m.metallic >= 0f ? m.metallic : 0f);
        mat.SetFloat("_Glossiness", m.smoothness >= 0f ? m.smoothness : 0.5f);
        Texture2D em = LoadTex(m.emission);
        mat.SetTexture("_EmissionMap", em);
        bool emissive = em != null && m.emissionStrength > 0f;
        mat.SetColor("_EmissionColor", emissive ? Color.white * m.emissionStrength : Color.black);
        SetKeyword(mat, "_EMISSION", emissive);
        mat.globalIlluminationFlags = emissive ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void SetKeyword(Material m, string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }

    static Texture2D LoadTex(string rel) => string.IsNullOrEmpty(rel) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/" + rel);

    static void Tex(string rel, bool srgb, bool normal)
    {
        if (string.IsNullOrEmpty(rel)) return;
        var ti = AssetImporter.GetAtPath(Root + "/" + rel) as TextureImporter;
        if (ti == null) return;
        TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (ti.textureType == type && ti.sRGBTexture == srgb && ti.wrapMode == TextureWrapMode.Repeat && ti.mipmapEnabled) return;
        ti.textureType = type;
        ti.sRGBTexture = srgb;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.mipmapEnabled = true;
        ti.SaveAndReimport();
    }

    static bool Copy(string source, string rel)
    {
        string from = Path.Combine(source, rel.Replace('/', Path.DirectorySeparatorChar));
        string to = Path.Combine(Directory.GetCurrentDirectory(), (Root + "/" + rel).Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(from)) { Debug.LogWarning("R1 import: kaynak yok: " + from); return false; }
        if (File.Exists(to) && new FileInfo(to).Length == new FileInfo(from).Length) return false;
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        File.Copy(from, to, true);
        return true;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static string Safe(string s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) && c < 128 ? c : c == ' ' || c == '-' ? '_' : '_');
        return sb.ToString().Replace("__", "_").Trim('_');
    }
}
