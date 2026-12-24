using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pirinç kafesi (v2): SoftBodySettings.riceMass ve riceLattice açıkken çalışır; kapalıysa v1 ya da orijinal yol kullanılır.
/// Topa bağlı 162 düğümlü hacimsel bir kafes vardır. Her düğüm, katı pozdan bir kayma, bir hız ve plastik bir hafıza taşır:
/// - Hız değişiminde (iniş, zıplama, dash, çarpma) kütle yerel olarak geride kalır; sönüm salınımsızdır (jöle yok).
/// - Temas düzlemleri (yer ve duvar) düğümleri durdurur; hacim düzeltmesi sıkışan kütleyi yanlara dağıtır.
/// - Kalkışta alt yüzey kısa süre yere yapışık kalır; deformasyonun bir kısmı hafızaya geçer ve yavaş silinir.
/// - Taneler kafesle birlikte kayar, deforme yüzeye göre eğilir, sıkışınca yassılır, yayılır ve hafifçe döner.
/// Elipsoid ölçekleme yoktur. Yalnızca görseldir; Rigidbody, collider ve hareket değişmez.
/// </summary>
public partial class TemariSoftBody
{
    const int SkinK = 6;
    const int MaxContacts = 6;

    bool latticeBuilt;
    int nodeCount;
    Vector3[] nodeDir;                 // topun yerel uzayında birim yön
    int[] nodeTris, nbrStart, nbrIdx;
    float shellRadius, restVolume, nodeArea;
    float[] nodeNoise;

    Vector3[] nodeOff, nodeVel, nodeMem, nodeAnchor, nodeRigid, nodeNrm, nodeRigidN, nodeGoal, nodeTmp;
    float[] nodeStick, nodePen, nodeComp;
    bool[] nodeHit;
    Vector3 latticePrevVel, prevVelForImpact;
    float[] spreadWeight;
    bool latticeHasPrev;

    // İniş / kalkış tepkisi (SoftBodySettings "Kafes iniş/kalkış"; varsayılanlarda kullanılmaz).
    float latAirTime;                  // temassız geçen süre (iniş yalnız havadan sonra)
    float latLandTimer;                // inişten sonraki yumuşama süresi
    float latTakeoffTimer;             // kalkış tutunma süresi
    Vector3 latPendingKick;            // üst tanelere gecikmeli verilecek hız
    float latPendingTime;

    // Tane kafes bağları ve her karede hesaplanan dönüşümleri (pirinç mesh uzayı).
    int[] grainSkinIdx;
    float[] grainSkinW;
    float[] grainA, grainB;            // 9'ar: konum ve normal matrisi
    Vector3[] grainT;

    // Temaslar (fizik adımından).
    readonly Vector3[] contactPoint = new Vector3[MaxContacts], contactNormal = new Vector3[MaxContacts];
    int contactCount;
    float contactStamp = -1f;

    // Süren temas yüzeyleri (zemin ve duvarlar ayrı izlenir): uyum birikimi ve soyulma.
    const int MaxSurf = 4;
    readonly Vector3[] surfN = new Vector3[MaxSurf], surfP = new Vector3[MaxSurf];
    readonly float[] surfSeat = new float[MaxSurf];
    readonly float[] surfW = new float[MaxSurf];
    readonly bool[] surfLive = new bool[MaxSurf];
    float latGroundSeat;
    float[] nodeStickW;

    // Hedef başına kafes bağı.
    readonly Dictionary<Target, Skin> skins = new Dictionary<Target, Skin>();
    class Skin { public int[] idx; public float[] w; public int[] best; }
    float[] bufX, bufY, bufZ, bufRot;

    /// <summary>Kafes düğümleri için temas noktalarını toplar (her fizik adımında yenilenir).</summary>
    void RecordContact(Vector3 point, Vector3 normal)
    {
        if (contactStamp != Time.fixedTime) { contactStamp = Time.fixedTime; contactCount = 0; }
        for (int i = 0; i < contactCount; i++)
            if (Vector3.Dot(contactNormal[i], normal) > 0.97f) return;
        if (contactCount < MaxContacts)
        {
            contactPoint[contactCount] = point;
            contactNormal[contactCount] = normal;
            contactCount++;
        }
    }

    void ResetLattice()
    {
        latticeHasPrev = false;
        latLandTimer = latTakeoffTimer = latPendingTime = latAirTime = 0f;
        latPendingKick = Vector3.zero;
        if (!latticeBuilt) return;
        System.Array.Clear(nodeOff, 0, nodeCount);
        System.Array.Clear(nodeVel, 0, nodeCount);
        System.Array.Clear(nodeMem, 0, nodeCount);
        System.Array.Clear(nodeStick, 0, nodeCount);
        System.Array.Clear(surfSeat, 0, MaxSurf);
        System.Array.Clear(surfW, 0, MaxSurf);
        latGroundSeat = 0f;
        System.Array.Clear(nodeComp, 0, nodeCount);
    }

    // ------------------------------------------------------------------ kurulum

    void BuildLattice()
    {
        latticeBuilt = true;
        Icosphere(2, out nodeDir, out nodeTris);
        nodeCount = nodeDir.Length;

        var sets = new HashSet<int>[nodeCount];
        for (int i = 0; i < nodeCount; i++) sets[i] = new HashSet<int>();
        for (int f = 0; f < nodeTris.Length; f += 3)
        {
            int a = nodeTris[f], b = nodeTris[f + 1], c = nodeTris[f + 2];
            sets[a].Add(b); sets[a].Add(c); sets[b].Add(a); sets[b].Add(c); sets[c].Add(a); sets[c].Add(b);
        }
        nbrStart = new int[nodeCount + 1];
        var list = new List<int>();
        float edgeAngle = 0f;
        int edges = 0;
        for (int i = 0; i < nodeCount; i++)
        {
            nbrStart[i] = list.Count;
            foreach (int j in sets[i])
            {
                list.Add(j);
                edgeAngle += Mathf.Acos(Mathf.Clamp(Vector3.Dot(nodeDir[i], nodeDir[j]), -1f, 1f));
                edges++;
            }
        }
        nbrStart[nodeCount] = list.Count;
        nbrIdx = list.ToArray();
        edgeAngle /= Mathf.Max(1, edges);

        // Kabuk yarıçapı: pirinç köşelerinin merkeze ortanca uzaklığı (tane uçları bunun dışında kalır).
        Vector3 center = transform.position + VisualOffset;
        shellRadius = radius * 0.92f;
        if (riceTarget != null)
        {
            Matrix4x4 l = riceTarget.filter.transform.localToWorldMatrix;
            var d = new float[riceTarget.rest.Length];
            for (int i = 0; i < d.Length; i++) d[i] = (l.MultiplyPoint3x4(riceTarget.rest[i]) - center).magnitude;
            System.Array.Sort(d);
            shellRadius = Mathf.Max(0.05f, d[d.Length / 2]);
        }
        restVolume = 0f;
        for (int f = 0; f < nodeTris.Length; f += 3)
        {
            Vector3 a = nodeDir[nodeTris[f]] * shellRadius, b = nodeDir[nodeTris[f + 1]] * shellRadius, c = nodeDir[nodeTris[f + 2]] * shellRadius;
            restVolume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6f;
        }
        nodeArea = 4f * Mathf.PI * shellRadius * shellRadius / nodeCount;

        nodeNoise = new float[nodeCount];
        for (int i = 0; i < nodeCount; i++) nodeNoise[i] = Noise(nodeDir[i] * 1.4f);
        nodeOff = new Vector3[nodeCount]; nodeVel = new Vector3[nodeCount]; nodeMem = new Vector3[nodeCount];
        nodeAnchor = new Vector3[nodeCount]; nodeRigid = new Vector3[nodeCount]; nodeNrm = new Vector3[nodeCount];
        nodeRigidN = new Vector3[nodeCount]; nodeGoal = new Vector3[nodeCount]; nodeTmp = new Vector3[nodeCount];
        nodeStick = new float[nodeCount]; nodeStickW = new float[nodeCount]; nodePen = new float[nodeCount]; nodeComp = new float[nodeCount];
        nodeHit = new bool[nodeCount];
        spreadWeight = new float[nodeCount];

        // Köşe ve tane bağları topun yerel uzayındaki yöne göre (top döndükçe birlikte döner).
        float sigma = edgeAngle * 0.75f;
        Matrix4x4 toBall = transform.worldToLocalMatrix;
        float shellLocal = shellRadius / Mathf.Max(1e-4f, transform.lossyScale.x);
        var scratchD = new float[nodeCount];
        skinSigma = sigma; skinShellLocal = shellLocal; skinScratch = scratchD;   // RebindLatticeSkin aynı değerleri kullanır
        foreach (Target t in targets)
        {
            Matrix4x4 m = toBall * t.filter.transform.localToWorldMatrix;
            var s = new Skin { idx = new int[t.rest.Length * SkinK], w = new float[t.rest.Length * SkinK], best = new int[t.rest.Length] };
            for (int i = 0; i < t.rest.Length; i++)
                s.best[i] = SkinPoint(m.MultiplyPoint3x4(t.rest[i]), shellLocal, sigma, s.idx, s.w, i, scratchD);
            skins[t] = s;
        }
        if (riceTarget != null && grainRest != null)
        {
            int n = grainRest.Length;
            grainSkinIdx = new int[n * SkinK];
            grainSkinW = new float[n * SkinK];
            grainA = new float[n * 9];
            grainB = new float[n * 9];
            grainT = new Vector3[n];
            Matrix4x4 m = toBall * riceTarget.filter.transform.localToWorldMatrix;
            for (int g = 0; g < n; g++) SkinPoint(m.MultiplyPoint3x4(grainRest[g]), shellLocal, sigma, grainSkinIdx, grainSkinW, g, scratchD);
        }
    }

    // Kurulumdaki bağ parametreleri (Rebind aynı değerlerle yeniden bağlar).
    float skinSigma, skinShellLocal;
    float[] skinScratch;

    // ------------------------------------------------------------------ kafes örnekleme kancası (salt okunur)

    /// <summary>Kafes örnekleme için bir noktanın bağ sayısı (düğüm/ağırlık dizilerinde nokta başına ayrılan yer).</summary>
    public const int LatticeSkinK = SkinK;

    /// <summary>
    /// İsteğe bağlı kanca (kimse çağırmazsa davranış aynıdır). Kafes kurulduysa true: noktalar bağlanabilir ve
    /// <see cref="LatticeDisplacement"/> geçerli kaymayı verir. Yalnız riceLattice açıkken (arena) kurulur.
    /// </summary>
    public bool LatticeReady => latticeBuilt && nodeOff != null && skinScratch != null;

    /// <summary>
    /// Kanca: topun yerel uzayındaki bir noktayı köşelerle aynı kuralla (en yakın SkinK düğüm, açısal Gauss ağırlığı,
    /// kabuk içi azaltma) kafese bağlar. idx/w en az (slot + 1) * LatticeSkinK uzunluğunda olmalıdır. Kafes yoksa false.
    /// Yalnız kurulumda ya da yer değişiminde çağrılır (düğüm sayısı kadar iç çarpım).
    /// </summary>
    public bool BindLatticePoint(Vector3 ballLocal, int[] idx, float[] w, int slot)
    {
        if (!LatticeReady) return false;
        SkinPoint(ballLocal, skinShellLocal, skinSigma, idx, w, slot, skinScratch);
        return true;
    }

    /// <summary>
    /// Kanca: bağlanmış bir noktanın bu karedeki dünya uzayı kafes kayması (köşelere yazılanla aynı ağırlıklı toplam;
    /// tane hareketi ve zemin güvenlik itmesi dahil değildir). Kafes yoksa sıfır. Ayırma yapmaz.
    /// </summary>
    int activeContactPlanes;   // son kafes adımındaki etkin temas düzlemi sayısı (salt okunur kanca için)

    /// <summary>Kanca (salt okunur): son kafes adımında pirinci yassılaştıran temas düzlemi sayısı (zemin, duvar). Kafes yoksa 0.</summary>
    public int LatticeContactCount => LatticeReady ? activeContactPlanes : 0;

    /// <summary>Kanca (salt okunur): i. temas düzlemi (dünya uzayı; nokta collider yüzeyinde, normal topa doğru).</summary>
    public void GetLatticeContact(int i, out Vector3 point, out Vector3 normal)
    {
        point = contactPoint[i];
        normal = contactNormal[i];
    }

    public Vector3 LatticeDisplacement(int[] idx, float[] w, int slot)
    {
        if (!LatticeReady) return Vector3.zero;
        int o = slot * SkinK;
        Vector3 d = Vector3.zero;
        for (int k = 0; k < SkinK; k++)
        {
            int j = idx[o + k];
            if (j >= 0) d += nodeOff[j] * w[o + k];
        }
        return d;
    }

    /// <summary>Rebind kancası: tek bir hedefin kafes bağını güncel dinlenme köşelerinden yeniden kurar.</summary>
    void RebindLatticeSkin(Target t)
    {
        if (!latticeBuilt) return;   // kafes henüz kurulmadı: kurulunca güncel köşelerden bağlanır
        Matrix4x4 m = transform.worldToLocalMatrix * t.filter.transform.localToWorldMatrix;
        int n = t.rest.Length;
        if (!skins.TryGetValue(t, out Skin s) || s.best.Length != n)
        {
            s = new Skin { idx = new int[n * SkinK], w = new float[n * SkinK], best = new int[n] };
            skins[t] = s;
        }
        for (int i = 0; i < n; i++)
            s.best[i] = SkinPoint(m.MultiplyPoint3x4(t.rest[i]), skinShellLocal, skinSigma, s.idx, s.w, i, skinScratch);
    }

    /// <summary>En yakın SkinK düğüme açısal Gauss ağırlığı; kabuğun içindeki noktalar daha az kayar. En yakın düğümü döndürür.</summary>
    int SkinPoint(Vector3 p, float shellLocal, float sigma, int[] idx, float[] w, int slot, float[] dots)
    {
        float len = p.magnitude;
        Vector3 dir = len > 1e-6f ? p / len : Vector3.up;
        for (int j = 0; j < nodeCount; j++) dots[j] = Vector3.Dot(dir, nodeDir[j]);
        int o = slot * SkinK;
        for (int k = 0; k < SkinK; k++) { idx[o + k] = -1; w[o + k] = -2f; }
        for (int j = 0; j < nodeCount; j++)
        {
            float d = dots[j];
            if (d <= w[o + SkinK - 1]) continue;
            int k = SkinK - 1;
            while (k > 0 && w[o + k - 1] < d) { w[o + k] = w[o + k - 1]; idx[o + k] = idx[o + k - 1]; k--; }
            w[o + k] = d; idx[o + k] = j;
        }
        float radial = Mathf.Clamp01(len / Mathf.Max(1e-4f, shellLocal));
        radial = radial * radial * (3f - 2f * radial);
        float sum = 0f;
        for (int k = 0; k < SkinK; k++)
        {
            float a = Mathf.Acos(Mathf.Clamp(w[o + k], -1f, 1f)) / sigma;
            w[o + k] = Mathf.Exp(-a * a);
            sum += w[o + k];
        }
        for (int k = 0; k < SkinK; k++) w[o + k] = w[o + k] / sum * radial;
        return idx[o];
    }

    static void Icosphere(int subdivisions, out Vector3[] verts, out int[] tris)
    {
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        var v = new List<Vector3>
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
        var f = new List<int>
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };
        for (int s = 0; s < subdivisions; s++)
        {
            var cache = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (cache.TryGetValue(key, out int m)) return m;
                v.Add(((v[a] + v[b]) * 0.5f).normalized);
                cache[key] = v.Count - 1;
                return v.Count - 1;
            }
            var nf = new List<int>(f.Count * 4);
            for (int i = 0; i < f.Count; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            f = nf;
        }
        // Dışa bakan sarım.
        for (int i = 0; i < f.Count; i += 3)
        {
            Vector3 a = v[f[i]], b = v[f[i + 1]], c = v[f[i + 2]];
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) { int x = f[i + 1]; f[i + 1] = f[i + 2]; f[i + 2] = x; }
        }
        verts = v.ToArray();
        tris = f.ToArray();
    }

    // ------------------------------------------------------------------ her kare

    /// <summary>Bir karelik kafes adımında bölümler arasında paylaşılan değerler (yalnız bu karede geçerli).</summary>
    struct LatticeFrame
    {
        public SoftBodySettings s;
        public float dt;
        public Vector3 center;
        public Quaternion rot;
        public float R, floatW, grounded;
        public Vector3 n, v;
        public float landW;
        public bool takeoffActive;
        public float vtm;
        public int planes;
        public float margin, adhesionReach, adhesionPull, stickTime, softRelease;
        public bool contactFx;
    }

    void ApplyLattice(float dt)
    {
        if (!latticeBuilt) BuildLattice();
        LatticeFrame f = BeginLatticeFrame(dt);
        ApplyVelocityChange(ref f);
        ApplyPendingKick(ref f);
        AdvanceLandingTakeoff(ref f);
        BuildLatticeGoals(ref f);
        PrepareLatticeContacts(ref f);
        IntegrateLattice(ref f);
        float maxDisp = UpdateLatticeMemory(ref f);
        UpdateLatticeNormalsAndCompression(ref f);

        UpdateLatticeGrains(dt);

        if (maxDisp < 1e-4f && grainMax < 1e-3f)
        {
            foreach (Target t in targets) if (!t.atRest) Restore(t);
            return;
        }

        WriteLatticeTargets(ref f);
    }

    /// <summary>Karenin ortak değerleri ve düğümlerin katı pozu.</summary>
    LatticeFrame BeginLatticeFrame(float dt)
    {
        var f = new LatticeFrame();
        f.dt = dt;
        f.s = settings;
        f.center = transform.position + VisualOffset;
        f.rot = transform.rotation;
        f.R = radius;
        f.floatW = Mathf.Clamp01(FloatWeight);
        f.grounded = contactWeight * (1f - f.floatW);
        f.n = supportNormal;
        Quaternion rot = f.rot;

        for (int i = 0; i < nodeCount; i++)
        {
            nodeRigidN[i] = rot * nodeDir[i];
            nodeRigid[i] = nodeRigidN[i] * shellRadius;
        }
        return f;
    }

    // 1) Hız değişimi: kütle, değişimin önündeki tarafta geride kalır (iniş: üst çöker; dash: ön sıkışır).
    void ApplyVelocityChange(ref LatticeFrame f)
    {
        SoftBodySettings s = f.s;
        float dt = f.dt;
        Vector3 v = rb.velocity;
        f.v = v;
        if (!latticeHasPrev) { latticePrevVel = v; latticeHasPrev = true; }
        Vector3 dv = v - latticePrevVel - Physics.gravity * dt * (1f - contactWeight);
        latticePrevVel = v;
        float dvm = dv.magnitude;
        if (dvm > 30f) dvm = 0f;   // ışınlanma / respawn
        bool recent = Time.time - lastContactTime <= Time.fixedDeltaTime * 2f + 0.01f;
        float airBefore = latAirTime;
        latAirTime = recent ? 0f : latAirTime + dt;
        if (dvm > 0.05f)
        {
            Vector3 k = dv / dvm;
            // Çarpma: hız bir temas yüzeyine doğruyken kesilir. Kütle temasa doğru çöker (önde kalan taraf geride kalır).
            // İtiş (zıplama, dash, boost): arka taraf geride kalır ve uzar.
            bool impact = false, groundImpact = false;
            if (recent)
                for (int c = 0; c < contactCount; c++)
                    if (Vector3.Dot(prevVelForImpact, contactNormal[c]) < -1f && Vector3.Dot(k, contactNormal[c]) > 0.4f)
                    {
                        impact = true;
                        if (contactNormal[c].y > 0.5f) groundImpact = true;
                    }
            // İniş: havadan yere (tümsek ve yuvarlanma değil). Kalkış: yerden belirgin yukarı itiş (zıplama, mochi).
            bool landing = groundImpact && airBefore > 0.06f && dvm >= s.landingMinSpeed;
            bool takeoff = !impact && s.takeoffClingTime > 0f && dv.y >= s.takeoffMinSpeed && contactWeight > 0.3f;
            float gain = impact ? s.inertia : (takeoff && s.takeoffInertia > 0f ? s.takeoffInertia : s.launchInertia);
            float sign = impact ? 1f : -1f;
            float defer = landing && s.landingUpperDelay > 0f ? s.landingUpperShare : 0f;
            float carry = landing ? s.landingMassCarry : 0f;
            for (int i = 0; i < nodeCount; i++)
            {
                float lag = Mathf.Clamp01(0.5f + 0.5f * sign * Vector3.Dot(nodeRigidN[i], k));
                lag = lag * lag * (1f + 0.35f * nodeNoise[i]);
                // carry: kütlenin tamamı temasa doğru yoluna devam eder (taban düzleme yayılır, yanlar şişer).
                nodeVel[i] -= dv * (gain * lag * (1f - defer) + carry * (1f + 0.15f * nodeNoise[i]));
            }
            if (landing)
            {
                if (s.landingBulge > 0f)
                {
                    // Alt yanlar (tabanın biraz üstü) temas düzleminde dışa taşar.
                    Vector3 up = k;
                    for (int i = 0; i < nodeCount; i++)
                    {
                        float hb = (Vector3.Dot(nodeRigidN[i], up) + 1f) * 0.5f;   // 0 alt, 1 üst
                        float band = Mathf.Exp(-((hb - 0.35f) * (hb - 0.35f)) / 0.03f);
                        Vector3 side = nodeRigidN[i] - up * Vector3.Dot(nodeRigidN[i], up);
                        nodeVel[i] += side * (dvm * s.landingBulge * band * (1f + 0.3f * nodeNoise[i]));
                    }
                }
                if (defer > 0f) { latPendingKick += dv * (gain * defer); latPendingTime = s.landingUpperDelay; }
                latLandTimer = s.landingSoftTime;
            }
            if (takeoff)
            {
                latTakeoffTimer = s.takeoffClingTime;
                for (int i = 0; i < nodeCount; i++)
                    if (nodeStick[i] > 0f) nodeStick[i] = Mathf.Max(nodeStick[i], s.takeoffClingTime);
            }
        }
        prevVelForImpact = v;
    }

    /// <summary>Üst tanelerin gecikmeli çöküşü: kalan pay, süre boyunca yükseklikle ağırlıklı verilir.</summary>
    void ApplyPendingKick(ref LatticeFrame f)
    {
        float dt = f.dt;
        if (latPendingTime > 0f)
        {
            float fr = Mathf.Min(1f, dt / latPendingTime);
            Vector3 part = latPendingKick * fr;
            latPendingKick -= part;
            latPendingTime -= dt;
            float pm = part.magnitude;
            if (pm > 1e-4f)
            {
                Vector3 k = part / pm;
                for (int i = 0; i < nodeCount; i++)
                {
                    float lag = Mathf.Clamp01(0.5f + 0.5f * Vector3.Dot(nodeRigidN[i], k));
                    nodeVel[i] -= part * (lag * lag * lag * (1f + 0.35f * nodeNoise[i]));
                }
            }
            if (latPendingTime <= 0f) latPendingKick = Vector3.zero;
        }
    }

    /// <summary>İniş yumuşaması (inişte 1, landingSoftTime içinde 0'a iner) ve kalkış tutunma süresi.</summary>
    void AdvanceLandingTakeoff(ref LatticeFrame f)
    {
        SoftBodySettings s = f.s;
        float dt = f.dt;
        // Yumuşama ağırlığı: inişte 1, landingSoftTime içinde 0'a (onaylı değerlere) iner.
        float landW = 0f;
        if (latLandTimer > 0f && s.landingSoftTime > 0f)
        {
            float u = latLandTimer / s.landingSoftTime;
            landW = u * u * (3f - 2f * u);
            latLandTimer -= dt;
        }
        bool takeoffActive = latTakeoffTimer > 0f;
        if (takeoffActive) latTakeoffTimer -= dt;
        f.landW = landW;
        f.takeoffActive = takeoffActive;
    }

    // 2) Hedef: hafıza + ağırlıkla çökme (alt sıkışır, üst bütün halinde iner) + hız yönünün arkasında uzama.
    void BuildLatticeGoals(ref LatticeFrame f)
    {
        SoftBodySettings s = f.s;
        Quaternion rot = f.rot;
        float R = f.R, grounded = f.grounded;
        Vector3 n = f.n, v = f.v;
        Vector3 tailDir = Vector3.zero;
        float tail = 0f;
        Vector3 vt = grounded > 0.5f ? v - Vector3.Project(v, n) : v;
        float vtm = vt.magnitude;
        if (vtm > 0.05f)
        {
            tailDir = -vt / vtm;
            tail = vtm * (grounded > 0.5f ? s.rollTail : s.airTail);
        }
        bool dashing = dashHold > 0f || (controller != null && controller.IsDashing);
        if (dashing && vtm > 0.05f) tail += s.dashTail;
        tail = Mathf.Min(tail, s.maxTail) * R;
        float sag = s.restSag * R * grounded;
        float organic = s.organicStretch;
        for (int i = 0; i < nodeCount; i++)
        {
            Vector3 g = rot * nodeMem[i];
            if (sag > 1e-5f)
            {
                float ht = (Vector3.Dot(nodeRigidN[i], n) + 1f) * 0.5f;
                float w = Mathf.Clamp01(ht / s.sagReach);
                w = w * w * (3f - 2f * w);
                g -= n * (sag * w * (1f + 0.3f * organic * nodeNoise[i]));
            }
            if (tail > 1e-5f)
            {
                float a = Vector3.Dot(nodeRigidN[i], tailDir);
                if (a > 0f) g += tailDir * (tail * a * Mathf.Sqrt(a) * (1f + organic * nodeNoise[i]));
            }
            nodeGoal[i] = g;
            nodePen[i] = 0f;
            nodeHit[i] = false;

            // Hacim ağırlığı: yerdeyken alt yanlarda (tabanın biraz üstü) toplanır; havada her yerde eşittir.
            float hb = (Vector3.Dot(nodeRigidN[i], n) + 1f) * 0.5f;            // 0 alt, 1 üst
            float band = Mathf.Exp(-((hb - 0.28f) * (hb - 0.28f)) / 0.018f);
            float lowerW = Mathf.Lerp(1f, 0.08f + band, s.lowerSpreadBias * grounded);
            spreadWeight[i] = lowerW;
        }
        f.vtm = vtm;
    }

    /// <summary>Etkin temas düzlemleri ve yapışma değerleri; 2b) yerel temas yayılması.</summary>
    void PrepareLatticeContacts(ref LatticeFrame f)
    {
        SoftBodySettings s = f.s;
        float dt = f.dt, R = f.R, floatW = f.floatW, vtm = f.vtm;
        Vector3 center = f.center, v = f.v;
        bool takeoffActive = f.takeoffActive;
        // Etkin temas düzlemleri.
        bool touching = Time.time - lastContactTime <= Time.fixedDeltaTime * 2f + 0.01f && floatW < 0.5f;
        int planes = touching ? contactCount : 0;
        activeContactPlanes = planes;
        float margin = Mathf.Max(0f, R - shellRadius);
        float speed = v.magnitude;
        float adhesionReach = s.adhesionReach * R;
        float adhesionPull = s.adhesionStrength / (1f + speed * 0.12f);
        float stickTime = s.adhesionTime;
        if (takeoffActive)
        {
            // Kalkış: alt kütle hızla zayıflamayan, daha uzağa uzanan bir çekişle kısa süre yerde kalır.
            adhesionPull = Mathf.Min(0.95f, s.adhesionStrength * s.takeoffAdhesionScale);
            adhesionReach *= s.takeoffReachScale;
            stickTime = Mathf.Max(s.adhesionTime, s.takeoffClingTime);
        }

        // 2b) Yerel temas yayılması: yüzeye yakın düğümler yüzeye uyar, sıkışan pirinç yüzey boyunca yana taşar.
        bool contactFx = s.contactSpread > 0f || s.contactConformity > 0f || s.contactAdhesionGain > 0f || s.contactWallAdhesion > 0f;
        if (contactFx) ApplyContactPatches(s, dt, center, planes, margin, vtm, R);
        else { latGroundSeat = 0f; System.Array.Clear(surfW, 0, MaxSurf); System.Array.Clear(surfSeat, 0, MaxSurf); }
        if (latGroundSeat > 0f && s.contactAdhesionGain > 0f)
            adhesionPull = Mathf.Min(0.95f, adhesionPull * (1f + s.contactAdhesionGain * latGroundSeat));
        float softRelease = takeoffActive ? s.takeoffSoftRelease : 0f;
        if (contactFx) softRelease = Mathf.Max(softRelease, s.contactSoftRelease);

        f.planes = planes;
        f.margin = margin;
        f.adhesionReach = adhesionReach;
        f.adhesionPull = adhesionPull;
        f.stickTime = stickTime;
        f.softRelease = softRelease;
        f.contactFx = contactFx;
    }

    // 3) Alt adımlar: aşırı sönümlü yay, kohezyon, hacim, sınır, temas ve yapışma.
    void IntegrateLattice(ref LatticeFrame f)
    {
        SoftBodySettings s = f.s;
        float dt = f.dt, landW = f.landW;
        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / SubStep), 1, 6);
        float h = dt / steps;
        float kStiff = s.latticeStiffness * Mathf.Lerp(1f, s.landingStiffnessScale, landW);
        float cDamp = 2f * s.latticeDamping * Mathf.Lerp(1f, s.landingDampingScale, landW) * Mathf.Sqrt(kStiff);
        float maxOff = s.maxOffset * f.R;
        float pullStep = 1f - Mathf.Pow(1f - f.adhesionPull, h * 60f);
        for (int step = 0; step < steps; step++)
        {
            StepLatticeSprings(h, kStiff, cDamp);
            if (s.cohesion > 0f) StepLatticeCohesion(s);
            if (s.volumeStiffness > 0f) StepLatticeVolume(s);
            StepLatticeContacts(ref f, h, maxOff, pullStep);
        }
    }

    void StepLatticeSprings(float h, float kStiff, float cDamp)
    {
        for (int i = 0; i < nodeCount; i++)
        {
            Vector3 a = (nodeGoal[i] - nodeOff[i]) * kStiff - nodeVel[i] * cDamp;
            nodeVel[i] += a * h;
            nodeOff[i] += nodeVel[i] * h;
        }
    }

    void StepLatticeCohesion(SoftBodySettings s)
    {
        for (int i = 0; i < nodeCount; i++)
        {
            Vector3 sum = Vector3.zero;
            int a = nbrStart[i], b = nbrStart[i + 1];
            for (int j = a; j < b; j++) sum += nodeOff[nbrIdx[j]];
            nodeTmp[i] = nodeOff[i] + (sum / (b - a) - nodeOff[i]) * s.cohesion;
        }
        System.Array.Copy(nodeTmp, nodeOff, nodeCount);
    }

    void StepLatticeVolume(SoftBodySettings s)
    {
        float vol = 0f;
        for (int f = 0; f < nodeTris.Length; f += 3)
        {
            int ia = nodeTris[f], ib = nodeTris[f + 1], ic = nodeTris[f + 2];
            vol += Vector3.Dot(nodeRigid[ia] + nodeOff[ia], Vector3.Cross(nodeRigid[ib] + nodeOff[ib], nodeRigid[ic] + nodeOff[ic])) / 6f;
        }
        float weightSum = 0f;
        for (int i = 0; i < nodeCount; i++) weightSum += spreadWeight[i] * (nodeHit[i] ? 0.1f : 1f);
        float delta = (restVolume - vol) / (nodeArea * weightSum) * s.volumeStiffness;
        for (int i = 0; i < nodeCount; i++)
        {
            Vector3 nn = nodeNrm[i].sqrMagnitude > 0.5f ? nodeNrm[i] : nodeRigidN[i];
            nodeOff[i] += nn * (delta * spreadWeight[i] * (nodeHit[i] ? 0.1f : 1f));
        }
    }

    /// <summary>Sınır, temas düzlemleri ve yapışma (bir alt adım).</summary>
    void StepLatticeContacts(ref LatticeFrame f, float h, float maxOff, float pullStep)
    {
        SoftBodySettings s = f.s;
        Vector3 center = f.center;
        int planes = f.planes;
        float margin = f.margin, adhesionReach = f.adhesionReach, stickTime = f.stickTime, softRelease = f.softRelease;
        bool takeoffActive = f.takeoffActive, contactFx = f.contactFx;
        for (int i = 0; i < nodeCount; i++)
        {
            if (nodeOff[i].sqrMagnitude > maxOff * maxOff) nodeOff[i] = nodeOff[i].normalized * maxOff;
            Vector3 x = center + nodeRigid[i] + nodeOff[i];
            bool hit = false;
            for (int c = 0; c < planes; c++)
            {
                Vector3 pn = contactNormal[c];
                float e = Vector3.Dot(x - contactPoint[c], pn) - margin;
                if (e >= 0f) continue;
                nodeOff[i] -= pn * e;
                x -= pn * e;
                float vn = Vector3.Dot(nodeVel[i], pn);
                if (vn < 0f) nodeVel[i] -= pn * vn;
                if (-e > nodePen[i]) nodePen[i] = -e;
                hit = true;
                if (pn.y > 0.5f) { nodeStick[i] = takeoffActive ? stickTime : s.adhesionTime; nodeAnchor[i] = x; nodeStickW[i] = 1f; }
                else if (s.contactWallAdhesion > 0f) { nodeStick[i] = s.adhesionTime; nodeAnchor[i] = x; nodeStickW[i] = s.contactWallAdhesion; }
            }
            if (hit) nodeHit[i] = true;
            else if (nodeStick[i] > 0f)
            {
                // Yapışma: alt yüzey kalkışta kısa süre yerde kalır; fazla uzarsa kopar.
                Vector3 pull = nodeAnchor[i] - x;
                if (pull.sqrMagnitude > adhesionReach * adhesionReach) nodeStick[i] = 0f;
                else
                {
                    float k = pullStep * Mathf.Min(1f, nodeStick[i] / Mathf.Max(1e-4f, stickTime));
                    if (contactFx) k *= nodeStickW[i];
                    if (softRelease > 0f)
                    {
                        // Kopma mesafesine yaklaşınca çekiş söner: tane yüzeyden yumuşakça ayrılır, geri fırlamaz.
                        float r = pull.magnitude / Mathf.Max(1e-4f, adhesionReach);
                        float fade = Mathf.Clamp01((r - 0.55f) / 0.45f);
                        k *= 1f - softRelease * fade * fade * (3f - 2f * fade);
                    }
                    nodeOff[i] += pull * k;
                    nodeStick[i] -= h;
                }
            }
        }
    }

    // 4) Hafıza: deformasyonun bir kısmı topun uzayına yazılır ve yavaş silinir (top dönerken iz taşınır).
    // Dönen değer: en büyük düğüm kayması (dinlenme kontrolü için).
    float UpdateLatticeMemory(ref LatticeFrame f)
    {
        SoftBodySettings s = f.s;
        float dt = f.dt, landW = f.landW;
        Quaternion inv = Quaternion.Inverse(f.rot);
        float memAttack = 1f - Mathf.Exp(-dt / (s.residualAttackTime * Mathf.Lerp(1f, s.landingMemoryAttackScale, landW)));
        float memDecay = Mathf.Exp(-dt / s.residualRecoveryTime);
        float maxDisp = 0f;
        for (int i = 0; i < nodeCount; i++)
        {
            Vector3 target = inv * nodeOff[i] * s.residualAmount;
            Vector3 m = nodeMem[i];
            if (target.sqrMagnitude > m.sqrMagnitude) m += (target - m) * memAttack;
            else m = target + (m - target) * memDecay;
            nodeMem[i] = m;
            float d2 = nodeOff[i].sqrMagnitude;
            if (d2 > maxDisp) maxDisp = d2;
        }
        return Mathf.Sqrt(maxDisp);
    }

    // 5) Deforme normaller ve sıkışma (temas basıncı + kütle merkezine göre içe kayma).
    void UpdateLatticeNormalsAndCompression(ref LatticeFrame f)
    {
        SoftBodySettings s = f.s;
        float R = f.R;
        for (int i = 0; i < nodeCount; i++) nodeTmp[i] = Vector3.zero;
        Vector3 mean = Vector3.zero;
        for (int i = 0; i < nodeCount; i++) mean += nodeOff[i];
        mean /= nodeCount;
        for (int fi = 0; fi < nodeTris.Length; fi += 3)
        {
            int ia = nodeTris[fi], ib = nodeTris[fi + 1], ic = nodeTris[fi + 2];
            Vector3 a = nodeRigid[ia] + nodeOff[ia], b = nodeRigid[ib] + nodeOff[ib], c = nodeRigid[ic] + nodeOff[ic];
            Vector3 fn = Vector3.Cross(b - a, c - a);
            nodeTmp[ia] += fn; nodeTmp[ib] += fn; nodeTmp[ic] += fn;
        }
        float compRef = 1f / Mathf.Max(1e-4f, s.grainCompressionRef * R);
        for (int i = 0; i < nodeCount; i++)
        {
            nodeNrm[i] = nodeTmp[i].normalized;
            float shrink = shellRadius - (nodeRigid[i] + nodeOff[i] - mean).magnitude - 0.02f * R;
            nodeComp[i] = Mathf.Clamp01((nodePen[i] + 0.5f * Mathf.Max(0f, shrink)) * compRef);
        }
        // Sıkışmayı komşulara yumuşat (taneler topak halinde tepki verir).
        for (int i = 0; i < nodeCount; i++)
        {
            float sum = 0f;
            int a = nbrStart[i], b = nbrStart[i + 1];
            for (int j = a; j < b; j++) sum += nodeComp[nbrIdx[j]];
            nodePen[i] = Mathf.Max(nodeComp[i], (nodeComp[i] + sum / (b - a)) * 0.5f);
        }
        System.Array.Copy(nodePen, nodeComp, nodeCount);
    }

    // 6) Köşeler: en çok yukarı bakan temas düzlemi zemin sayılır, her görünür hedef kafesle yazılır.
    void WriteLatticeTargets(ref LatticeFrame f)
    {
        int planes = f.planes;
        Vector3 groundN = Vector3.up, groundP = Vector3.zero;
        bool hasGround = false;
        for (int c = 0; c < planes; c++)
            if (contactNormal[c].y > 0.5f && (!hasGround || contactNormal[c].y > groundN.y)) { groundN = contactNormal[c]; groundP = contactPoint[c]; hasGround = true; }
        foreach (Target t in targets)
        {
            if (t.excluded || t.renderer == null || !t.renderer.enabled || !t.filter.gameObject.activeInHierarchy) continue;
            if (!skins.TryGetValue(t, out Skin skin)) continue;
            WriteLatticeTarget(t, skin, hasGround, groundP, groundN);
        }
    }

    void UpdateLatticeGrains(float dt)
    {
        grainMax = 0f;
        if (riceTarget == null || grainSkinIdx == null) return;
        SoftBodySettings s = settings;
        Matrix4x4 w2l = riceTarget.filter.transform.worldToLocalMatrix;
        float attack = 1f - Mathf.Exp(-dt / 0.03f);
        float tilt = s.grainTilt, twist = s.grainTwist * Mathf.Rad2Deg;
        float gSq = s.grainSquash, gSp = s.grainSpread;
        int count = grainT.Length;
        for (int g = 0; g < count; g++)
        {
            int o = g * SkinK;
            Vector3 off = Vector3.zero, nr = Vector3.zero, nd = Vector3.zero;
            float comp = 0f;
            for (int k = 0; k < SkinK; k++)
            {
                int j = grainSkinIdx[o + k];
                float w = grainSkinW[o + k];
                off += nodeOff[j] * w;
                nr += nodeRigidN[j] * w;
                nd += nodeNrm[j] * w;
                comp += nodeComp[j] * w;
            }
            grainT[g] = w2l.MultiplyVector(off);

            // Viskoelastik tane durumu: hızlı sıkışır, kendi gecikmesiyle toparlanır.
            float st = grainState[g];
            if (comp > st) st += (comp - st) * attack;
            else
            {
                float tau = s.grainRecoveryTime * (1f + s.grainRecoveryJitter * grainLag[g]);
                st = comp + (st - comp) * Mathf.Exp(-dt / tau);
                if (st < 1e-3f) st = 0f;
            }
            grainState[g] = st;
            if (st > grainMax) grainMax = st;

            Vector3 rl = w2l.MultiplyVector(nr).normalized;
            Vector3 dl = w2l.MultiplyVector(nd).normalized;
            Quaternion q = Quaternion.FromToRotation(rl, Vector3.Slerp(rl, dl, tilt));
            if (st > 1e-3f) q = Quaternion.AngleAxis(twist * st * (grainLag[g] * 2f - 1f), dl) * q;
            Matrix4x4 r = Matrix4x4.Rotate(q);

            // S = I - a·nnᵀ + b·(I - nnᵀ): normal boyunca yassılma, yüzey boyunca yayılma.
            // Açık skaler hal (P4, sonuç aynı): S = (1+b)·I - (a+b)·nnᵀ, S⁻¹ = (1+ib)·I - (ib-ia)·nnᵀ;
            // A = S·R = pa·R - qa·n·(nᵀR), B = S⁻¹·R aynı biçimde. Vector3/Matrix4x4 indeksleyicileri kullanılmaz.
            float a = st * gSq, b = st * gSp;
            float ia = 1f / (1f - a) - 1f, ib = 1f / (1f + b) - 1f;
            float pa = 1f + b, qa = a + b, pb = 1f + ib, qb = ib - ia;
            float nx = dl.x, ny = dl.y, nz = dl.z;
            float r00 = r.m00, r01 = r.m01, r02 = r.m02, r10 = r.m10, r11 = r.m11, r12 = r.m12, r20 = r.m20, r21 = r.m21, r22 = r.m22;
            float t0 = nx * r00 + ny * r10 + nz * r20, t1 = nx * r01 + ny * r11 + nz * r21, t2 = nx * r02 + ny * r12 + nz * r22;
            float ax = qa * nx, ay = qa * ny, az = qa * nz, bx = qb * nx, by = qb * ny, bz = qb * nz;
            int m = g * 9;
            float[] GA = grainA, GB = grainB;
            GA[m] = pa * r00 - ax * t0; GA[m + 1] = pa * r01 - ax * t1; GA[m + 2] = pa * r02 - ax * t2;
            GA[m + 3] = pa * r10 - ay * t0; GA[m + 4] = pa * r11 - ay * t1; GA[m + 5] = pa * r12 - ay * t2;
            GA[m + 6] = pa * r20 - az * t0; GA[m + 7] = pa * r21 - az * t1; GA[m + 8] = pa * r22 - az * t2;
            GB[m] = pb * r00 - bx * t0; GB[m + 1] = pb * r01 - bx * t1; GB[m + 2] = pb * r02 - bx * t2;
            GB[m + 3] = pb * r10 - by * t0; GB[m + 4] = pb * r11 - by * t1; GB[m + 5] = pb * r12 - by * t2;
            GB[m + 6] = pb * r20 - bz * t0; GB[m + 7] = pb * r21 - bz * t1; GB[m + 8] = pb * r22 - bz * t2;
        }
    }

    void WriteLatticeTarget(Target t, Skin skin, bool hasGround, Vector3 groundP, Vector3 groundN)
    {
        Transform tr = t.filter.transform;
        Matrix4x4 w2l = tr.worldToLocalMatrix, l2w = tr.localToWorldMatrix;

        // Düğüm kaymaları ve normal dönüşleri bu parçanın uzayında.
        if (bufX == null || bufX.Length != nodeCount)
        {
            bufX = new float[nodeCount]; bufY = new float[nodeCount]; bufZ = new float[nodeCount]; bufRot = new float[nodeCount * 9];
        }
        float[] dlx = bufX, dly = bufY, dlz = bufZ, rotM = bufRot;
        for (int j = 0; j < nodeCount; j++)
        {
            Vector3 d = w2l.MultiplyVector(nodeOff[j]);
            dlx[j] = d.x; dly[j] = d.y; dlz[j] = d.z;
            Vector3 a = w2l.MultiplyVector(nodeRigidN[j]).normalized, b = w2l.MultiplyVector(nodeNrm[j]).normalized;
            Matrix4x4 r = Matrix4x4.Rotate(Quaternion.FromToRotation(a, b));
            int o = j * 9;
            rotM[o] = r.m00; rotM[o + 1] = r.m01; rotM[o + 2] = r.m02;
            rotM[o + 3] = r.m10; rotM[o + 4] = r.m11; rotM[o + 5] = r.m12;
            rotM[o + 6] = r.m20; rotM[o + 7] = r.m21; rotM[o + 8] = r.m22;
        }

        Vector3 nl = w2l.MultiplyVector(groundN);
        float toLocal = nl.magnitude;
        nl /= Mathf.Max(1e-6f, toLocal);
        Vector3 pl = w2l.MultiplyPoint3x4(groundP);
        float planeD = Vector3.Dot(pl, nl);
        float band = 0.03f * radius * toLocal, invB = 1f / Mathf.Max(1e-6f, band);
        float nx = nl.x, ny = nl.y, nz = nl.z;

        bool grains = t == riceTarget && grainOf != null && grainA != null;
        Vector3[] rest = t.rest, verts = t.verts, rn = t.restNormals, nn = t.normals;
        bool hasNormals = nn != null;
        int[] idx = skin.idx, best = skin.best;
        float[] w = skin.w;

        for (int i = 0; i < rest.Length; i++)
        {
            Vector3 r = rest[i];
            float qx, qy, qz, mx = 0f, my = 0f, mz = 0f;
            float ox = 0f, oy = 0f, oz = 0f;
            if (hasNormals) { Vector3 o = rn[i]; ox = o.x; oy = o.y; oz = o.z; }
            int g = grains ? grainOf[i] : -1;
            if (g >= 0)
            {
                // Tane bütün halinde kayar, eğilir ve sıkışır (merkezi etrafında; aralık açılmaz).
                Vector3 gc = grainRest[g], gt = grainT[g];
                float dx = r.x - gc.x, dy = r.y - gc.y, dz = r.z - gc.z;
                int m = g * 9;
                float[] A = grainA;
                qx = gc.x + gt.x + A[m] * dx + A[m + 1] * dy + A[m + 2] * dz;
                qy = gc.y + gt.y + A[m + 3] * dx + A[m + 4] * dy + A[m + 5] * dz;
                qz = gc.z + gt.z + A[m + 6] * dx + A[m + 7] * dy + A[m + 8] * dz;
                if (hasNormals)
                {
                    float[] B = grainB;
                    mx = B[m] * ox + B[m + 1] * oy + B[m + 2] * oz;
                    my = B[m + 3] * ox + B[m + 4] * oy + B[m + 5] * oz;
                    mz = B[m + 6] * ox + B[m + 7] * oy + B[m + 8] * oz;
                }
            }
            else
            {
                int o = i * SkinK;
                qx = r.x; qy = r.y; qz = r.z;
                for (int k = 0; k < SkinK; k++)
                {
                    int j = idx[o + k];
                    float wk = w[o + k];
                    qx += dlx[j] * wk; qy += dly[j] * wk; qz += dlz[j] * wk;
                }
                if (hasNormals)
                {
                    int b = best[i] * 9;
                    mx = rotM[b] * ox + rotM[b + 1] * oy + rotM[b + 2] * oz;
                    my = rotM[b + 3] * ox + rotM[b + 4] * oy + rotM[b + 5] * oz;
                    mz = rotM[b + 6] * ox + rotM[b + 7] * oy + rotM[b + 8] * oz;
                }
            }
            if (hasGround)
            {
                // Güvenlik: hiçbir köşe zemine girmez (dar, yumuşak sınır; doku yassılmaz).
                float e = planeD - (qx * nx + qy * ny + qz * nz);
                if (e > -band)
                {
                    float push = e + band * Mathf.Exp(-(e + band) * invB);
                    qx += nx * push; qy += ny * push; qz += nz * push;
                }
            }
            verts[i] = new Vector3(qx, qy, qz);
            if (hasNormals)
            {
                float inv = 1f / Mathf.Sqrt(mx * mx + my * my + mz * mz + 1e-12f);
                nn[i] = new Vector3(mx * inv, my * inv, mz * inv);
            }
        }
        t.mesh.SetVertices(verts);
        if (nn != null) t.mesh.SetNormals(nn);
        t.atRest = false;
    }

    /// <summary>
    /// Yerel temas yamaları. Her yüzey (zemin, duvar) ayrı izlenir: temas anında contactInstant payı gelir,
    /// süren temasla uyum büyür, temas bitince contactPeelTime ile soyulur. Yüzeye yakın düğümler yüzeye uyar
    /// (yama genişler), sıkışan pirinç yüzey boyunca dışa taşar. Temastan uzak bölgeler yuvarlak kalır.
    /// </summary>
    void ApplyContactPatches(SoftBodySettings s, float dt, Vector3 center, int planes, float margin, float vtm, float R)
    {
        for (int k = 0; k < MaxSurf; k++) surfLive[k] = false;
        for (int c = 0; c < planes; c++)
        {
            Vector3 pn = contactNormal[c];
            int slot = -1;
            for (int k = 0; k < MaxSurf && slot < 0; k++)
                if (surfW[k] > 0f && !surfLive[k] && Vector3.Dot(surfN[k], pn) > 0.9f) slot = k;
            if (slot < 0)
            {
                float lo = float.MaxValue;
                for (int k = 0; k < MaxSurf; k++)
                    if (!surfLive[k] && surfW[k] < lo) { lo = surfW[k]; slot = k; }
                if (slot < 0) continue;
                surfSeat[slot] = 0f; surfW[slot] = 0f;
            }
            surfN[slot] = pn; surfP[slot] = contactPoint[c]; surfLive[slot] = true;
        }

        float roll = vtm / Mathf.Max(0.1f, s.contactRollSpeed);
        float keep = 1f / (1f + roll * roll);                 // yuvarlanırken söner
        float rise = 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, s.contactConformTime));
        float peel = Mathf.Exp(-dt / Mathf.Max(0.01f, s.contactPeelTime));
        float reach = Mathf.Max(1e-4f, s.contactReach * R);
        float spread = s.contactSpread * R;
        latGroundSeat = 0f;
        for (int k = 0; k < MaxSurf; k++)
        {
            float target;
            if (surfLive[k])
            {
                surfSeat[k] += (keep - surfSeat[k]) * rise;
                target = keep * s.contactInstant + (1f - s.contactInstant) * surfSeat[k];
            }
            else
            {
                surfSeat[k] *= peel;
                target = 0f;
            }
            // Temas anında hemen gelir; azalırken soyulma süresiyle söner.
            surfW[k] = target > surfW[k] ? target : target + (surfW[k] - target) * peel;
            if (surfW[k] < 1e-3f && !surfLive[k]) { surfW[k] = 0f; surfSeat[k] = 0f; continue; }
            if (surfN[k].y > 0.5f && surfSeat[k] > latGroundSeat) latGroundSeat = surfSeat[k];

            float w = surfW[k] * (surfLive[k] ? keep : 1f);
            Vector3 N = surfN[k], P = surfP[k];
            for (int i = 0; i < nodeCount; i++)
            {
                float facing = -Vector3.Dot(nodeRigidN[i], N);
                if (facing <= 0f) continue;
                float d = Vector3.Dot(center + nodeRigid[i] + nodeGoal[i] - P, N) - margin;
                if (d >= reach) continue;
                float u = Mathf.Clamp01(d / reach);
                float f = (1f - u * u) * w;
                // Uyum: yüzeye yakın düğümler yüzeye iner (yama yüzey boyunca genişler).
                if (d > 0f) nodeGoal[i] -= N * (d * s.contactConformity * f);
                // Yayılma: sıkışan pirinç yama merkezinden yüzey boyunca dışa taşar (yumuşak, kohezif şişkinlik).
                Vector3 tan = nodeRigidN[i] + N * facing;
                nodeGoal[i] += tan * (spread * f * (1f + 0.25f * nodeNoise[i]));
            }
        }
    }
}
