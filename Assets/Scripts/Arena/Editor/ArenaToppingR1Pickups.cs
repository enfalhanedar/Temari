using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SE417 Challenge: R1 topping'lerinin malzeme verisi ve toplanabilir prefab'ları (kurulum aracı; bir kez çalışır, var olanın
/// üzerine yazmaz).
/// - Eksik Ingredient asset'lerini Data/Arena/Ingredients altında oluşturur; ToppingR1_Set'te boş eşlemeleri doldurur
///   (dolu eşleme değişmez; Avocado, Nori, Shrimp mevcut Data asset'lerini kullanır).
/// - Her R1 girdisi için Prefabs/Arena/Pickups/Pickup_R1_&lt;Key&gt;.prefab: mevcut saydam kabarcık sistemiyle aynı yapı
///   (kökte trigger SphereCollider + IngredientPickup + PickupBeacon; Visual altında M_Bubble kabarcığı ve model).
///   Model, R1 A varyantının değiştirilmemiş iç içe prefab örneğidir (kabarcığa sığacak kadar ölçeklenir ve ortalanır).
/// Toplanınca IngredientPickup → OrderManager.TryCollect → IngredientCollected yolu çalışır (ChallengeR1Toppings bunu dinler).
/// Haritaya yerleştirme, nadirlik ve puan bu aracın işi değildir.
/// </summary>
public static class ArenaToppingR1Pickups
{
    const string SetPath = "Assets/Settings/Arena/ToppingR1_Set.asset";
    const string IngredientFolder = "Assets/Data/Arena/Ingredients";
    const string PrefabFolder = "Assets/Prefabs/Arena/Pickups";
    const string BubbleSource = "Assets/Prefabs/Pickups/Pickup_Avocado.prefab";   // kabarcık mesh'i, M_Bubble ve beacon ayarları
    const string BubbleChild = "Visual/PROP_Avocado_Bubble";
    const float FillRatio = 0.78f;     // modelin en büyük boyutu / kabarcık çapı
    const float ViewTilt = -20f;       // modelin üst yüzü bakana hafif dönük

    struct NewIngredient { public string key, name; public Color color; }

    static readonly NewIngredient[] Missing =
    {
        new NewIngredient { key = "Cucumber",   name = "Cucumber",   color = new Color(0.36f, 0.62f, 0.25f) },
        new NewIngredient { key = "Ikura",      name = "Ikura",      color = new Color(0.95f, 0.33f, 0.10f) },
        new NewIngredient { key = "Kinpaku",    name = "Kinpaku",    color = new Color(0.93f, 0.75f, 0.30f) },
        new NewIngredient { key = "Maguro",     name = "Maguro",     color = new Color(0.78f, 0.12f, 0.18f) },
        new NewIngredient { key = "Narutomaki", name = "Narutomaki", color = new Color(0.98f, 0.95f, 0.92f) },
        new NewIngredient { key = "Octopus",    name = "Octopus",    color = new Color(0.80f, 0.30f, 0.30f) },
        new NewIngredient { key = "Otoro",      name = "Otoro",      color = new Color(0.92f, 0.60f, 0.62f) },
        new NewIngredient { key = "Salmon",     name = "Salmon",     color = new Color(0.98f, 0.50f, 0.30f) },
        new NewIngredient { key = "Shiso",      name = "Shiso",      color = new Color(0.30f, 0.60f, 0.25f) },
        new NewIngredient { key = "Tamago",     name = "Tamago",     color = new Color(0.98f, 0.82f, 0.30f) },
        new NewIngredient { key = "Unagi",      name = "Unagi",      color = new Color(0.50f, 0.28f, 0.12f) },
        new NewIngredient { key = "Uni",        name = "Uni",        color = new Color(0.95f, 0.62f, 0.15f) },
    };

    public static string PrefabPath(string key) => $"{PrefabFolder}/Pickup_R1_{key}.prefab";

    [MenuItem("Temari/SE417/Toppings/Setup R1 Ingredients And Pickups")]
    static void Menu() => Debug.Log(Run());

    public static string Run()
    {
        var set = AssetDatabase.LoadAssetAtPath<ToppingR1Set>(SetPath);
        if (set == null) return "R1 pickups: ToppingR1_Set yok.";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(BubbleSource);
        Transform bubbleTr = source != null ? source.transform.Find(BubbleChild) : null;
        if (bubbleTr == null) return "R1 pickups: kabarcık kaynağı yok (" + BubbleSource + ").";
        var log = new StringBuilder("R1 pickups:\n");

        // 1) Malzemeler ve eşleme
        EnsureFolder(IngredientFolder);
        bool setDirty = false;
        foreach (NewIngredient n in Missing)
        {
            ToppingR1Entry e = set.Find(n.key);
            if (e == null) { log.AppendLine($"- {n.key}: R1 girdisi yok, atlandı"); continue; }
            string path = $"{IngredientFolder}/{n.key}.asset";
            var ing = AssetDatabase.LoadAssetAtPath<Ingredient>(path);
            if (ing == null)
            {
                ing = ScriptableObject.CreateInstance<Ingredient>();
                ing.displayName = n.name;
                ing.color = n.color;
                AssetDatabase.CreateAsset(ing, path);
                log.AppendLine($"- {n.key}: Ingredient oluşturuldu");
            }
            if (e.ingredient == null) { e.ingredient = ing; setDirty = true; log.AppendLine($"- {n.key}: eşlendi"); }
            else if (e.ingredient != ing) log.AppendLine($"- {n.key}: zaten {AssetDatabase.GetAssetPath(e.ingredient)} ile eşli, değişmedi");
        }
        // Hemen diske: kaydedilmemiş değişiklik Test Runner sonrası geri alınabilir ya da build eski asset ile alınır.
        if (setDirty) { EditorUtility.SetDirty(set); AssetDatabase.SaveAssetIfDirty(set); }

        // 2) Prefab'lar
        EnsureFolder(PrefabFolder);
        var beacon = source.GetComponent<PickupBeacon>();
        var sourcePickup = source.GetComponent<IngredientPickup>();
        var sourceCollider = source.GetComponent<SphereCollider>();
        Mesh bubbleMesh = bubbleTr.GetComponent<MeshFilter>().sharedMesh;
        var bubbleRenderer = bubbleTr.GetComponent<MeshRenderer>();
        float bubbleRadius = bubbleMesh.bounds.extents.x;
        foreach (ToppingR1Entry e in set.entries)
        {
            if (e == null || e.variants == null || e.variants.Length == 0 || e.variants[0] == null) continue;
            string path = PrefabPath(e.key);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) { log.AppendLine($"- {Path.GetFileName(path)}: zaten var, dokunulmadı"); continue; }
            if (e.ingredient == null) { log.AppendLine($"- {e.key}: Ingredient yok, prefab atlandı"); continue; }
            var root = new GameObject("Pickup_R1_" + e.key);
            try
            {
                var col = root.AddComponent<SphereCollider>();
                col.radius = sourceCollider != null ? sourceCollider.radius : bubbleRadius;
                col.isTrigger = true;
                var pickup = root.AddComponent<IngredientPickup>();
                CopySerialized(sourcePickup, pickup);
                var so = new SerializedObject(pickup);
                so.FindProperty("ingredient").objectReferenceValue = e.ingredient;
                so.FindProperty("tintPlaceholder").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                if (beacon != null) CopySerialized(beacon, root.AddComponent<PickupBeacon>());

                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                var bubble = new GameObject("Bubble");
                bubble.transform.SetParent(visual, false);
                bubble.AddComponent<MeshFilter>().sharedMesh = bubbleMesh;
                var br = bubble.AddComponent<MeshRenderer>();
                br.sharedMaterials = bubbleRenderer.sharedMaterials;
                br.shadowCastingMode = bubbleRenderer.shadowCastingMode;
                br.receiveShadows = bubbleRenderer.receiveShadows;
                br.lightProbeUsage = bubbleRenderer.lightProbeUsage;
                br.reflectionProbeUsage = bubbleRenderer.reflectionProbeUsage;

                var model = new GameObject("Model").transform;
                model.SetParent(visual, false);
                model.localRotation = Quaternion.Euler(ViewTilt, 0f, 0f);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(e.variants[0]);
                inst.transform.SetParent(model, false);
                Bounds b = PrefabBounds(e.variants[0]);
                float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
                float k = size > 1e-4f ? FillRatio * 2f * bubbleRadius / size : 1f;
                inst.transform.localScale = Vector3.one * k;
                inst.transform.localPosition = -b.center * k;
                inst.transform.localRotation = Quaternion.identity;

                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.AppendLine($"- {Path.GetFileName(path)}: oluşturuldu (model {e.variants[0].name}, ölçek {k:0.000})");
            }
            finally { Object.DestroyImmediate(root); }
        }
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    static Bounds PrefabBounds(GameObject prefab)
    {
        Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;
        bool any = false;
        var b = new Bounds();
        foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Matrix4x4 m = toRoot * mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = m.MultiplyPoint3x4(c);
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    static void CopySerialized(Object from, Object to)
    {
        if (from != null && to != null) EditorUtility.CopySerialized(from, to);
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
