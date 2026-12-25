using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pirinç topağı bu karaktere çarpınca, tam isabet noktasında gövdeye ezilip yayılan bir pirinç kütlesi oluşturur
/// (RiceCluster). Nokta, topağın uçuş yönünde gövdeye ilk değdiği yerdir; kütle o gövde parçasına bağlanır ve
/// karakterin animasyonuyla (bükülme, zıplama, basılma) birlikte hareket eder.
/// Gövde yüzeyi, modelin köşe noktalarından (Read/Write açık modeller) ya da okunamayan modellerde parçanın
/// sınır elipsoidinden üretilen bir nokta bulutuyla temsil edilir; çarpma anında bir kez hesaplanır.
/// Karakter prefab'ının köküne eklenir (Temari > Setup Rice Throw).
/// </summary>
public class RiceCling : MonoBehaviour
{
    [Tooltip("Kütlelerin tutunacağı model (görsel kök). Boşsa bu obje.")]
    [SerializeField] Transform surfaceRoot;
    [Tooltip("Kütle konmayacak parçalar ve altları. Boş bırakılırsa her gövde parçasına konabilir.")]
    [SerializeField] Transform[] excludedParts = new Transform[0];
    [Tooltip("Aynı anda en fazla kütle; fazlası en eskisinden başlayarak küçülüp kaybolur.")]
    [Min(1)] [SerializeField] int maxClusters = 3;
    [Tooltip("Kütle boyutu çarpanı (temel boyut RiceSettings'teki clingSize).")]
    [Min(0.1f)] [SerializeField] float sizeMultiplier = 1f;
    [Tooltip("Hacmi en büyük parçanın bu oranından küçük parçalar (bacak, anten, göz gibi ayrıntılar) yok sayılır.")]
    [Range(0f, 1f)] [SerializeField] float minPartVolume = 0.15f;
    [Tooltip("Büyütülmüş kopyalar için (ör. arenadaki ×1.5 karides): model isabet trigger'ından büyük ve kaymışsa kütle " +
             "gövdenin görünen yüzüne oturur. İsabet araması model ile trigger merkezi arasındaki farkla kaydırılır, " +
             "tolerans parça ölçeğiyle büyür; ışında yüzey yoksa atışa bakan en yakın nokta seçilir. Kapalıyken eski davranış.")]
    [SerializeField] bool fitEnlargedModel;

    const int MaxPointsPerMesh = 1500;
    const int EllipsoidPoints = 320;
    static readonly Dictionary<Mesh, (Vector3[] points, Vector3[] normals)> cloudCache =
        new Dictionary<Mesh, (Vector3[], Vector3[])>();

    readonly List<RiceCluster> clusters = new List<RiceCluster>();
    readonly List<MeshFilter> parts = new List<MeshFilter>();
    MeshFilter mainPart;

    void Awake()
    {
        if (surfaceRoot == null) surfaceRoot = transform;
        CollectParts();
    }

    void CollectParts()
    {
        float largest = 0f;
        var candidates = new List<(MeshFilter filter, float volume)>();
        foreach (MeshFilter mf in surfaceRoot.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null || IsExcluded(mf.transform)) continue;
            Vector3 size = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
            float volume = Mathf.Abs(size.x * size.y * size.z);
            candidates.Add((mf, volume));
            largest = Mathf.Max(largest, volume);
        }
        foreach (var c in candidates)
            if (c.volume >= largest * minPartVolume) parts.Add(c.filter);
        foreach (var c in candidates)
            if (c.volume >= largest && largest > 0f) mainPart = c.filter;
        if (parts.Count == 0) Debug.LogWarning("RiceCling: kütlenin tutunacağı bir gövde parçası bulunamadı.", this);
    }

    bool IsExcluded(Transform t)
    {
        foreach (Transform e in excludedParts)
            if (e != null && t.IsChildOf(e)) return true;
        return false;
    }

    /// <summary>
    /// İsabet noktasına bir kütle ekler; kütle seconds sonra küçülüp kaybolur.
    /// direction: topağın uçuş yönü (gövdeye değdiği noktayı bulmak için).
    /// </summary>
    public void AddCluster(Vector3 point, Vector3 direction, RiceSettings settings, float seconds)
    {
        clusters.RemoveAll(c => c == null || c.IsVanishing);
        while (clusters.Count >= maxClusters)
        {
            clusters[0].Vanish();
            clusters.RemoveAt(0);
        }
        Surface surface = Snapshot();
        if (surface.Count == 0) return;
        float size = settings.radius * settings.clingSize * sizeMultiplier;
        float tolerance = size * 0.12f;
        if (fitEnlargedModel)
        {
            point += ModelOffset();
            tolerance *= PartScale();
        }
        if (!surface.Impact(point, direction, tolerance, fitEnlargedModel, out int index)) return;
        clusters.Add(RiceCluster.Create(settings, surface, surface.Points[index], surface.Normals[index],
                                        surface.Owners[index], size, seconds));
    }

    /// <summary>Ana gövde parçasının görünen merkezi ile isabet trigger'ının merkezi arasındaki fark.</summary>
    Vector3 ModelOffset()
    {
        Collider trigger = GetComponent<Collider>();
        Renderer body = mainPart != null ? mainPart.GetComponent<Renderer>() : null;
        if (trigger == null || body == null) return Vector3.zero;
        return body.bounds.center - trigger.bounds.center;
    }

    /// <summary>Gövde parçalarının en büyük dünya ölçeği; en az 1.</summary>
    float PartScale()
    {
        float scale = 1f;
        foreach (MeshFilter mf in parts)
        {
            if (mf == null) continue;
            Vector3 s = mf.transform.lossyScale;
            scale = Mathf.Max(scale, Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        }
        return scale;
    }

    /// <summary>Kütleler en az seconds daha kalsın (ör. karides yapışınca, Wasabi sersemleyince).</summary>
    public void Hold(float seconds)
    {
        foreach (RiceCluster c in clusters)
            if (c != null) c.Extend(seconds);
    }

    // ------------------------------------------------------------------ gövde yüzeyi

    /// <summary>Gövdenin o anki yüzeyi: dünya uzayında noktalar, normaller ve her noktanın ait olduğu parça.</summary>
    public class Surface : IRiceSurface
    {
        public readonly List<Vector3> Points = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Transform> Owners = new List<Transform>();
        public int Count => Points.Count;

        /// <summary>
        /// Topağın değdiği nokta: isabet noktasının gerisinden uçuş yönünde bir ışına tolerance kadar yakın,
        /// ışına bakan noktalardan ilki. Hiçbiri yoksa (sıyırma) isabet noktasına en yakın nokta.
        /// </summary>
        public bool Impact(Vector3 hitPoint, Vector3 direction, float tolerance, out int index) =>
            Impact(hitPoint, direction, tolerance, false, out index);

        /// <param name="facingFallback">Işında yüzey yoksa isabet noktasına en yakın nokta yerine atışa bakan,
        /// ışına en yakın nokta seçilir (kütle gövdenin arkasına düşmez).</param>
        public bool Impact(Vector3 hitPoint, Vector3 direction, float tolerance, bool facingFallback, out int index)
        {
            Vector3 dir = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.down;
            Vector3 origin = hitPoint - dir * 2f;
            index = -1;
            float bestT = float.MaxValue, tol2 = tolerance * tolerance;
            for (int i = 0; i < Points.Count; i++)
            {
                if (Vector3.Dot(Normals[i], dir) > 0f) continue;            // ışına sırtını dönen yüzey
                Vector3 v = Points[i] - origin;
                float t = Vector3.Dot(v, dir);
                if (t <= 0f || t >= bestT) continue;
                if (v.sqrMagnitude - t * t <= tol2) { bestT = t; index = i; }
            }
            if (index < 0 && facingFallback)
            {
                float bestD = float.MaxValue;
                for (int i = 0; i < Points.Count; i++)
                {
                    if (Vector3.Dot(Normals[i], dir) > 0f) continue;
                    Vector3 v = Points[i] - origin;
                    float t = Vector3.Dot(v, dir);
                    if (t <= 0f) continue;
                    float d = v.sqrMagnitude - t * t;
                    if (d < bestD) { bestD = d; index = i; }
                }
            }
            if (index < 0) index = Nearest(hitPoint);
            return index >= 0;
        }

        public int Nearest(Vector3 world)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < Points.Count; i++)
            {
                float d = (Points[i] - world).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>
        /// Noktanın yüzeydeki karşılığı: en yakın yüzey noktasının teğet düzlemine izdüşüm (köşe aralığından bağımsız,
        /// yumuşak bir yüzey verir) ve o noktanın normali.
        /// </summary>
        public bool Project(Vector3 world, out Vector3 point, out Vector3 normal)
        {
            int i = Nearest(world);
            normal = Normals[i];
            point = world - normal * Vector3.Dot(world - Points[i], normal);
            return true;
        }
    }

    Surface Snapshot()
    {
        var s = new Surface();
        foreach (MeshFilter mf in parts)
        {
            if (mf == null || !mf.gameObject.activeInHierarchy) continue;
            var (points, normals) = LocalCloud(mf.sharedMesh);
            Matrix4x4 m = mf.transform.localToWorldMatrix;
            Matrix4x4 nm = mf.transform.worldToLocalMatrix.transpose;   // normaller için ters-devrik
            for (int i = 0; i < points.Length; i++)
            {
                s.Points.Add(m.MultiplyPoint3x4(points[i]));
                Vector3 n = nm.MultiplyVector(normals[i]);
                s.Normals.Add(n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up);
                s.Owners.Add(mf.transform);
            }
        }
        return s;
    }

    /// <summary>
    /// Mesh'in yerel nokta bulutu (önbellekli). Okunabilir mesh'te köşe noktaları (fazlaysa seyreltilir),
    /// okunamayanda sınır kutusuna oturan elipsoidin yüzeyine eşit dağılmış noktalar.
    /// </summary>
    static (Vector3[] points, Vector3[] normals) LocalCloud(Mesh mesh)
    {
        if (cloudCache.TryGetValue(mesh, out var cached)) return cached;
        (Vector3[], Vector3[]) cloud;
        if (mesh.isReadable && mesh.vertexCount > 0)
        {
            Vector3[] v = mesh.vertices;
            Vector3[] n = mesh.normals;
            int stride = Mathf.Max(1, Mathf.CeilToInt(v.Length / (float)MaxPointsPerMesh));
            int count = (v.Length + stride - 1) / stride;
            var points = new Vector3[count];
            var normals = new Vector3[count];
            Vector3 center = mesh.bounds.center;
            for (int i = 0, j = 0; j < count; i += stride, j++)
            {
                points[j] = v[i];
                normals[j] = n.Length == v.Length ? n[i] : (v[i] - center).normalized;
            }
            cloud = (points, normals);
        }
        else
        {
            Bounds b = mesh.bounds;
            Vector3 ext = Vector3.Max(b.extents, Vector3.one * 1e-4f);
            var points = new Vector3[EllipsoidPoints];
            var normals = new Vector3[EllipsoidPoints];
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < EllipsoidPoints; i++)
            {
                float y = 1f - (i + 0.5f) / EllipsoidPoints * 2f;
                float r = Mathf.Sqrt(1f - y * y);
                Vector3 q = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
                points[i] = b.center + Vector3.Scale(q, ext);
                normals[i] = new Vector3(q.x / ext.x, q.y / ext.y, q.z / ext.z).normalized;
            }
            cloud = (points, normals);
        }
        cloudCache[mesh] = cloud;
        return cloud;
    }
}
