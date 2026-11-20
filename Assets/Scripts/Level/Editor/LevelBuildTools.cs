using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level kurulum butonlarının ortak yardımcıları: obje bulma ve kapatma, basit parçalar,
/// malzeme ve doku üretimi, doğuş noktası, kamera ve level listesi. Yalnızca Editor'de çalışır.
/// </summary>
public static class LevelBuildTools
{
    public const string TextureFolder = "Assets/Art/Textures";
    const string LevelListPath = "Assets/Data/LevelList.asset";

    // ------------------------------------------------------------------ sahne

    public static Transform FindInScene(Scene scene, string objectName)
    {
        foreach (GameObject rootObject in scene.GetRootGameObjects())
            foreach (Transform t in rootObject.GetComponentsInChildren<Transform>(true))
                if (t.name == objectName) return t;
        return null;
    }

    /// <summary>Objeyi siler gibi değil, kapatır (Ctrl+Z ile geri alınır).</summary>
    public static void Deactivate(Transform t, string undoName)
    {
        if (t == null || !t.gameObject.activeSelf) return;
        Undo.RecordObject(t.gameObject, undoName);
        t.gameObject.SetActive(false);
        Debug.Log($"'{t.name}' kapatıldı (silinmedi).", t);
    }

    /// <summary>Objenin altındaki zemine olan yüksekliği (kendi collider'ları sayılmaz).</summary>
    public static float HeightAboveGround(Transform t)
    {
        Physics.SyncTransforms();
        Vector3 origin = t.position + Vector3.up * 0.05f;
        float best = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, 50f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == t || hit.transform.IsChildOf(t)) continue;
            best = Mathf.Min(best, hit.distance);
        }
        return best == float.MaxValue ? 0.5f : Mathf.Clamp(best - 0.05f, 0f, 3f);
    }

    public static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    /// <summary>Basit şekil. withCollider = false ise yalnızca görünüştür.</summary>
    public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
                                       Material material, bool withCollider = false, Quaternion? rotation = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation ?? Quaternion.identity);
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!withCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    /// <summary>
    /// Dünya ölçüsünde dokulanan düz döşeme (üst yüz + yanlar). Tahta dokusu büyük parçalarda sünmez.
    /// Collider'lı; mesh sahneye kaydedilir.
    /// </summary>
    public static GameObject PlanarSlab(string name, Transform parent, Rect area, float top, float thickness,
                                        Material material, float tileSize = 2f)
    {
        float x0 = area.xMin, x1 = area.xMax, z0 = area.yMin, z1 = area.yMax, y0 = top - thickness, y1 = top;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            uvs.AddRange(new[] { ua / tileSize, ub / tileSize, uc / tileSize, ud / tileSize });
            triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); // a-b-c-d yukarıdan bakınca saat yönünde
        }
        Quad(new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0),
             new Vector2(x0, z0), new Vector2(x0, z1), new Vector2(x1, z1), new Vector2(x1, z0));                 // üst
        Quad(new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0),
             new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1, y0));                 // güney
        Quad(new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1),
             new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1), new Vector2(x0, y0));                 // kuzey
        Quad(new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0),
             new Vector2(z1, y0), new Vector2(z1, y1), new Vector2(z0, y1), new Vector2(z0, y0));                 // batı
        Quad(new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1),
             new Vector2(z0, y0), new Vector2(z0, y1), new Vector2(z1, y1), new Vector2(z1, y0));                 // doğu

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        go.GetComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    // ------------------------------------------------------------------ doğuş, kamera, level listesi

    /// <summary>Doğuş noktasını kurar, TemariHealth'e bağlar; kamerayı topun arkasına, verilen yöne baktırır.</summary>
    public static void SetupSpawnAndCamera(Transform root, Transform temari, float cameraYaw, string undoName)
    {
        var spawn = new GameObject("SpawnPoint").transform;
        spawn.SetParent(root, false);
        spawn.position = temari.position;

        TemariHealth health = temari.GetComponent<TemariHealth>();
        if (health != null)
        {
            var so = new SerializedObject(health);
            SerializedProperty prop = so.FindProperty("spawnPoint");
            if (prop != null) { prop.objectReferenceValue = spawn; so.ApplyModifiedProperties(); }
        }

        // TemariCamera başlangıç yönünü kameranın kendi dönüşünden alır.
        Camera cam = Camera.main;
        if (cam == null) return;
        Undo.RecordObject(cam.transform, undoName);
        Quaternion rotation = Quaternion.Euler(25f, cameraYaw, 0f);
        cam.transform.SetPositionAndRotation(temari.position - rotation * Vector3.forward * 6f + Vector3.up, rotation);
    }

    /// <summary>Açık sahne Level List'te yoksa ilk level olarak onu yazar ve GameManager'a bağlar.</summary>
    public static void SetupLevelList(Scene scene, string undoName)
    {
        var list = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
        if (list == null)
        {
            list = ScriptableObject.CreateInstance<LevelList>();
            list.scenes.Add("Level02_NarrowPaths");
            AssetDatabase.CreateAsset(list, LevelListPath);
        }
        if (!list.Contains(scene.name))
        {
            Undo.RecordObject(list, undoName);
            if (list.scenes.Count > 0 && list.scenes[0].StartsWith("Level01")) list.scenes[0] = scene.name;
            else list.scenes.Insert(0, scene.name);
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
            Debug.Log($"Level List'in ilk level'i '{scene.name}' yapıldı. Build Settings'e eklemeyi unutma.");
        }

        GameManager game = Object.FindObjectOfType<GameManager>(true);
        if (game == null) { Debug.LogWarning("GameManager bulunamadı; Level List bağlanmadı."); return; }
        var so = new SerializedObject(game);
        SerializedProperty prop = so.FindProperty("levelList");
        if (prop != null) { prop.objectReferenceValue = list; so.ApplyModifiedProperties(); }
    }

    // ------------------------------------------------------------------ malzeme ve doku

    /// <summary>URP Lit malzemesini bulur ya da oluşturur; mat (metalik değil) ayarlar.</summary>
    public static Material MakeMaterial(string folder, string name, Color color, Texture2D texture = null,
                                        float smoothness = 0.15f)
    {
        EnsureFolder(folder);
        string path = $"{folder}/M_{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
        foreach (string prop in new[] { "_BaseMap", "_MainTex" })
            if (material.HasProperty(prop)) material.SetTexture(prop, texture);
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>Kodla çizilen dokuyu PNG olarak kaydeder, tekrar eden doku olarak içe aktarır.</summary>
    public static Texture2D SaveTexture(Texture2D tex, string name)
    {
        EnsureFolder(TextureFolder);
        string path = $"{TextureFolder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    public static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    public static float Frac(float value) => value - Mathf.Floor(value);
}
