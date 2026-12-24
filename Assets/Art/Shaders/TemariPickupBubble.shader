// SE417 R1 malzeme pickup kabarcığı: Standard ışık ve yansıma (M_Bubble gibi) + nadirlik renginde parlak kenar.
// İç kısım neredeyse saydam kalır (malzeme görünür); kenar fresnel ile renklenir ve hafif kendi ışığıyla parlar.
// Premultiplied alfa: emisyon saydamlıktan bağımsız eklenir, bu yüzden kenar parlaklığı _RimEmission ile sınırlı tutulur.
Shader "Temari/PickupBubble"
{
    Properties
    {
        _Color ("Interior Tint (A = interior opacity)", Color) = (1, 1, 1, 0.08)
        _RimColor ("Rim Color", Color) = (1, 1, 1, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.6
        _RimAlpha ("Rim Opacity", Range(0, 1)) = 0.55
        _RimEmission ("Rim Emission", Range(0, 2)) = 0.55
        _Glossiness ("Smoothness", Range(0, 1)) = 0.96
        _Metallic ("Metallic", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        LOD 200
        ZWrite Off

        CGPROGRAM
        #pragma surface surf Standard alpha:premul noshadow
        #pragma target 3.0

        fixed4 _Color;
        fixed4 _RimColor;
        half _RimPower, _RimAlpha, _RimEmission, _Glossiness, _Metallic;

        struct Input { float3 viewDir; float3 worldNormal; };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            half rim = pow(1.0 - saturate(dot(normalize(IN.viewDir), o.Normal)), _RimPower);
            o.Albedo = lerp(_Color.rgb, _RimColor.rgb, rim);
            o.Emission = _RimColor.rgb * (rim * _RimEmission);
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = lerp(_Color.a, _RimAlpha, rim);
        }
        ENDCG
    }
    FallBack "Transparent/VertexLit"
}
