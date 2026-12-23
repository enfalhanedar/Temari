using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// P9: Level01'de kapalı duran eski Momentum haritasını (Level01_Map, Level01_Hazards, Terrain_Ground) yalnız
/// player build'inde sahnenin build kopyasından çıkarır. Kayıtlı sahne, kaynak asset'ler, Play Mode ve
/// Build Level (KitchenSetupTool) değişmez: editörde objeler yerinde ve kapalı kalır.
/// Güvenlik: sahne yolu tam eşleşmeli; her kök sahnenin kökünde tek, kapalı ve beklenen obje sayısında olmalı;
/// kalan hiçbir bileşen bu köklerin içine referans vermemeli. Bir koşul tutmazsa hiçbir şey çıkarılmaz
/// (uyarı yazılır, build eski davranışla sürer).
/// Ayar: Assets/Settings/Level01LegacyBuildStrip.asset. Doğrulama: Temari > Build > Validate Level01 Legacy Build Strip.
/// </summary>
public class LegacyBuildStrip : IProcessSceneWithReport
{
    public const string SettingsPath = "Assets/Settings/Level01LegacyBuildStrip.asset";
    const string Title = "Legacy Build Strip";

    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        // Play Mode'da da çağrılır; yalnız player build'inde çalışır.
        if (!BuildPipeline.isBuildingPlayer) return;
        var s = AssetDatabase.LoadAssetAtPath<LegacyBuildStripSettings>(SettingsPath);
        if (s == null || !s.enabled || scene.path != s.scenePath) return;

        List<GameObject> roots = Check(scene, s, out string problems, out int objects);
        if (roots == null)
        {
            Debug.LogWarning($"{Title}: {scene.path} içinde hiçbir şey çıkarılmadı (build eski davranışla sürüyor).\n{problems}");
            return;
        }
        foreach (GameObject r in roots) Object.DestroyImmediate(r);
        Debug.Log($"{Title}: {scene.path} build kopyasından {roots.Count} kapalı kök ({objects} obje) çıkarıldı.");
    }

    /// <summary>Çıkarılacak kökler; bir koşul tutmazsa null ve nedenleri.</summary>
    public static List<GameObject> Check(Scene scene, LegacyBuildStripSettings s, out string problems, out int objects)
    {
        var sb = new StringBuilder();
        var result = new List<GameObject>();
        objects = 0;
        var strip = new HashSet<Transform>();
        foreach (LegacyBuildStripSettings.StripRoot root in s.roots)
        {
            if (root == null || string.IsNullOrEmpty(root.name)) continue;
            var matches = new List<GameObject>();
            foreach (GameObject g in scene.GetRootGameObjects()) if (g.name == root.name) matches.Add(g);
            if (matches.Count != 1) { sb.AppendLine($"  '{root.name}': sahnenin kökünde {matches.Count} adet (1 bekleniyor)."); continue; }
            GameObject go = matches[0];
            if (go.activeSelf) { sb.AppendLine($"  '{root.name}': açık (yalnız kapalı kökler çıkarılır)."); continue; }
            Transform[] all = go.GetComponentsInChildren<Transform>(true);
            if (root.expectedObjectCount > 0 && all.Length != root.expectedObjectCount)
                sb.AppendLine($"  '{root.name}': {all.Length} obje (beklenen {root.expectedObjectCount}); ayar ya da sahne gözden geçirilmeli.");
            foreach (Transform t in all) strip.Add(t);
            objects += all.Length;
            result.Add(go);
        }

        // Kalan bileşenlerden çıkarılacak objelere referans var mı?
        int refs = 0;
        foreach (GameObject g in scene.GetRootGameObjects())
            foreach (Component c in g.GetComponentsInChildren<Component>(true))
            {
                if (c == null || strip.Contains(c.transform)) continue;
                var so = new SerializedObject(c);
                SerializedProperty it = so.GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                    Object o = it.objectReferenceValue;
                    Transform t = o is GameObject go ? go.transform : o is Component comp ? comp.transform : null;
                    if (t == null || !strip.Contains(t)) continue;
                    if (refs++ < 10) sb.AppendLine($"  referans: {c.gameObject.name}.{c.GetType().Name}.{it.propertyPath} → {t.name}");
                }
            }
        if (refs > 0) sb.AppendLine($"  kalan bileşenlerden {refs} referans çıkarılacak objelere bakıyor.");

        problems = sb.ToString();
        return problems.Length == 0 ? result : null;
    }

    [MenuItem("Temari/Build/Validate Level01 Legacy Build Strip")]
    static void ValidateMenu()
    {
        var s = AssetDatabase.LoadAssetAtPath<LegacyBuildStripSettings>(SettingsPath);
        if (s == null) { Debug.LogWarning($"{Title}: ayar bulunamadı ({SettingsPath})."); return; }
        Scene scene = SceneManager.GetSceneByPath(s.scenePath);
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning($"{Title}: önce {s.scenePath} açılmalı (salt okunur denetim)."); return; }
        List<GameObject> roots = Check(scene, s, out string problems, out int objects);
        var sb = new StringBuilder($"{Title} doğrulama ({s.scenePath}, {(s.enabled ? "açık" : "kapalı")})\n");
        if (roots != null)
        {
            foreach (GameObject r in roots) sb.AppendLine($"  build'de çıkarılacak: {r.name} ({r.GetComponentsInChildren<Transform>(true).Length} obje)");
            sb.AppendLine($"  kalan bileşenlerden referans: 0\nSONUÇ: tamam ({roots.Count} kök, {objects} obje). Kayıtlı sahne değişmez.");
        }
        else sb.Append(problems).AppendLine("SONUÇ: EKSİK — build'de hiçbir şey çıkarılmaz.");
        Debug.Log(sb.ToString());
    }
}
