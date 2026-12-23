using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// P6: ArenaInstancingSetup'taki tekrarlanan mesh'leri static batching'den çıkarır ve GPU instancing ile çizdirir.
/// - Yalnız BatchingStatic bayrağı kaldırılır; diğer statik bayraklar, LOD, collider, transform ve shader değerleri aynı kalır.
/// - Instancing yalnız instancingFolders altındaki (kullanıcıya ait arena) materyallerde açılır.
/// - Level01 ile paylaşılan materyaller değişmez: grupta useArenaCopies açıksa arenaya özel birebir kopya atanır.
/// - Prefab'dan gelen kopyalar (sınır bambuları) prefab üzerinden güncellenir.
/// - Tekrar çalıştırmak güvenlidir: zaten uygun olan hiçbir şeye dokunmaz.
/// Apply Blender Edits, Boundary Rebuild ya da bambu kümelerinin yeniden üretilmesinden sonra yeniden çalıştırılır
/// (bu araçlar yeni objelere BatchingStatic yazar ve eski materyali atayabilir).
/// </summary>
public static class ArenaInstancingSetupTool
{
    public const string SettingsPath = "Assets/Settings/Arena/ArenaInstancingSetup.asset";
    const string ArenaSceneName = "SE417_OpenArena";
    const string Title = "Repeated Mesh Instancing";

    [MenuItem("Temari/SE417/Rendering/Apply Repeated Mesh Instancing")]
    static void ApplyMenu()
    {
        var s = LoadForArena(); if (s == null) return;
        string preview = Run(s, null, false);
        if (!EditorUtility.DisplayDialog(Title, preview + "\nUygulansın mı? Sonra sahneyi kaydedin.", "Apply", "Cancel")) return;
        Debug.Log(Run(s, null, true));
    }

    [MenuItem("Temari/SE417/Rendering/Validate Repeated Mesh Instancing")]
    static void ValidateMenu()
    {
        var s = LoadForArena(); if (s == null) return;
        Debug.Log(Validate(s));
    }

    public static ArenaInstancingSetup LoadForArena()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning($"{Title}: Play Mode'da çalışmaz."); return null; }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != ArenaSceneName) { Debug.LogWarning($"{Title}: yalnız {ArenaSceneName} açıkken çalışır."); return null; }
        var s = AssetDatabase.LoadAssetAtPath<ArenaInstancingSetup>(SettingsPath);
        if (s == null) Debug.LogWarning($"{Title}: ayar bulunamadı ({SettingsPath}).");
        return s;
    }

    // ------------------------------------------------------------------ uygulama

    /// <summary>groupNames boşsa bütün gruplar. apply false iken yalnız ne değişeceğini sayar.</summary>
    public static string Run(ArenaInstancingSetup s, string[] groupNames, bool apply)
    {
        var groups = s.groups.Where(g => g.enabled && (groupNames == null || groupNames.Contains(g.name))).ToList();
        var meshGroup = new Dictionary<Mesh, ArenaInstancingSetup.MeshGroup>();
        foreach (var g in groups) foreach (var m in g.meshes) if (m != null) meshGroup[m] = g;

        var sb = new StringBuilder($"{Title} ({(apply ? "uygulandı" : "önizleme")}; gruplar: {string.Join(", ", groups.Select(g => g.name))})\n");

        // 1. Arena kopyaları (yalnız kopya kullanan bir grup seçiliyse)
        var copies = new Dictionary<Material, Material>();
        if (groups.Any(g => g.useArenaCopies))
        {
            foreach (var c in s.materialCopies)
            {
                if (c.source == null) continue;
                if (c.arenaCopy == null)
                {
                    if (!apply) { sb.AppendLine($"  kopya oluşturulacak: {c.source.name}"); copies[c.source] = c.source; continue; }
                    c.arenaCopy = CreateCopy(s, c.source);
                    EditorUtility.SetDirty(s);
                    sb.AppendLine($"  kopya oluşturuldu: {AssetDatabase.GetAssetPath(c.arenaCopy)}");
                }
                copies[c.source] = c.arenaCopy;
            }
        }

        var usedMaterials = new HashSet<Material>();

        // 2. Prefab'lar
        var prefabPaths = new HashSet<string>();
        int pFlags = 0, pMats = 0;
        foreach (var p in s.prefabs)
        {
            if (p == null) continue;
            string path = AssetDatabase.GetAssetPath(p);
            prefabPaths.Add(path);
            var root = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !meshGroup.TryGetValue(mf.sharedMesh, out var g)) continue;
                if (ClearBatching(r.gameObject, false)) { pFlags++; changed = true; }
                if (g.useArenaCopies && SwapMaterials(r, copies, false)) { pMats++; changed = true; }
                foreach (var m in r.sharedMaterials) if (m != null) usedMaterials.Add(copies.TryGetValue(m, out var cm) && g.useArenaCopies ? cm : m);
            }
            if (changed && apply) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
        sb.AppendLine($"  prefab: {prefabPaths.Count} dosya, BatchingStatic kaldırılan {pFlags}, materyal kopyası atanan {pMats} renderer");

        // 3. Sahne
        var scene = EditorSceneManager.GetActiveScene();
        int sFlags = 0, sMats = 0, viaPrefab = 0, total = 0;
        var perGroup = groups.ToDictionary(g => g, g => 0);
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>(true))
        {
            if (r.gameObject.scene != scene || !r.gameObject.activeInHierarchy || !r.enabled) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !meshGroup.TryGetValue(mf.sharedMesh, out var g)) continue;
            total++; perGroup[g]++;
            bool fromPrefab = PrefabUtility.IsPartOfPrefabInstance(r) &&
                              prefabPaths.Contains(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r));
            if (fromPrefab && !apply) { viaPrefab++; continue; }   // önizlemede prefab adımı sayıldı
            if (ClearBatching(r.gameObject, apply)) sFlags++;
            if (g.useArenaCopies && SwapMaterials(r, copies, apply)) sMats++;
            foreach (var m in r.sharedMaterials) if (m != null) usedMaterials.Add(g.useArenaCopies && copies.TryGetValue(m, out var cm) ? cm : m);
        }
        sb.AppendLine($"  sahne: {total} renderer ({string.Join(", ", perGroup.Select(kv => $"{kv.Key.name} {kv.Value}"))}); " +
                      $"BatchingStatic kaldırılan {sFlags}, materyal kopyası atanan {sMats}" + (viaPrefab > 0 ? $", prefab üzerinden {viaPrefab}" : ""));

        // 4. Instancing
        int on = 0, already = 0; var blocked = new List<string>();
        foreach (var m in usedMaterials.OrderBy(x => x.name))
        {
            if (m.enableInstancing) { already++; continue; }
            string path = AssetDatabase.GetAssetPath(m);
            if (copies.ContainsValue(m) && path == AssetDatabase.GetAssetPath(copies.First(kv => kv.Value == m).Key)) { on++; continue; } // önizleme: kopya henüz yok
            if (!InFolders(path, s.instancingFolders)) { blocked.Add($"{m.name} ({path})"); continue; }
            if (apply) { Undo.RecordObject(m, "Repeated Mesh Instancing"); m.enableInstancing = true; EditorUtility.SetDirty(m); }
            on++;
        }
        sb.AppendLine($"  instancing: açılan {on}, zaten açık {already} materyal");
        if (blocked.Count > 0) sb.AppendLine($"  DOKUNULMADI (izinli klasör dışında, instancing kapalı): {string.Join(", ", blocked)}");

        if (apply && (sFlags + sMats + on + pFlags + pMats) > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            sb.AppendLine("  Sahne değişti: kaydedin, sonra Validate Repeated Mesh Instancing ve Validate Arena NavMesh Bake çalıştırın.");
        }
        else if (apply) sb.AppendLine("  Değişiklik yok (zaten uygulanmış).");
        return sb.ToString();
    }

    static bool ClearBatching(GameObject go, bool apply)
    {
        var f = GameObjectUtility.GetStaticEditorFlags(go);
        if ((f & StaticEditorFlags.BatchingStatic) == 0) return false;
        if (apply)
        {
            Undo.RecordObject(go, "Repeated Mesh Instancing");
            GameObjectUtility.SetStaticEditorFlags(go, f & ~StaticEditorFlags.BatchingStatic);
        }
        else if (PrefabUtility.IsPartOfPrefabAsset(go) || go.scene.IsValid() && EditorSceneManager.IsPreviewScene(go.scene))
            GameObjectUtility.SetStaticEditorFlags(go, f & ~StaticEditorFlags.BatchingStatic);   // prefab içeriği: kaydedilmeden atılır
        return true;
    }

    static bool SwapMaterials(Renderer r, Dictionary<Material, Material> copies, bool apply)
    {
        var mats = r.sharedMaterials; bool changed = false;
        for (int i = 0; i < mats.Length; i++)
            if (mats[i] != null && copies.TryGetValue(mats[i], out var c)) { mats[i] = c; changed = true; }   // önizlemede kopya henüz yoksa c kaynağın kendisidir
        if (!changed) return false;
        bool previewScene = r.gameObject.scene.IsValid() && EditorSceneManager.IsPreviewScene(r.gameObject.scene);
        if (apply || previewScene)
        {
            if (!previewScene) Undo.RecordObject(r, "Repeated Mesh Instancing");
            r.sharedMaterials = mats;
        }
        return true;
    }

    static Material CreateCopy(ArenaInstancingSetup s, Material source)
    {
        Directory.CreateDirectory(s.copyFolder);
        AssetDatabase.Refresh();
        string dst = $"{s.copyFolder}/{source.name}_ArenaInstanced.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(dst);
        if (existing == null)
        {
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), dst);   // birebir kopya: shader, doku ve değerler aynı
            existing = AssetDatabase.LoadAssetAtPath<Material>(dst);
        }
        existing.enableInstancing = true;
        EditorUtility.SetDirty(existing);
        AssetDatabase.SaveAssets();
        return existing;
    }

    static bool InFolders(string path, List<string> folders) =>
        folders.Any(f => !string.IsNullOrEmpty(f) && path.StartsWith(f.TrimEnd('/') + "/"));

    // ------------------------------------------------------------------ doğrulama

    public static string Validate(ArenaInstancingSetup s)
    {
        var sb = new StringBuilder($"{Title} doğrulama\n");
        bool ok = true;
        var scene = EditorSceneManager.GetActiveScene();
        var meshGroup = new Dictionary<Mesh, ArenaInstancingSetup.MeshGroup>();
        var excluded = new HashSet<Mesh>();
        foreach (var g in s.groups) foreach (var m in g.meshes) if (m != null) { if (g.enabled) meshGroup[m] = g; else excluded.Add(m); }
        foreach (var g in s.groups.Where(g => !g.enabled))
            sb.AppendLine($"  {g.name}: bilerek hariç ({g.meshes.Count} mesh, static batching'de kalır){(string.IsNullOrEmpty(g.note) ? "" : " — " + g.note)}");
        var sources = new HashSet<Material>(s.materialCopies.Where(c => c.source != null).Select(c => c.source));

        // Kopyalar kaynakla birebir mi?
        foreach (var c in s.materialCopies)
        {
            if (c.source == null) continue;
            if (c.arenaCopy == null) { sb.AppendLine($"  EKSİK kopya: {c.source.name}"); ok = false; continue; }
            string diff = CompareMaterials(c.source, c.arenaCopy);
            sb.AppendLine($"  kopya {c.arenaCopy.name}: {(diff.Length == 0 ? "kaynakla aynı" : "FARKLI: " + diff)}; instancing {(c.arenaCopy.enableInstancing ? "açık" : "KAPALI")}; kaynak instancing {(c.source.enableInstancing ? "açık" : "kapalı")} (değişmemeli)");
            if (diff.Length > 0 || !c.arenaCopy.enableInstancing) ok = false;
        }

        // Grup başına sahne durumu
        var counts = new Dictionary<ArenaInstancingSetup.MeshGroup, int[]>();   // toplam, batching, kaynak materyal, instancing kapalı
        foreach (var g in s.groups.Where(g => g.enabled)) counts[g] = new int[4];
        var others = new Dictionary<Mesh, int>();
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>(true))
        {
            if (r.gameObject.scene != scene || !r.gameObject.activeInHierarchy || !r.enabled) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            bool batching = (GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) != 0;
            if (!meshGroup.TryGetValue(mf.sharedMesh, out var g))
            {
                if (batching && !excluded.Contains(mf.sharedMesh)) { others.TryGetValue(mf.sharedMesh, out int n); others[mf.sharedMesh] = n + 1; }
                continue;
            }
            var c = counts[g];
            c[0]++;
            if (batching) c[1]++;
            if (g.useArenaCopies && r.sharedMaterials.Any(m => m != null && sources.Contains(m))) c[2]++;
            if (r.sharedMaterials.Any(m => m != null && !m.enableInstancing)) c[3]++;
        }
        foreach (var kv in counts)
        {
            var c = kv.Value;
            bool gOk = c[1] == 0 && c[2] == 0 && c[3] == 0 && kv.Key.meshes.All(m => m != null);
            ok &= gOk;
            sb.AppendLine($"  {kv.Key.name}: {kv.Key.meshes.Count} mesh, {c[0]} renderer; hâlâ BatchingStatic {c[1]}, kaynak materyalde kalan {c[2]}, instancing kapalı materyal {c[3]} → {(gOk ? "tamam" : "EKSİK")}");
        }

        var fresh = others.Where(kv => kv.Value >= s.minInstances).OrderByDescending(kv => kv.Value).ToList();
        if (fresh.Count > 0)
            sb.AppendLine($"  Not: listede olmayan, ≥{s.minInstances} kez static batch'lenen {fresh.Count} mesh var (ör. yeni senkron): " +
                          string.Join(", ", fresh.Take(10).Select(kv => $"{kv.Key.name}×{kv.Value}")));
        sb.AppendLine(ok ? "SONUÇ: tamam" : "SONUÇ: EKSİK — Apply Repeated Mesh Instancing'i çalıştırın.");
        return sb.ToString();
    }

    /// <summary>Shader, keyword, render queue, GI bayrağı ve bütün shader özelliklerini karşılaştırır (instancing hariç).</summary>
    public static string CompareMaterials(Material a, Material b)
    {
        var d = new List<string>();
        if (a.shader != b.shader) d.Add("shader");
        if (!a.shaderKeywords.OrderBy(x => x).SequenceEqual(b.shaderKeywords.OrderBy(x => x))) d.Add("keywords");
        if (a.renderQueue != b.renderQueue) d.Add("renderQueue");
        if (a.globalIlluminationFlags != b.globalIlluminationFlags) d.Add("GI");
        if (a.doubleSidedGI != b.doubleSidedGI) d.Add("doubleSidedGI");
        var sh = a.shader;
        for (int i = 0; i < ShaderUtil.GetPropertyCount(sh); i++)
        {
            string n = ShaderUtil.GetPropertyName(sh, i);
            switch (ShaderUtil.GetPropertyType(sh, i))
            {
                case ShaderUtil.ShaderPropertyType.Color: if (a.GetColor(n) != b.GetColor(n)) d.Add(n); break;
                case ShaderUtil.ShaderPropertyType.Vector: if (a.GetVector(n) != b.GetVector(n)) d.Add(n); break;
                case ShaderUtil.ShaderPropertyType.Float:
                case ShaderUtil.ShaderPropertyType.Range: if (a.GetFloat(n) != b.GetFloat(n)) d.Add(n); break;
                case ShaderUtil.ShaderPropertyType.TexEnv:
                    if (a.GetTexture(n) != b.GetTexture(n) || a.GetTextureScale(n) != b.GetTextureScale(n) || a.GetTextureOffset(n) != b.GetTextureOffset(n)) d.Add(n);
                    break;
            }
        }
        return string.Join(", ", d);
    }
}
