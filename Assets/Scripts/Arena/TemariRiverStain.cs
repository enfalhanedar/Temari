using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SE417 arenası: Sakura nehri pirinç tanelerini yumuşak pembeye boyar (yalnız görsel; fizik, deformasyon ve ceza yok).
/// Level01'in TemariSoyCoating yolunu izler:
/// - Pirinç mesh'indeki her tane (bağlı köşe adası) ayrı takip edilir. Tane yalnız su yüzeyinin altına indiğinde boyanır;
///   yeni girişte ve suda kaldıkça boya birikir.
/// - Değerler köşe renklerine yazılır (R = 1 - boya, G = 1 - ıslaklık, B = tane başına rastgelelik) ve
///   Temari/RiceSoyCoat shader'ı rengi tint ile çizer. Köşe renkleri yumuşak gövdenin mesh kopyasında durduğu için
///   kafes deformasyonunda ve yuvarlanırken boya kendi tanesinde kalır.
/// - Sudan çıkan tane rastgele bir gecikmeyle solar (önce ıslak parlaklık, sonra renk) ve fadeSeconds içinde
///   pirincin ilk haline döner. Yeniden giriş tazeler.
/// Malzeme parçalarına dokunulmaz (yalnız pirinç mesh'inin materyali değişir). Su yüzeyleri sahnedeki LiquidSurface'lerdir
/// (Arena_River_Surface); yüzey ve geometrisi değişmez. ArenaPlayer tarafından oyun başında eklenir.
/// </summary>
public class TemariRiverStain : MonoBehaviour
{
    RiverStainSettings settings;
    TemariSoftBody softBody;
    readonly List<Renderer> water = new List<Renderer>();

    MeshFilter rice;
    Mesh mesh;
    bool initialized, failed;

    int[] vertexGroup;
    Vector3[] groupCenter;
    float[] groupReach;
    float[] stain, wet, absorb, peak, dryTime, delay;
    bool[] submerged;
    byte[] noise;
    Color32[] colors;
    Material[] coatMats;
    float colorTimer;
    readonly List<Vector3> vbuf = new List<Vector3>();
    Vector3[] gsum;
    int[] gcnt;
    bool dirty, anySubmerged;

    /// <summary>Ortalama boya (0..1).</summary>
    public float Coverage { get; private set; }

    // ---- Nehir teması olayları (ses, VFX ve oynanış efektleri için; boyamayı etkilemez) ----
    /// <summary>Topun alt kısmı şu an nehir suyunun içinde mi.</summary>
    public bool InRiver { get; private set; }
    /// <summary>Nehre girildi.</summary>
    public event System.Action RiverEntered;
    /// <summary>Nehirdeyken her kare (değer: geçen süre, s).</summary>
    public event System.Action<float> RiverStay;
    /// <summary>Nehirden çıkıldı.</summary>
    public event System.Action RiverExited;

    public void Bind(RiverStainSettings s)
    {
        settings = s;
        water.Clear();
        grids.Clear();
        foreach (LiquidSurface l in FindObjectsOfType<LiquidSurface>())
            if (l.TryGetComponent(out Renderer r))
            {
                water.Add(r);
                grids.Add(WaterGrid.Build(r, settings != null ? settings.waterGridCell : 1f));
            }
    }

    // Her su yüzeyi için XZ doluluk ızgarası (water ile aynı sırada; null = mesh okunamadı, sınır kutusu kullanılır).
    readonly List<WaterGrid> grids = new List<WaterGrid>();

    /// <summary>
    /// Su mesh'inin dünya XZ düzleminde kapladığı hücreler ve hücredeki en yüksek yüzey. Bind'da bir kez kurulur
    /// (su yüzeyleri hareket etmez). Bir hücre, merkezi bir üçgenin içindeyse ya da bir köşe o hücreye düşüyorsa doludur.
    /// </summary>
    sealed class WaterGrid
    {
        const int MaxCells = 512;
        float minX, minZ, cell;
        int nx, nz;
        float[] height;   // NaN = su yok

        public static WaterGrid Build(Renderer r, float cellSize)
        {
            if (!r.TryGetComponent(out MeshFilter mf) || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return null;
            Mesh m = mf.sharedMesh;
            Vector3[] v = m.vertices;
            int[] t = m.triangles;
            if (v.Length == 0 || t.Length < 3) return null;
            Bounds b = r.bounds;
            var g = new WaterGrid
            {
                cell = Mathf.Max(cellSize, Mathf.Max(b.size.x, b.size.z) / MaxCells, 0.05f),
                minX = b.min.x,
                minZ = b.min.z,
            };
            g.nx = Mathf.Max(1, Mathf.CeilToInt(b.size.x / g.cell));
            g.nz = Mathf.Max(1, Mathf.CeilToInt(b.size.z / g.cell));
            g.height = new float[g.nx * g.nz];
            for (int i = 0; i < g.height.Length; i++) g.height[i] = float.NaN;

            Matrix4x4 l2w = r.transform.localToWorldMatrix;
            var w = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) w[i] = l2w.MultiplyPoint3x4(v[i]);
            for (int k = 0; k + 2 < t.Length; k += 3)
            {
                Vector3 a = w[t[k]], c = w[t[k + 1]], d = w[t[k + 2]];
                g.Mark(a.x, a.z, a.y); g.Mark(c.x, c.z, c.y); g.Mark(d.x, d.z, d.y);
                float det = (c.z - d.z) * (a.x - d.x) + (d.x - c.x) * (a.z - d.z);
                if (Mathf.Abs(det) < 1e-8f) continue;
                int x0 = g.Cell(Mathf.Min(a.x, Mathf.Min(c.x, d.x)), g.minX, g.nx), x1 = g.Cell(Mathf.Max(a.x, Mathf.Max(c.x, d.x)), g.minX, g.nx);
                int z0 = g.Cell(Mathf.Min(a.z, Mathf.Min(c.z, d.z)), g.minZ, g.nz), z1 = g.Cell(Mathf.Max(a.z, Mathf.Max(c.z, d.z)), g.minZ, g.nz);
                for (int iz = z0; iz <= z1; iz++)
                    for (int ix = x0; ix <= x1; ix++)
                    {
                        float px = g.minX + (ix + 0.5f) * g.cell, pz = g.minZ + (iz + 0.5f) * g.cell;
                        float u = ((c.z - d.z) * (px - d.x) + (d.x - c.x) * (pz - d.z)) / det;
                        float s = ((d.z - a.z) * (px - d.x) + (a.x - d.x) * (pz - d.z)) / det;
                        if (u < 0f || s < 0f || u + s > 1f) continue;
                        g.Set(ix, iz, u * a.y + s * c.y + (1f - u - s) * d.y);
                    }
            }
            return g;
        }

        int Cell(float p, float min, int n) => Mathf.Clamp(Mathf.FloorToInt((p - min) / cell), 0, n - 1);
        void Mark(float x, float z, float y) => Set(Cell(x, minX, nx), Cell(z, minZ, nz), y);

        void Set(int ix, int iz, float y)
        {
            int i = iz * nx + ix;
            if (float.IsNaN(height[i]) || y > height[i]) height[i] = y;
        }

        /// <summary>Noktanın altındaki su yüzeyi yüksekliği; su yoksa false.</summary>
        public bool SurfaceAt(Vector3 p, out float y)
        {
            y = 0f;
            float fx = (p.x - minX) / cell, fz = (p.z - minZ) / cell;
            if (fx < 0f || fz < 0f || fx >= nx || fz >= nz) return false;
            y = height[(int)fz * nx + (int)fx];
            return !float.IsNaN(y);
        }
    }

    void Awake() => softBody = GetComponent<TemariSoftBody>();

    void LateUpdate()
    {
        if (settings == null || failed || water.Count == 0) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        bool near = NearWater(out float waterY);
        if (near != InRiver)
        {
            InRiver = near;
            if (near) RiverEntered?.Invoke(); else RiverExited?.Invoke();
        }
        if (near) RiverStay?.Invoke(dt);
        if (!initialized)
        {
            if (!near) return;
            if (softBody != null && softBody.enabled && softBody.VisualRadius <= 0f) return;
            Initialize();
            if (!initialized) return;
        }

        if (near) Contact(dt, waterY);
        else if (anySubmerged) { System.Array.Clear(submerged, 0, submerged.Length); anySubmerged = false; }
        Dry(dt);

        colorTimer -= dt;
        if (dirty && colorTimer <= 0f)
        {
            WriteColors();
            colorTimer = 1f / Mathf.Max(1f, settings.updateHz);
        }
    }

    /// <summary>Topun merkezi bir su yüzeyinin üstünde (doluluk ızgarası) ve alt kısmı yüzeyin altında mı.</summary>
    bool NearWater(out float waterY)
    {
        waterY = 0f;
        Vector3 p = transform.position;
        float r = softBody != null && softBody.VisualRadius > 0f ? softBody.VisualRadius : 1f;
        for (int i = 0; i < water.Count; i++)
        {
            Renderer w = water[i];
            if (w == null || !w.enabled || !w.gameObject.activeInHierarchy) continue;
            Bounds b = w.bounds;
            if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
            float y = b.max.y;
            WaterGrid grid = i < grids.Count ? grids[i] : null;
            if (grid != null && !grid.SurfaceAt(p, out y)) continue;   // kutunun içinde ama su mesh'inin dışında: kuru zemin
            if (p.y - r * 1.2f < y - settings.contactDepth && p.y + r > y - 3f) { waterY = y; return true; }
        }
        return false;
    }

    // ------------------------------------------------------------------ kurulum

    void Initialize()
    {
        Transform anchor = transform.Find("ToppingAnchor");
        if (anchor == null) { failed = true; return; }
        foreach (MeshFilter f in anchor.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null || f.GetComponentInParent<ToppingPart>() != null) continue;
            if (rice == null || f.sharedMesh.vertexCount > rice.sharedMesh.vertexCount) rice = f;
        }
        if (rice == null || !rice.sharedMesh.isReadable || settings.coatingShader == null)
        {
            Debug.LogWarning("TemariRiverStain: Pirinç mesh'i okunamıyor ya da shader atanmamış; nehir boyaması kapalı.", this);
            failed = true;
            return;
        }

        mesh = rice.sharedMesh;
        if (softBody == null || !softBody.enabled)
        {
            mesh = Instantiate(mesh);
            rice.sharedMesh = mesh;
        }

        BuildGroups(mesh);
        colors = new Color32[mesh.vertexCount];
        for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, noise[vertexGroup[i]], 255);
        mesh.SetColors(colors);

        Renderer r = rice.GetComponent<Renderer>();
        Material[] mats = r.sharedMaterials;
        coatMats = new Material[mats.Length];
        for (int i = 0; i < mats.Length; i++)
        {
            Material src = mats[i];
            if (src == null) continue;
            var m = new Material(settings.coatingShader) { name = src.name + " (River)" };
            if (src.HasProperty("_Color")) m.SetColor("_Color", src.GetColor("_Color"));
            if (src.HasProperty("_MainTex") && src.GetTexture("_MainTex") != null) m.SetTexture("_MainTex", src.GetTexture("_MainTex"));
            if (src.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", src.GetFloat("_Glossiness"));
            if (src.HasProperty("_Metallic")) m.SetFloat("_Metallic", src.GetFloat("_Metallic"));
            mats[i] = coatMats[i] = m;
        }
        r.sharedMaterials = mats;
        ApplyMaterialSettings();
        initialized = true;
    }

    /// <summary>Inspector değerlerini kaplama materyallerine yazar (oyun sırasında ayar değişince de çağrılabilir).</summary>
    public void ApplyMaterialSettings()
    {
        if (coatMats == null || settings == null) return;
        foreach (Material m in coatMats)
        {
            if (m == null) continue;
            m.SetColor("_SoyColor", settings.tint);
            m.SetFloat("_StainStrength", settings.intensity);
            m.SetFloat("_WetDarken", settings.wetDarken);
            m.SetFloat("_WetGloss", settings.wetGloss);
            m.SetFloat("_StainGloss", settings.stainGloss);
        }
    }

#if UNITY_EDITOR
    float lastTweak;
    void Update()
    {
        // Editörde Inspector'dan yapılan ayar değişikliği oyun sırasında görünsün.
        if (initialized && Time.unscaledTime - lastTweak > 0.5f) { lastTweak = Time.unscaledTime; ApplyMaterialSettings(); }
    }
#endif

    /// <summary>TemariSoyCoating ile aynı tane gruplaması (bağlı ve aynı konumdaki köşeler tek tane).</summary>
    void BuildGroups(Mesh m)
    {
        Vector3[] verts = m.vertices;
        int count = verts.Length;
        var parent = new int[count];
        for (int i = 0; i < count; i++) parent[i] = i;
        int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }

        var perVertex = new bool[count];
        for (int s = 0; s < m.subMeshCount; s++)
        {
            int[] tris = m.GetTriangles(s);
            if (s == 0 && m.subMeshCount > 1) { foreach (int t in tris) perVertex[t] = true; continue; }
            for (int i = 0; i < tris.Length; i += 3) { Union(tris[i], tris[i + 1]); Union(tris[i + 1], tris[i + 2]); }
        }
        var weld = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < count; i++)
        {
            if (perVertex[i]) continue;
            Vector3Int key = Vector3Int.RoundToInt(verts[i] * 10000f);
            if (weld.TryGetValue(key, out int j)) Union(i, j); else weld[key] = i;
        }

        vertexGroup = new int[count];
        var rootToGroup = new Dictionary<int, int>();
        var sums = new List<Vector3>();
        var counts = new List<int>();
        for (int i = 0; i < count; i++)
        {
            int root = perVertex[i] ? -1 - i : Find(i);
            if (!rootToGroup.TryGetValue(root, out int g))
            {
                g = sums.Count; rootToGroup[root] = g;
                sums.Add(Vector3.zero); counts.Add(0);
            }
            vertexGroup[i] = g;
            sums[g] += verts[i]; counts[g]++;
        }

        int groups = sums.Count;
        groupCenter = new Vector3[groups];
        groupReach = new float[groups];
        stain = new float[groups]; wet = new float[groups]; absorb = new float[groups];
        peak = new float[groups]; dryTime = new float[groups]; delay = new float[groups];
        submerged = new bool[groups]; noise = new byte[groups];
        for (int g = 0; g < groups; g++) groupCenter[g] = sums[g] / counts[g];
        for (int i = 0; i < count; i++)
        {
            int g = vertexGroup[i];
            groupReach[g] = Mathf.Max(groupReach[g], (verts[i] - groupCenter[g]).magnitude);
        }
        var random = new System.Random(1704);
        for (int g = 0; g < groups; g++)
        {
            absorb[g] = 0.6f + (float)random.NextDouble() * 0.5f;
            noise[g] = (byte)random.Next(0, 256);
            delay[g] = (float)random.NextDouble();
            groupReach[g] *= 0.6f;
        }
    }

    // ------------------------------------------------------------------ boyama

    /// <summary>
    /// Tane merkezi deforme mesh'ten okunur (yumuşak gövde köşeleri her karede yazar), bu yüzden kafes ezildiğinde
    /// suya inen taneler boyanır. Köşe okuması yalnız su içindeyken yapılır.
    /// </summary>
    void Contact(float dt, float waterY)
    {
        Matrix4x4 l2w = rice.transform.localToWorldMatrix;
        float scale = rice.transform.lossyScale.x;
        float surface = waterY - settings.contactDepth;
        mesh.GetVertices(vbuf);
        float dip = settings.stainPerDip, perSecond = settings.stainPerSecond * dt;
        if (gsum == null) { gsum = new Vector3[groupCenter.Length]; gcnt = new int[groupCenter.Length]; }
        System.Array.Clear(gsum, 0, gsum.Length); System.Array.Clear(gcnt, 0, gcnt.Length);
        for (int i = 0; i < vbuf.Count; i++) { int g = vertexGroup[i]; gsum[g] += vbuf[i]; gcnt[g]++; }
        var sum = gsum; var cnt = gcnt;
        for (int g = 0; g < groupCenter.Length; g++)
        {
            Vector3 w = l2w.MultiplyPoint3x4(sum[g] / Mathf.Max(1, cnt[g]));
            bool inside = w.y - groupReach[g] * scale < surface;
            if (inside)
            {
                float a = absorb[g];
                float s = stain[g];
                if (!submerged[g]) s += (1f - s) * dip * a;
                s += (1f - s) * perSecond * a;
                stain[g] = Mathf.Min(1f, s);
                peak[g] = stain[g];
                dryTime[g] = 0f;
                wet[g] = 1f;
                dirty = true;
            }
            submerged[g] = inside;
            anySubmerged |= inside;
        }
    }

    void Dry(float dt)
    {
        float total = Mathf.Max(0.1f, settings.fadeSeconds);
        float variation = Mathf.Clamp(settings.fadeVariation, 0f, 0.8f);
        float span = total * (1f - variation);
        float wetFraction = Mathf.Clamp(settings.wetFadeFraction, 0.1f, 1f);
        bool any = false;
        for (int g = 0; g < wet.Length; g++)
        {
            if (submerged[g] || (stain[g] <= 0f && wet[g] <= 0f)) continue;
            dryTime[g] += dt;
            float p = Mathf.Clamp01((dryTime[g] - delay[g] * variation * total) / span);
            if (p >= 1f) { stain[g] = 0f; wet[g] = 0f; peak[g] = 0f; }
            else
            {
                float q = Mathf.Clamp01(p / wetFraction);
                wet[g] = 1f - q * q * (3f - 2f * q);
                stain[g] = peak[g] * (1f - p * p * (3f - 2f * p));
            }
            any = true;
        }
        if (any) dirty = true;
    }

    void WriteColors()
    {
        dirty = false;
        float total = 0f;
        for (int g = 0; g < stain.Length; g++) total += stain[g];
        Coverage = stain.Length > 0 ? total / stain.Length : 0f;
        for (int i = 0; i < colors.Length; i++)
        {
            int g = vertexGroup[i];
            colors[i].r = (byte)(255f - stain[g] * 255f);
            colors[i].g = (byte)(255f - wet[g] * 255f);
        }
        mesh.SetColors(colors);
    }
}
