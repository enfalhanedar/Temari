using UnityEngine;

/// <summary>
/// Karakterin gövdesine çarpıp ezilmiş, yüzeye yayılmış yumuşak pirinç kütlesi (RiceCling oluşturur).
/// - Kütle, isabet noktasında gövde parçasının yüzeyini izleyen bir kubbe olarak üretilir: ortası kabarık,
///   kenarları incelip gövdeye gömülür, düzensiz ve el yapımı görünür; altı kapalıdır. Gövde yüzeyi RiceCling'den gelir.
/// - Üzerine yarı gömülü pirinç taneleri serpilir; uzaktan da pirinç olduğu seçilir.
/// - İsabet aldığı gövde parçasına bağlıdır: karakterin bükülme, zıplama ve basılma animasyonlarıyla birlikte hareket eder.
/// - Çarpınca basık ve geniş başlar, yaylanarak oturur; süresi dolunca küçülerek kaybolur.
/// Mesh çarpma anında bir kez üretilir; collider ve fizik yoktur. Taneler paylaşılan mesh ve materyal kullanır.
/// </summary>
public class RiceCluster : MonoBehaviour
{
    const int Rings = 7;
    const int Segments = 26;

    static Mesh grainMesh;
    static Material grainMaterial;
    static Material grainSource;

    RiceSettings settings;
    Transform shape;
    float age, life, vanishAge = -1f;

    public bool IsVanishing => vanishAge >= 0f;

    /// <param name="surface">Kütlenin oturacağı yüzey (canlının gövdesi ya da çarpılan collider).</param>
    /// <param name="point">Tam isabet noktası (yüzeyde).</param>
    /// <param name="normal">İsabet noktasındaki yüzey normali.</param>
    /// <param name="parent">Kütlenin bağlanacağı obje; onunla birlikte hareket eder (gövde parçası, chopstick, zemin).</param>
    public static RiceCluster Create(RiceSettings settings, IRiceSurface surface, Vector3 point, Vector3 normal,
                                     Transform parent, float size, float seconds)
    {
        var go = new GameObject("RiceMass");
        go.transform.SetPositionAndRotation(point,
            Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        if (parent != null) go.transform.SetParent(parent, true);
        var cluster = go.AddComponent<RiceCluster>();
        cluster.Build(settings, surface, size, seconds);
        return cluster;
    }

    void Build(RiceSettings s, IRiceSurface surface, float size, float seconds)
    {
        settings = s;
        life = Mathf.Max(0.2f, seconds);
        shape = new GameObject("Shape").transform;
        shape.SetParent(transform, false);

        float radius = size * 0.5f;
        float thickness = size * s.clingThickness;
        Vector3 center = transform.position;
        Quaternion frame = transform.rotation;
        Vector3 up = frame * Vector3.up;

        // Düzensiz kenar: birkaç dalga ve bir "akıntı" çıkıntısı.
        float p1 = Random.value * 6.3f, p2 = Random.value * 6.3f, p3 = Random.value * 6.3f, drip = Random.value * 6.3f;
        float EdgeRadius(float a) => radius * (1f + 0.16f * Mathf.Sin(3f * a + p1) + 0.08f * Mathf.Sin(5f * a + p2)
                                               + 0.22f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a - drip)), 12f));
        float Thick(float a) => thickness * (1f + 0.12f * Mathf.Sin(2f * a + p3));

        // Bir noktanın kütle üzerindeki yeri: teğet düzlemdeki konum gövde yüzeyine oturtulur, yüzey normali
        // boyunca kubbe profiline göre kabartılır. Gövde kütlenin altında kıvrılıp kaçıyorsa kenar orada biter.
        bool Sample(float ring, float angle, out Vector3 point, out Vector3 surfaceNormal)
        {
            float r = ring * EdgeRadius(angle);
            Vector3 tangent = frame * new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
            if (!surface.Project(center + tangent, out Vector3 onBody, out surfaceNormal) ||
                Vector3.Dot(surfaceNormal, up) < 0.2f) { point = Vector3.zero; return false; }
            // Yuvarlak, tombul bir profil; kenar gövdenin içine girer ki kütle yüzeyden kalkmış görünmesin.
            float h = Mathf.Sqrt(Mathf.Max(0f, 1f - ring * ring)) * Thick(angle);
            point = onBody + surfaceNormal * (h - size * 0.07f * ring * ring);
            return true;
        }

        // Kubbe mesh'i: merkez + halkalar. Gövdenin kaçtığı yerde önceki halkanın noktası tekrar kullanılır.
        // Son köşe: alt kapağın merkezi, gövdenin içinde. Kütle kapalı bir hacim olur, hiçbir açıdan kabuk gibi görünmez.
        var vertices = new Vector3[2 + Rings * Segments];
        if (!Sample(0f, 0f, out Vector3 top, out _)) top = center + up * thickness;
        vertices[0] = ToLocal(top);
        int bottom = vertices.Length - 1;
        vertices[bottom] = ToLocal(center - up * thickness * 0.8f);
        for (int seg = 0; seg < Segments; seg++)
        {
            float a = seg / (float)Segments * Mathf.PI * 2f;
            Vector3 last = vertices[0];
            for (int ring = 1; ring <= Rings; ring++)
            {
                int i = 1 + (ring - 1) * Segments + seg;
                vertices[i] = Sample(ring / (float)Rings, a, out Vector3 p, out _) ? ToLocal(p) : last;
                last = vertices[i];
            }
        }
        var triangles = new int[Segments * 6 + (Rings - 1) * Segments * 6];
        int t = 0;
        int outer = 1 + (Rings - 1) * Segments;
        for (int seg = 0; seg < Segments; seg++)
        {
            int next = (seg + 1) % Segments;
            triangles[t++] = 0; triangles[t++] = 1 + next; triangles[t++] = 1 + seg;
            // Alt kapak (ters yön): dış halkadan gövdenin içindeki merkeze.
            triangles[t++] = bottom; triangles[t++] = outer + seg; triangles[t++] = outer + next;
            for (int ring = 1; ring < Rings; ring++)
            {
                int a = 1 + (ring - 1) * Segments + seg, b = 1 + (ring - 1) * Segments + next;
                int c = a + Segments, d = b + Segments;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                triangles[t++] = b; triangles[t++] = d; triangles[t++] = c;
            }
        }
        var mesh = new Mesh { name = "RiceMass", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var mass = new GameObject("Mass");
        mass.transform.SetParent(shape, false);
        mass.AddComponent<MeshFilter>().sharedMesh = mesh;
        var massRenderer = mass.AddComponent<MeshRenderer>();
        massRenderer.sharedMaterial = s.riceMaterial;

        // Taneler: kütlenin üstüne yarı gömülü, yüzeye yatık, rastgele yönlü.
        Mesh grain = GrainMesh();
        Material grainMat = GrainMaterial(s.riceMaterial);
        for (int i = 0; i < s.clingGrains; i++)
        {
            float ring = Mathf.Sqrt(Random.value) * 0.88f;
            float angle = Random.value * Mathf.PI * 2f;
            if (!Sample(ring, angle, out Vector3 p, out Vector3 n)) continue;
            float length = size * Random.Range(0.1f, 0.14f);
            float width = length * Random.Range(0.48f, 0.56f);
            Vector3 along = Vector3.ProjectOnPlane(Random.onUnitSphere, n);
            if (along.sqrMagnitude < 1e-4f) along = Vector3.Cross(n, Vector3.right);
            Quaternion rot = Quaternion.LookRotation(along.normalized, n) * Quaternion.Euler(Random.Range(-20f, 20f), 0f, Random.Range(-15f, 15f));

            var g = new GameObject("Grain");
            g.transform.SetParent(shape, false);
            g.transform.localPosition = ToLocal(p - n * width * 0.25f);
            g.transform.localRotation = Quaternion.Inverse(frame) * rot;
            g.transform.localScale = new Vector3(width, width * 0.85f, length);
            g.AddComponent<MeshFilter>().sharedMesh = grain;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = grainMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        Animate();
    }

    /// <summary>Dünya noktasını kütlenin yerel uzayına çevirir (kök, kurulduğu anda dünya ölçeğinde 1'dir).</summary>
    Vector3 ToLocal(Vector3 world) => Quaternion.Inverse(transform.rotation) * (world - transform.position);

    public void Extend(float seconds)
    {
        if (!IsVanishing) life = Mathf.Max(life, age + seconds);
    }

    public void Vanish()
    {
        if (!IsVanishing) vanishAge = 0f;
    }

    void LateUpdate()
    {
        if (transform.parent == null) { Destroy(gameObject); return; }
        age += Time.deltaTime;
        if (!IsVanishing && age >= life) vanishAge = 0f;
        if (IsVanishing) vanishAge += Time.deltaTime;
        Animate();
    }

    void Animate()
    {
        // Çarpma: basık ve geniş başlar (ezilme), sönümlü bir yayla oturur.
        float k = Mathf.Clamp01(age / Mathf.Max(0.01f, settings.clingImpactSeconds));
        float spring = Mathf.Exp(-5f * k) * Mathf.Cos(k * Mathf.PI * 2.2f);
        float spread = 1f - 0.4f * spring;
        float height = 1f + 0.5f * spring;
        // Kaybolma: önce incelir, sonra küçülür.
        if (IsVanishing)
        {
            float g = Mathf.Clamp01(vanishAge / Mathf.Max(0.01f, settings.clingVanishSeconds));
            spread *= 1f - g * g;
            height *= 1f - g;
            if (g >= 1f) { Destroy(gameObject); return; }
        }
        shape.localScale = new Vector3(spread, height, spread);
    }

    /// <summary>Taneler kütleden bir ton açık: üstünde seçilsinler. Pirinç materyalinden bir kez türetilir.</summary>
    static Material GrainMaterial(Material source)
    {
        if (source == null) return null;
        if (grainMaterial != null && grainSource == source) return grainMaterial;
        grainSource = source;
        grainMaterial = new Material(source) { name = source.name + " (Grain)", enableInstancing = true };
        if (grainMaterial.HasProperty("_Color")) grainMaterial.color = Color.Lerp(source.color, Color.white, 0.45f);
        if (grainMaterial.HasProperty("_Glossiness")) grainMaterial.SetFloat("_Glossiness", 0.45f);
        return grainMaterial;
    }

    /// <summary>Bir pirinç tanesi: çapı 1 olan alçak çokgenli küre (ölçekle uzatılır). Bir kez üretilir.</summary>
    static Mesh GrainMesh()
    {
        if (grainMesh != null) return grainMesh;
        const int lon = 10, lat = 6;
        var vertices = new Vector3[(lon + 1) * (lat + 1)];
        var normals = new Vector3[vertices.Length];
        for (int y = 0; y <= lat; y++)
        {
            float theta = (float)y / lat * Mathf.PI;
            for (int x = 0; x <= lon; x++)
            {
                float phi = (float)x / lon * Mathf.PI * 2f;
                Vector3 n = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                int i = y * (lon + 1) + x;
                vertices[i] = n * 0.5f;
                normals[i] = n;
            }
        }
        var triangles = new int[lon * lat * 6];
        int t = 0;
        for (int y = 0; y < lat; y++)
            for (int x = 0; x < lon; x++)
            {
                int a = y * (lon + 1) + x, b = a + lon + 1;
                triangles[t++] = a; triangles[t++] = a + 1; triangles[t++] = b;
                triangles[t++] = a + 1; triangles[t++] = b + 1; triangles[t++] = b;
            }
        grainMesh = new Mesh { name = "RiceGrain", vertices = vertices, normals = normals, triangles = triangles };
        grainMesh.RecalculateBounds();
        return grainMesh;
    }
}
