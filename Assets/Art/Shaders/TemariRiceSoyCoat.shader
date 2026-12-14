// Temari/RiceSoyCoat - soya sosuyla kaplanabilen pirinç taneleri (Built-in, Standard aydınlatma).
// Kaplama köşe renklerinden okunur (TemariSoyCoating yazar):
//   R = 1 - boya (kalıcı kahverengi), G = 1 - ıslaklık (koyulaşma ve parlaklık, zamanla söner), B = tane başına rastgelelik.
// Köşe rengi olmayan mesh beyaz döner = temiz pirinç (görünüm Standard ile aynı).
Shader "Temari/RiceSoyCoat"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0, 1)) = 0.15
        _Metallic ("Metallic", Range(0, 1)) = 0
        _SoyColor ("Soy Stain Color", Color) = (0.42, 0.22, 0.10, 1)
        _StainStrength ("Stain Strength", Range(0, 1)) = 0.75
        _WetDarken ("Wet Darken", Range(0, 1)) = 0.4
        _WetGloss ("Wet Smoothness", Range(0, 1)) = 0.82
        _StainGloss ("Stained Smoothness", Range(0, 1)) = 0.28
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color, _SoyColor;
        half _Glossiness, _Metallic, _StainStrength, _WetDarken, _WetGloss, _StainGloss;

        struct Input
        {
            float2 uv_MainTex;
            float4 coat;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.coat = v.color;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 base = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            half grain = IN.coat.b;                                   // tane başına 0..1
            half stain = saturate((1 - IN.coat.r) * _StainStrength * lerp(0.8, 1.15, grain));
            half wet = 1 - IN.coat.g;

            // Sos rengi taneden taneye hafif değişir (bazısı daha kehribar, bazısı daha koyu).
            // Karışım algısal (gamma) uzayda yapılır: kısmi boyada da sıcak kahverengi tonu korunur, griye kaçmaz.
            half3 soy = LinearToGammaSpace(_SoyColor.rgb) * lerp(0.85, 1.1, grain);
            half3 albedo = GammaToLinearSpace(lerp(LinearToGammaSpace(base.rgb), soy, stain));
            // Islakken koyulaşır (yalnız sos değen tanelerde).
            albedo *= 1 - _WetDarken * wet * saturate(stain * 2);

            o.Albedo = albedo;
            o.Metallic = _Metallic;
            half gloss = lerp(_Glossiness, _StainGloss, stain);
            o.Smoothness = lerp(gloss, _WetGloss, wet * saturate(stain * 3));
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
