using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pirinç topunun yumuşatılmış dış zarfı: yön → yarıçap (yemek modeli uzayında, merkez orijin).
/// Enlem-boylam ızgarasında hücre başına en büyük köşe yarıçapı alınır, boş hücreler komşulardan doldurulur ve
/// bir kez yumuşatılır. Kompozisyonlar zarfın üstündeki yüksekliklerini koruyarak taşınır: pirince gömülmez, havada kalmaz.
/// </summary>
public sealed class RiceEnvelope
{
    readonly int nLat, nLon;
    readonly float cell;
    readonly float[] r;

    public float Min { get; }
    public float Max { get; }

    public RiceEnvelope(Vector3[] verts, Matrix4x4 toDish, float cellDegrees)
    {
        cell = Mathf.Clamp(cellDegrees, 2f, 30f);
        nLat = Mathf.Max(2, Mathf.RoundToInt(180f / cell));
        nLon = Mathf.Max(4, Mathf.RoundToInt(360f / cell));
        r = new float[nLat * nLon];
        var raw = new float[r.Length];
        for (int i = 0; i < raw.Length; i++) raw[i] = -1f;
        foreach (Vector3 v0 in verts)
        {
            Vector3 v = toDish.MultiplyPoint3x4(v0);
            float len = v.magnitude;
            if (len < 1e-5f) continue;
            Cell(v / len, out int a, out int b);
            int k = a * nLon + b;
            if (len > raw[k]) raw[k] = len;
        }
        // Boş hücreler: komşu ortalamasıyla, dolana kadar.
        for (int pass = 0; pass < 64; pass++)
        {
            bool empty = false;
            var next = (float[])raw.Clone();
            for (int a = 0; a < nLat; a++)
                for (int b = 0; b < nLon; b++)
                {
                    if (raw[a * nLon + b] >= 0f) continue;
                    float s = 0f; int n = 0;
                    for (int da = -1; da <= 1; da++)
                        for (int db = -1; db <= 1; db++)
                        {
                            int aa = a + da; if (aa < 0 || aa >= nLat) continue;
                            float x = raw[aa * nLon + (b + db + nLon) % nLon];
                            if (x >= 0f) { s += x; n++; }
                        }
                    if (n > 0) next[a * nLon + b] = s / n; else empty = true;
                }
            raw = next;
            if (!empty) break;
        }
        // Bir yumuşatma geçişi (tane uçlarındaki sıçramalar kompozisyona taşınmasın).
        float mn = float.MaxValue, mx = 0f;
        for (int a = 0; a < nLat; a++)
            for (int b = 0; b < nLon; b++)
            {
                float s = 0f; int n = 0;
                for (int da = -1; da <= 1; da++)
                    for (int db = -1; db <= 1; db++)
                    {
                        int aa = a + da; if (aa < 0 || aa >= nLat) continue;
                        s += raw[aa * nLon + (b + db + nLon) % nLon]; n++;
                    }
                float x = Mathf.Max(0.01f, s / n);
                r[a * nLon + b] = x;
                mn = Mathf.Min(mn, x); mx = Mathf.Max(mx, x);
            }
        Min = mn; Max = mx;

        // Tane uçları için ince, yumuşatılmamış tepe ızgarası (gömülme denetimi).
        peakLat = 90; peakLon = 180;
        peak = new float[peakLat * peakLon];
        foreach (Vector3 v0 in verts)
        {
            Vector3 v = toDish.MultiplyPoint3x4(v0);
            float len = v.magnitude;
            if (len < 1e-5f) continue;
            PeakCell(v / len, out int a, out int b);
            int k = a * peakLon + b;
            if (len > peak[k]) peak[k] = len;
        }
    }

    readonly int peakLat, peakLon;
    readonly float[] peak;

    void PeakCell(Vector3 d, out int a, out int b)
    {
        float lat = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg + 90f;
        float lon = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 180f;
        a = Mathf.Clamp((int)(lat * peakLat / 180f), 0, peakLat - 1);
        b = Mathf.Clamp((int)(lon * peakLon / 360f), 0, peakLon - 1);
    }

    /// <summary>İnce tepe ızgarasındaki hücre (yerel kaldırmada tümsekleri birleştirmek için).</summary>
    public int PeakIndex(Vector3 d) { PeakCell(d, out int a, out int b); return a * peakLon + b; }
    public int PeakCellCount => peak.Length;

    /// <summary>Yönün çevresindeki (~±3°) en yüksek gerçek pirinç köşesi yarıçapı.</summary>
    public float Peak(Vector3 d)
    {
        PeakCell(d, out int a, out int b);
        float best = 0f;
        for (int da = -1; da <= 1; da++)
        {
            int aa = a + da; if (aa < 0 || aa >= peakLat) continue;
            for (int db = -1; db <= 1; db++)
            {
                float x = peak[aa * peakLon + (b + db + peakLon) % peakLon];
                if (x > best) best = x;
            }
        }
        return best;
    }

    void Cell(Vector3 d, out int a, out int b)
    {
        float lat = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg + 90f;
        float lon = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 180f;
        a = Mathf.Clamp((int)(lat / cell), 0, nLat - 1);
        b = Mathf.Clamp((int)(lon / cell), 0, nLon - 1);
    }

    /// <summary>Birim yön için zarf yarıçapı (çift doğrusal).</summary>
    public float Sample(Vector3 d)
    {
        float lat = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg + 90f;
        float lon = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 180f;
        float fa = Mathf.Clamp(lat / cell - 0.5f, 0f, nLat - 1);
        float fb = lon / cell - 0.5f;
        int a0 = Mathf.Min((int)fa, nLat - 2), a1 = a0 + 1;
        float ta = fa - a0;
        int b0 = Mathf.FloorToInt(fb);
        float tb = fb - b0;
        b0 = (b0 % nLon + nLon) % nLon;
        int b1 = (b0 + 1) % nLon;
        float x0 = Mathf.Lerp(r[a0 * nLon + b0], r[a0 * nLon + b1], tb);
        float x1 = Mathf.Lerp(r[a1 * nLon + b0], r[a1 * nLon + b1], tb);
        return Mathf.Lerp(x0, x1, ta);
    }
}

/// <summary>Bir kompozisyonun yazıldığı pozdaki şekli (yemek modeli uzayında): merkez, eksenler, açısal ayak izi.</summary>
public sealed class CompositionShape
{
    /// <summary>Ayak izinin merkez yönü.</summary>
    public Vector3 center;
    /// <summary>Teğet düzlemde uzun eksen (x) ve kısa eksen (y = center × long).</summary>
    public Vector3 longAxis, shortAxis;
    /// <summary>Azimut eşit uzaklık izdüşümünde köşeler (radyan, uzun/kısa eksen).</summary>
    float[] qx, qy;
    /// <summary>Sargılar için enlem aralığı (derece).</summary>
    public float latMin, latMax;
    /// <summary>Zarfın üstündeki en büyük yükseklik (m) — merkeze yakın köşeler (garnitür oturma yüksekliği için).</summary>
    public float topHeight;
    public int vertexCount;

    public CompositionShape(List<Vector3> dishVerts, RiceEnvelope env)
    {
        vertexCount = dishVerts.Count;
        Vector3 c = Vector3.zero;
        latMin = 90f; latMax = -90f;
        foreach (Vector3 v in dishVerts)
        {
            float len = v.magnitude;
            if (len < 1e-5f) continue;
            Vector3 d = v / len;
            c += d;
            float lat = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
            latMin = Mathf.Min(latMin, lat); latMax = Mathf.Max(latMax, lat);
        }
        center = c.sqrMagnitude > 1e-8f ? c.normalized : Vector3.up;

        // Teğet düzlemde başlangıç ekseni; PCA ile uzun eksen bulunur.
        Vector3 t0 = Vector3.Cross(center, Mathf.Abs(center.y) < 0.95f ? Vector3.up : Vector3.forward).normalized;
        Vector3 t1 = Vector3.Cross(center, t0);
        int n = dishVerts.Count;
        var px = new float[n]; var py = new float[n];
        double sxx = 0, syy = 0, sxy = 0;
        for (int i = 0; i < n; i++)
        {
            Project(dishVerts[i], center, t0, t1, out px[i], out py[i]);
            sxx += px[i] * px[i]; syy += py[i] * py[i]; sxy += px[i] * py[i];
        }
        float ang = 0.5f * Mathf.Atan2((float)(2.0 * sxy), (float)(sxx - syy));
        longAxis = (t0 * Mathf.Cos(ang) + t1 * Mathf.Sin(ang)).normalized;
        // İşaret deterministik: uzun eksen +x'e (yoksa +z'ye) bakar.
        if (longAxis.x < -1e-4f || (Mathf.Abs(longAxis.x) <= 1e-4f && longAxis.z < 0f)) longAxis = -longAxis;
        shortAxis = Vector3.Cross(center, longAxis).normalized;

        qx = new float[n]; qy = new float[n];
        for (int i = 0; i < n; i++) Project(dishVerts[i], center, longAxis, shortAxis, out qx[i], out qy[i]);

        topHeight = 0f;
        foreach (Vector3 v in dishVerts)
        {
            float len = v.magnitude;
            if (len < 1e-5f) continue;
            Vector3 d = v / len;
            if (Vector3.Angle(d, center) > 12f) continue;
            topHeight = Mathf.Max(topHeight, len - env.Sample(d));
        }
    }

    static void Project(Vector3 v, Vector3 c, Vector3 ex, Vector3 ey, out float x, out float y)
    {
        Vector3 d = v.normalized;
        float th = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, c), -1f, 1f));
        Vector3 tan = d - c * Vector3.Dot(d, c);
        float m = tan.magnitude;
        if (m < 1e-6f) { x = y = 0f; return; }
        x = Vector3.Dot(tan, ex) / m * th;
        y = Vector3.Dot(tan, ey) / m * th;
    }

    /// <summary>Teğet düzlemde (uzun, kısa) eksen koordinatlarındaki birim yöne açısal uzanım (derece).</summary>
    public float Support(float ux, float uy)
    {
        float best = 0f;
        for (int i = 0; i < qx.Length; i++) { float s = qx[i] * ux + qy[i] * uy; if (s > best) best = s; }
        return best * Mathf.Rad2Deg;
    }

    public float WrapCenterLatitude => (latMin + latMax) * 0.5f;
    public float WrapWidth => latMax - latMin;
}

/// <summary>Bir yerleşimin geometrik parametreleri.</summary>
public struct ConformParams
{
    public bool wrap;
    /// <summary>Rijit (yüzey/garnitür): hedef yön, uzun ekseni enleme teğet hizalayan dönüşe eklenen açı, açısal ölçek, ek yükseklik.</summary>
    public Vector3 target;
    public float twist, scale, lift;
    /// <summary>Sargı: enlem kaydırması (derece).</summary>
    public float latShift;

    public bool Approximately(ConformParams o) =>
        wrap == o.wrap && Vector3.Angle(target, o.target) < 0.25f && Mathf.Abs(twist - o.twist) < 0.25f &&
        Mathf.Abs(scale - o.scale) < 0.004f && Mathf.Abs(lift - o.lift) < 0.0005f && Mathf.Abs(latShift - o.latShift) < 0.25f;

    public override string ToString() => wrap
        ? $"wrap Δlat {latShift:0.0}°"
        : $"lat {Mathf.Asin(Mathf.Clamp(target.y, -1f, 1f)) * Mathf.Rad2Deg:0.0}° lon {Mathf.Atan2(target.x, target.z) * Mathf.Rad2Deg:0.0}° ×{scale:0.00}" +
          (lift > 0f ? $" +{lift * 1000f:0}mm" : "");
}

/// <summary>Küresel uyum: kompozisyonu, zarf üstündeki yüksekliğini koruyarak yeni bölgeye taşır.</summary>
public static class ToppingConform
{
    /// <summary>Hedef yönde teğet çerçeve: doğu (enleme teğet) ve kuzey.</summary>
    public static void Frame(Vector3 t, out Vector3 east, out Vector3 north)
    {
        Vector3 e = Vector3.Cross(Vector3.up, t);
        if (e.sqrMagnitude < 1e-6f) e = Vector3.right;   // kutup: doğu +x
        east = e.normalized;
        north = Vector3.Cross(t, east);
    }

    public static Vector3 Direction(float latDeg, float lonDeg)
    {
        float la = latDeg * Mathf.Deg2Rad, lo = lonDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(la) * Mathf.Sin(lo), Mathf.Sin(la), Mathf.Cos(la) * Mathf.Cos(lo));
    }

    /// <summary>Yazıldığı pozdan hedefe rijit dönüş (uzun eksen → doğu, merkez → hedef).</summary>
    public static Quaternion RigidRotation(CompositionShape s, Vector3 target, float twist)
    {
        Frame(target, out Vector3 east, out Vector3 north);
        Quaternion qa = Quaternion.LookRotation(s.center, s.shortAxis);   // x → uzun eksen
        Quaternion qt = Quaternion.AngleAxis(twist, target) * Quaternion.LookRotation(target, north);   // x → doğu
        return qt * Quaternion.Inverse(qa);
    }

    /// <summary>Kaynak köşeleri (yemek uzayı) hedefe uyarlar; çıktı yemek uzayındadır.</summary>
    public static void Apply(CompositionShape s, RiceEnvelope env, ConformParams p,
                             List<Vector3> srcV, List<Vector3> srcN, List<Vector3> outV, List<Vector3> outN)
    {
        outV.Clear(); outN.Clear();
        bool hasN = srcN != null && srcN.Count == srcV.Count;
        Quaternion rigid = p.wrap ? Quaternion.identity : RigidRotation(s, p.target, p.twist);
        float k = p.wrap ? 1f : Mathf.Clamp(p.scale, 0.1f, 1f);
        for (int i = 0; i < srcV.Count; i++)
        {
            Vector3 v = srcV[i];
            float h = v.magnitude;
            if (h < 1e-6f) { outV.Add(v); if (hasN) outN.Add(srcN[i]); continue; }
            Vector3 d = v / h;
            float above = h - env.Sample(d);
            Quaternion q;
            Vector3 d2;
            if (p.wrap)
            {
                float lat = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
                float lon = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                d2 = Direction(Mathf.Clamp(lat + p.latShift, -89f, 89f), lon);
                q = Quaternion.FromToRotation(d, d2);
            }
            else
            {
                Vector3 dr = rigid * d;
                q = rigid;
                if (k < 0.9999f)
                {
                    float cos = Mathf.Clamp(Vector3.Dot(p.target, dr), -1f, 1f);
                    float th = Mathf.Acos(cos);
                    if (th > 1e-5f)
                    {
                        Vector3 axis = Vector3.Cross(p.target, dr).normalized;
                        Quaternion shrink = Quaternion.AngleAxis((k - 1f) * th * Mathf.Rad2Deg, axis);
                        dr = shrink * dr;
                        q = shrink * rigid;
                    }
                }
                d2 = dr.normalized;
            }
            outV.Add(d2 * (env.Sample(d2) + above + p.lift));
            if (hasN) outN.Add(q * srcN[i]);
        }
    }

    /// <summary>Uyarlanmış köşelerin en derin gömülmesi: tepe pirinç yarıçapı + boşluk − köşe yarıçapı (m, ≤ 0 ise gömülme yok).</summary>
    public static float Penetration(List<Vector3> v, RiceEnvelope env, float clearance)
    {
        float worst = float.NegativeInfinity;
        for (int i = 0; i < v.Count; i++)
        {
            float h = v[i].magnitude;
            if (h < 1e-6f) continue;
            float e = env.Peak(v[i] / h) + clearance - h;
            if (e > worst) worst = e;
        }
        return worst;
    }

    static readonly List<Vector3> pokeDir = new List<Vector3>();
    static readonly List<float> pokeDepth = new List<float>();
    static readonly List<int> touched = new List<int>();
    static int[] pokeCell;

    /// <summary>
    /// Tane uçlarına göre yerel kaldırma: gömülen her köşe bir "tümsek" bırakır; her köşe, yönüne göre en yüksek tümseğin
    /// değeri kadar dışa taşınır (yumuşak düşüş, 'radiusDeg' içinde). Aynı yöndeki üst ve alt yüz aynı miktarda kalktığı için
    /// kalınlık korunur; kompozisyon tanelerin üstüne bastırılmış gibi durur. En fazla 'maxLift' (m). Uygulanan en büyük kaldırmayı döndürür.
    /// </summary>
    public static float LiftOverGrains(List<List<Vector3>> parts, RiceEnvelope env, float clearance, float radiusDeg, float maxLift)
    {
        pokeDir.Clear(); pokeDepth.Clear();
        if (pokeCell == null || pokeCell.Length != env.PeakCellCount)
        {
            pokeCell = new int[env.PeakCellCount];
            for (int i = 0; i < pokeCell.Length; i++) pokeCell[i] = -1;
        }
        // Tümsekler ince ızgara hücresi başına birleşir (hücrenin en derin köşesi): köşe × tümsek döngüsü kısalır.
        foreach (List<Vector3> v in parts)
            for (int i = 0; i < v.Count; i++)
            {
                float h = v[i].magnitude;
                if (h < 1e-6f) continue;
                Vector3 d = v[i] / h;
                float e = Mathf.Min(env.Peak(d) + clearance - h, maxLift);
                if (e <= 0f) continue;
                int cell = env.PeakIndex(d);
                int k = pokeCell[cell];
                if (k < 0) { pokeCell[cell] = pokeDir.Count; touched.Add(cell); pokeDir.Add(d); pokeDepth.Add(e); }
                else if (e > pokeDepth[k]) { pokeDir[k] = d; pokeDepth[k] = e; }
            }
        foreach (int cell in touched) pokeCell[cell] = -1;
        touched.Clear();
        if (pokeDir.Count == 0 || maxLift <= 0f) return 0f;
        float cosR = Mathf.Cos(radiusDeg * Mathf.Deg2Rad), inv = 1f / Mathf.Max(1e-4f, 1f - cosR);
        float applied = 0f;
        foreach (List<Vector3> v in parts)
            for (int i = 0; i < v.Count; i++)
            {
                float h = v[i].magnitude;
                if (h < 1e-6f) continue;
                Vector3 d = v[i] / h;
                float lift = 0f;
                for (int j = 0; j < pokeDir.Count; j++)
                {
                    float c = Vector3.Dot(d, pokeDir[j]);
                    if (c <= cosR) continue;
                    float x = 1f - (1f - c) * inv;          // 1 merkezde, 0 kenarda
                    float w = pokeDepth[j] * x * x * (3f - 2f * x);
                    if (w > lift) lift = w;
                }
                if (lift <= 0f) continue;
                v[i] = d * (h + lift);
                if (lift > applied) applied = lift;
            }
        return applied;
    }
}
