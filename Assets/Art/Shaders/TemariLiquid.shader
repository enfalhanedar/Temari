// Temari/Liquid - stilize sıvı yüzeyi (soya sosu, havuz, taş su teknesi). Built-in, saydam.
// - Derinliğe göre renk: kenarda açık/şeffaf, ortada koyu (kamera derinlik dokusu; LiquidSurface açar).
// - Kenarda ince köpük/ışık çizgisi, yavaş kayan prosedürel dalgacıklar (doku gerekmez).
// - Güneş parlaması, ortam yansıması (reflection probe), fresnel.
// - Temari sıvıya girince çevresinde halkalar (LiquidContact: _TemariContact = konum, w = etki).
Shader "Temari/Liquid"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.55, 0.32, 0.18, 0.55)
        _DeepColor ("Deep Color", Color) = (0.16, 0.05, 0.02, 0.95)
        _DepthRange ("Depth Range (m)", Range(0.01, 5)) = 0.5
        _EdgeColor ("Edge Highlight", Color) = (1, 0.85, 0.7, 1)
        _EdgeWidth ("Edge Width (m)", Range(0, 1)) = 0.12
        _Gloss ("Gloss", Range(0.05, 1)) = 0.92
        _SpecColor2 ("Specular", Color) = (1, 0.95, 0.88, 1)
        _Reflection ("Reflection", Range(0, 1)) = 0.35
        _RippleScale ("Ripple Scale", Range(0.05, 5)) = 0.9
        _RippleSpeed ("Ripple Speed", Range(0, 3)) = 0.35
        _RippleStrength ("Ripple Strength", Range(0, 1)) = 0.18
        _ContactRings ("Contact Ring Strength", Range(0, 2)) = 0.9
        _ContactRadius ("Contact Ring Radius (m)", Range(0.2, 10)) = 2.5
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

            fixed4 _ShallowColor, _DeepColor, _EdgeColor, _SpecColor2;
            half _DepthRange, _EdgeWidth, _Gloss, _Reflection, _RippleScale, _RippleSpeed, _RippleStrength;
            half _ContactRings, _ContactRadius;
            float4 _TemariContact;          // xyz = top konumu, w = etki (0..1)
            float _TemariWindTime;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float4 screen : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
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
            float height(float2 p, float t)
            {
                return vnoise(p + float2(t, t * 0.6)) * 0.6 + vnoise(p * 2.3 - float2(t * 0.8, -t * 0.4)) * 0.4;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = (_TemariWindTime > 0 ? _TemariWindTime : _Time.y) * _RippleSpeed;
                float2 p = i.wpos.xz * _RippleScale;
                float e = 0.15;
                float h = height(p, t);
                float2 grad = float2(height(p + float2(e, 0), t) - h, height(p + float2(0, e), t) - h) / e;
                float3 n = normalize(float3(-grad.x * _RippleStrength, 1, -grad.y * _RippleStrength));

                // Temari'nin çevresinde yayılan halkalar
                float d = distance(i.wpos.xz, _TemariContact.xz);
                float ring = sin(d * 6.0 - _Time.y * 7.0) * exp(-d / _ContactRadius) * _TemariContact.w * _ContactRings;
                float2 away = d > 1e-3 ? (i.wpos.xz - _TemariContact.xz) / d : 0;
                n = normalize(n + float3(away.x, 0, away.y) * ring * 0.5);

                // derinlik
                float scene = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen)));
                float depth = max(0, scene - i.screen.z);
                float deep = saturate(depth / _DepthRange);
                fixed4 col = lerp(_ShallowColor, _DeepColor, deep);

                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 H = normalize(L + V);
                half spec = pow(saturate(dot(n, H)), _Gloss * 256.0) * _Gloss * 2.0;
                half fres = pow(1.0 - saturate(dot(n, V)), 4.0);
                half3 refl = DecodeHDR(UNITY_SAMPLE_TEXCUBE(unity_SpecCube0, reflect(-V, n)), unity_SpecCube0_HDR);
                half diff = saturate(dot(n, L)) * 0.5 + 0.5;

                col.rgb = col.rgb * (_LightColor0.rgb * diff * 0.6 + ShadeSH9(float4(n, 1)) * 0.6);
                col.rgb = lerp(col.rgb, refl, fres * _Reflection);
                col.rgb += _SpecColor2.rgb * _LightColor0.rgb * spec;
                float edge = (1.0 - saturate(depth / max(_EdgeWidth, 1e-3))) * (0.6 + 0.4 * h);
                col.rgb = lerp(col.rgb, _EdgeColor.rgb, edge * 0.6 + saturate(ring) * 0.15);
                col.a = saturate(max(col.a, fres * 0.6 + spec) + edge * 0.3);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
    FallBack Off
}
