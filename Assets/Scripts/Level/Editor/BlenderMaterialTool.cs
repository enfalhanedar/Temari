using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menü: Temari > Extract Blender Materials
/// Blender FBX'lerinin materyalleri varsayılan olarak FBX'in içinde durur: Unity onları salt okunur gösterir (tiling, renk,
/// parlaklık değiştirilemez) ve her yeni export'ta yeniden üretir. Bu araç her materyali bir kez projeye ait düzenlenebilir
/// bir .mat dosyasına kopyalar (Assets/Art/Materials/Blender) ve FBX'i bu dosyaya yönlendirir (Unity "remap").
/// Sonrasında:
/// - Tiling, renk ve parlaklık Unity'de, .mat dosyasında düzenlenir; Blender'dan tekrar export edilince korunur.
/// - Geometri ve UV değişiklikleri Blender'dan gelmeye devam eder. Blender'daki materyal değişiklikleri gelmez.
/// - Blender'da yeni bir materyal eklenirse araç tekrar çalıştırılır: yalnızca yeni olanlar çıkarılır, mevcut .mat'lara dokunulmaz.
/// Aynı adlı materyal birden çok FBX'te geçiyorsa hepsi aynı .mat dosyasını kullanır. Sahnelere dokunmaz.
/// </summary>
public static class BlenderMaterialTool
{
    const string MaterialFolder = "Assets/Art/Materials/Blender";

    [MenuItem("Temari/Extract Blender Materials")]
    public static void Extract()
    {
        BlenderImportSettings settings = BlenderImportSettings.Load();
        EnsureFolder(MaterialFolder);

        int created = 0, linked = 0, models = 0;
        var log = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { settings.modelFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) continue;

            // FBX'in kendi (içindeki) materyalleri; zaten yönlendirilmiş olanlar burada görünmez.
            List<Material> embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToList();
            Dictionary<string, Object> existing = importer.GetExternalObjectMap()
                .Where(kv => kv.Key.type == typeof(Material))
                .ToDictionary(kv => kv.Key.name, kv => kv.Value);

            bool changed = false;
            foreach (Material source in embedded)
            {
                if (existing.TryGetValue(source.name, out Object current) && current != null) continue;
                string matPath = $"{MaterialFolder}/{Sanitize(source.name)}.mat";
                var external = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (external == null)
                {
                    external = new Material(source) { name = source.name };
                    AssetDatabase.CreateAsset(external, matPath);
                    created++;
                    log.Add($"  + {matPath}");
                }
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), source.name), external);
                linked++;
                changed = true;
            }
            if (!changed) continue;
            AssetDatabase.WriteImportSettingsIfDirty(path);
            importer.SaveAndReimport();
            models++;
            log.Add($"{path}: materyaller projeye yönlendirildi");
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Blender materyalleri: {created} yeni .mat, {linked} bağlantı, {models} model güncellendi. Klasör: {MaterialFolder}\n" +
                  string.Join("\n", log));
        var folder = AssetDatabase.LoadAssetAtPath<Object>(MaterialFolder);
        if (folder != null) EditorGUIUtility.PingObject(folder);
    }

    static string Sanitize(string name)
    {
        foreach (char c in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
