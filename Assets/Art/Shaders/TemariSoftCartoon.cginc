// Soft Cartoon ortak aydınlatması (Built-in Forward, yalnız yiyecek ve karakterler). Kullananlar:
//   Temari/SoftCartoon, Temari/SoftCartoonTopping, Temari/SoftCartoonRiceCoat.
// Bütün geçişler yumuşaktır: sert cel sınırı, kontur ve keskin parlama yoktur. Yansıma probu ve metal/gloss haritası okunmaz.
// Sayılar materyallerdedir; Settings/SoftCartoonLook.asset'ten Temari > Materials > Apply Soft Cartoon ile yazılır.
#ifndef TEMARI_SOFT_CARTOON_INCLUDED
#define TEMARI_SOFT_CARTOON_INCLUDED

sampler2D _MainTex;
fixed4 _Color;
half _Glossiness, _Metallic;
half4 _ShadeTint;      // rgb = gölge tarafının dolgu rengi, a = miktarı
half4 _DamageTint;     // hasar kızarması: rgb = renk, a = miktar (0 = görünüm değişmez); ArenaPlayerVfx yazar
half _RampCenter, _RampSoft, _Sheen, _Rim, _Split, _Scatter, _Richness, _Brightness, _MipBias;

struct SurfaceOutputSoftCartoon
{
    fixed3 Albedo; fixed3 Normal; half3 Emission; fixed Alpha;
    half Smoothness;
    half Face;         // 1 = boyalı yüz: parlama ve kenar ışığı yok denecek kadar az
    half Wet;          // ıslak tane: ek yumuşak parlama
};

half3 SoftCartoonRichness(half3 a, half amount)
{
    return max(0, lerp(dot(a, half3(0.2126, 0.7152, 0.0722)).xxx, a, 1 + amount));
}

half3 SoftCartoonDamage(half3 a)
{
    return lerp(a, _DamageTint.rgb * (0.3 + 0.9 * dot(a, half3(0.2126, 0.7152, 0.0722))), _DamageTint.a);
}

// İnce doku gürültüsü mip kaydırmasıyla yumuşar, boyanmış renk kalır.
half3 SoftCartoonAlbedo(float2 uv)
{
    half3 a = tex2Dbias(_MainTex, float4(uv, 0, _MipBias)).rgb * _Color.rgb;
    return SoftCartoonDamage(SoftCartoonRichness(a, _Richness) * _Brightness);
}

// Dokuya boyalı yüz (wasabi): göz, kaş, ağız ve yanaklar doygun yeşil gövdeden ayrılır. 1 = yüz.
half SoftCartoonFace(half3 c)
{
    half hi = max(c.r, max(c.g, c.b)), lo = min(c.r, min(c.g, c.b));
    half sat = (hi - lo) / max(hi, 0.001);
    half grey = 1 - smoothstep(0.45, 0.68, sat), dark = 1 - smoothstep(0.05, 0.14, hi), pink = smoothstep(0.02, 0.10, c.r - c.g);
    return saturate(max(grey, max(dark, pink)));
}

half4 LightingSoftCartoon(SurfaceOutputSoftCartoon s, half3 l, half3 v, half atten)
{
    half3 sun = _LightColor0.rgb, a = s.Albedo; half lum = dot(sun, 0.333);
    half3 n = normalize(s.Normal);
    half h = dot(n, l) * 0.5 + 0.5, nh = saturate(dot(n, normalize(l + v)));

    half r = smoothstep(_RampCenter - _RampSoft, _RampCenter + _RampSoft, h);
    half lit = r * atten, edge = r * (1 - r) * 4;

    // Sıcak ışık, serin geçiş; ışık sınırında hafif sıcak parıltı.
    half3 c = a * sun * lit * lerp(half3(1 - 0.10 * _Split, 1 - 0.08 * _Split, 1 + 0.12 * _Split), half3(1 + 0.08 * _Split, 1, 1 - 0.12 * _Split), r);
    c += a * half3(1, 0.55, 0.40) * (lum * edge * _Scatter * lerp(0.4, 1, atten));

    // Geniş, düşük parlama.
    half3 metal = lerp(half3(1, 1, 1), a * 3, _Metallic);
    half n8 = nh * nh; n8 *= n8; n8 *= n8;
    half gloss = n8 * _Sheen * (0.5 + 0.5 * s.Smoothness) * (1 - 0.9 * s.Face);
#ifdef SOFT_CARTOON_WET
    half n32 = n8 * n8; n32 *= n32;
    gloss += n32 * s.Wet;
#endif
    c += metal * sun * (gloss * lit);

#ifdef UNITY_PASS_FORWARDBASE
    half fres = 1 - saturate(dot(n, v));
    c += a * _ShadeTint.rgb * (lum * (1 - lit) * _ShadeTint.a * (0.75 + 0.25 * n.y));
    c += (a * 0.85 + 0.06) * (lum * fres * fres * fres * _Rim * (1 - s.Face) * (n.y * 0.4 + 0.6));
#endif
    return half4(c, s.Alpha);
}
#endif
