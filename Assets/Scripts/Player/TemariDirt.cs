using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Temari'nin kirlenmesi (yalnızca görsel). Kirleten zeminde (ör. toprak) yuvarlandıkça topun yere değdiği noktaya
/// küçük, düzensiz 3D toprak kırıntıları yapışır; topun çocuğu oldukları için onunla döner ve yüzeye dağılırlar.
/// Diğer zeminlerde yuvarlandıkça yere değen kırıntılar kopar, küçük parçalara ufalanır ve yere düşer.
/// Pirincin materyali değişmez; malzeme parçalarının üstüne kırıntı konmaz. Kırıntılar ve parçalar havuzdan
/// alınır, collider ve Rigidbody kullanmaz. Hız, puan ve tarif etkilenmez. Temari objesine eklenir (Temari > Setup Dirt).
/// </summary>
[RequireComponent(typeof(TemariController))]
public class TemariDirt : MonoBehaviour
{
    [SerializeField] DirtSettings settings;

    const int MeshVariants = 5;
    static Mesh[] crumbMeshes;

    /// <summary>Kirlilik oranı: topun üzerindeki kırıntı sayısı / en fazla kırıntı.</summary>
    public float Dirt01 => settings == null || settings.maxCrumbs <= 0 ? 0f : crumbs.Count / (float)settings.maxCrumbs;
    public int CrumbCount => crumbs.Count;

    class Crumb { public Transform t; public Vector3 scale; public float grow; public MeshRenderer r; public MeshFilter f; }
    class Fragment { public Transform t; public Vector3 velocity; public Vector3 scale; public float rest; public bool landed; public float shrink; }

    readonly List<Crumb> crumbs = new List<Crumb>();
    readonly Stack<Crumb> crumbPool = new Stack<Crumb>();
    readonly List<Fragment> fragments = new List<Fragment>();
    readonly Stack<Fragment> fragmentPool = new Stack<Fragment>();
    readonly List<Renderer> toppings = new List<Renderer>();

    TemariController controller;
    Rigidbody body;
    Transform anchor;
    float radius = 0.5f;
    float pickup, shed;
    bool toppingsCached;

    void Awake()
    {
        controller = GetComponent<TemariController>();
        body = GetComponent<Rigidbody>();
        if (settings == null || settings.materials == null || settings.materials.Length == 0)
            Debug.LogWarning("TemariDirt: Settings ya da kırıntı materyalleri boş (Temari > Setup Dirt).", this);
    }

    void OnEnable() => controller.Landed += OnLanded;
    void OnDisable() => controller.Landed -= OnLanded;

    void Start()
    {
        // Topun çocuğu: dönüşü takip eder; ölçeği geri alınır ki kırıntılar metre cinsinden yerleşsin.
        Vector3 s = transform.lossyScale;
        anchor = new GameObject("DirtAnchor").transform;
        anchor.SetParent(transform, false);
        anchor.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
        if (TryGetComponent(out SphereCollider col)) radius = col.radius * Mathf.Max(s.x, s.y, s.z);
        if (crumbMeshes == null) BuildMeshes();
    }

    void Update()
    {
        if (settings == null || settings.materials == null || settings.materials.Length == 0 || anchor == null) return;
        float dt = Time.deltaTime;

        if (controller.IsGrounded && dt > 0f && controller.Speed > 0.05f)
        {
            float distance = controller.Speed * dt;
            SurfaceSettings.Surface surface = controller.Surface;
            if (surface != null && surface.dirties)
            {
                shed = 0f;
                pickup += distance * settings.pickupPerMeter;
                while (pickup >= 1f) { pickup -= 1f; if (crumbs.Count < settings.maxCrumbs) AddCrumb(); }
            }
            else
            {
                // Hızlı yuvarlandıkça daha çok kırıntı kopar.
                pickup = 0f;
                float fast = Mathf.Lerp(1f, settings.fastShedMultiplier, controller.Speed / settings.fastSpeed);
                shed += distance * settings.shedPerMeter * fast;
                while (shed >= 1f) { shed -= 1f; if (crumbs.Count > 0) Shed(); }
            }
        }

        GrowCrumbs(dt);
        UpdateFragments(dt);
    }

    // ------------------------------------------------------------------ yapışma

    void AddCrumb()
    {
        if (!toppingsCached) CacheToppings();
        // Topun yere değdiği nokta (biraz dağıtılarak): top döndükçe kırıntılar yüzeyin her yerine yayılır.
        for (int attempt = 0; attempt < 4; attempt++)
        {
            Vector3 dir = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up) *
                          Quaternion.AngleAxis(Random.Range(0f, settings.spreadAngle), Vector3.right) * Vector3.down;
            Vector3 point = transform.position + dir * radius;
            if (OnTopping(point)) continue;

            float size = Random.Range(settings.sizeRange.x, settings.sizeRange.y);
            Crumb c = crumbPool.Count > 0 ? crumbPool.Pop() : NewCrumb();
            c.t.SetParent(anchor, false);
            Vector3 localDir = anchor.InverseTransformDirection(dir).normalized;
            c.t.localPosition = localDir * (radius - size * settings.embed);
            c.t.localRotation = Quaternion.LookRotation(localDir) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            c.scale = new Vector3(Random.Range(0.8f, 1.2f), Random.Range(0.6f, 0.9f), Random.Range(0.8f, 1.2f)) * size;
            c.f.sharedMesh = crumbMeshes[Random.Range(0, crumbMeshes.Length)];
            c.r.sharedMaterial = settings.materials[Random.Range(0, settings.materials.Length)];
            c.grow = 0f;
            c.t.localScale = Vector3.zero;
            c.t.gameObject.SetActive(true);
            crumbs.Add(c);
            return;
        }
    }

    Crumb NewCrumb()
    {
        var go = new GameObject("Crumb");
        var c = new Crumb { t = go.transform, f = go.AddComponent<MeshFilter>(), r = go.AddComponent<MeshRenderer>() };
        c.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return c;
    }

    /// <summary>Yapışırken hafifçe taşarak büyür (basılıp oturur gibi).</summary>
    void GrowCrumbs(float dt)
    {
        foreach (Crumb c in crumbs)
        {
            if (c.grow >= 1f) continue;
            c.grow = Mathf.Min(1f, c.grow + dt / settings.popInSeconds);
            float k = c.grow;
            float overshoot = 1f + Mathf.Sin(k * Mathf.PI) * 0.25f;
            c.t.localScale = c.scale * (k * overshoot);
        }
    }

    bool OnTopping(Vector3 point)
    {
        foreach (Renderer r in toppings)
        {
            if (r == null || !r.gameObject.activeInHierarchy) continue;
            Bounds b = r.bounds;
            b.Expand(settings.toppingClearance * 2f);
            if (b.Contains(point)) return true;
        }
        return false;
    }

    void CacheToppings()
    {
        toppingsCached = true;
        foreach (ToppingPart part in GetComponentsInChildren<ToppingPart>(true))
            toppings.AddRange(part.GetComponentsInChildren<Renderer>(true));
        // Yer tutucu malzemeler (yemek modeli yokken) ToppingAnchor'ın altındadır.
        Transform placeholder = transform.Find("ToppingAnchor");
        if (toppings.Count == 0 && placeholder != null) toppings.AddRange(placeholder.GetComponentsInChildren<Renderer>(true));
    }

    // ------------------------------------------------------------------ dökülme

    /// <summary>
    /// İniş darbesi: düşüş hızına göre kırıntıların bir kısmı (sert inişte hepsi) aynı anda kopar ve topun
    /// yüzeyinden dışa doğru savrulup ufalanır. Normal bir zıplama kirin büyük kısmını, ikincisi kalanını döker.
    /// </summary>
    void OnLanded(float fallSpeed)
    {
        if (settings == null || crumbs.Count == 0 || crumbMeshes == null) return;
        float t = Mathf.InverseLerp(settings.landMinSpeed, settings.landFullSpeed, fallSpeed);
        if (t <= 0f) return;
        float fraction = Mathf.Pow(t, settings.landCurve);
        int count = fraction >= 0.999f ? crumbs.Count : Mathf.Clamp(Mathf.RoundToInt(crumbs.Count * fraction), 1, crumbs.Count);
        // Geriye birkaç kırıntı kalacaksa onlar da düşer: ikinci zıplamada top tamamen temizlenir.
        if (fraction >= 0.5f && crumbs.Count - count <= 5) count = crumbs.Count;
        for (int i = 0; i < count; i++)
        {
            Crumb c = crumbs[Random.Range(0, crumbs.Count)];
            Vector3 outward = (c.t.position - transform.position).normalized;
            Detach(c, outward * settings.landKick * Mathf.Lerp(0.6f, 1.2f, t), Mathf.Max(1, settings.fragmentsPerCrumb.x - 1),
                   settings.fragmentsPerCrumb.y);
        }
    }

    /// <summary>Yere en yakın kırıntı kopar ve küçük parçalara ufalanır.</summary>
    void Shed()
    {
        int lowest = 0;
        float lowestY = float.MaxValue;
        for (int i = 0; i < crumbs.Count; i++)
        {
            float y = crumbs[i].t.position.y;
            if (y < lowestY) { lowestY = y; lowest = i; }
        }
        Detach(crumbs[lowest], Vector3.zero, settings.fragmentsPerCrumb.x, settings.fragmentsPerCrumb.y);
    }

    /// <summary>Kırıntıyı topdan ayırır ve küçük parçalara ufalar; extraVelocity parçalara eklenir.</summary>
    void Detach(Crumb c, Vector3 extraVelocity, int minFragments, int maxFragments)
    {
        crumbs.Remove(c);
        Vector3 pos = c.t.position;
        float size = c.t.lossyScale.magnitude * 0.577f;
        int count = Random.Range(minFragments, maxFragments + 1);
        for (int i = 0; i < count && fragments.Count < settings.maxFragments; i++)
            SpawnFragment(pos, size, c.r.sharedMaterial, extraVelocity);

        c.t.gameObject.SetActive(false);
        crumbPool.Push(c);
    }

    void SpawnFragment(Vector3 position, float crumbSize, Material material, Vector3 extraVelocity)
    {
        Fragment f = fragmentPool.Count > 0 ? fragmentPool.Pop() : NewFragment();
        float s = crumbSize * settings.fragmentScale * Random.Range(0.7f, 1.2f);
        f.scale = new Vector3(Random.Range(0.8f, 1.2f), Random.Range(0.6f, 1f), Random.Range(0.8f, 1.2f)) * s;
        f.t.SetPositionAndRotation(position + Random.insideUnitSphere * crumbSize * 0.4f, Random.rotation);
        f.t.localScale = f.scale;
        f.t.GetComponent<MeshFilter>().sharedMesh = crumbMeshes[Random.Range(0, crumbMeshes.Length)];
        f.t.GetComponent<MeshRenderer>().sharedMaterial = material;
        Vector3 kick = Random.insideUnitSphere * settings.fragmentKick;
        kick.y = Mathf.Abs(kick.y) * 0.6f + 0.4f;
        f.velocity = controller.CurrentVelocity * 0.25f + kick + extraVelocity;
        f.landed = false; f.rest = 0f; f.shrink = 0f;
        f.t.gameObject.SetActive(true);
        fragments.Add(f);
    }

    Fragment NewFragment()
    {
        var go = new GameObject("DirtFragment");
        go.AddComponent<MeshFilter>();
        var r = go.AddComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return new Fragment { t = go.transform };
    }

    /// <summary>Parçalar yerçekimiyle düşer, yere değince durur, bir süre kalıp küçülerek kaybolur.</summary>
    void UpdateFragments(float dt)
    {
        if (dt <= 0f) return;
        Vector3 g = Physics.gravity;
        for (int i = fragments.Count - 1; i >= 0; i--)
        {
            Fragment f = fragments[i];
            if (!f.landed)
            {
                f.velocity += g * dt;
                Vector3 step = f.velocity * dt;
                float reach = step.magnitude + 0.02f;
                if (Physics.Raycast(f.t.position, step.sqrMagnitude > 1e-8f ? step.normalized : Vector3.down, out RaycastHit hit,
                                    reach, ~0, QueryTriggerInteraction.Ignore) && hit.rigidbody != body)
                {
                    f.t.position = hit.point + hit.normal * f.scale.y * 0.4f;
                    f.landed = true;
                }
                else
                {
                    f.t.position += step;
                    f.t.Rotate(f.velocity * (dt * 200f), Space.World);
                }
                // Hiçbir yere değmeden çok aşağı düştüyse (boşluk) kaldırılır.
                if (f.t.position.y < transform.position.y - 30f) f.landed = true;
            }
            else if ((f.rest += dt) >= settings.fragmentRestSeconds)
            {
                f.shrink += dt / 0.25f;
                f.t.localScale = f.scale * Mathf.Max(0f, 1f - f.shrink);
                if (f.shrink >= 1f)
                {
                    f.t.gameObject.SetActive(false);
                    fragments.RemoveAt(i);
                    fragmentPool.Push(f);
                }
            }
        }
    }

    void OnDestroy()
    {
        foreach (Fragment f in fragments) if (f.t != null) Destroy(f.t.gameObject);
        foreach (Fragment f in fragmentPool) if (f.t != null) Destroy(f.t.gameObject);
    }

    // ------------------------------------------------------------------ mesh

    /// <summary>Birkaç farklı düzensiz kırıntı biçimi: köşeleri rastgele itilmiş ikosfer (çapı ~1). Bir kez üretilir.</summary>
    static void BuildMeshes()
    {
        crumbMeshes = new Mesh[MeshVariants];
        var random = new System.Random(1234);
        for (int m = 0; m < MeshVariants; m++)
        {
            List<Vector3> v = Icosahedron(out List<int> tris);
            Subdivide(v, tris);
            var displaced = new Vector3[v.Count];
            for (int i = 0; i < v.Count; i++)
            {
                float k = 0.72f + (float)random.NextDouble() * 0.45f;
                displaced[i] = v[i].normalized * 0.5f * k;
            }
            // Köşeler paylaşılmadan çizilir: yüzeyler hafif köşeli, toprak topağı gibi görünür.
            var verts = new Vector3[tris.Count];
            var idx = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++) { verts[i] = displaced[tris[i]]; idx[i] = i; }
            var mesh = new Mesh { name = "DirtCrumb" + m, vertices = verts, triangles = idx };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            crumbMeshes[m] = mesh;
        }
    }

    static List<Vector3> Icosahedron(out List<int> tris)
    {
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        var v = new List<Vector3>
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        tris = new List<int>
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
        };
        return v;
    }

    static void Subdivide(List<Vector3> v, List<int> tris)
    {
        var cache = new Dictionary<long, int>();
        int Mid(int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int i)) return i;
            v.Add((v[a] + v[b]) * 0.5f);
            cache[key] = v.Count - 1;
            return v.Count - 1;
        }
        var result = new List<int>();
        for (int i = 0; i < tris.Count; i += 3)
        {
            int a = tris[i], b = tris[i + 1], c = tris[i + 2];
            int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
            result.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
        }
        tris.Clear();
        tris.AddRange(result);
    }
}
