// Temari/Foliage - stilize bitki örtüsü (sakura, çalı, bonsai, saksı çiçekleri). Built-in, surface shader.
// - Alpha cutout kartlar, çift yüz (Cull Off). Kart normalleri Blender'da "hacim normali" olarak yazıldı:
//   taç tek bir yumuşak kütle gibi ışık alır.
// - Yumuşak (wrap) ışık + arkadan gelen güneşte yapraktan geçen ışık (translucency).
// - Vertex rengi (Blender "Wind"): R = salınım ağırlığı, G = faz, B = iç gölge (AO).
// - Rüzgâr global değerlerden gelir (ShaderWind: _TemariWind, _TemariWindTime); script yoksa hafif varsayılan esinti.
// İç hacimler (Shell) aynı shader'ı dokusuz kullanır.
Shader "Temari/Foliage"
{
    Properties
    {
        _MainTex ("Atlas (RGB) Alpha (A)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.45
        _Wrap ("Soft Light Wrap", Range(0,1)) = 0.55
        _AOStrength ("Inner Shadow", Range(0,1)) = 0.45
        _Translucency ("Translucency", Range(0,2)) = 0.6
        _TransColor ("Translucency Color", Color) = (1,0.75,0.6,1)
        _WindStrength ("Wind Sway (m)", Range(0,3)) = 0.6
        _WindFrequency ("Wind Frequency", Range(0,4)) = 1.1
        _FlutterStrength ("Card Flutter (m)", Range(0,0.5)) = 0.06
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        LOD 200
        Cull Off

        CGPROGRAM
        #pragma surface surf Foliage vertex:vert alphatest:_Cutoff addshadow fullforwardshadows
        #pragma target 3.0
        #include "UnityPBSLighting.cginc"

        sampler2D _MainTex;
        fixed4 _Color;
        half _Wrap, _AOStrength, _Translucency, _WindStrength, _WindFrequency, _FlutterStrength;
        fixed4 _TransColor;
        float4 _TemariWind;       // xyz = yön * güç, w = esinti (0..1)
        float _TemariWindTime;    // oyun duraklayınca durur

        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
        };

        void vert(inout appdata_full v)
        {
            float weight = v.color.r;
            float phase = v.color.g * 6.2831;
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            float3 wind = _TemariWind.xyz;
            float strength = length(wind);
            float gust = _TemariWind.w;
            float time = _TemariWindTime;
            if (strength < 1e-4) { wind = float3(0.7, 0, 0.3); strength = 0.35; gust = 0.2; time = _Time.y; }
            float3 dir = wind / strength;
            float t = time * _WindFrequency;
            // Büyük, yavaş salınım (bütün taç) + daha hızlı ikincil dalga (dal grupları).
            float sway = sin(t + wp.x * 0.045 + wp.z * 0.035) * 0.6 + sin(t * 2.3 + phase) * 0.25;
            float bend = strength * 0.5 + gust * 0.6;
            float3 offset = dir * (sway * 0.5 + bend * 0.5) * weight * _WindStrength;
            offset.y -= abs(sway) * 0.15 * weight * _WindStrength;       // eğilen dal hafifçe aşağı iner
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, offset);
            // Kart titreşimi: esintide yapraklar kıpırdar.
            v.vertex.xyz += v.normal * sin(t * 6.0 + phase + wp.y * 0.3) * _FlutterStrength * weight * (0.5 + gust);
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            half ao = lerp(1.0 - _AOStrength, 1.0, saturate(IN.color.b));
            o.Albedo = c.rgb * ao;
            o.Alpha = c.a;
        }

        half4 LightingFoliage(SurfaceOutput s, half3 viewDir, UnityGI gi)
        {
            half3 L = gi.light.dir;
            half ndl = dot(s.Normal, L);
            half diff = saturate((ndl + _Wrap) / (1.0 + _Wrap));
            half back = pow(saturate(dot(viewDir, -L)), 4.0) * (1.0 - saturate(ndl) * 0.5);
            half4 c;
            c.rgb = s.Albedo * gi.light.color * diff
                  + s.Albedo * _TransColor.rgb * gi.light.color * back * _Translucency;
            #ifdef UNITY_LIGHT_FUNCTION_APPLY_INDIRECT
            c.rgb += s.Albedo * gi.indirect.diffuse;
            #endif
            c.a = s.Alpha;
            return c;
        }

        void LightingFoliage_GI(SurfaceOutput s, UnityGIInput data, inout UnityGI gi)
        {
            gi = UnityGlobalIllumination(data, 1.0, s.Normal);
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/Cutout/VertexLit"
}
