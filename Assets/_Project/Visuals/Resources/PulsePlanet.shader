// Planetas e luas (2026-11-25): so o sol ilumina. Lado do dia com a cor e o relevo (normal map), transicao suave
// no terminador e o lado da noite quase preto (nada da luz ambiente colorida do ceu, que deixava o corpo todo aceso).
Shader "PulseFactor/Planet"
{
    Properties
    {
        _BaseMap ("Cor", 2D) = "white" {}
        _BaseColor ("Tinta", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Relevo", 2D) = "bump" {}
        _BumpScale ("Forca do relevo", Range(0, 2)) = 1
        _Night ("Noite (luz minima)", Range(0, 0.2)) = 0.015
        _Terminator ("Suavidade do terminador", Range(0.01, 0.5)) = 0.18
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _BumpScale;
                half _Night;
                half _Terminator;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 tangentWS : TEXCOORD2; float3 bitangentWS : TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(i.normalOS, i.tangentOS);
                o.positionCS = p.positionCS;
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.normalWS = n.normalWS;
                o.tangentWS = n.tangentWS;
                o.bitangentWS = n.bitangentWS;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                float3 geo = normalize(i.normalWS);
                float3 n = normalize(TransformTangentToWorld(nTS, half3x3(i.tangentWS, i.bitangentWS, geo)));
                Light sun = GetMainLight();
                // Terminador pela normal da esfera (suave) e relevo pela normal do mapa (so no lado do dia).
                float day = smoothstep(-_Terminator, _Terminator, dot(geo, sun.direction));
                float shade = saturate(dot(n, sun.direction) * 0.85 + 0.15);
                half3 col = albedo.rgb * (sun.color * day * shade + _Night);
                return half4(col, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
