using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SE417 R1 malzeme pickup'larını uzaktan daha kolay tanınır yapar (yalnız Prefabs/Arena/Pickups/Pickup_R1_*.prefab):
/// - Kabarcık içindeki modelin materyalleri pickup'a özel kopyalarla değiştirilir (Art/Arena/Toppings/PickupMaterials).
///   Kopyada albedo, renk ve doku aynıdır; yalnız emisyon açılır (doku ya da renk × ArenaPickupLook.emissionStrength).
///   R1 kaynak materyalleri ve Temari üstündeki topping'ler değişmez.
/// - Kabarcık (M_Bubble), şekil, saydamlık ve ışık aynı kalır; zemindeki halka PickupBeacon.showGroundRing ile kapanır.
/// Tekrar çalıştırılabilir: kopyalar kaynaktan yeniden üretilir.
/// </summary>
public static class ArenaPickupGlowTool
{
    const string SettingsPath = "Assets/Settings/Arena/ArenaPickupLook.asset";
    const string PrefabFolder = "Assets/Prefabs/Arena/Pickups";
    const string MaterialFolder = "Assets/Art/Arena/Toppings/PickupMaterials";
    const string ScoresPath = "Assets/Settings/Arena/ChallengeIngredientScores.asset";
    const string OriginalBubblePath = "Assets/Art/Materials/Blender/M_Bubble.mat";
    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");
    static readonly int MainTex = Shader.PropertyToID("_MainTex");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    [MenuItem("Temari/SE417/Toppings/Apply Pickup Glow")]
    static void Menu() => Debug.Log(Run());

    public static string Run()
    {
        var settings = AssetDatabase.LoadAssetAtPath<ArenaPickupLookSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<ArenaPickupLookSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/Art/Arena/Toppings", "PickupMaterials");

        var log = new StringBuilder("Pickup glow:\n");
        var copies = new Dictionary<Material, Material>();
        var bubbles = new Dictionary<CollectibleRarity, Material>();
        if (settings.rarityColors == null)
            settings.rarityColors = AssetDatabase.LoadAssetAtPath<ChallengeIngredientScores>(ScoresPath);
        foreach (string guid in AssetDatabase.FindAssets("Pickup_R1_ t:Prefab", new[] { PrefabFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Excluded(path, settings)) { log.AppendLine($"- {System.IO.Path.GetFileName(path)}: atlandı (hariç)"); continue; }
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int swapped = 0;
                Transform model = root.transform.Find("Visual/Model");
                if (model != null)
                    foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            Material src = Source(mats[i]);
                            if (src == null) continue;
                            mats[i] = Copy(src, settings, copies);
                            swapped++;
                        }
                        r.sharedMaterials = mats;
                    }
                string bubbleNote = Bubble(root, settings, bubbles);
                string sizeNote = FitModel(root, path, settings);
                var beacon = root.GetComponent<PickupBeacon>();
                if (beacon != null)
                {
                    var so = new SerializedObject(beacon);
                    so.FindProperty("showGroundRing").boolValue = settings.showGroundRing;
                    so.FindProperty("showLight").boolValue = settings.showGroundLight;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                var casting = settings.castShadows ? UnityEngine.Rendering.ShadowCastingMode.On
                                                   : UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = casting;
                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.AppendLine($"- {System.IO.Path.GetFileName(path)}: {swapped} materyal, kabarcık {bubbleNote}, model {sizeNote}, " +
                               $"halka {(settings.showGroundRing ? "açık" : "kapalı")}, zemin ışığı {(settings.showGroundLight ? "açık" : "kapalı")}, " +
                               $"gölge {(settings.castShadows ? "açık" : "kapalı")}");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        log.AppendLine($"{copies.Count} pickup materyali, emisyon {settings.emissionStrength:0.00}.");
        return log.ToString();
    }

    static bool Excluded(string path, ArenaPickupLookSettings s)
    {
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        if (s.excludedKeys != null)
            foreach (string k in s.excludedKeys)
                if (!string.IsNullOrEmpty(k) && name.EndsWith("_" + k)) return true;
        return false;
    }

    /// <summary>
    /// Visual/Model'i yalnız tekdüze ölçek ve X eğimiyle kabarcığa sığdırır: en uzak köşe, kabarcık merkezinden
    /// fill × yarıçap uzaklıkta olur. Model dönerken de içeride kalır. Doku ve geometri değişmez; tekrar çalıştırılabilir.
    /// </summary>
    static string FitModel(GameObject root, string path, ArenaPickupLookSettings s)
    {
        Transform model = root.transform.Find("Visual/Model");
        Transform bubbleT = root.transform.Find("Visual/Bubble");
        var bubble = bubbleT != null ? bubbleT.GetComponent<Renderer>() : null;
        if (model == null || bubble == null) return "yok";
        float fill = s.modelFill, tilt = -20f;
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        if (s.modelOverrides != null)
            foreach (var o in s.modelOverrides)
                if (o != null && !string.IsNullOrEmpty(o.key) && name.EndsWith("_" + o.key)) { fill = o.fill; tilt = o.tiltX; }
        Vector3 e = model.localEulerAngles;
        model.localRotation = Quaternion.Euler(tilt, e.y, e.z);
        float before = model.localScale.x;
        for (int it = 0; it < 4; it++)                               // pivot merkezde değilse birkaç adımda yakınsar
        {
            Vector3 c = bubble.bounds.center;
            float radius = bubble.bounds.extents.x, maxR = 0f;
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                    maxR = Mathf.Max(maxR, Vector3.Distance(mf.transform.TransformPoint(v), c));
            }
            if (maxR <= 0f) return "mesh yok";
            model.localScale *= fill * radius / maxR;
        }
        return $"×{model.localScale.x / Mathf.Max(0.0001f, before):0.00} (ölçek {model.localScale.x:0.000}, eğim {tilt:0})";
    }

    /// <summary>Doygunluğu artırılmış kenar rengi; HUD'daki nadirlik rengi değişmez.</summary>
    static Color RimColor(Color c, ArenaPickupLookSettings s)
    {
        Color.RGBToHSV(c, out float h, out float sat, out float v);
        sat = Mathf.Clamp(sat * s.rimSaturationBoost, s.rimSaturationMin, s.rimSaturationMax);
        return Color.HSVToRGB(h, sat, v);
    }

    /// <summary>Kabarcığa malzemenin nadirlik renginde Temari/PickupBubble materyali atar (kapalıysa M_Bubble'a döner).</summary>
    static string Bubble(GameObject root, ArenaPickupLookSettings s, Dictionary<CollectibleRarity, Material> bubbles)
    {
        Transform t = root.transform.Find("Visual/Bubble");
        var r = t != null ? t.GetComponent<Renderer>() : null;
        if (r == null) return "yok";
        if (!s.tintBubbles)
        {
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(OriginalBubblePath);
            return "M_Bubble";
        }
        var pickup = root.GetComponent<IngredientPickup>();
        Ingredient ing = pickup != null ? pickup.Ingredient : null;
        if (ing == null || s.rarityColors == null || !s.rarityColors.TryGet(ing, out CollectibleRarity rarity, out int _))
            return "nadirlik yok (değişmedi)";
        if (!bubbles.TryGetValue(rarity, out Material mat))
        {
            string path = $"{MaterialFolder}/M_PickupBubble_{rarity}.mat";
            mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Temari/PickupBubble");
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;
            Color c = Color.white;
            foreach (var rs in s.rarityColors.rarityScores)
                if (rs != null && rs.rarity == rarity) { c = rs.color; break; }
            c = RimColor(c, s);
            Color inner = Color.Lerp(Color.white, c, s.interiorTint); inner.a = s.interiorAlpha;
            mat.SetColor("_Color", inner);
            mat.SetColor("_RimColor", new Color(c.r, c.g, c.b, 1f));
            mat.SetFloat("_RimPower", s.rimPower);
            mat.SetFloat("_RimAlpha", s.rimAlpha);
            mat.SetFloat("_RimEmission", s.rimEmission);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            bubbles[rarity] = mat;
        }
        r.sharedMaterial = mat;
        return rarity.ToString();
    }

    /// <summary>Daha önce üretilmiş bir kopyaysa kaynağını bulur (adı "&lt;kaynak&gt;_Pickup").</summary>
    static Material Source(Material m)
    {
        if (m == null) return null;
        string p = AssetDatabase.GetAssetPath(m);
        if (!p.StartsWith(MaterialFolder)) return m;
        string srcName = m.name.EndsWith("_Pickup") ? m.name.Substring(0, m.name.Length - 7) : m.name;
        foreach (string g in AssetDatabase.FindAssets(srcName + " t:Material", new[] { "Assets/Art/Arena/Toppings/R1" }))
        {
            var cand = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
            if (cand != null && cand.name == srcName) return cand;
        }
        return m;
    }

    static Material Copy(Material src, ArenaPickupLookSettings s, Dictionary<Material, Material> copies)
    {
        if (copies.TryGetValue(src, out Material done)) return done;
        string path = $"{MaterialFolder}/{src.name}_Pickup.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(src); AssetDatabase.CreateAsset(mat, path); }
        else { mat.shader = src.shader; mat.CopyPropertiesFromMaterial(src); }
        mat.name = src.name + "_Pickup";
        if (mat.HasProperty(EmissionColor))
        {
            Texture tex = mat.HasProperty(MainTex) ? mat.GetTexture(MainTex) : null;
            Color baseColor = mat.HasProperty(ColorId) ? mat.GetColor(ColorId) : Color.white;
            mat.EnableKeyword("_EMISSION");
            if (tex != null)
            {
                mat.SetTexture(EmissionMap, tex);
                mat.SetTextureScale(EmissionMap, mat.GetTextureScale(MainTex));
                mat.SetTextureOffset(EmissionMap, mat.GetTextureOffset(MainTex));
                mat.SetColor(EmissionColor, new Color(baseColor.r, baseColor.g, baseColor.b) * s.emissionStrength);
            }
            else
            {
                mat.SetTexture(EmissionMap, null);
                mat.SetColor(EmissionColor, new Color(baseColor.r, baseColor.g, baseColor.b) * s.emissionStrength);
            }
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        SoftCartoonSetupTool.Convert(mat);
        EditorUtility.SetDirty(mat);
        copies[src] = mat;
        return mat;
    }
}
