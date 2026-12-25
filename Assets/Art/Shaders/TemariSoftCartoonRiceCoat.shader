// Temari/SoftCartoonRiceCoat - soya ya da nehirle boyanan pirinç taneleri, Soft Cartoon aydınlatmasıyla.
// Köşe renkleri Temari/RiceSoyCoat ile aynıdır (RiceCoatingLayer yazar):
//   R = 1 - boya, G = 1 - ıslaklık, B = tane başına rastgelelik. Boyasız tane Temari/SoftCartoon ile birebir aynı görünür.
Shader "Temari/SoftCartoonRiceCoat"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness (sheen weight)", Range(0,1)) = 0.15
        [Gamma] _Metallic ("Metallic (sheen tint)", Range(0,1)) = 0
        _SoyColor ("Stain Color", Color) = (0.42, 0.22, 0.10, 1)
        _StainStrength ("Stain Strength", Range(0, 1)) = 0.75
        _WetDarken ("Wet Darken", Range(0, 1)) = 0.4
        _WetGloss ("Wet Smoothness", Range(0, 1)) = 0.82
        _StainGloss ("Stained Smoothness", Range(0, 1)) = 0.28
        _WetHighlight ("Wet Highlight", Range(0, 0.45)) = 0.35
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
        LOD 200

        CGPROGRAM
        #pragma surface surf SoftCartoon vertex:vert fullforwardshadows nolightmap nodynlightmap nodirlightmap
        #pragma target 3.0
        #define SOFT_CARTOON_WET
        #include "TemariSoftCartoon.cginc"

        fixed4 _SoyColor;
        half _StainStrength, _WetDarken, _WetGloss, _StainGloss, _WetHighlight;

        struct Input { float2 uv_MainTex; float4 coat; };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.coat = v.color;
        }

        void surf(Input IN, inout SurfaceOutputSoftCartoon o)
        {
            half3 base = tex2Dbias(_MainTex, float4(IN.uv_MainTex, 0, _MipBias)).rgb * _Color.rgb;
            half grain = IN.coat.b;
            half stain = saturate((1 - IN.coat.r) * _StainStrength * lerp(0.8, 1.15, grain));
            half wet = 1 - IN.coat.g;

            // Boya karışımı Temari/RiceSoyCoat ile aynıdır (algısal uzayda; kısmi boya griye kaçmaz).
            half3 soy = LinearToGammaSpace(_SoyColor.rgb) * lerp(0.85, 1.1, grain);
            half3 mixed = GammaToLinearSpace(lerp(LinearToGammaSpace(base), soy, stain));
            half3 albedo = lerp(base, mixed, saturate(stain * 50));      // boyasız tane: dönüşüm yuvarlaması yok
            albedo *= 1 - _WetDarken * wet * saturate(stain * 2);

            o.Albedo = SoftCartoonDamage(SoftCartoonRichness(albedo, _Richness) * _Brightness);
            half wetGrain = wet * saturate(stain * 3);
            o.Smoothness = lerp(lerp(_Glossiness, _StainGloss, stain), _WetGloss, wetGrain);
            o.Wet = _WetHighlight * wetGrain;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
