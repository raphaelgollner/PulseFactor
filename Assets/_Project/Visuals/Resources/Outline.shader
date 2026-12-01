// Contorno ambar da arma selecionada na previa do estaleiro (2026-11-27): casca invertida (so as faces de tras),
// empurrada pela normal, cor solida HDR. _Width em metros no espaco do objeto do mundo (a previa tem escala 1).
Shader "PulseFactor/Outline"
{
    Properties
    {
        _Color("Color", Color) = (1, 0.62, 0.17, 1)
        _Width("Width", Float) = 0.06
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Width;
            CBUFFER_END

            struct A { float4 pos : POSITION; float3 normal : NORMAL; };
            struct V { float4 pos : SV_POSITION; };

            V vert(A i)
            {
                V o;
                float3 world = TransformObjectToWorld(i.pos.xyz);
                float3 n = normalize(TransformObjectToWorldNormal(i.normal));
                o.pos = TransformWorldToHClip(world + n * _Width);
                return o;
            }

            half4 frag(V i) : SV_Target { return half4(_Color.rgb * 2.2, 1); }
            ENDHLSL
        }
    }
}
