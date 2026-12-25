// Temari/SoftCartoon - yumuşak çizgi film görünümü (Built-in): pirinç, karides, wasabi, malzemeler, mochi, lotus platformu.
// _FACE_PROTECT: dokuya boyalı yüz (wasabi) bulanıklaşmaz, renk değiştirmez ve parlamaz.
Shader "Temari/SoftCartoon"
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
        [Toggle(_FACE_PROTECT)] _FaceProtect ("Protect Painted Face", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf SoftCartoon fullforwardshadows nolightmap nodynlightmap nodirlightmap
        #pragma target 3.0
        #pragma shader_feature_local _NORMALMAP
        #pragma shader_feature_local _EMISSION
        #pragma shader_feature_local _FACE_PROTECT
        #include "TemariSoftCartoon.cginc"

        sampler2D _BumpMap, _EmissionMap;
        half _BumpScale, _ReliefScale;
        half4 _EmissionColor;

        struct Input { float2 uv_MainTex; };

        void surf(Input IN, inout SurfaceOutputSoftCartoon o)
        {
        #ifdef _FACE_PROTECT
            half3 c = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            o.Face = SoftCartoonFace(c);
            o.Albedo = SoftCartoonRichness(c, _Richness * (1 - o.Face)) * _Brightness;
        #else
            o.Albedo = SoftCartoonAlbedo(IN.uv_MainTex);
        #endif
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
