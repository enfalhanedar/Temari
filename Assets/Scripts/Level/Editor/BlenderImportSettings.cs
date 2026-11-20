using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Blender'dan gelen FBX'lerin Unity'ye nasıl alınacağı (BlenderModelPostprocessor kullanır).
/// FBX formatı parlaklık, metaliklik, saydamlık ve ışıma bilgisini taşımadığı için bunlar burada tutulur;
/// model her tekrar export edildiğinde aynı ayarlar yeniden uygulanır.
/// Asset yoksa aşağıdaki varsayılanlar kullanılır. Düzenlemek için: Temari > Create Blender Import Settings.
/// </summary>
public class BlenderImportSettings : ScriptableObject
{
    [Serializable]
    public class MaterialOverride
    {
        [Tooltip("Blender'daki materyal adı (ör. M_GoldTrim).")]
        public string materialName;
        [Range(0f, 1f)] public float smoothness = 0.25f;
        [Range(0f, 1f)] public float metallic;
        [Tooltip("Saydam materyal (ör. kabarcık).")]
        public bool transparent;
        [Range(0f, 1f)] public float alpha = 1f;
        [Tooltip("Işıma: renk dokusu ışıma dokusu olarak da kullanılır (fener kâğıdı) ya da düz renk (parlama halkası).")]
        public bool emissive;
        public bool emissionFromBaseMap;
        [ColorUsage(false, true)] public Color emissionColor = Color.black;
    }

    [Tooltip("Bu klasörün altındaki FBX'ler işlenir.")]
    public string modelFolder = "Assets/Art/Blender";
    [Tooltip("Adı bununla biten mesh'ler görünmez MeshCollider olur.")]
    public string collisionSuffix = "_COL";
    [Tooltip("Kökü bu önekle başlayan objelerin collider'ları konveks yapılır (dönen, kinematik engeller).")]
    public string convexRootPrefix = "HZ_";
    [Tooltip("Listede olmayan materyallerin parlaklığı.")]
    [Range(0f, 1f)] public float defaultSmoothness = 0.25f;

    public List<MaterialOverride> materials = new List<MaterialOverride>
    {
        new MaterialOverride { materialName = "M_GoldTrim", smoothness = 0.73f, metallic = 0.9f },
        new MaterialOverride { materialName = "M_RedLacquer", smoothness = 0.62f },
        new MaterialOverride { materialName = "M_BlackLacquer", smoothness = 0.65f },
        new MaterialOverride { materialName = "M_PlateCeramic", smoothness = 0.8f },
        new MaterialOverride { materialName = "M_Nori", smoothness = 0.5f },
        new MaterialOverride { materialName = "M_Wasabi", smoothness = 0.35f },
        new MaterialOverride { materialName = "M_AvocadoPit", smoothness = 0.7f },
        new MaterialOverride { materialName = "M_FaceBlack", smoothness = 0.8f },
        new MaterialOverride { materialName = "M_Bubble", smoothness = 0.95f, transparent = true, alpha = 0.2f },
        new MaterialOverride { materialName = "M_LanternPaper", smoothness = 0.1f, emissive = true, emissionFromBaseMap = true, emissionColor = Color.white * 1.5f },
        new MaterialOverride { materialName = "M_PlateGlow", smoothness = 0.5f, emissive = true, emissionColor = new Color(1f, 0.78f, 0.4f) * 4f },
        new MaterialOverride { materialName = "M_FaceWhite", smoothness = 0.8f, emissive = true, emissionColor = Color.white * 0.6f },
    };

    public MaterialOverride Find(string materialName) =>
        materials.Find(m => m.materialName == materialName);

    /// <summary>Projedeki ayar asset'ini, yoksa varsayılanları döndürür.</summary>
    public static BlenderImportSettings Load()
    {
        string[] guids = AssetDatabase.FindAssets("t:BlenderImportSettings");
        if (guids.Length > 0)
        {
            var asset = AssetDatabase.LoadAssetAtPath<BlenderImportSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
            if (asset != null) return asset;
        }
        return CreateInstance<BlenderImportSettings>();
    }

    [MenuItem("Temari/Create Blender Import Settings")]
    static void CreateAsset()
    {
        const string path = "Assets/Settings/BlenderImportSettings.asset";
        var existing = AssetDatabase.LoadAssetAtPath<BlenderImportSettings>(path);
        if (existing == null)
        {
            existing = CreateInstance<BlenderImportSettings>();
            AssetDatabase.CreateAsset(existing, path);
            AssetDatabase.SaveAssets();
        }
        Selection.activeObject = existing;
        Debug.Log("Ayarları değiştirdikten sonra FBX'e sağ tık > Reimport ile yeniden uygula.", existing);
    }
}
