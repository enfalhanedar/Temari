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
/// Tane kaplaması RiceCoatingLayer'dadır (TemariSoyCoating ile ortak); burada su teması, olaylar ve zamanlama kalır.
/// </summary>
public class TemariRiverStain : MonoBehaviour
{
    RiverStainSettings settings;
    TemariSoftBody softBody;
    readonly List<Renderer> water = new List<Renderer>();

    RiceCoatingLayer coat;
    bool initialized, failed;

    Material[] coatMats;
    float colorTimer;
    readonly List<Vector3> vbuf = new List<Vector3>();
    Vector3[] gsum;
    int[] gcnt;

    /// <summary>Ortalama boya (0..1).</summary>
    public float Coverage => coat != null ? coat.Coverage : 0f;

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
        else coat.ClearSubmerged();
        Dry(dt);

        colorTimer -= dt;
        if (coat.dirty && colorTimer <= 0f)
        {
            coat.WriteColors();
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
        MeshFilter rice = RiceCoatingLayer.FindRice(anchor);
        if (rice == null || !rice.sharedMesh.isReadable || settings.coatingShader == null)
        {
            Debug.LogWarning("TemariRiverStain: Pirinç mesh'i okunamıyor ya da shader atanmamış; nehir boyaması kapalı.", this);
            failed = true;
            return;
        }

        coat = new RiceCoatingLayer(rice, softBody, 1704);
        coatMats = coat.CloneMaterials(settings.coatingShader, " (River)");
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

    // ------------------------------------------------------------------ boyama

    /// <summary>
    /// Tane merkezi deforme mesh'ten okunur (yumuşak gövde köşeleri her karede yazar), bu yüzden kafes ezildiğinde
    /// suya inen taneler boyanır. Köşe okuması yalnız su içindeyken yapılır.
    /// </summary>
    void Contact(float dt, float waterY)
    {
        Transform rt = coat.rice.transform;
        Matrix4x4 l2w = rt.localToWorldMatrix;
        float scale = rt.lossyScale.x;
        float surface = waterY - settings.contactDepth;
        coat.mesh.GetVertices(vbuf);
        float dip = settings.stainPerDip, perSecond = settings.stainPerSecond * dt;
        int[] vertexGroup = coat.vertexGroup;
        float[] reach = coat.groupReach;
        int groups = coat.groupCenter.Length;
        if (gsum == null) { gsum = new Vector3[groups]; gcnt = new int[groups]; }
        System.Array.Clear(gsum, 0, gsum.Length); System.Array.Clear(gcnt, 0, gcnt.Length);
        for (int i = 0; i < vbuf.Count; i++) { int g = vertexGroup[i]; gsum[g] += vbuf[i]; gcnt[g]++; }
        var sum = gsum; var cnt = gcnt;
        for (int g = 0; g < groups; g++)
        {
            Vector3 w = l2w.MultiplyPoint3x4(sum[g] / Mathf.Max(1, cnt[g]));
            coat.Dip(g, w.y - reach[g] * scale < surface, dip, perSecond);
        }
    }

    /// <summary>Sudan çıkan tane fadeSeconds içinde pirincin ilk haline döner (RiceCoatingLayer.Dry).</summary>
    void Dry(float dt)
    {
        coat.Dry(dt,
            Mathf.Max(0.1f, settings.fadeSeconds),
            Mathf.Clamp(settings.fadeVariation, 0f, 0.8f),
            Mathf.Clamp(settings.wetFadeFraction, 0.1f, 1f));
    }
}
