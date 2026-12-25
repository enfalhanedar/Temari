using UnityEngine;

/// <summary>
/// Pirinç tanelerinin geçici sıvı kaplaması (yalnız görsel); soya sosu (TemariSoyCoating) ve Sakura nehri (TemariRiverStain) ortak kullanır.
/// - Her tane (RiceGrainGroups grubu) ayrı takip edilir. Sıvıya giren tanede boya birikir: yeni girişte dip, içeride kaldıkça saniye başına.
/// - Sıvıdan çıkan tane kendi gecikmesiyle solar (önce ıslaklık, sonra boya) ve toplam süre içinde ilk haline döner. Yeniden giriş tazeler.
/// - Değerler köşe renklerine yazılır (R = 1 - boya, G = 1 - ıslaklık, B = tane başına rastgelelik).
/// "Tane sıvının içinde mi" kararı, güncelleme zamanlaması ve materyal değerleri bileşenlerde kalır.
/// </summary>
public sealed class RiceCoatingLayer
{
    public readonly MeshFilter rice;
    public readonly Mesh mesh;

    // Tane (grup) verileri
    public int[] vertexGroup;
    public Vector3[] groupCenter;     // mesh uzayında
    public float[] groupReach;        // merkezden en alt noktaya yaklaşık uzaklık (mesh uzayı)
    public float[] stain, wet, absorb;
    public float[] peak, dryTime, delay;   // çıkıştaki boya, çıkıştan beri geçen süre, solmaya başlama gecikmesi (0..1)
    public bool[] submerged;
    public byte[] noise;
    public bool dirty, anySubmerged;
    readonly Color32[] colors;

    /// <summary>Ortalama kaplama (0..1); WriteColors'ta güncellenir.</summary>
    public float Coverage { get; private set; }

    /// <summary>Pirinç: ToppingAnchor altında en çok köşeli mesh (malzeme parçaları değil). Yoksa null.</summary>
    public static MeshFilter FindRice(Transform anchor)
    {
        MeshFilter rice = null;
        foreach (MeshFilter f in anchor.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null || f.GetComponentInParent<ToppingPart>() != null) continue;
            if (rice == null || f.sharedMesh.vertexCount > rice.sharedMesh.vertexCount) rice = f;
        }
        return rice;
    }

    /// <summary>
    /// Kaplamayı kurar. Yumuşak gövde yoksa mesh asset'ini değiştirmemek için kopya alınır; varsa onun mesh kopyasına yazılır.
    /// Tane başına emme, rastgelelik ve gecikme <paramref name="seed"/> ile grup sırasında dağıtılır.
    /// </summary>
    public RiceCoatingLayer(MeshFilter rice, TemariSoftBody softBody, int seed)
    {
        this.rice = rice;
        mesh = rice.sharedMesh;
        if (softBody == null || !softBody.enabled)
        {
            mesh = Object.Instantiate(mesh);
            rice.sharedMesh = mesh;
        }

        BuildGroups(mesh, seed);
        colors = new Color32[mesh.vertexCount];
        for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, noise[vertexGroup[i]], 255);
        mesh.SetColors(colors);
    }

    void BuildGroups(Mesh m, int seed)
    {
        Vector3[] verts = m.vertices;
        int count = verts.Length;
        vertexGroup = RiceGrainGroups.Build(m, verts, RiceGrainGroups.CoreMode.SeparateIfMultiSubmesh, out groupCenter);

        int groups = groupCenter.Length;
        groupReach = new float[groups];
        stain = new float[groups]; wet = new float[groups]; absorb = new float[groups];
        submerged = new bool[groups]; noise = new byte[groups];
        peak = new float[groups]; dryTime = new float[groups]; delay = new float[groups];
        for (int i = 0; i < count; i++)
        {
            int g = vertexGroup[i];
            groupReach[g] = Mathf.Max(groupReach[g], (verts[i] - groupCenter[g]).magnitude);
        }
        var random = new System.Random(seed);
        for (int g = 0; g < groups; g++)
        {
            // Taneler sıvıyı farklı emer: organik, lekeli görünüm.
            absorb[g] = 0.6f + (float)random.NextDouble() * 0.5f;
            noise[g] = (byte)random.Next(0, 256);
            delay[g] = (float)random.NextDouble();
            groupReach[g] *= 0.6f;
        }
    }

    // Soft Cartoon pirincinin görünüm değerleri: iki shader da taşıyorsa kopyalanır, ilk temasta görünüm atlamaz.
    static readonly int ShadeTint = Shader.PropertyToID("_ShadeTint");
    static readonly int[] LookFloats = System.Array.ConvertAll(new[] { "_RampCenter", "_RampSoft", "_Sheen", "_Rim", "_Split", "_Scatter",
        "_Richness", "_Brightness", "_MipBias" }, Shader.PropertyToID);

    /// <summary>
    /// Pirincin materyallerini kaplama shader'ına geçirir; orijinal renk, doku ve parlaklık korunur. Kopyalar renderer'a atanır
    /// ve döndürülür (kaynağı boş olan yuva boş kalır). Kaplama değerlerini (renk, güç, ıslaklık) çağıran yazar.
    /// </summary>
    public Material[] CloneMaterials(Shader shader, string nameSuffix)
    {
        Renderer r = rice.GetComponent<Renderer>();
        Material[] mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            Material src = mats[i];
            if (src == null) continue;
            var m = new Material(shader) { name = src.name + nameSuffix };
            if (src.HasProperty("_Color")) m.SetColor("_Color", src.GetColor("_Color"));
            if (src.HasProperty("_MainTex") && src.GetTexture("_MainTex") != null) m.SetTexture("_MainTex", src.GetTexture("_MainTex"));
            if (src.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", src.GetFloat("_Glossiness"));
            if (src.HasProperty("_Metallic")) m.SetFloat("_Metallic", src.GetFloat("_Metallic"));
            foreach (int id in LookFloats) if (src.HasProperty(id) && m.HasProperty(id)) m.SetFloat(id, src.GetFloat(id));
            if (src.HasProperty(ShadeTint) && m.HasProperty(ShadeTint)) m.SetColor(ShadeTint, src.GetColor(ShadeTint));
            mats[i] = m;
        }
        r.sharedMaterials = mats;
        return mats;
    }

    /// <summary>
    /// Bir tanenin bu karedeki sıvı teması. İçerideyse boya birikir (yeni girişte <paramref name="dip"/>, kaldıkça
    /// <paramref name="perSecond"/>; ikisi de tanenin emmesiyle çarpılır) ve solma baştan başlar (birikmiş boya korunur).
    /// </summary>
    public void Dip(int g, bool inside, float dip, float perSecond)
    {
        if (inside)
        {
            float a = absorb[g];
            float s = stain[g];
            if (!submerged[g]) s += (1f - s) * dip * a;      // yeni dalış
            s += (1f - s) * perSecond * a;                    // sıvının içinde kaldıkça
            stain[g] = Mathf.Min(1f, s);
            peak[g] = stain[g];
            dryTime[g] = 0f;
            wet[g] = 1f;
            dirty = true;
        }
        submerged[g] = inside;
        anySubmerged |= inside;
    }

    /// <summary>Top sıvıdan çıktı: son karede içeride kalan taneler de kurumaya başlar.</summary>
    public void ClearSubmerged()
    {
        if (!anySubmerged) return;
        System.Array.Clear(submerged, 0, submerged.Length);
        anySubmerged = false;
    }

    /// <summary>
    /// Sıvıdan çıkan tane, kendi rastgele gecikmesinden (delay × variation × total) sonra yumuşakça solar. Islaklık
    /// önce (wetFraction), boya sonra geçer; her tane <paramref name="total"/> saniye içinde ilk haline döner.
    /// Değerler çağıran tarafından sınırlanmış gelir.
    /// </summary>
    public void Dry(float dt, float total, float variation, float wetFraction)
    {
        float span = total * (1f - variation);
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

    /// <summary>Coverage'ı günceller ve boya/ıslaklığı köşe renklerine yazar.</summary>
    public void WriteColors()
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
