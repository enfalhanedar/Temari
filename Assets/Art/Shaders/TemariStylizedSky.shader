// Temari/StylizedSky — Level01 için stilize gökyüzü (Built-in RP, skybox materyali).
// Mavi gradyan, yumuşak güneş, yavaşça kayan organik bulutlar (domain-warped fbm, güneşe göre gölgelenir)
// ve ufukta iki katman uzak dağ silüeti (pusla karışır). Doku kullanmaz; tüm değerler materyaldedir.
Shader "Temari/StylizedSky"
{
    Properties
    {
        [Header(Sky)]
        _ZenithColor ("Zenith", Color) = (0.24, 0.50, 0.86, 1)
        _HorizonColor ("Horizon", Color) = (0.70, 0.84, 0.95, 1)
        _GroundColor ("Below Horizon", Color) = (0.62, 0.70, 0.74, 1)
        _GradientPower ("Gradient Power", Range(0.2, 3)) = 0.55
        _Exposure ("Exposure", Range(0.2, 3)) = 1

        [Header(Sun)]
        _SunColor ("Sun Color", Color) = (1, 0.95, 0.85, 1)
        _SunSize ("Sun Size", Range(0.995, 0.99995)) = 0.9993
        _SunGlow ("Sun Glow", Range(0, 2)) = 0.35

        [Header(Clouds)]
        _CloudColor ("Lit Color", Color) = (1, 0.99, 0.97, 1)
        _CloudShadow ("Shadow Color", Color) = (0.66, 0.74, 0.86, 1)
        _CloudScale ("Scale", Range(0.1, 4)) = 0.9
        _CloudCoverage ("Coverage", Range(0, 1)) = 0.48
        _CloudSoftness ("Softness", Range(0.01, 0.5)) = 0.18
        _CloudWarp ("Organic Warp", Range(0, 2)) = 0.8
        _CloudSpeed ("Speed", Range(0, 0.05)) = 0.006
        _CloudDir ("Wind Direction (xy)", Vector) = (1, 0.35, 0, 0)
        _CloudOpacity ("Opacity", Range(0, 1)) = 0.92
        _CloudHorizonFade ("Horizon Fade", Range(0.01, 0.5)) = 0.12

        [Header(Mountains)]
        _MountainFar ("Far Color", Color) = (0.55, 0.66, 0.80, 1)
        _MountainNear ("Near Color", Color) = (0.42, 0.55, 0.66, 1)
        _MountainHeight ("Height (rad)", Range(0, 0.3)) = 0.085
        _MountainSeed ("Seed", Float) = 3.7
        _MountainHaze ("Base Haze", Range(0, 1)) = 0.55
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            half4 _ZenithColor, _HorizonColor, _GroundColor, _SunColor, _CloudColor, _CloudShadow, _MountainFar, _MountainNear;
            half _GradientPower, _Exposure, _SunSize, _SunGlow;
            float _CloudScale, _CloudCoverage, _CloudSoftness, _CloudWarp, _CloudSpeed, _CloudOpacity, _CloudHorizonFade;
            float4 _CloudDir;
            float _MountainHeight, _MountainSeed, _MountainHaze;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash21 (float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

            float noise2 (float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i), b = hash21(i + float2(1, 0)), c = hash21(i + float2(0, 1)), d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm (float2 p, int octaves)
            {
                float v = 0.0, a = 0.5;
                const float2x2 r = float2x2(0.8, -0.6, 0.6, 0.8);
                for (int i = 0; i < octaves; i++) { v += a * noise2(p); p = mul(r, p) * 2.03 + 17.1; a *= 0.5; }
                return v;
            }

            // Bulut yoğunluğu: büyük ölçekli kümeler + domain warp ile organik kenarlar.
            float cloudDensity (float2 uv)
            {
                float2 w = float2(fbm(uv * 0.7 + 3.1, 3), fbm(uv * 0.7 + 8.7, 3)) - 0.5;
                float2 p = uv + w * _CloudWarp;
                float base = fbm(p, 5);
                float billow = 1.0 - abs(fbm(p * 2.1 + 5.0, 3) * 2.0 - 1.0);   // kabarık kenarlar
                float d = base * 0.8 + billow * 0.2;
                float cov = 1.0 - _CloudCoverage;
                return smoothstep(cov - _CloudSoftness, cov + _CloudSoftness, d);
            }

            // Dikişsiz sırt çizgisi: azimutu bir daire üzerinde örnekler.
            float ridge (float az, float seed, float freq)
            {
                float2 c = float2(cos(az), sin(az)) * freq + seed;
                float n = fbm(c, 4);
                float sharp = 1.0 - abs(noise2(c * 1.7 + 11.0) * 2.0 - 1.0);
                return n * 0.75 + sharp * 0.25;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float elev = asin(clamp(d.y, -1, 1));
                float az = atan2(d.z, d.x);

                // Gökyüzü gradyanı
                float t = pow(saturate(d.y), _GradientPower);
                half3 col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, t);
                col = d.y < 0 ? lerp(_HorizonColor.rgb, _GroundColor.rgb, saturate(-d.y * 6.0)) : col;

                // Güneş
                float3 sunDir = normalize(_WorldSpaceLightPos0.xyz);
                float sd = dot(d, sunDir);
                col += _SunColor.rgb * _SunGlow * pow(saturate(sd), 24.0) * 0.6;
                col += _SunColor.rgb * _SunGlow * pow(saturate(sd), 4.0) * 0.15;
                float disc = smoothstep(_SunSize, _SunSize + 0.00025, sd);

                // Bulutlar (yalnız ufkun üstünde, düzlem projeksiyonu)
                float cloudMask = 0.0;
                if (d.y > 0.0)
                {
                    float2 uv = d.xz / (d.y + 0.18) * _CloudScale;
                    float2 wind = normalize(_CloudDir.xy + 1e-4) * _Time.y * _CloudSpeed;
                    uv += wind;
                    float den = cloudDensity(uv);
                    // Güneşe doğru kaydırılmış ikinci örnekle basit öz-gölgeleme
                    float2 toSun = normalize(sunDir.xz + 1e-4) * 0.12;
                    float den2 = cloudDensity(uv + toSun);
                    float lit = saturate(1.0 - (den2 - den * 0.6) * 1.6);
                    half3 cc = lerp(_CloudShadow.rgb, _CloudColor.rgb, lit);
                    cc += _SunColor.rgb * pow(saturate(sd), 8.0) * (1.0 - den) * 0.5;   // güneş kenarında gümüş çizgi
                    float fade = smoothstep(0.0, _CloudHorizonFade, d.y);
                    cloudMask = den * _CloudOpacity * fade;
                    col = lerp(col, cc, cloudMask);
                }
                col += _SunColor.rgb * disc * (1.0 - cloudMask) * 3.0;

                // Uzak dağlar: arka (yüksek, açık) ve ön (alçak, koyu) katman
                float hFar = (ridge(az, _MountainSeed, 2.2) - 0.25) * _MountainHeight * 1.25;
                float hNear = (ridge(az, _MountainSeed + 9.3, 3.4) - 0.35) * _MountainHeight * 0.85;
                float aa = 0.0015;
                float mFar = 1.0 - smoothstep(hFar - aa, hFar + aa, elev);
                float mNear = 1.0 - smoothstep(hNear - aa, hNear + aa, elev);
                // Pus: dağın tabanı ufuk rengine karışır, tepeler daha belirgin kalır.
                half3 farCol = lerp(_MountainFar.rgb, _HorizonColor.rgb, _MountainHaze * (0.6 + 0.4 * (1.0 - saturate((hFar - elev) * 30.0))));
                half3 nearCol = lerp(_MountainNear.rgb, _HorizonColor.rgb, _MountainHaze * (0.4 + 0.6 * (1.0 - saturate((hNear - elev) * 30.0))));
                // Dağ tepelerine güneş yönünden hafif ışık
                float sunSide = saturate(dot(normalize(float2(d.x, d.z)), normalize(sunDir.xz + 1e-4)) * 0.5 + 0.5);
                farCol *= lerp(0.94, 1.06, sunSide);
                nearCol *= lerp(0.92, 1.06, sunSide);
                col = lerp(col, farCol, mFar * step(-0.02, elev));
                col = lerp(col, nearCol, mNear * step(-0.02, elev));

                return half4(col * _Exposure, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
