using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// P2: listedeki sahnelerde (MainMenu, Level02) hareketsiz harita geometrisini yalnız player build'inde, sahnenin
/// build kopyasında StaticBatchingUtility ile birleştirir (static batching). Kayıtlı sahne, statik bayraklar, editör, Play Mode,
/// Build Level, collider'lar, materyaller ve ışık değişmez. Global render ayarına dokunulmaz.
/// Bir renderer yalnız şu koşullarda aday olur: aktif ve açık; kendisinde ve üstlerinde Rigidbody, Animator, Animation,
/// ParticleSystem, Cloth ya da (pasif olanlar dışında) proje bileşeni yok; sahnedeki hiçbir proje bileşeni ona ya da
/// üstlerine referans vermiyor; adı dışlama listesinde değil; materyalleri eksiksiz, opak ve dışlanan shader'larda değil.
/// Aday sayısı ayardakiyle aynı değilse o sahnede hiçbir şey birleştirilmez (uyarı yazılır, build eski davranışla sürer).
/// Ayar: Assets/Settings/AdventureStaticBatching.asset. Doğrulama: Temari > Build > Validate Static Batching Build Step.
/// </summary>
public class StaticBatchBuildStep : IProcessSceneWithReport
{
    public const string SettingsPath = "Assets/Settings/AdventureStaticBatching.asset";
    const string Title = "Static Batch Build Step";

    public int callbackOrder => 10;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (!BuildPipeline.isBuildingPlayer) return;
        var s = AssetDatabase.LoadAssetAtPath<StaticBatchBuildSettings>(SettingsPath);
        if (s == null || !s.enabled) return;
        foreach (StaticBatchBuildSettings.SceneRoot entry in s.scenes)
        {
            if (entry == null || entry.scenePath != scene.path) continue;
            List<GameObject> targets = Collect(scene, entry, s, out string problems);
            if (targets == null)
            {
                Debug.LogWarning($"{Title}: {scene.path} içinde hiçbir şey birleştirilmedi (build eski davranışla sürüyor).\n{problems}");
                continue;
            }
            // Unity, bu aşamada yazılan BatchingStatic bayrağını build'de uygulamıyor (2022.3.49f1'de ölçüldü: 0 renderer
            // batch'lendi). Bu yüzden aynı doğrulanmış liste build kopyasında doğrudan birleştirilir; sonuç Unity'nin
            // static batching'iyle aynıdır (birleşik mesh sahneye yazılır, renderer'lar alt aralıklarını çizer).
            GameObject root = targets[0].transform.root.gameObject;
            StaticBatchingUtility.Combine(targets.ToArray(), root);
            int batched = 0;
            foreach (GameObject go in targets) if (go.GetComponent<MeshRenderer>().isPartOfStaticBatch) batched++;
            Debug.Log($"{Title}: {scene.path} › {entry.rootName}: {targets.Count} adaydan {batched} renderer build kopyasında static batch'e alındı.");
        }
    }

    /// <summary>Birleştirilecek objeler; bir koşul tutmazsa null ve nedenleri.</summary>
    public static List<GameObject> Collect(Scene scene, StaticBatchBuildSettings.SceneRoot entry, StaticBatchBuildSettings s, out string problems)
    {
        var sb = new StringBuilder();
        var roots = new List<GameObject>();
        foreach (GameObject g in scene.GetRootGameObjects()) if (g.name == entry.rootName) roots.Add(g);
        if (roots.Count != 1) { problems = $"  '{entry.rootName}': sahnenin kökünde {roots.Count} adet (1 bekleniyor).\n"; return null; }
        GameObject root = roots[0];
        if (!root.activeSelf) { problems = $"  '{entry.rootName}': kapalı.\n"; return null; }

        var passive = new HashSet<string>(s.passiveComponents);
        var names = new HashSet<string>(s.excludedObjectNames);

        // Sahnedeki proje bileşenlerinin referans verdiği objeler (hareket ettirilen, gizlenen ya da okunan görseller).
        var referenced = new HashSet<Transform>();
        foreach (GameObject g in scene.GetRootGameObjects())
            foreach (MonoBehaviour c in g.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c == null || IsUnityType(c) || passive.Contains(c.GetType().Name)) continue;
                SerializedProperty it = new SerializedObject(c).GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                    Object o = it.objectReferenceValue;
                    Transform t = o is GameObject go ? go.transform : o is Component comp ? comp.transform : null;
                    if (t != null && t.gameObject.scene == scene && t != c.transform) referenced.Add(t);
                }
            }

        var result = new List<GameObject>();
        foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(false))
            if (IsCandidate(mr, s, passive, names, referenced)) result.Add(mr.gameObject);

        if (entry.expectedRendererCount <= 0)
            sb.AppendLine($"  '{entry.rootName}': beklenen renderer sayısı ayarlanmamış (birebir doğrulama zorunlu).");
        else if (result.Count != entry.expectedRendererCount)
            sb.AppendLine($"  '{entry.rootName}': {result.Count} aday (beklenen {entry.expectedRendererCount}); sahnede hareketli, etkileşimli ya da yeni bir obje olabilir. Validate çalıştırılıp ayar gözden geçirilmeli.");
        if (result.Count == 0) sb.AppendLine($"  '{entry.rootName}': aday yok.");
        problems = sb.ToString();
        return problems.Length == 0 ? result : null;
    }

    static bool IsCandidate(MeshRenderer mr, StaticBatchBuildSettings s, HashSet<string> passive, HashSet<string> names, HashSet<Transform> referenced)
    {
        if (!mr.enabled || !mr.gameObject.activeInHierarchy) return false;
        MeshFilter mf = mr.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return false;
        for (Transform t = mr.transform; t != null; t = t.parent)
        {
            if (referenced.Contains(t) || names.Contains(t.name)) return false;
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c == null) return false;   // eksik script: güvenli tarafta kal
                if (c is Rigidbody || c is Animator || c is Animation || c is ParticleSystem || c is Cloth || c is SkinnedMeshRenderer) return false;
                if (c is MonoBehaviour && !IsUnityType(c) && !passive.Contains(c.GetType().Name)) return false;
            }
        }
        foreach (Material m in mr.sharedMaterials)
        {
            if (m == null || m.shader == null || m.renderQueue > 2500) return false;
            foreach (string prefix in s.excludedShaderPrefixes)
                if (!string.IsNullOrEmpty(prefix) && m.shader.name.StartsWith(prefix)) return false;
        }
        return true;
    }

    static bool IsUnityType(Component c)
    {
        string ns = c.GetType().Namespace;
        return ns != null && (ns.StartsWith("UnityEngine") || ns.StartsWith("TMPro"));
    }

    [MenuItem("Temari/Build/Validate Static Batching Build Step")]
    static void ValidateMenu()
    {
        var s = AssetDatabase.LoadAssetAtPath<StaticBatchBuildSettings>(SettingsPath);
        if (s == null) { Debug.LogWarning($"{Title}: ayar bulunamadı ({SettingsPath})."); return; }
        var sb = new StringBuilder($"{Title} doğrulama ({(s.enabled ? "açık" : "kapalı")}; salt okunur, sahneler kaydedilmez)\n");
        bool ok = true;
        string active = SceneManager.GetActiveScene().path;
        if (SceneManager.GetActiveScene().isDirty) { Debug.LogWarning($"{Title}: açık sahnede kaydedilmemiş değişiklik var; önce kaydedin ya da geri alın."); return; }
        foreach (StaticBatchBuildSettings.SceneRoot entry in s.scenes)
        {
            Scene scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(entry.scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            List<GameObject> targets = Collect(scene, entry, s, out string problems);
            if (targets != null) sb.AppendLine($"  {entry.scenePath} › {entry.rootName}: {targets.Count} renderer (beklenen {entry.expectedRendererCount}) — tamam");
            else { ok = false; sb.AppendLine($"  {entry.scenePath}: EKSİK\n{problems}"); }
        }
        if (!string.IsNullOrEmpty(active)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
        sb.AppendLine(ok ? "SONUÇ: tamam." : "SONUÇ: EKSİK — eksik sahnelerde build'de birleştirme yapılmaz.");
        Debug.Log(sb.ToString());
    }
}
