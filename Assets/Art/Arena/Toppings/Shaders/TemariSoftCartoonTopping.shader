// Temari/SoftCartoonTopping - Temari/ToppingDeform'un (D2 + temas sıkıştırması) Soft Cartoon aydınlatmalı sürümü.
// Köşe aşaması Temari/ToppingDeform ile birebir aynıdır (_TCtrl, temas düzlemleri, UV2 indeks / UV3 ağırlık); birinde yapılan
// değişiklik diğerine de yapılır. Kaymayı ChallengeR1Toppings yazar; gölge geçişi de aynı kaymayı kullanır (addshadow).
Shader "Temari/SoftCartoonTopping"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpScale ("Normal Scale", Float) = 1
        _ReliefScale ("Normal Relief (Soft Cartoon)", Range(0,1)) = 0.15
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _Glossiness ("Smoothness (sheen weight)", Range(0,1)) = 0.5
        [Gamma] _Metallic ("Metallic (sheen tint)", Range(0,1)) = 0
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _EmissionMap ("Emission Map", 2D) = "white" {}
        [Header(Soft Cartoon)]
        _ShadeTint ("Shade Fill (A amount)", Color) = (0.94,0.86,0.88,0.24)
        _RampCenter ("Ramp Center", Range(0,1)) = 0.56
        _RampSoft ("Ramp Softness", Range(0.12,0.6)) = 0.34
        _Sheen ("Sheen", Range(0,1)) = 0.1
        _Rim ("Rim", Range(0,1)) = 0.26
        _Split ("Warm Light, Cool Shade", Range(0,1)) = 0.45
        _Scatter ("Soft Edge Glow", Range(0,1)) = 0.1
        _Richness ("Color Richness", Range(-1,1)) = 0.1
        _Brightness ("Brightness", Range(0.5,1.2)) = 0.94
        _MipBias ("Texture Softness (mip bias)", Range(0,4)) = 2.2
        [HideInInspector] _DamageTint ("Damage Tint (A amount, runtime)", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf SoftCartoon vertex:vert fullforwardshadows addshadow nolightmap nodynlightmap nodirlightmap
        #pragma target 3.5
        #pragma shader_feature_local _NORMALMAP
        #pragma shader_feature_local _EMISSION
        #include "Assets/Art/Shaders/TemariSoftCartoon.cginc"

        sampler2D _BumpMap, _EmissionMap;
        half _BumpScale, _ReliefScale;
        half4 _EmissionColor;

        #define TOPPING_MAX_CONTROLS 64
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

        void surf(Input IN, inout SurfaceOutputSoftCartoon o)
        {
            o.Albedo = SoftCartoonAlbedo(IN.uv_MainTex);
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        #ifdef _NORMALMAP
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale * _ReliefScale);
        #endif
        #ifdef _EMISSION
            o.Emission = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
        #endif
        }
        ENDCG
    }
    FallBack "Diffuse"
}
