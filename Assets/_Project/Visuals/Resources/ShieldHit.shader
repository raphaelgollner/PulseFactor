// Impacto no escudo (pacote visual 5, 2026-12-01): casca em volta da nave (esfera achatada no tamanho dela) que so
// aparece quando o escudo leva tiro. Do ponto do impacto sai uma onda pela casca, desenhando a grade de hexagonos;
// o centro do impacto brilha forte e some rapido. Ate 4 impactos ao mesmo tempo. Aditiva, sem profundidade.
Shader "PulseFactor/ShieldHit"
{
    Properties
    {
        _Color ("Cor do escudo", Color) = (0.35, 0.75, 1.6, 1)
        _HexScale ("Hexagonos por unidade", Float) = 14
        _Life ("Duracao da onda (s)", Float) = 0.9
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _HexScale, _Life;
            CBUFFER_END
            float4 _Hits[4]; // xyz = ponto na casca (espaco do objeto, raio 0,5), w = idade do impacto (s)

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posOS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 viewWS : TEXCOORD2; float3 normalOS : TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.posOS = i.positionOS.xyz;
                o.normalOS = i.normalOS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.viewWS = GetWorldSpaceViewDir(p.positionWS);
                return o;
            }

            // Borda do hexagono (0 no miolo, 1 na aresta) numa grade 2D.
            float HexEdge(float2 p)
            {
                const float2 s = float2(1.0, 1.7320508);
                float2 a = (frac(p / s) - 0.5) * s;
                float2 b = (frac((p - s * 0.5) / s) - 0.5) * s;
                float2 g = dot(a, a) < dot(b, b) ? a : b;
                g = abs(g);
                float d = max(dot(g, s * 0.5), g.x);
                return smoothstep(0.4, 0.49, d);
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = abs(normalize(i.normalOS));
                float2 plane = n.x > n.y && n.x > n.z ? i.posOS.yz : (n.y > n.z ? i.posOS.xz : i.posOS.xy);
                float hex = HexEdge(plane * _HexScale);
                float3 dirOS = normalize(i.posOS) * 0.5;

                float wave = 0.0, spot = 0.0, alive = 0.0;
                [unroll]
                for (int k = 0; k < 4; k++)
                {
                    float age = _Hits[k].w;
                    if (age < 0.0 || age > _Life) continue;
                    float life = 1.0 - age / _Life;
                    float d = distance(dirOS, _Hits[k].xyz);          // 0..1 pela casca
                    float front2 = age / _Life * 0.75;                  // a onda corre ate 3/4 da casca
                    float ring = exp(-pow((d - front2) / 0.05, 2.0));
                    float reach = saturate(1.0 - d / 0.8);              // mais fraca longe do impacto
                    wave += ring * life * reach * reach;
                    spot += exp(-d * d / 0.012) * saturate(1.0 - age / 0.35);
                    alive = max(alive, life);
                }
                float fres = pow(1.0 - saturate(abs(dot(normalize(i.normalWS), normalize(i.viewWS)))), 3.0);
                float glow = wave * (0.15 + hex * 1.6) + spot * (0.9 + hex) + fres * alive * 0.06;
                glow *= front ? 1.0 : 0.45; // o lado de dentro da casca mais fraco
                return half4(_Color.rgb * glow, 0);
            }
            ENDHLSL
        }
    }
}
