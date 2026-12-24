// SE417 Challenge, deneysel (Aşama 3, seçenek D2): R1 topping parçaları için seyrek kontrol noktası deformasyonu.
// Aydınlatma Built-in Standard (metallic) ile aynı modeldir; aynı haritalar ve anahtar kelimeler (_NORMALMAP,
// _METALLICGLOSSMAP, _EMISSION). Köşe kayması: UV2 = 4 kontrol indeksi, UV3 = 4 ağırlık; _TCtrl = kontrol
// kaymaları (nesne uzayı, ChallengeR1Toppings her kare MaterialPropertyBlock ile yazar). Normaller değişmez.
// Gölge geçişi de aynı kaymayı kullanır (addshadow). Kaynak geometri değişmez; UV2/UV3 çalışma anı kopyasındadır.
// Temas sıkıştırması (yalnız görsel, köşe başına; ChallengeR1Toppings.CompressPoint ile birebir aynı formül):
// _TContactPlane0/1 = (n.xyz, d) dünya düzlemleri, _TContactBall = (merkez.xyz, pirinç yarıçapı), _TContactParams = (bant, korunan oran, düzlem sayısı).
Shader "Temari/ToppingDeform"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpScale ("Normal Scale", Float) = 1
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _MetallicGlossMap ("Metallic (R) Smoothness (A)", 2D) = "white" {}
        [Gamma] _Metallic ("Metallic", Range(0,1)) = 0
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _GlossMapScale ("Smoothness Scale", Range(0,1)) = 1
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _EmissionMap ("Emission Map", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard vertex:vert fullforwardshadows addshadow
        #pragma target 3.5
        #pragma shader_feature_local _NORMALMAP
        #pragma shader_feature_local _METALLICGLOSSMAP
        #pragma shader_feature_local _EMISSION

        #define TOPPING_MAX_CONTROLS 64

        sampler2D _MainTex, _BumpMap, _MetallicGlossMap, _EmissionMap;
        fixed4 _Color;
        half _BumpScale, _Metallic, _Glossiness, _GlossMapScale;
        half4 _EmissionColor;
        float4 _TCtrl[TOPPING_MAX_CONTROLS];
        float4 _TContactPlane0, _TContactPlane1, _TContactBall, _TContactParams;

        float3 CompressPlane(float3 pw, float3 dir, float3 rice, float thick, float4 pl)
        {
            float band = _TContactParams.x;
            float g = dot(pw, pl.xyz) - pl.w;
            float target = band * exp((g - band) / band);
            float down = max(0.0, -dot(dir, pl.xyz));
            float fl = max(dot(rice, pl.xyz) - pl.w, 0.0) - _TContactParams.y * thick * down;
            float gNew = max(g, min(target, max(fl, g)));
            return (g < band) ? pw + pl.xyz * (gNew - g) : pw;
        }

        struct Input { float2 uv_MainTex; };

        void vert(inout appdata_full v)
        {
            float4 ci = v.texcoord2;
            float4 cw = v.texcoord3;
            float3 d = _TCtrl[(int)ci.x].xyz * cw.x + _TCtrl[(int)ci.y].xyz * cw.y
                     + _TCtrl[(int)ci.z].xyz * cw.z + _TCtrl[(int)ci.w].xyz * cw.w;
            float3 restW = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
            v.vertex.xyz += d;
            if (_TContactParams.z > 0.5)
            {
                float3 pw = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                float thick = max(0.0, length(restW - _TContactBall.xyz) - _TContactBall.w);
                float3 off = pw - _TContactBall.xyz;
                float len = max(length(off), 1e-6);
                float3 dir = off / len;
                float3 rice = pw - dir * thick;
                pw = CompressPlane(pw, dir, rice, thick, _TContactPlane0);
                if (_TContactParams.z > 1.5) pw = CompressPlane(pw, dir, rice, thick, _TContactPlane1);
                v.vertex.xyz = mul(unity_WorldToObject, float4(pw, 1.0)).xyz;
            }
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a;
        #ifdef _METALLICGLOSSMAP
            fixed4 mg = tex2D(_MetallicGlossMap, IN.uv_MainTex);
            o.Metallic = mg.r;
            o.Smoothness = mg.a * _GlossMapScale;
        #else
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
        #endif
        #ifdef _NORMALMAP
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
        #endif
        #ifdef _EMISSION
            o.Emission = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
        #endif
        }
        ENDCG
    }
    FallBack "Standard"
}
