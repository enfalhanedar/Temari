// Temari/SoySauce - Level01 soya sosu kasesi (Built-in, saydam ama neredeyse opak).
// - Koyu, parlak sos; yalnız ince yerlerde (kase kenarı, topla temas çizgisi) kehribar renginde ışık geçirir.
// - Yüzey SoySauceSurface'in yükseklik dokusuyla (_SoyHeightTex) köşe bazında yükselir; normal dokudan hesaplanır.
// - Durgunken neredeyse düz ve parlak; yalnız çok hafif, uzun dalga boylu kıpırtı. Güneş parlaması, reflection probe yansıması, fresnel.
// - Topla kesişme yumuşatılır: derinlik farkı küçüldükçe sos incelir ve kehribara döner (sert kesim çizgisi olmaz).
Shader "Temari/SoySauce"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.075, 0.022, 0.010, 0.97)
        _AmberColor ("Shallow Amber", Color) = (0.62, 0.27, 0.07, 0.7)
        _AmberDepth ("Amber Depth (m)", Range(0.002, 0.2)) = 0.035
        _ContactSoftness ("Contact Softness (m)", Range(0.001, 0.05)) = 0.012
        _Gloss ("Gloss", Range(0.5, 1)) = 0.95
        _SpecColor2 ("Specular", Color) = (1, 0.93, 0.84, 1)
        _Reflection ("Reflection", Range(0, 1)) = 0.6
        _RippleScale ("Micro Ripple Scale", Range(0.5, 20)) = 6
        _RippleSpeed ("Micro Ripple Speed", Range(0, 2)) = 0.25
        _RippleStrength ("Micro Ripple Strength", Range(0, 0.3)) = 0.04
        _WaveNormal ("Wave Normal Strength", Range(0, 3)) = 1
        [HideInInspector] _SoyHeightTex ("Height", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _DeepColor, _AmberColor, _SpecColor2;
            half _AmberDepth, _ContactSoftness, _Gloss, _Reflection, _RippleScale, _RippleSpeed, _RippleStrength, _WaveNormal;
            sampler2D _SoyHeightTex;
            float4 _SoyRect;     // xy = ızgara köşesi (dünya xz), z = 1 / genişlik, w = dinlenme yüksekliği
            float4 _SoyGrid;     // x = ızgara boyutu, y = hücre (m)
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float4 screen : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            // Izgara noktaları dokunun texel merkezlerine denk gelir.
            float2 HeightUV(float2 xz)
            {
                float2 g = saturate((xz - _SoyRect.xy) * _SoyRect.z);
                float size = max(_SoyGrid.x, 2);
                return (g * (size - 1) + 0.5) / size;
            }

            v2f vert(appdata_base v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                if (_SoyGrid.x > 1) w.y += tex2Dlod(_SoyHeightTex, float4(HeightUV(w.xz), 0, 0)).r;
                o.wpos = w;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                o.screen = ComputeScreenPos(o.pos);
                COMPUTE_EYEDEPTH(o.screen.z);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), u.x),
                            lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), u.x), u.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Dalga normali (yükseklik dokusundan merkezi fark)
                float3 n = float3(0, 1, 0);
                if (_SoyGrid.x > 1)
                {
                    // Geniş örnekleme (2 hücre): ızgara ölçeğindeki keskinlik normale yansımaz.
                    float texel = 2.0 / _SoyGrid.x;
                    float2 uv = HeightUV(i.wpos.xz);
                    float hl = tex2D(_SoyHeightTex, uv - float2(texel, 0)).r, hr = tex2D(_SoyHeightTex, uv + float2(texel, 0)).r;
                    float hd = tex2D(_SoyHeightTex, uv - float2(0, texel)).r, hu = tex2D(_SoyHeightTex, uv + float2(0, texel)).r;
                    float2 grad = float2(hr - hl, hu - hd) / (4.0 * _SoyGrid.y);
                    n = normalize(float3(-grad.x * _WaveNormal, 1, -grad.y * _WaveNormal));
                }
                // Neredeyse durgun yüzey: tek oktavlı, uzun dalga boylu, çok yavaş kıpırtı (tekrar eden desen yok).
                float t = _Time.y * _RippleSpeed;
                float2 p = i.wpos.xz * _RippleScale;
                float e = 0.25;
                float h0 = vnoise(p + t);
                float hx = vnoise(p + float2(e, 0) + t);
                float hz = vnoise(p + float2(0, e) + t);
                n = normalize(n + float3(-(hx - h0), 0, -(hz - h0)) / e * _RippleStrength);

                // İnce yerler: kase kenarı ve topla temas
                float scene = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen)));
                float depth = max(0, scene - i.screen.z);
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float thickness = depth * saturate(abs(V.y) + 0.15);          // görüş açısına göre sıvının kalınlığı
                float amber = 1.0 - saturate(thickness / _AmberDepth);
                amber *= amber * amber;                                         // yalnız gerçekten ince yerlerde
                fixed4 col = lerp(_DeepColor, _AmberColor, amber);

                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 H = normalize(L + V);
                half spec = pow(saturate(dot(n, H)), _Gloss * 512.0) * _Gloss * 3.0;
                half fres = 0.04 + 0.96 * pow(1.0 - saturate(dot(n, V)), 5.0);
                half3 refl = DecodeHDR(UNITY_SAMPLE_TEXCUBE(unity_SpecCube0, reflect(-V, n)), unity_SpecCube0_HDR);
                half diff = saturate(dot(n, L)) * 0.4 + 0.6;

                // Kehribar kısımda ışık sıvının içinden geçer (alttaki seramik ve ışık rengi karışır)
                col.rgb *= _LightColor0.rgb * diff * 0.55 + ShadeSH9(float4(n, 1)) * 0.7 + amber * _LightColor0.rgb * 0.35;
                col.rgb = lerp(col.rgb, refl * 0.85, saturate(fres * _Reflection));
                col.rgb += _SpecColor2.rgb * _LightColor0.rgb * spec;

                // Topla ve kenarla kesişmede sert çizgi yerine birkaç milimetrelik yumuşak geçiş
                float contact = saturate(depth / _ContactSoftness);
                col.a = saturate(max(col.a, fres * 0.8 + spec)) * lerp(0.55, 1.0, contact);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
    FallBack Off
}
