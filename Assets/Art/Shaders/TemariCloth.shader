// Temari/Cloth - rüzgârda salınan kumaş (noren perdeleri). Built-in Standard ışığı + vertex salınımı.
// Üst kenar sabit, alt kenar en çok salınır: ağırlık UV'nin dikey ekseninden gelir (Blender'da üst v = 1).
// Rüzgâr ShaderWind'in global değerlerinden gelir; script yoksa hafif varsayılan esinti.
Shader "Temari/Cloth"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.15
        _SwayAmount ("Sway (m)", Range(0, 2)) = 0.35
        _SwaySpeed ("Sway Speed", Range(0, 5)) = 1.4
        _Ripple ("Fabric Ripple", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard vertex:vert addshadow fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness, _SwayAmount, _SwaySpeed, _Ripple;
        float4 _TemariWind;
        float _TemariWindTime;

        struct Input { float2 uv_MainTex; };

        void vert(inout appdata_full v)
        {
            float w = 1.0 - saturate(v.texcoord.y);
            w = w * w;                                    // üst sabit, alt serbest
            float3 wind = _TemariWind.xyz;
            float s = length(wind);
            float time = _TemariWindTime;
            float gust = _TemariWind.w;
            if (s < 1e-4) { wind = float3(0.7, 0, 0.3); s = 0.35; time = _Time.y; gust = 0.2; }
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            float t = time * _SwaySpeed;
            float wave = sin(t + wp.x * 0.25) * 0.6 + sin(t * 2.7 + wp.x * 0.9 + v.texcoord.y * 3.0) * _Ripple * 0.4;
            float3 dir = wind / s;
            float3 offset = dir * (s * 0.4 + gust * 0.6 + wave * 0.5) * w * _SwayAmount;
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, offset);
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
