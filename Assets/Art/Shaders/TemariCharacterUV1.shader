// Temari/CharacterUV1 - Built-in Standard ışığı, albedo ikinci UV setinden (TEXCOORD1) okunur.
// Level01 wasabisi: onaylı boyalı yüzlü 4K doku Blender'daki UV_Wasabi'ye (FBX'te ikinci UV) aittir;
// birinci UV (Tripo) başka bir düzendir. Faz 8'deki yüz shader'ı bunun yerine geçecek.
Shader "Temari/CharacterUV1"
{
    Properties
    {
        _MainTex ("Albedo (UV1)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;

        struct Input { float2 uv2_MainTex; };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv2_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Metallic = 0;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
