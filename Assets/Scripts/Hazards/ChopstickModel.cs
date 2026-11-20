using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dönen chopstick engelinin görsel modeli ve collider'ları (prosedürel mesh).
/// Yan yana yatan bir çift yemek çubuğu: yuvarlak uçlu kalın tutma kısmı, kumaş sargı ve
/// iki yanında ince şeritler, ucuna doğru incelen gövde.
/// - Inspector'daki ayarlar değişince model anında yeniden üretilir.
/// - Her çubuğun collider'ı kendi şeklinden üretilen konveks bir mesh'tir; model ile birebir örtüşür.
/// - Mesh'ler sahneye ya da prefab'a kaydedilmez; her açılışta yeniden üretilir.
/// Dönme ve savurma SpinningChopsticks'tedir. Prefab: Temari > Create Chopstick Prefab.
/// Malzeme sırası: 0 ahşap, 1 kumaş, 2 şerit, 3 taban ahşabı.
/// Collider sırası: önce çubuklar, sonra taban (prefab'da 3 MeshCollider bulunur).
/// </summary>
public enum ArmLayout { Pair, Single, Cross }

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ChopstickModel : MonoBehaviour
{
    [Header("Boyut")]
    [Tooltip("Bir çubuğun uzunluğu (m). Top çapı 1 m'dir.")]
    [Min(1f)] public float length = 5f;
    [Tooltip("Tutma kısmının yarıçapı (m).")]
    [Min(0.02f)] public float handleRadius = 0.17f;
    [Tooltip("Ucun yarıçapı (m). Çok ince olursa hızlı dönen çubuk topu kaçırabilir.")]
    [Min(0.02f)] public float tipRadius = 0.08f;
    [Tooltip("Pair: yan yana bir çift. Single: tek çubuk (pivot 0.1 civarıyla ucundan döner). Cross: çapraz iki çubuk.")]
    public ArmLayout arms = ArmLayout.Pair;
    [Tooltip("Tutma uçlarında iki çubuk arasındaki boşluk (m).")]
    [Min(0f)] public float handleGap = 0.12f;
    [Tooltip("Uçlarda iki çubuk arasındaki boşluk (m).")]
    [Min(0f)] public float tipGap = 0.03f;

    [Header("Yerleşim")]
    [Tooltip("Dönme ekseninin çubuk boyunca yeri: 0 = tutma ucu, 0.5 = orta, 1 = sivri uç.")]
    [Range(0f, 1f)] public float pivot = 0.5f;
    [Tooltip("Çubuğun objenin tabanından yüksekliği (m). Topun merkezine denk gelmesi için 0.5.")]
    public float height = 0.5f;

    [Header("Dönme tabanı")]
    [Tooltip("Dönme ekseninde ahşap silindir taban.")]
    public bool hub = true;
    [Tooltip("Tabanın yarıçapı (m).")]
    [Min(0.1f)] public float hubRadius = 0.45f;
    [Tooltip("Tabanın yüksekliği (m). Çubuğun üstüne çıkarsa çubukların kesiştiği yeri örter.")]
    [Min(0.1f)] public float hubHeight = 0.8f;

    [Header("Kumaş sargı")]
    [Tooltip("Kumaşın başladığı ve bittiği yer (çubuk boyunun oranı, tutma ucundan).")]
    [Range(0f, 1f)] public float fabricStart = 0.08f;
    [Range(0f, 1f)] public float fabricEnd = 0.32f;
    [Tooltip("Kumaşın ahşaptan kalınlığı (oran).")]
    [Range(0f, 0.3f)] public float fabricThickness = 0.07f;
    [Tooltip("Bir sargı turunun çubuk boyunca uzunluğu (m).")]
    [Min(0.02f)] public float wrapPitch = 0.24f;
    [Tooltip("Sargı çizgilerinin kabarıklığı (oran).")]
    [Range(0f, 0.1f)] public float wrapBulge = 0.035f;
    [Tooltip("Kenar şeritlerinin genişliği (m).")]
    [Min(0.005f)] public float trimWidth = 0.05f;

    [Header("Çözünürlük")]
    [Range(8, 48)] public int sides = 24;

    Mesh visualMesh;
    readonly List<Mesh> colliderMeshes = new List<Mesh>();

    /// <summary>Kesitte bir halka: çubuk boyundaki yeri, yarıçapı, malzemesi ve kumaş sargısı olup olmadığı.</summary>
    struct Ring
    {
        public float s, r; public int submesh; public float wrap; // wrap: sargı kabarıklığının payı (0-1)
        public Ring(float s, float r, int submesh, float wrap = 0f)
        { this.s = s; this.r = r; this.submesh = submesh; this.wrap = wrap; }
    }

    void OnEnable() => Rebuild();

#if UNITY_EDITOR
    void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && isActiveAndEnabled) Rebuild();
        };
    }
#endif

    void OnDestroy()
    {
        Release(visualMesh);
        foreach (Mesh m in colliderMeshes) Release(m);
    }

    /// <summary>Modeli ve collider'ları ayarlardan yeniden üretir.</summary>
    public void Rebuild()
    {
        int stickCount = arms == ArmLayout.Single ? 1 : 2;

        // ---- Görsel mesh ----
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        List<List<Ring>> profile = Profile();
        for (int stick = 0; stick < stickCount; stick++)
            foreach (List<Ring> strip in profile)
                AddLathe(strip, stick, sides, vertices, normals, uvs, triangles[strip[0].submesh]);
        if (hub) AddHub(vertices, normals, uvs, triangles, sides);

        if (visualMesh == null) visualMesh = new Mesh { name = "Chopsticks", hideFlags = HideFlags.DontSave };
        visualMesh.Clear();
        visualMesh.SetVertices(vertices);
        visualMesh.SetNormals(normals);
        visualMesh.SetUVs(0, uvs);
        visualMesh.subMeshCount = 4;
        for (int i = 0; i < 4; i++) visualMesh.SetTriangles(triangles[i], i);
        visualMesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = visualMesh;

        // ---- Collider'lar: her çubuğa ve tabana birer konveks mesh ----
        int needed = stickCount + (hub ? 1 : 0);
        MeshCollider[] colliders = GetComponents<MeshCollider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (i >= needed) { colliders[i].sharedMesh = null; colliders[i].enabled = false; continue; }
            while (colliderMeshes.Count <= i) colliderMeshes.Add(new Mesh { name = "Chopstick Collider", hideFlags = HideFlags.DontSave });
            if (i < stickCount) BuildColliderMesh(colliderMeshes[i], i);
            else BuildHubColliderMesh(colliderMeshes[i]);
            colliders[i].convex = true;
            colliders[i].enabled = true;
            colliders[i].sharedMesh = null; // yeniden pişirmeyi zorla
            colliders[i].sharedMesh = colliderMeshes[i];
        }
        if (colliders.Length < needed)
            Debug.LogWarning($"ChopstickModel: {needed} MeshCollider gerekli (çubuklar + taban), {colliders.Length} var. " +
                             "Temari > Create Chopstick Prefab ile prefab'ı güncelle.", this);
    }

    // ------------------------------------------------------------------ dönme tabanı

    /// <summary>Dönme ekseninde silindir taban: ahşap gövde, ince şerit ve kumaş kaplı yuvarlatılmış üst.</summary>
    void AddHub(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int>[] triangles, int sideCount)
    {
        float R = hubRadius, top = hubHeight;
        // Kesit (yarıçap, yükseklik, malzeme): alttan yukarı, sonra üstte merkeze
        var strips = new List<(Vector2 p, int sub)[]>
        {
            new[] { (new Vector2(R, 0f), 3), (new Vector2(R, top - 0.14f), 3) },
            new[] { (new Vector2(R, top - 0.14f), 2), (new Vector2(R * 1.04f, top - 0.11f), 2),
                    (new Vector2(R * 1.04f, top - 0.07f), 2), (new Vector2(R, top - 0.04f), 2) },
            new[] { (new Vector2(R, top - 0.04f), 1), (new Vector2(R * 0.93f, top), 1), (new Vector2(0f, top), 1) },
        };
        foreach (var strip in strips)
        {
            int start = vertices.Count, cols = sideCount + 1;
            for (int i = 0; i < strip.Length; i++)
            {
                Vector2 prev = strip[Mathf.Max(0, i - 1)].p, next = strip[Mathf.Min(strip.Length - 1, i + 1)].p;
                Vector2 tangent = (next - prev).normalized;
                Vector2 n2 = new Vector2(tangent.y, -tangent.x); // kesitte dışa/yukarı bakan yön
                for (int j = 0; j <= sideCount; j++)
                {
                    float a = 2f * Mathf.PI * j / sideCount;
                    Vector3 radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    vertices.Add(radial * strip[i].p.x + Vector3.up * strip[i].p.y);
                    normals.Add((radial * n2.x + Vector3.up * n2.y).normalized);
                    uvs.Add(strip[i].sub == 1 ? new Vector2(radial.x, radial.z) * strip[i].p.x * 2f
                                              : new Vector2(a * R, strip[i].p.y));
                }
            }
            List<int> tris = triangles[strip[0].sub];
            for (int i = 0; i < strip.Length - 1; i++)
                for (int j = 0; j < sideCount; j++)
                {
                    int a = start + i * cols + j, b = a + cols;
                    // Kesit yukarı/içe, açı saat yönünün tersine ilerler: bu sıra yüzeyi dışa çevirir.
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
        }
    }

    void BuildHubColliderMesh(Mesh mesh)
    {
        var vertices = new List<Vector3>();
        for (int j = 0; j < 12; j++)
        {
            float a = 2f * Mathf.PI * j / 12;
            Vector3 radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * hubRadius;
            vertices.Add(radial);
            vertices.Add(radial + Vector3.up * hubHeight);
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        // Konveks collider yalnızca noktalardan zarf oluşturur; yine de geçerli bir mesh için üçgen ekle.
        var tris = new List<int>();
        for (int j = 0; j < 12; j++)
        {
            int a = j * 2, b = ((j + 1) % 12) * 2;
            tris.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
        }
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }

    // ------------------------------------------------------------------ şekil

    /// <summary>Tutma ucundan sivri uca halkalar. Malzeme değişen yerde yeni şerit başlar.</summary>
    List<List<Ring>> Profile()
    {
        float L = length;
        float R = handleRadius;
        float fabricR = R * (1f + fabricThickness);
        float trimR = R * (1f + fabricThickness * 1.6f);
        float f0 = Mathf.Clamp(fabricStart * L, R, L * 0.9f);
        float f1 = Mathf.Clamp(fabricEnd * L, f0 + 2f * trimWidth + 0.05f, L * 0.95f);
        float bodyEnd = L - tipRadius;

        var strips = new List<List<Ring>>();

        // Tutma ucu: yuvarlatılmış kapak ve kumaşa kadar ahşap
        var head = new List<Ring>();
        const int capSteps = 6;
        for (int i = 0; i <= capSteps; i++)
        {
            float a = 0.5f * Mathf.PI * i / capSteps;
            head.Add(new Ring(R * 0.8f * (1f - Mathf.Cos(a)), R * Mathf.Sin(a), 0));
        }
        head.Add(new Ring(f0 - trimWidth, R, 0));
        strips.Add(head);

        strips.Add(TrimBand(f0 - trimWidth, f0, R, trimR, fabricR));

        // Kumaş sargı: sarmal kabarıklıklar AddLathe'de eklenir
        var fabric = new List<Ring>();
        int fabricSteps = Mathf.Max(8, Mathf.CeilToInt((f1 - f0) / (wrapPitch / 6f)));
        for (int i = 0; i <= fabricSteps; i++)
        {
            float t = (float)i / fabricSteps;
            // Kabarıklık şeritlere yaklaşınca söner; birleşim yerinde aralık kalmaz.
            float fade = Mathf.Clamp01(Mathf.Min(t, 1f - t) / 0.08f);
            fabric.Add(new Ring(Mathf.Lerp(f0, f1, t), fabricR, 1, fade));
        }
        strips.Add(fabric);

        strips.Add(TrimBand(f1, f1 + trimWidth, fabricR, trimR, R));

        // Gövde: ucuna doğru yumuşakça incelir, yuvarlak uçla biter
        var body = new List<Ring> { new Ring(f1 + trimWidth, R, 0) };
        const int bodySteps = 16;
        for (int i = 1; i <= bodySteps; i++)
        {
            float t = (float)i / bodySteps;
            // Doğrusala yakın, iki ucu hafif yumuşatılmış incelme
            float r = Mathf.Lerp(R, tipRadius, Mathf.SmoothStep(0f, 1f, t) * 0.35f + t * 0.65f);
            body.Add(new Ring(Mathf.Lerp(f1 + trimWidth, bodyEnd, t), r, 0));
        }
        for (int i = 1; i <= capSteps; i++)
        {
            float a = 0.5f * Mathf.PI * i / capSteps;
            body.Add(new Ring(bodyEnd + tipRadius * Mathf.Sin(a), tipRadius * Mathf.Cos(a), 0));
        }
        strips.Add(body);
        return strips;
    }

    /// <summary>Kumaşın kenarındaki ince şerit: iki yanı yuvarlatılmış kabarık halka.</summary>
    static List<Ring> TrimBand(float s0, float s1, float rIn, float rTrim, float rOut)
    {
        float w = s1 - s0;
        return new List<Ring>
        {
            new Ring(s0, rIn, 2),
            new Ring(s0 + w * 0.15f, rTrim * 0.985f, 2),
            new Ring(s0 + w * 0.5f, rTrim, 2),
            new Ring(s1 - w * 0.15f, rTrim * 0.985f, 2),
            new Ring(s1, rOut, 2),
        };
    }

    /// <summary>Çubuğun s noktasındaki eksen merkezi (objenin yerel uzayında) ve çubuk yönü.</summary>
    void StickAxis(int stick, float s, out Vector3 center, out Vector3 along, out Vector3 side)
    {
        along = Vector3.right;               // çubuklar yerel +X boyunca uzanır
        side = Vector3.forward;
        float t = s / length;
        float sign = arms != ArmLayout.Pair ? 0f : (stick == 0 ? 1f : -1f);
        // Çift çubuk: tutma uçları biraz ayrık, uçlar birbirine yakın (hafif V)
        float offset = Mathf.Lerp(handleGap * 0.5f + handleRadius, tipGap * 0.5f + tipRadius, t) * sign;
        center = along * (s - pivot * length) + side * offset + Vector3.up * height;
        // V açısı yüzünden çubuk hafifçe içe döner
        float slope = (tipGap * 0.5f + tipRadius - handleGap * 0.5f - handleRadius) / length * sign;
        along = (Vector3.right + side * slope).normalized;
        side = Vector3.Cross(Vector3.up, along).normalized * -1f;

        // Çapraz: ikinci çubuk dönme ekseni etrafında 90° döndürülür (X biçimi)
        if (arms == ArmLayout.Cross && stick == 1)
        {
            Quaternion turn = Quaternion.Euler(0f, 90f, 0f);
            center = turn * center;
            along = turn * along;
            side = turn * side;
        }
    }

    /// <summary>Halkaları çubuk ekseni etrafında döndürüp yüzey yapar.</summary>
    void AddLathe(List<Ring> rings, int stick, int sideCount, List<Vector3> vertices, List<Vector3> normals,
                  List<Vector2> uvs, List<int> triangles)
    {
        int start = vertices.Count;
        int cols = sideCount + 1;
        float vOffset = stick * 0.37f; // ikinci çubuğun damarları farklı görünsün

        for (int i = 0; i < rings.Count; i++)
        {
            Ring ring = rings[i];
            StickAxis(stick, ring.s, out Vector3 center, out Vector3 along, out Vector3 side);
            Vector3 up = Vector3.Cross(along, side).normalized;
            if (Vector3.Dot(up, Vector3.up) < 0f) up = -up;

            // Yüzey eğimi: yarıçap değişimi normali eksen yönüne yatırır
            float dr = 0f;
            if (rings.Count > 1)
            {
                Ring a = rings[Mathf.Max(0, i - 1)], b = rings[Mathf.Min(rings.Count - 1, i + 1)];
                float ds = b.s - a.s;
                dr = ds > 0.0001f ? (b.r - a.r) / ds : (b.r < a.r ? 1e4f : -1e4f);
            }

            for (int j = 0; j <= sideCount; j++)
            {
                float angle = 2f * Mathf.PI * j / sideCount;
                Vector3 radial = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                float r = ring.r;
                if (ring.wrap > 0f)
                {
                    // Sarmal sargı çizgileri: her turda bir kabarıklık, aralarda ince oluk
                    float phase = ring.s / wrapPitch + (float)j / sideCount;
                    float wave = Mathf.Sin(Mathf.PI * (phase - Mathf.Floor(phase)));
                    r *= 1f + wrapBulge * ring.wrap * (Mathf.Sqrt(wave) - 0.7f);
                }
                vertices.Add(center + radial * r);
                normals.Add((radial - along * dr).normalized);
                // Kumaşta kaydırma yok: desen sarmal kabarıklıkla hizalı kalsın.
                uvs.Add(new Vector2(ring.s, (float)j / sideCount + (ring.submesh == 0 ? vOffset : 0f)));
            }
        }

        // Satırlar çubuk boyunca, sütunlar çevresinde ilerler: yüzey dışa bakar.
        for (int i = 0; i < rings.Count - 1; i++)
        {
            for (int j = 0; j < sideCount; j++)
            {
                int a = start + i * cols + j;
                int b = a + cols;
                triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
            }
        }
    }

    /// <summary>Bir çubuğun kaba, konveks collider mesh'i: 8 kenarlı, birkaç halkalı.</summary>
    void BuildColliderMesh(Mesh mesh, int stick)
    {
        float trimR = handleRadius * (1f + fabricThickness * 1.6f);
        float f1 = Mathf.Clamp(fabricEnd * length, 0f, length * 0.95f);
        var rings = new List<Ring>
        {
            new Ring(0f, handleRadius * 0.6f, 0),
            new Ring(handleRadius * 0.8f, trimR, 0),
            new Ring(f1 + trimWidth, trimR, 0),
            new Ring(length - tipRadius, tipRadius, 0),
            new Ring(length, tipRadius * 0.6f, 0),
        };
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        AddLathe(rings, stick, 8, vertices, normals, uvs, triangles);
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }

    static void Release(Mesh mesh)
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
    }
}
