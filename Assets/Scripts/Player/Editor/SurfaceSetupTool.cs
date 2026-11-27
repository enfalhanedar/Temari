using UnityEditor;
using UnityEngine;

/// <summary>
/// Menü: Temari > Setup Surfaces
/// Assets/Settings/SurfaceSettings.asset yoksa oluşturur (toprak: Soil fizik materyali) ve projedeki TemariSettings
/// asset'lerinin "surfaces" alanına bağlar. Sahneye dokunmaz; mevcut değerleri değiştirmez.
/// </summary>
public static class SurfaceSetupTool
{
    const string SettingsPath = "Assets/Settings/SurfaceSettings.asset";
    const string SoilPath = "Assets/Settings/Soil.physicMaterial";

    [MenuItem("Temari/Setup Surfaces")]
    public static void Setup()
    {
        var soil = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(SoilPath);
        if (soil == null)
        {
            Debug.LogWarning($"Setup Surfaces: {SoilPath} bulunamadı. Önce Temari > Setup Terrain çalıştırılmalı.");
            return;
        }

        var surfaces = AssetDatabase.LoadAssetAtPath<SurfaceSettings>(SettingsPath);
        if (surfaces == null)
        {
            surfaces = ScriptableObject.CreateInstance<SurfaceSettings>();
            AssetDatabase.CreateAsset(surfaces, SettingsPath);
        }
        foreach (SurfaceSettings.Surface s in surfaces.surfaces)
            if (s.material == null && s.name == "Soil") s.material = soil;
        EditorUtility.SetDirty(surfaces);

        int linked = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:TemariSettings"))
        {
            var temari = AssetDatabase.LoadAssetAtPath<TemariSettings>(AssetDatabase.GUIDToAssetPath(guid));
            if (temari == null || temari.surfaces == surfaces) continue;
            temari.surfaces = surfaces;
            EditorUtility.SetDirty(temari);
            linked++;
        }
        AssetDatabase.SaveAssets();
        Selection.activeObject = surfaces;
        Debug.Log($"Zemin türleri kuruldu: {SettingsPath}, {linked} TemariSettings bağlandı.", surfaces);
    }
}
