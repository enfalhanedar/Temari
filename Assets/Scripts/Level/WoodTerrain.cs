using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Zemin şeklinin türü. Her türün hangi alanları kullandığı alanların açıklamasında yazar.</summary>
public enum TerrainFeatureType
{
    Plateau,  // yükseltilmiş, köşeleri yuvarlak dikdörtgen platform
    Ramp,     // iki nokta arasında yükselen ya da alçalan düz yol
    Arc,      // kavisli yol: yükselip alçalabilir, dış kenarı yükseltilerek yana eğimli viraj olur
    Hill,     // tepe (eksi yükseklikte çukur)
    Wave,     // bir yol boyunca art arda dalgalar
    Halfpipe, // zemine gömülü U oluk: height = derinlik, width = düz taban, falloff = kavisli duvar genişliği
    QuarterPipe, // yolun soluna doğru içe kavisli yükselen rampa: height = yükseklik, width = kavis genişliği
}

/// <summary>Plato üstünün malzemesi.</summary>
public enum TopSurface { Planks, Bamboo, Lacquer, Hinoki }

/// <summary>Zemindeki tek bir şekil. Inspector'daki Features listesinde düzenlenir.</summary>
[Serializable]
public class TerrainFeature
{
    [Tooltip("Yalnızca ayırt etmek için.")]
    public string name = "Feature";
    public TerrainFeatureType type = TerrainFeatureType.Plateau;

    [Tooltip("Plateau, Hill: merkez (x, z). Arc: dairenin merkezi.")]
    public Vector2 center;
    [Tooltip("Ramp, Wave, Halfpipe, QuarterPipe: başlangıç noktası (x, z).")]
    public Vector2 start;
    [Tooltip("Ramp, Wave, Halfpipe, QuarterPipe: bitiş noktası (x, z).")]
    public Vector2 end = new Vector2(10f, 0f);
    [Tooltip("Plateau, Hill: genişlik (x) ve derinlik (z), metre.")]
    public Vector2 size = new Vector2(10f, 10f);
    [Tooltip("Plateau, Hill: döndürme (derece).")]
    public float rotation;

    [Tooltip("Plateau: yükseklik. Hill: tepe yüksekliği (eksi = çukur). Ramp, Arc: başlangıç yüksekliği. Wave: dalga yüksekliği.")]
    public float height = 2f;
    [Tooltip("Ramp, Arc: bitiş yüksekliği.")]
    public float endHeight;
    [Tooltip("Ramp, Arc, Wave: yolun düz kısmının genişliği (m).")]
    public float width = 6f;
    [Tooltip("Kenarın yere inme mesafesi (m). Küçük = dik duvar, büyük = yumuşak yokuş.")]
    [Min(0.1f)] public float falloff = 2f;
    [Tooltip("Plateau: köşe yuvarlaklığı (m).")]
    [Min(0f)] public float cornerRadius = 1.5f;

    [Tooltip("Arc: yarıçap (m).")]
    [Min(1f)] public float radius = 10f;
    [Tooltip("Arc: başlangıç ve bitiş açısı (derece). 0 = merkezin +Z yönü, 90 = +X yönü. En fazla 180 derecelik yay.")]
    public float startAngle;
    public float endAngle = 90f;
    [Tooltip("Arc: dış kenarın fazladan yükselmesi (m). Virajı dışa doğru yatırır.")]
    public float bankHeight;

    [Tooltip("Wave: iki dalga tepesi arası (m).")]
    [Min(0.5f)] public float wavelength = 6f;
    [Tooltip("Plateau: üst yüzeyin malzemesi.")]
    public TopSurface topSurface = TopSurface.Planks;
}

/// <summary>
/// Tek parça ahşap zemin: Features listesindeki şekillerden üretilen dalgalı yükseklik haritası.
/// - Platformlar, rampalar ve kavisli yollar üst üste geldiğinde yüksek olan kazanır;
///   tepeler ve dalgalar üstüne eklenir. Böylece her şey tek yüzeyde, dikişsiz birleşir.
/// - Haritanın kenarı skatepark gibi hafifçe yükselir (kenar dudağı).
/// - Yüzey eğimine göre renklenir: düz yerler açık tahta, rampalar koyu tahta, dik duvarlar krem panel.
///
/// Objenin konumu haritanın ortasıdır; x ve z değerleri buna göredir. Yükseklik 0 = vadi tabanı.
/// Malzeme sırası: 0 düz tahta, 1 rampa tahtası, 2 krem panel (dik yüzler ve yanlar),
/// 3 bambu, 4 kırmızı lake, 5 hinoki (açık ahşap).
/// </summary>
public class WoodTerrain : ProceduralShape
{
    [Header("Harita")]
    [Tooltip("Haritanın genişliği (x) ve derinliği (z), metre.")]
    public Vector2 size = new Vector2(70f, 50f);
    [Tooltip("Izgara aralığı (m). Küçüldükçe yüzey daha yumuşak ama mesh daha ağır olur.")]
    [Range(0.25f, 2f)] public float resolution = 0.5f;
    [Tooltip("Yanların vadi tabanından ne kadar aşağı indiği (m). Yalnızca görünüş içindir.")]
    [Min(0.5f)] public float baseDepth = 3f;

    [Header("Kenar dudağı")]
    [Tooltip("Harita kenarındaki yükselmenin genişliği (m).")]
    [Min(0.1f)] public float lipWidth = 3f;
    [Tooltip("Harita kenarındaki yükselmenin yüksekliği (m). 0 = yok.")]
    [Min(0f)] public float lipHeight = 1.5f;

    [Header("Doku")]
    [Tooltip("Tahta dokusunun tekrar mesafesi (m).")]
    [Min(0.1f)] public float plankTileSize = 2f;

    [Header("Şekiller")]
    public List<TerrainFeature> features = new List<TerrainFeature>();

    const int SubPlanks = 0, SubRamp = 1, SubPanel = 2;
    const int MaterialCount = 6;

    protected override void Build(MeshData data)
    {
        int nx = Mathf.Max(2, Mathf.RoundToInt(size.x / resolution) + 1);
        int nz = Mathf.Max(2, Mathf.RoundToInt(size.y / resolution) + 1);
        float x0 = -size.x * 0.5f, z0 = -size.y * 0.5f;
        float dx = size.x / (nx - 1), dz = size.y / (nz - 1);
        float bottom = -baseDepth;

        // ---- Üst yüzey ----
        var heights = new float[nz, nx];
        int start = -1;
        for (int r = 0; r < nz; r++)
        {
            for (int c = 0; c < nx; c++)
            {
                float x = x0 + c * dx, z = z0 + r * dz;
                heights[r, c] = HeightAt(x, z);
                int index = data.AddVertex(new Vector3(x, heights[r, c], z), new Vector2(x, z) / plankTileSize);
                if (start < 0) start = index;
            }
        }
        data.EnsureSubmeshes(MaterialCount);

        for (int r = 0; r < nz - 1; r++)
        {
            for (int c = 0; c < nx - 1; c++)
            {
                int a = start + r * nx + c;  // satırlar +z, sütunlar +x boyunca: yüzey yukarı bakar
                int b = a + nx;
                int d = a + 1;
                int e = b + 1;
                // Dörtgenin iki üçgeni aynı malzemeyi alır: renk sınırları tırtıklı görünmez.
                int submesh = Classify(Point(r, c), Point(r + 1, c), Point(r, c + 1), Point(r + 1, c + 1));
                data.AddTriangle(submesh, true, a, b, d);
                data.AddTriangle(submesh, true, d, b, e);
            }
        }

        Vector3 Point(int r, int c) => new Vector3(x0 + c * dx, heights[r, c], z0 + r * dz);

        // ---- Yanlar ve alt (krem panel) ----
        var south = new Vector3[nx, 2];
        var north = new Vector3[nx, 2];
        for (int c = 0; c < nx; c++)
        {
            south[c, 0] = Point(0, c);
            south[c, 1] = new Vector3(south[c, 0].x, bottom, south[c, 0].z);
            int k = nx - 1 - c; // kuzey: x azalarak, yüz +z'ye bakar
            north[c, 0] = Point(nz - 1, k);
            north[c, 1] = new Vector3(north[c, 0].x, bottom, north[c, 0].z);
        }
        var west = new Vector3[nz, 2];
        var east = new Vector3[nz, 2];
        for (int r = 0; r < nz; r++)
        {
            int k = nz - 1 - r; // batı: z azalarak, yüz -x'e bakar
            west[r, 0] = Point(k, 0);
            west[r, 1] = new Vector3(west[r, 0].x, bottom, west[r, 0].z);
            east[r, 0] = Point(r, nx - 1);
            east[r, 1] = new Vector3(east[r, 0].x, bottom, east[r, 0].z);
        }
        data.AddGrid(south, SubPanel);
        data.AddGrid(north, SubPanel);
        data.AddGrid(west, SubPanel);
        data.AddGrid(east, SubPanel);

        float x1 = -x0, z1 = -z0;
        var under = new Vector3[2, 2]
        {
            { new Vector3(x0, bottom, z0), new Vector3(x0, bottom, z1) },
            { new Vector3(x1, bottom, z0), new Vector3(x1, bottom, z1) },
        };
        data.AddGrid(under, SubPanel, false);
    }

    /// <summary>
    /// Izgara dörtgeninin malzemesi (a köşe, b +z komşusu, d +x komşusu, e çapraz):
    /// eğime göre tahta / rampa / panel; düz plato üstünde platonun malzemesi.
    /// </summary>
    int Classify(Vector3 a, Vector3 b, Vector3 d, Vector3 e)
    {
        Vector3 normal = (Vector3.Cross(b - a, d - a) + Vector3.Cross(b - d, e - d)).normalized;
        if (normal.y < 0.70f) return SubPanel;      // ~45°'den dik: platform duvarı
        if (normal.y < 0.985f) return SubRamp;      // ~10°'den dik: rampa

        Vector3 mid = (a + b + d + e) / 4f;
        foreach (TerrainFeature f in features)
        {
            if (f.type != TerrainFeatureType.Plateau || f.topSurface == TopSurface.Planks) continue;
            if (PlateauDistance(f, mid.x, mid.z) < -0.3f && Mathf.Abs(mid.y - f.height) < 0.3f)
                return 2 + (int)f.topSurface; // Bamboo = 3, Lacquer = 4, Hinoki = 5
        }
        return SubPlanks;
    }

    // ------------------------------------------------------------------ yükseklik

    /// <summary>Yerel (x, z) noktasındaki zemin yüksekliği.</summary>
    public float HeightAt(float x, float z)
    {
        float h = 0f;
        // Yapı: platformlar, rampalar ve kavisli yollar. Üst üste gelince yüksek olan kazanır.
        foreach (TerrainFeature f in features)
        {
            switch (f.type)
            {
                case TerrainFeatureType.Plateau: h = Mathf.Max(h, Plateau(f, x, z)); break;
                case TerrainFeatureType.Ramp: h = Mathf.Max(h, Ramp(f, x, z)); break;
                case TerrainFeatureType.Arc: h = Mathf.Max(h, Arc(f, x, z)); break;
                case TerrainFeatureType.QuarterPipe: h = Mathf.Max(h, QuarterPipe(f, x, z)); break;
            }
        }
        h = Mathf.Max(h, Lip(x, z));
        // Ayrıntı: tepeler, çukurlar, dalgalar ve oluklar yapının üstüne eklenir.
        foreach (TerrainFeature f in features)
        {
            if (f.type == TerrainFeatureType.Hill) h += Hill(f, x, z);
            else if (f.type == TerrainFeatureType.Wave) h += Wave(f, x, z);
            else if (f.type == TerrainFeatureType.Halfpipe) h -= Halfpipe(f, x, z);
        }
        return h;
    }

    /// <summary>U oluğun derinliği: tabanda tam, kavisli duvarda yumuşakça 0'a; uçlarda kapanır.</summary>
    static float Halfpipe(TerrainFeature f, float x, float z)
    {
        Segment(f, x, z, out float t, out float lateral, out float length);
        float alongOut = t < 0f ? -t * length : (t > 1f ? (t - 1f) * length : 0f);
        float wall = Mathf.Max(0.1f, f.falloff);
        float u = Mathf.Max(0f, Mathf.Abs(lateral) - f.width * 0.5f) / wall;
        float across = 1f - Smooth01(u);                       // duvarın iki ucu da yatay: kenar keskin değil
        float ends = 1f - Smooth01(alongOut / wall);
        return f.height * across * ends;
    }

    /// <summary>
    /// Quarter pipe: yolun sol tarafında (başlangıçtan bitişe bakınca) içe kavisli yükselir,
    /// tepede width kadar düz kalır, arkasında falloff ile iner.
    /// </summary>
    static float QuarterPipe(TerrainFeature f, float x, float z)
    {
        Segment(f, x, z, out float t, out float lateral, out float length);
        if (lateral <= 0f) return 0f;
        float alongOut = t < 0f ? -t * length : (t > 1f ? (t - 1f) * length : 0f);
        float curve = Mathf.Max(0.1f, f.width);
        float u = lateral / curve;
        float rise = u <= 1f ? u * u : 1f;                      // içe kavisli: dibi yatay, tepesi dik
        float behind = Mathf.Max(0f, lateral - curve * 2f);     // tepede bir kavis genişliği kadar düz şerit
        return f.height * rise * Falloff(Mathf.Sqrt(alongOut * alongOut + behind * behind), f.falloff);
    }

    /// <summary>Dünya konumunda, (x, z) yerel noktasındaki zemin noktası.</summary>
    public Vector3 SurfacePoint(float x, float z) => transform.TransformPoint(new Vector3(x, HeightAt(x, z), z));

    /// <summary>(x, z) yerel noktasındaki yüzeyin yukarı yönü (dünya).</summary>
    public Vector3 NormalAt(float x, float z)
    {
        const float e = 0.25f;
        float hx = HeightAt(x + e, z) - HeightAt(x - e, z);
        float hz = HeightAt(x, z + e) - HeightAt(x, z - e);
        return transform.TransformDirection(new Vector3(-hx, 2f * e, -hz).normalized);
    }

    static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    /// <summary>Kenardan d metre uzakta kalan pay: kenarda 1, falloff mesafesinde 0.</summary>
    static float Falloff(float d, float falloff) => d <= 0f ? 1f : 1f - Smooth01(d / falloff);

    static Vector2 Rotate(Vector2 p, float degrees)
    {
        float a = -degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
        return new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
    }

    /// <summary>Platonun kenarına işaretli uzaklık: içeride eksi.</summary>
    static float PlateauDistance(TerrainFeature f, float x, float z)
    {
        Vector2 p = Rotate(new Vector2(x, z) - f.center, f.rotation);
        float cr = Mathf.Min(f.cornerRadius, Mathf.Min(f.size.x, f.size.y) * 0.5f);
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (f.size * 0.5f - Vector2.one * cr);
        Vector2 outside = Vector2.Max(q, Vector2.zero);
        return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - cr;
    }

    static float Plateau(TerrainFeature f, float x, float z) => f.height * Falloff(PlateauDistance(f, x, z), f.falloff);

    /// <summary>Noktanın bir doğru parçasına göre konumu: t (0 başlangıç, 1 bitiş), yanal uzaklık, uzunluk.</summary>
    static void Segment(TerrainFeature f, float x, float z, out float t, out float lateral, out float length)
    {
        Vector2 dir = f.end - f.start;
        length = Mathf.Max(0.01f, dir.magnitude);
        Vector2 n = dir / length;
        Vector2 p = new Vector2(x, z) - f.start;
        t = Vector2.Dot(p, n) / length;
        lateral = n.x * p.y - n.y * p.x;
    }

    static float Ramp(TerrainFeature f, float x, float z)
    {
        Segment(f, x, z, out float t, out float lateral, out float length);
        float alongOut = t < 0f ? -t * length : (t > 1f ? (t - 1f) * length : 0f);
        float sideOut = Mathf.Max(0f, Mathf.Abs(lateral) - f.width * 0.5f);
        float baseHeight = Mathf.Lerp(f.height, f.endHeight, Smooth01(t)); // uçlar yatay: pürüzsüz bağlanır
        return baseHeight * Falloff(Mathf.Sqrt(alongOut * alongOut + sideOut * sideOut), f.falloff);
    }

    static float Arc(TerrainFeature f, float x, float z)
    {
        Vector2 offset = new Vector2(x, z) - f.center;
        float angle = Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg;
        float sweep = Mathf.DeltaAngle(f.startAngle, f.endAngle);
        if (Mathf.Abs(sweep) < 0.1f) return 0f;
        float s = Mathf.DeltaAngle(f.startAngle, angle) / sweep;
        float arcLength = Mathf.Abs(sweep) * Mathf.Deg2Rad * f.radius;
        float alongOut = s < 0f ? -s * arcLength : (s > 1f ? (s - 1f) * arcLength : 0f);

        float lateral = offset.magnitude - f.radius;   // dışa doğru artı
        float half = f.width * 0.5f;
        float sideOut = Mathf.Max(0f, Mathf.Abs(lateral) - half);
        float bank = f.bankHeight * Mathf.Pow(Mathf.Clamp01(lateral / half), 2f); // dış kenar çeyrek boru gibi yükselir
        float baseHeight = Mathf.Lerp(f.height, f.endHeight, Smooth01(s));
        return (baseHeight + bank) * Falloff(Mathf.Sqrt(alongOut * alongOut + sideOut * sideOut), f.falloff);
    }

    static float Hill(TerrainFeature f, float x, float z)
    {
        Vector2 p = Rotate(new Vector2(x, z) - f.center, f.rotation);
        Vector2 half = Vector2.Max(f.size * 0.5f, Vector2.one * 0.1f);
        float d = new Vector2(p.x / half.x, p.y / half.y).magnitude;
        return d >= 1f ? 0f : f.height * 0.5f * (1f + Mathf.Cos(Mathf.PI * d));
    }

    static float Wave(TerrainFeature f, float x, float z)
    {
        Segment(f, x, z, out float t, out float lateral, out float length);
        if (t <= 0f || t >= 1f) return 0f;
        float along = t * length;
        // İlk ve son dalga yumuşakça başlar ve biter; yanlarda yola doğru söner.
        float ends = Smooth01(Mathf.Min(along, length - along) / f.wavelength);
        float sides = Falloff(Mathf.Max(0f, Mathf.Abs(lateral) - f.width * 0.5f), f.falloff);
        float wave = 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * along / f.wavelength));
        return f.height * wave * ends * sides;
    }

    static float Lip(float x, float z, Vector2 size, float width, float height)
    {
        float dx = Mathf.Max(0f, Mathf.Abs(x) - (size.x * 0.5f - width));
        float dz = Mathf.Max(0f, Mathf.Abs(z) - (size.y * 0.5f - width));
        float u = Mathf.Clamp01(Mathf.Max(dx, dz) / width);
        return height * u * u;
    }

    float Lip(float x, float z) => lipHeight <= 0f ? 0f : Lip(x, z, size, lipWidth, lipHeight);

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        // Şekillerin adlarını ve ana noktalarını göster.
        Gizmos.color = new Color(1f, 0.4f, 0.5f);
        foreach (TerrainFeature f in features)
        {
            bool segment = f.type == TerrainFeatureType.Ramp || f.type == TerrainFeatureType.Wave ||
                           f.type == TerrainFeatureType.Halfpipe || f.type == TerrainFeatureType.QuarterPipe;
            Vector2 anchor = segment
                ? (f.start + f.end) * 0.5f : f.center;
            Vector3 p = SurfacePoint(anchor.x, anchor.y) + Vector3.up * 0.5f;
            Gizmos.DrawWireSphere(p, 0.4f);
            UnityEditor.Handles.Label(p + Vector3.up * 0.6f, f.name);
            if (segment)
                Gizmos.DrawLine(SurfacePoint(f.start.x, f.start.y) + Vector3.up * 0.3f,
                                SurfacePoint(f.end.x, f.end.y) + Vector3.up * 0.3f);
        }
    }
#endif
}
