using System;
using UnityEngine;

/// <summary>
/// Zıplatan mochi. Top üstüne değince ezilir, oyuncuyu yukarı fırlatır, jöle gibi titreyerek toparlanır.
/// - Fizik: collider sabit kalır (FBX'teki _COL); fırlatma TemariController.Knockback ile, yatay hız büyük ölçüde korunur.
///   Space basılı tutulursa daha yükseğe çıkar.
/// - Görsel: ezilme 'visual' objesine uygulanır; pivot tabandadır (Blender), mochi yerinden kopmaz.
///   Sönümlü yay hafifçe öbür yöne geçer: ezilme (squash) ardından uzama (stretch) ile jöle gibi toparlanır.
///   Temas noktasından beyaz un bulutu çıkar (flourPuff; ayarları PropSettings'te, parçacık Inspector'da).
/// Kurulum: Temari > Kitchen > Build Level, adı GP_Mochi_ ile başlayan collider objelerine ekler.
/// Ses ve efekt Bounced olayını dinler.
/// </summary>
[RequireComponent(typeof(Collider))]
public class MochiBounce : MonoBehaviour
{
    [SerializeField] PropSettings settings;
    [Tooltip("Ezilen görsel (taban pivotlu). Boşsa bu obje.")]
    [SerializeField] Transform visual;
    [Tooltip("Sekmede temas noktasından çıkan un bulutu (isteğe bağlı). Emisyonu kapalı; script Emit ile tetikler.")]
    [SerializeField] ParticleSystem flourPuff;

    /// <summary>Top fırlatıldığında; değer, çıkış hızı (m/s).</summary>
    public event Action<float> Bounced;

    /// <summary>
    /// İsteğe bağlı kanca (SE417 arenası, ArenaMochiSizeTier): zıplama yüksekliği çarpanı. Varsayılan 1;
    /// kimse ayarlamazsa davranış değişmez (Level01).
    /// </summary>
    public float HeightScale { get; set; } = 1f;

    /// <summary>Ezilen görsel (salt okunur; boyut ölçümü için).</summary>
    public Transform Visual => visual != null ? visual : transform;

    Collider col;
    // Ayrık parçalı collider (ör. TRV-MOCHI-M_B__Sky1: tek collider'da üç mochi). Yalnız 2+ parçada dolu; tek parçada null
    // ve "üstten" testi eskisi gibi bütün collider'ın tepesini (bounds.max.y) kullanır.
    Bounds[] islandBounds;
    Vector3 baseScale;
    float squash, squashVelocity;   // 0 = normal, + = basık
    float cooldown;

    void Awake()
    {
        col = GetComponent<Collider>();
        islandBounds = FindIslands(col);
        if (visual == null) visual = transform;
        baseScale = visual.localScale;
        if (settings == null) Debug.LogError("MochiBounce: Settings alanı boş.", this);
    }

    void OnCollisionEnter(Collision c) => TryBounce(c);
    void OnCollisionStay(Collision c) => TryBounce(c);

    void TryBounce(Collision c)
    {
        if (settings == null || cooldown > 0f || c.rigidbody == null) return;
        var temari = c.rigidbody.GetComponent<TemariController>();
        if (temari == null) return;
        // Yalnızca üstten: topun merkezi mochi'nin üst yüzeyinin üstünde olmalı (yandan çarpınca sekmez).
        if (temari.transform.position.y < TopUnder(c) + 0.15f) return;

        float height = (TemariInput.JumpHeld ? settings.mochiHeldBounceHeight : settings.mochiBounceHeight) * HeightScale;
        // Yükseliş yerçekimi çarpanı varsa (SE417 arenası) hız ona göre artar; tepe yüksekliği aynı kalır.
        float up = temari.LaunchSpeedFor(height);
        Vector3 v = temari.CurrentVelocity;
        v = new Vector3(v.x * settings.mochiKeepHorizontal, up, v.z * settings.mochiKeepHorizontal);
        temari.Knockback(v, true);

        // Ezilme: düşüş hızı arttıkça biraz daha basık.
        float impact = Mathf.Clamp01(-temari.PreStepVelocity.y / 8f);
        squash = settings.mochiSquash * Mathf.Lerp(0.6f, 1f, impact);
        squashVelocity = 0f;
        cooldown = settings.mochiCooldown;

        // Un bulutu: topun değdiği yerde, mochi'nin üst yüzeyinde.
        if (flourPuff != null && settings.mochiPuffCount > 0)
        {
            Vector3 p = temari.transform.position;
            flourPuff.transform.position = new Vector3(p.x, col.bounds.max.y, p.z);
            flourPuff.Emit(Mathf.Max(1, Mathf.RoundToInt(settings.mochiPuffCount * Mathf.Lerp(0.5f, 1f, impact))));
        }
        Bounced?.Invoke(up);
    }

    /// <summary>
    /// "Üstten" testinin tepe yüksekliği. Tek parçalı collider: bounds.max.y (önceki davranış). Çok parçalı: topun
    /// değdiği parçaların en alçak tepesi; böylece kümedeki iki mochi arasına inen top da kendi mochi'sinin üstünde sayılır.
    /// </summary>
    float TopUnder(Collision c)
    {
        if (islandBounds == null) return col.bounds.max.y;
        float top = float.MaxValue;
        for (int i = 0; i < c.contactCount; i++)
        {
            Vector3 p = c.GetContact(i).point;
            foreach (Bounds b in islandBounds)
                if (p.x >= b.min.x - 0.05f && p.x <= b.max.x + 0.05f && p.z >= b.min.z - 0.05f && p.z <= b.max.z + 0.05f
                    && p.y <= b.max.y + 0.05f)
                    top = Mathf.Min(top, b.max.y);
        }
        return top < float.MaxValue ? top : col.bounds.max.y;
    }

    /// <summary>
    /// İçbükey MeshCollider'ın birbirine bağlı olmayan parçalarının dünya sınırları (konuma göre kaynaşmış köşeler).
    /// Mochi'ler sabit olduğu için bir kez hesaplanır. Tek parça, dışbükey ya da okunamayan mesh: null.
    /// </summary>
    static Bounds[] FindIslands(Collider collider)
    {
        var mc = collider as MeshCollider;
        if (mc == null || mc.convex || mc.sharedMesh == null || !mc.sharedMesh.isReadable) return null;
        Vector3[] v = mc.sharedMesh.vertices;
        int[] t = mc.sharedMesh.triangles;
        var weld = new System.Collections.Generic.Dictionary<Vector3Int, int>();
        int[] id = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 1000f), Mathf.RoundToInt(v[i].y * 1000f), Mathf.RoundToInt(v[i].z * 1000f));
            if (!weld.TryGetValue(k, out int w)) { w = weld.Count; weld[k] = w; }
            id[i] = w;
        }
        int[] parent = new int[weld.Count];
        for (int i = 0; i < parent.Length; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        for (int k = 0; k < t.Length; k += 3)
        {
            int a = Find(id[t[k]]);
            parent[Find(id[t[k + 1]])] = a;
            parent[Find(id[t[k + 2]])] = a;
        }
        var islands = new System.Collections.Generic.Dictionary<int, Bounds>();
        Transform tr = collider.transform;
        for (int i = 0; i < v.Length; i++)
        {
            int root = Find(id[i]);
            Vector3 p = tr.TransformPoint(v[i]);
            if (islands.TryGetValue(root, out Bounds b)) { b.Encapsulate(p); islands[root] = b; }
            else islands[root] = new Bounds(p, Vector3.zero);
        }
        if (islands.Count < 2) return null;
        var result = new Bounds[islands.Count];
        islands.Values.CopyTo(result, 0);
        return result;
    }

    void Update()
    {
        if (settings == null) return;
        float dt = Time.deltaTime;      // oyun duraklayınca durur
        if (cooldown > 0f) cooldown -= dt;
        if (Mathf.Abs(squash) < 1e-4f && Mathf.Abs(squashVelocity) < 1e-4f) return;

        // Sönümlü yay: basıklık sıfıra döner, hafifçe öbür yöne geçip titrer.
        float accel = -settings.mochiStiffness * squash - settings.mochiDamping * squashVelocity;
        squashVelocity += accel * dt;
        squash += squashVelocity * dt;
        float widen = 1f + squash * settings.mochiWiden;
        visual.localScale = Vector3.Scale(baseScale, new Vector3(widen, 1f - squash, widen));
    }

    void OnDisable()
    {
        if (visual != null) visual.localScale = baseScale;
        squash = squashVelocity = 0f;
    }
}
