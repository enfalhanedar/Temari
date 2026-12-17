using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sakura Reverie arayüz görsellerini koddan üretir (PNG, saydam, mipmap'siz; kâğıt ve plakalar 9-slice).
/// Yalnız soyut parçalar üretilir: kâğıt, kurdele, plaka, dalga, kordon ve basit glif ikonlar. İllüstrasyon
/// gerektiren varlıklar (maskot, malzeme ve yetenek ikonları) üretilmez; SE417_ARENA.md'deki listeye göre çizilir.
/// Aynı dosyaların üzerine yazar (yalnız Assets/Art/UI/Reverie).
/// </summary>
static class ReverieArt
{
    public const string Folder = "Assets/Art/UI/Reverie";

    // Sabit palet (görsellere gömülen renkler). Boyanan sprite'lar beyaz tabanlıdır.
    static readonly Color Cream = new Color(0.975f, 0.94f, 0.86f);
    static readonly Color KraftEdge = new Color(0.62f, 0.45f, 0.3f);
    static readonly Color Ink = new Color(0.29f, 0.2f, 0.15f);
    static readonly Color Vermilion = new Color(0.74f, 0.26f, 0.2f);
    static readonly Color VermilionDark = new Color(0.45f, 0.13f, 0.1f);
    static readonly Color Gold = new Color(0.9f, 0.7f, 0.33f);
    static readonly Color GoldDark = new Color(0.55f, 0.37f, 0.13f);

    public static Sprite Card, Grain, InnerCard, Plaque, Ribbon, Wave, CordBow;
    public static Sprite Play, Torii, Gear, Door, Back, Clock, Coin, Fan;
    public static Sprite Help, Close, Lock, Check, Bowl, Plate, MapPath, Disc, Ring;

    public static void GenerateAll()
    {
        HudSetupTool.EnsureFolder(Folder);
        Card = Save("UIR_Card", 256, 256, CardPixel, new Vector4(76, 76, 76, 76));
        Grain = Save("UIR_PaperGrain", 256, 256, GrainPixel, Vector4.zero, wrap: true);
        InnerCard = Save("UIR_InnerCard", 192, 192, InnerCardPixel, new Vector4(60, 60, 60, 60));
        Plaque = Save("UIR_Plaque", 256, 112, PlaquePixel, new Vector4(56, 40, 56, 40));
        Ribbon = Save("UIR_Ribbon", 384, 128, RibbonPixel, new Vector4(92, 44, 92, 44));
        Wave = Save("UIR_Seigaiha", 128, 64, WavePixel, Vector4.zero, wrap: true);
        CordBow = Save("UIR_CordBow", 192, 144, CordPixel, Vector4.zero);
        Play = Save("UIR_Icon_Play", 128, 128, Glyph(PlaySdf), Vector4.zero);
        Torii = Save("UIR_Icon_Torii", 128, 128, Glyph(ToriiSdf), Vector4.zero);
        Gear = Save("UIR_Icon_Gear", 128, 128, Glyph(GearSdf), Vector4.zero);
        Door = Save("UIR_Icon_Door", 128, 128, Glyph(DoorSdf), Vector4.zero);
        Back = Save("UIR_Icon_Back", 128, 128, Glyph(BackSdf), Vector4.zero);
        Clock = Save("UIR_Icon_Clock", 128, 128, Glyph(ClockSdf), Vector4.zero);
        Fan = Save("UIR_Icon_Fan", 128, 128, Glyph(FanSdf), Vector4.zero);
        Coin = Save("UIR_Icon_Coin", 128, 128, CoinPixel, Vector4.zero);
        Help = Save("UIR_Icon_Help", 128, 128, Glyph(HelpSdf), Vector4.zero);
        Close = Save("UIR_Icon_Close", 128, 128, Glyph(CloseSdf), Vector4.zero);
        Lock = Save("UIR_Icon_Lock", 128, 128, Glyph(LockSdf), Vector4.zero);
        Check = Save("UIR_Icon_Check", 128, 128, Glyph(CheckSdf), Vector4.zero);
        Bowl = Save("UIR_Icon_Bowl", 128, 128, Glyph(BowlSdf), Vector4.zero);
        Plate = Save("UIR_Icon_Plate", 128, 128, Glyph(PlateSdf), Vector4.zero);
        MapPath = Save("UIR_MapDot", 32, 32, Glyph(p => Vector2.Distance(p, new Vector2(16f, 16f)) - 11f), Vector4.zero);
        Disc = Save("UIR_Disc", 128, 128, Glyph(p => Vector2.Distance(p, new Vector2(64f, 64f)) - 60f), Vector4.zero);
        Ring = Save("UIR_Ring", 128, 128, Glyph(p => Mathf.Abs(Vector2.Distance(p, new Vector2(64f, 64f)) - 56f) - 5f), Vector4.zero);
    }

    // ------------------------------------------------------------------ kâğıt

    /// <summary>Organik (yırtık washi) kenarlı krem kart; kenarda hafif kraft yanığı, altında yumuşak gölge.</summary>
    static Color CardPixel(int x, int y)
    {
        Vector2 p = new Vector2(x - 127.5f, y - 127.5f);
        float wobble = (Fbm(x * 0.09f, y * 0.09f, 3) - 0.5f) * 7f + (Hash(x, y) - 0.5f) * 1.2f;
        float d = RoundedBox(p, new Vector2(110f, 110f), 20f) + wobble;
        float shadowD = RoundedBox(p + new Vector2(0f, 5f), new Vector2(110f, 110f), 24f);
        float shadow = 0.24f * Smooth(16f, -2f, shadowD);
        if (d > 0.8f) return new Color(0.1f, 0.06f, 0.03f, shadow);

        float grain = (Fbm(x * 0.05f, y * 0.05f, 4) - 0.5f) * 0.05f + (Hash(x * 3, y * 7) - 0.5f) * 0.02f;
        Color c = Cream * (1f + grain);
        float edge = Smooth(-16f, 0f, d);                                     // kenara doğru kraft yanığı
        c = Color.Lerp(c, new Color(0.9f, 0.8f, 0.63f), edge * 0.55f);
        c = Color.Lerp(c, KraftEdge, Smooth(-2.2f, 0f, d) * 0.55f);           // ince kraft kenar çizgisi
        c.a = Mathf.Max(Smooth(0.8f, -0.6f, d), shadow);
        return c;
    }

    /// <summary>Döşenebilir washi lifleri: çoğu saydam, ince açık/koyu lifler.</summary>
    static Color GrainPixel(int x, int y)
    {
        float u = x / 256f, v = y / 256f;
        float fib = 0f;
        // Döşenebilir olsun diye gürültü torus üzerinde örneklenir.
        float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f;
        float nx = Mathf.Cos(a) * 3f + 10f, ny = Mathf.Sin(a) * 3f + 10f, nz = Mathf.Cos(b) * 3f + 20f, nw = Mathf.Sin(b) * 3f + 20f;
        float streak = Mathf.PerlinNoise(nx * 0.7f + nz * 6f, ny * 0.7f + nw * 6f);
        fib += Mathf.Max(0f, streak - 0.62f) * 2.2f;
        float speck = Hash(x, y);
        float darkSpeck = speck > 0.995f ? 0.5f : 0f;
        float mottled = Mathf.PerlinNoise(nx * 2f + nz, ny * 2f + nw) - 0.5f;
        float alpha = Mathf.Clamp01(fib * 0.35f + darkSpeck * 0.4f + Mathf.Abs(mottled) * 0.08f);
        Color tone = darkSpeck > 0f ? KraftEdge : (mottled > 0f ? new Color(1f, 0.99f, 0.95f) : new Color(0.75f, 0.62f, 0.45f));
        tone.a = alpha;
        return tone;
    }

    /// <summary>İç kart: biraz koyu kâğıt, çift ince kahve çerçeve.</summary>
    static Color InnerCardPixel(int x, int y)
    {
        Vector2 p = new Vector2(x - 95.5f, y - 95.5f);
        float wobble = (Fbm(x * 0.12f, y * 0.12f, 2) - 0.5f) * 3f;
        float d = RoundedBox(p, new Vector2(84f, 84f), 12f) + wobble;
        float shadow = 0.18f * Smooth(8f, -2f, RoundedBox(p + new Vector2(0f, 3f), new Vector2(84f, 84f), 14f));
        if (d > 0.8f) return new Color(0.1f, 0.06f, 0.03f, shadow);
        float grain = (Fbm(x * 0.07f, y * 0.07f, 3) - 0.5f) * 0.05f;
        Color c = new Color(0.985f, 0.955f, 0.885f) * (1f + grain);
        float line1 = Smooth(1.6f, 0.4f, Mathf.Abs(d + 10f));
        float line2 = Smooth(1.1f, 0.2f, Mathf.Abs(d + 15f));
        c = Color.Lerp(c, KraftEdge, line1 * 0.6f + line2 * 0.35f);
        c = Color.Lerp(c, KraftEdge, Smooth(-1.8f, 0f, d) * 0.4f);
        c.a = Mathf.Max(Smooth(0.8f, -0.6f, d), shadow);
        return c;
    }

    // ------------------------------------------------------------------ butonlar

    /// <summary>Beyaz tabanlı kâğıt plaka: ince iç çizgi, koyu kenar, altta gölge. Renkle boyanır.</summary>
    static Color PlaquePixel(int x, int y)
    {
        Vector2 p = new Vector2(x - 127.5f, y - 57.5f);
        float wobble = (Fbm(x * 0.1f, y * 0.1f, 2) - 0.5f) * 2.2f;
        float d = RoundedBox(p, new Vector2(118f, 44f), 26f) + wobble;
        float shadow = 0.28f * Smooth(7f, -2f, RoundedBox(p + new Vector2(0f, 4.5f), new Vector2(118f, 44f), 26f));
        if (d > 0.8f) return new Color(0.08f, 0.05f, 0.03f, shadow);
        float grain = (Fbm(x * 0.08f, y * 0.08f, 3) - 0.5f) * 0.06f + (Hash(x, y) - 0.5f) * 0.015f;
        float lum = 1f + grain - 0.04f;
        lum -= Smooth(-8f, 0f, d) * 0.06f;                                   // kenara doğru hafif koyulaşma
        lum = Mathf.Lerp(lum, 0.72f, Smooth(1.3f, 0.2f, Mathf.Abs(d + 7f)) * 0.7f);   // iç çizgi
        lum = Mathf.Lerp(lum, 0.5f, Smooth(-2f, 0f, d));                      // dış kenar
        Color c = new Color(lum, lum, lum, Mathf.Max(Smooth(0.8f, -0.6f, d), shadow));
        return c;
    }

    /// <summary>Uçları çatallı (swallowtail) vermilyon kurdele, krem dikiş çizgisi.</summary>
    static Color RibbonPixel(int x, int y)
    {
        float cy = 63.5f, half = 40f;
        float dy = Mathf.Abs(y - cy);
        float notch = 24f * (1f - dy / half);
        float left = 14f + notch, right = 369f - notch;
        float wav = (Fbm(x * 0.05f, y * 0.05f, 2) - 0.5f) * 2f;
        // İşaretli uzaklık: içeride negatif.
        float d = Mathf.Max(dy - half + wav, Mathf.Max(left - x, x - right));
        float shadowD = Mathf.Max(Mathf.Abs(y + 5f - cy) - half, Mathf.Max(left - x, x - right));
        float shadow = 0.3f * Smooth(7f, -2f, shadowD);
        if (d > 0.8f) return new Color(0.1f, 0.03f, 0.02f, shadow);

        float t = (y - (cy - half)) / (2f * half);                           // 0 alt, 1 üst
        Color c = Vermilion * Mathf.Lerp(0.86f, 1.07f, t);
        float cloth = (Fbm(x * 0.12f, y * 0.4f, 3) - 0.5f) * 0.08f;
        c *= 1f + cloth;
        float stitch = Smooth(1.3f, 0.3f, Mathf.Abs(dy - (half - 8f))) * Smooth(10f, 14f, Mathf.Min(x - left, right - x));
        c = Color.Lerp(c, new Color(0.99f, 0.9f, 0.78f), stitch * 0.7f);
        c = Color.Lerp(c, VermilionDark, Smooth(-2.2f, 0f, d) * 0.85f);
        c.a = Mathf.Max(Smooth(0.8f, -0.6f, d), shadow);
        return c;
    }

    // ------------------------------------------------------------------ süsler

    /// <summary>Seigaiha (dalga) deseni: beyaz halkalar, döşenebilir.</summary>
    static Color WavePixel(int x, int y)
    {
        const float R = 64f;
        Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
        float bestY = float.MaxValue, dist = 0f;
        bool found = false;
        for (int row = -1; row <= 4; row++)
        {
            float cyy = row * R * 0.5f;
            float offset = (row & 1) == 1 ? R : 0f;
            for (int k = -1; k <= 2; k++)
            {
                Vector2 c = new Vector2(offset + k * 2f * R, cyy);
                float dd = Vector2.Distance(p, c);
                if (dd < R && cyy < bestY) { bestY = cyy; dist = dd; found = true; }
            }
        }
        if (!found) return new Color(1f, 1f, 1f, 0f);
        float ring = Mathf.Repeat(dist, R / 4f);
        float line = Smooth(2.2f, 0.8f, Mathf.Min(ring, R / 4f - ring));
        float outer = Smooth(2.4f, 0.8f, Mathf.Abs(dist - R + 1.2f));
        return new Color(1f, 1f, 1f, Mathf.Max(line, outer));
    }

    /// <summary>Kırmızı kordon fiyonku: iki ilmek, düğüm ve püsküllü iki uç.</summary>
    static Color CordPixel(int x, int y)
    {
        Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
        Vector2 knot = new Vector2(96f, 84f);
        float d = float.MaxValue;
        // İlmekler (elips halkalar).
        d = Mathf.Min(d, EllipseRing(p, new Vector2(60f, 98f), new Vector2(36f, 24f), 18f, 7.5f));
        d = Mathf.Min(d, EllipseRing(p, new Vector2(132f, 98f), new Vector2(36f, 24f), -18f, 7.5f));
        // Uçlar: hafif kıvrımlı eğriler.
        d = Mathf.Min(d, Curve(p, t => new Vector2(Mathf.Lerp(92f, 50f, t) + Mathf.Sin(t * 5f) * 7f, Mathf.Lerp(80f, 22f, t)), 6.5f));
        d = Mathf.Min(d, Curve(p, t => new Vector2(Mathf.Lerp(100f, 140f, t) - Mathf.Sin(t * 5f) * 7f, Mathf.Lerp(80f, 28f, t)), 6.5f));
        // Püsküller ve düğüm.
        float tassel = Mathf.Min(Vector2.Distance(p, new Vector2(50f, 18f)) - 10f, Vector2.Distance(p, new Vector2(140f, 24f)) - 10f);
        float knotD = Vector2.Distance(p, knot) - 15f;
        float all = Mathf.Min(Mathf.Min(d, tassel), knotD);
        if (all > 1.2f) return new Color(0f, 0f, 0f, 0f);
        float shade = Mathf.Clamp01(-all / 7f);                               // tüp gibi ortası açık
        Color c = Color.Lerp(VermilionDark, Vermilion * 1.12f, Mathf.Sqrt(shade));
        if (knotD < 0f) c = Color.Lerp(c, Vermilion * 0.9f, 0.3f);
        c.a = Smooth(1.2f, -0.4f, all);
        return c;
    }

    static float EllipseRing(Vector2 p, Vector2 c, Vector2 r, float angleDeg, float width)
    {
        float a = angleDeg * Mathf.Deg2Rad;
        Vector2 q = p - c;
        q = new Vector2(q.x * Mathf.Cos(a) + q.y * Mathf.Sin(a), -q.x * Mathf.Sin(a) + q.y * Mathf.Cos(a));
        float k = new Vector2(q.x / r.x, q.y / r.y).magnitude;
        float approx = (k - 1f) * Mathf.Min(r.x, r.y);
        return Mathf.Abs(approx) - width;
    }

    static float Curve(Vector2 p, Func<float, Vector2> f, float width)
    {
        float best = float.MaxValue;
        Vector2 prev = f(0f);
        for (int i = 1; i <= 24; i++)
        {
            Vector2 next = f(i / 24f);
            best = Mathf.Min(best, Segment(p, prev, next));
            prev = next;
        }
        return best - width;
    }

    // ------------------------------------------------------------------ ikonlar (beyaz glif)

    static Func<int, int, Color> Glyph(Func<Vector2, float> sdf) => (x, y) =>
    {
        float d = sdf(new Vector2(x + 0.5f, y + 0.5f));
        return new Color(1f, 1f, 1f, Smooth(1f, -1f, d));
    };

    static float PlaySdf(Vector2 p)
    {
        // Yuvarlatılmış üçgen.
        Vector2 a = new Vector2(38f, 26f), b = new Vector2(38f, 102f), c = new Vector2(104f, 64f);
        return Triangle(p, a, b, c) - 7f;
    }

    static float ToriiSdf(Vector2 p)
    {
        float d = float.MaxValue;
        // Kasagi: uçları yukarı kıvrık üst kiriş.
        float u = (p.x - 64f) / 58f;
        float top = 104f + 7f * u * u;
        if (Mathf.Abs(p.x - 64f) < 58f) d = Mathf.Min(d, Mathf.Abs(p.y - top) - 6f);
        else d = Mathf.Min(d, Vector2.Distance(p, new Vector2(64f + Mathf.Sign(p.x - 64f) * 58f, 111f)) - 6f);
        d = Mathf.Min(d, Box(p, new Vector2(64f, 90f), new Vector2(46f, 4f)));    // shimaki
        d = Mathf.Min(d, Box(p, new Vector2(64f, 70f), new Vector2(46f, 4.5f)));  // nuki
        d = Mathf.Min(d, Box(p, new Vector2(64f, 80f), new Vector2(4f, 7f)));     // gakuzuka
        d = Mathf.Min(d, Box(p, new Vector2(38f, 52f), new Vector2(6f, 42f)));    // direkler
        d = Mathf.Min(d, Box(p, new Vector2(90f, 52f), new Vector2(6f, 42f)));
        return d;
    }

    static float GearSdf(Vector2 p)
    {
        Vector2 q = p - new Vector2(64f, 64f);
        float r = q.magnitude;
        float ang = Mathf.Atan2(q.y, q.x);
        float teeth = Mathf.Cos(ang * 8f);
        float outer = 40f + Mathf.Clamp(teeth * 14f, -3f, 7f);
        float body = r - outer;
        float hole = 16f - r;
        return Mathf.Max(body, hole);
    }

    static float DoorSdf(Vector2 p)
    {
        // Çerçeve (açık kapı) ve içeri açılan kanat; kanadın tokmağı boşluk.
        float frame = Mathf.Abs(Box(p, new Vector2(70f, 64f), new Vector2(30f, 50f))) - 4.5f;
        float leaf = Quad(p, new Vector2(40f, 14f), new Vector2(76f, 24f), new Vector2(76f, 104f), new Vector2(40f, 114f));
        float knob = 5.5f - Vector2.Distance(p, new Vector2(66f, 64f));
        return Mathf.Min(Mathf.Max(frame, -(leaf - 3f)), Mathf.Max(leaf, knob));
    }

    /// <summary>Soru işareti: üstte kanca, altta nokta.</summary>
    static float HelpSdf(Vector2 p)
    {
        float hook = Curve(p, t =>
        {
            if (t < 0.7f)
            {
                float a = Mathf.Lerp(200f, -60f, t / 0.7f) * Mathf.Deg2Rad;
                return new Vector2(64f + 26f * Mathf.Cos(a), 82f + 24f * Mathf.Sin(a));
            }
            float k = (t - 0.7f) / 0.3f;
            return Vector2.Lerp(new Vector2(64f + 26f * Mathf.Cos(-60f * Mathf.Deg2Rad), 82f + 24f * Mathf.Sin(-60f * Mathf.Deg2Rad)), new Vector2(64f, 46f), k);
        }, 8.5f);
        float dot = Vector2.Distance(p, new Vector2(64f, 22f)) - 9.5f;
        return Mathf.Min(hook, dot);
    }

    static float CloseSdf(Vector2 p) =>
        Mathf.Min(Segment(p, new Vector2(36f, 36f), new Vector2(92f, 92f)), Segment(p, new Vector2(36f, 92f), new Vector2(92f, 36f))) - 8f;

    static float LockSdf(Vector2 p)
    {
        float body = RoundedBox(p - new Vector2(64f, 46f), new Vector2(34f, 28f), 8f);
        float shackle = Mathf.Abs(Vector2.Distance(p, new Vector2(64f, 80f)) - 22f) - 7f;
        shackle = Mathf.Max(shackle, 70f - p.y);
        float legs = Mathf.Min(Box(p, new Vector2(42f, 74f), new Vector2(7f, 8f)), Box(p, new Vector2(86f, 74f), new Vector2(7f, 8f)));
        float hole = 6f - Vector2.Distance(p, new Vector2(64f, 48f));
        return Mathf.Max(Mathf.Min(body, Mathf.Min(shackle, legs)), hole);
    }

    static float CheckSdf(Vector2 p) =>
        Mathf.Min(Segment(p, new Vector2(30f, 66f), new Vector2(54f, 40f)), Segment(p, new Vector2(54f, 40f), new Vector2(100f, 94f))) - 9f;

    /// <summary>Pirinç kâsesi: sipariş / malzeme adımı.</summary>
    static float BowlSdf(Vector2 p)
    {
        float bowl = Mathf.Max(Vector2.Distance(p, new Vector2(64f, 70f)) - 46f, p.y - 70f);
        float rice = Mathf.Max(Vector2.Distance(p, new Vector2(64f, 70f)) - 34f, 70f - p.y);
        rice = Mathf.Max(rice, -(p.y - 74f));
        float foot = Box(p, new Vector2(64f, 20f), new Vector2(18f, 4f));
        return Mathf.Min(Mathf.Min(bowl, foot), rice);
    }

    /// <summary>Servis tabağı ve kubbe: teslim adımı.</summary>
    static float PlateSdf(Vector2 p)
    {
        float plate = RoundedBox(p - new Vector2(64f, 34f), new Vector2(54f, 6f), 6f);
        float dome = Mathf.Max(Mathf.Abs(Vector2.Distance(p, new Vector2(64f, 44f)) - 36f) - 6f, 44f - p.y);
        float knob = Vector2.Distance(p, new Vector2(64f, 88f)) - 8f;
        return Mathf.Min(plate, Mathf.Min(dome, knob));
    }

    static float BackSdf(Vector2 p) =>
        Mathf.Min(Segment(p, new Vector2(80f, 102f), new Vector2(44f, 64f)), Segment(p, new Vector2(44f, 64f), new Vector2(80f, 26f))) - 8f;

    static float ClockSdf(Vector2 p)
    {
        Vector2 c = new Vector2(64f, 64f);
        float ring = Mathf.Abs(Vector2.Distance(p, c) - 44f) - 6f;
        float hands = Mathf.Min(Segment(p, c, new Vector2(64f, 96f)) - 5f, Segment(p, c, new Vector2(88f, 64f)) - 5f);
        return Mathf.Min(ring, hands);
    }

    /// <summary>Uchiwa/sensu yelpaze: zorluk seçimi ikonu.</summary>
    static float FanSdf(Vector2 p)
    {
        Vector2 c = new Vector2(64f, 22f);
        Vector2 q = p - c;
        float r = q.magnitude;
        float ang = Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg;                    // dikeyden açı
        float wedge = Mathf.Max(Mathf.Abs(ang) - 62f, Mathf.Max(r - 92f, 26f - r));
        // Kaburgalar arası ince boşluklar.
        float ribs = Mathf.Abs(Mathf.Repeat(ang + 62f, 124f / 6f) - 124f / 12f);
        float gap = (124f / 12f - ribs) * r * Mathf.Deg2Rad - 1.6f;
        float leaf = Mathf.Max(wedge, -gap);
        float handle = Vector2.Distance(p, c) - 9f;
        return Mathf.Min(leaf, handle);
    }

    /// <summary>Altın para: hedef puan ikonu (renkli).</summary>
    static Color CoinPixel(int x, int y)
    {
        Vector2 p = new Vector2(x + 0.5f, y + 0.5f), c = new Vector2(64f, 64f);
        float r = Vector2.Distance(p, c);
        float d = r - 52f;
        if (d > 1.2f) return new Color(0f, 0f, 0f, 0f);
        float t = (p.y - 12f) / 104f;
        Color col = Gold * Mathf.Lerp(0.85f, 1.12f, t);
        col = Color.Lerp(col, GoldDark, Smooth(1.6f, 0.3f, Mathf.Abs(r - 42f)) * 0.7f);
        // Ortada beş yapraklı çiçek.
        Vector2 q = p - c;
        float ang = Mathf.Atan2(q.y, q.x);
        float petal = q.magnitude - (14f + 9f * Mathf.Abs(Mathf.Cos(ang * 2.5f)));
        col = Color.Lerp(col, GoldDark * 1.15f, Smooth(1f, -1f, petal) * 0.55f);
        col = Color.Lerp(col, GoldDark * 0.8f, Smooth(-2.4f, 0f, d));
        col.a = Smooth(1.2f, -0.4f, d);
        return col;
    }

    // ------------------------------------------------------------------ yardımcılar

    static Sprite Save(string name, int w, int h, Func<int, int, Color> pixel, Vector4 border, bool wrap = false)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var colors = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                colors[y * w + x] = pixel(x, y);
        tex.SetPixels(colors);
        string path = $"{Folder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.sRGBTexture = true;
        importer.wrapMode = wrap ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spriteBorder = border;       // x sol, y alt, z sağ, w üst
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static float Smooth(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    static float RoundedBox(Vector2 p, Vector2 half, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + new Vector2(r, r);
        return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
    }

    static float Box(Vector2 p, Vector2 c, Vector2 half) => RoundedBox(p - c, half, 1.5f);

    static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    /// <summary>Dışbükey çokgen için işaretli uzaklık (içeride negatif). Köşeler saat yönünün tersine verilir ya da değil; mutlak değer kullanılır.</summary>
    static float Polygon(Vector2 p, params Vector2[] v)
    {
        float d = float.MaxValue;
        bool inside = true;
        float sign = 0f;
        for (int i = 0; i < v.Length; i++)
        {
            Vector2 a = v[i], b = v[(i + 1) % v.Length];
            d = Mathf.Min(d, Segment(p, a, b));
            float s = Mathf.Sign(Cross(b - a, p - a));
            if (sign == 0f) sign = s;
            else if (s != sign) inside = false;
        }
        return inside ? -d : d;
    }

    static float Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c) => Polygon(p, a, b, c);
    static float Quad(Vector2 p, Vector2 a, Vector2 b, Vector2 c, Vector2 d) => Polygon(p, a, b, c, d);

    static float Hash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h ^ (h >> 16)) / (float)uint.MaxValue;
        }
    }

    static float Fbm(float x, float y, int octaves)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Mathf.PerlinNoise(x + i * 17.3f, y + i * 31.7f) * amp;
            norm += amp; amp *= 0.5f; x *= 2f; y *= 2f;
        }
        return sum / norm;
    }
}
