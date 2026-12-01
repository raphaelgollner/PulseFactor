// Planetas e luas (2026-11-25): so o sol ilumina. Lado do dia com a cor e o relevo (normal map), transicao suave
// no terminador e o lado da noite quase preto (nada da luz ambiente colorida do ceu, que deixava o corpo todo aceso).
// Pacote visual 2 (2026-12-01): nuvens procedurais girando (com sombra no chao), luzes de cidade no lado da noite,
// nevoa de atmosfera na borda do disco e faixa de por do sol no terminador. Tudo zerado por padrao (luas secas).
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
        _RoughMap ("Rugosidade (R: 0 liso, 1 fosco)", 2D) = "white" {}
        _Spec ("Brilho do sol na parte lisa", Range(0, 2)) = 0.6
        _CloudColor ("Nuvens: cor", Color) = (1, 1, 1, 1)
        _CloudAlpha ("Nuvens: opacidade", Range(0, 1)) = 0
        _CloudCover ("Nuvens: limiar (maior = menos nuvem)", Range(0.2, 0.8)) = 0.5
        _CloudScale ("Nuvens: escala", Range(0.5, 8)) = 3
        _CloudSpeed ("Nuvens: giro (rad/s)", Float) = 0.004
        _CityColor ("Cidades: cor", Color) = (1, 0.75, 0.4, 1)
        _CityStrength ("Cidades: forca", Range(0, 3)) = 0
        _AtmoColor ("Atmosfera: cor da borda", Color) = (0.35, 0.6, 1, 1)
        _AtmoStrength ("Atmosfera: forca", Range(0, 1.5)) = 0
        _SunsetColor ("Atmosfera: por do sol", Color) = (1, 0.45, 0.18, 1)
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
            TEXTURE2D(_RoughMap); SAMPLER(sampler_RoughMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Spec;
                half4 _BaseColor;
                half _BumpScale;
                half _Night;
                half _Terminator;
                half4 _CloudColor, _CityColor, _AtmoColor, _SunsetColor;
                half _CloudAlpha, _CloudCover, _CloudScale, _CityStrength, _AtmoStrength;
                float _CloudSpeed;
            CBUFFER_END

            // Ruido de valor 3D na direcao da esfera (sem costura de UV nos polos).
            float Hash3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1) * 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise3(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float Fbm(float3 p, int octaves)
            {
                float a = 0.5, sum = 0.0;
                for (int k = 0; k < octaves; k++) { sum += a * Noise3(p); p = p * 2.03 + 17.1; a *= 0.5; }
                return sum;
            }

            // Nuvem na direcao d (espaco do objeto), girando em torno do eixo do planeta; o ruido torce a si mesmo
            // (domain warp) para sair em redemoinhos e faixas, nao em bolhas.
            float Cloud(float3 d)
            {
                float t = _Time.y * _CloudSpeed;
                float c = cos(t), s = sin(t);
                d = float3(c * d.x - s * d.z, d.y, s * d.x + c * d.z);
                float3 q = d * _CloudScale;
                q.y *= 1.6; // faixas de latitude
                q += (Fbm(q * 0.7 + 3.1, 2) - 0.5) * 1.8;
                return smoothstep(_CloudCover, _CloudCover + 0.16, Fbm(q, 4));
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 tangentWS : TEXCOORD2; float3 bitangentWS : TEXCOORD3; float3 positionWS : TEXCOORD4; float3 dirOS : TEXCOORD5; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(i.normalOS, i.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.normalWS = n.normalWS;
                o.tangentWS = n.tangentWS;
                o.bitangentWS = n.bitangentWS;
                o.dirOS = i.normalOS;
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
                // Rugosidade (2026-11-28): oceano e gelo lisos refletem o sol (brilho especular); rocha fica fosca.
                half rough = SAMPLE_TEXTURE2D(_RoughMap, sampler_RoughMap, i.uv).r;
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 h = normalize(sun.direction + v);
                float gloss = lerp(600.0, 8.0, rough);
                float spec = pow(saturate(dot(n, h)), gloss) * (1.0 - rough) * _Spec * day * (gloss + 8.0) / 64.0;
                col += sun.color * spec;

                float3 d = normalize(i.dirOS);
                float ndl = dot(geo, sun.direction);
                // Nuvens: sombra levemente deslocada para longe do sol, depois a nuvem por cima com a mesma luz do dia.
                float cloud = 0.0;
                if (_CloudAlpha > 0.001)
                {
                    float3 sunOS = normalize(TransformWorldToObjectDir(sun.direction));
                    cloud = Cloud(d) * _CloudAlpha;
                    float shadowCloud = Cloud(normalize(d - sunOS * 0.015)) * _CloudAlpha;
                    col *= 1.0 - shadowCloud * 0.45;
                    // Mesma queda de luz do chao (o terminador suave do chao deixava as nuvens acesas no lado da noite).
                    half3 cloudLit = _CloudColor.rgb * (sun.color * smoothstep(-0.04, 0.2, ndl) * saturate(ndl * 0.6 + 0.55) + _Night * 1.5);
                    col = lerp(col, cloudLit, cloud);
                }
                // Cidades: regioes (ruido largo) cheias de pontos (ruido fino), so em terra firme (parte fosca) e so
                // no lado da noite; as nuvens apagam um pouco.
                if (_CityStrength > 0.001)
                {
                    float region = smoothstep(0.52, 0.7, Fbm(d * 5.0 + 11.0, 2));
                    float dots = smoothstep(0.62, 0.92, Noise3(d * 260.0)) + 0.35 * smoothstep(0.7, 0.95, Noise3(d * 90.0 + 5.0));
                    float land = smoothstep(0.35, 0.6, rough);
                    float night = smoothstep(0.02, -0.22, ndl);
                    col += _CityColor.rgb * (region * dots * land * night * (1.0 - cloud * 0.75) * _CityStrength * 1.6);
                }
                // Atmosfera: nevoa na borda do disco (lado iluminado) e faixa quente no terminador.
                if (_AtmoStrength > 0.001)
                {
                    float rim = pow(1.0 - saturate(dot(geo, v)), 2.6);
                    col += _AtmoColor.rgb * sun.color * rim * saturate(ndl * 1.6 + 0.35) * _AtmoStrength;
                    // Por do sol: faixa estreita no terminador, forte so perto da borda do disco.
                    float band = exp(-(ndl - 0.06) * (ndl - 0.06) / 0.003);
                    col += _SunsetColor.rgb * sun.color * band * (0.02 + rim) * 0.5 * _AtmoStrength;
                }
                return half4(col, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
