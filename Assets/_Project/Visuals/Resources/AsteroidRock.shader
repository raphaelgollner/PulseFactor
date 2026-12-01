// Rocha dos asteroides (pedido do autor, 2026-12-01): textura de rocha feita no shader (granulado, manchas,
// pintas escuras e camadas), no espaco do objeto (nao estica nem tem costura), e o minerio por cima, entregando o
// recurso: manchas e veios na cor do minerio, mais metalicos e lisos, com pontos brilhantes (ouro, platina) e um
// brilho proprio leve (Liborium). Sem minerio (_OreAmount 0): rocha padrao, usada tambem nas rochas de enfeite.
// Iluminacao do URP (sol, sombras, ambiente, reflexo do ceu); instancing para as rochas desenhadas na GPU.
Shader "PulseFactor/AsteroidRock"
{
    Properties
    {
        _RockLight ("Rocha clara", Color) = (0.47, 0.43, 0.39, 1)
        _RockDark ("Rocha escura", Color) = (0.17, 0.155, 0.145, 1)
        _NoiseScale ("Escala do desenho (no objeto)", Float) = 3
        _Bands ("Camadas (0-1)", Range(0, 1)) = 0
        _OreColor ("Minerio: cor", Color) = (0, 0, 0, 1)
        _OreColor2 ("Minerio: segunda cor (a = usa)", Color) = (0, 0, 0, 0)
        _OreAmount ("Minerio: quantidade", Range(0, 1)) = 0
        _OreVeins ("Minerio: 0 manchas, 1 veios", Range(0, 1)) = 0.5
        _OreMetal ("Minerio: metalico", Range(0, 1)) = 0.4
        _OreSmooth ("Minerio: liso", Range(0, 1)) = 0.5
        _Sparkle ("Pontos brilhantes", Range(0, 6)) = 0
        _OreGlow ("Brilho proprio", Range(0, 4)) = 0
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
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RockLight, _RockDark, _OreColor, _OreColor2;
                float _NoiseScale, _Bands, _OreAmount, _OreVeins, _OreMetal, _OreSmooth, _Sparkle, _OreGlow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 posOS : TEXCOORD2;
                float fog : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.posOS = i.positionOS.xyz;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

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

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 p = i.posOS * _NoiseScale;
                float3 n = normalize(i.normalWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));

                // Rocha: manchas grandes, granulado fino, pintas escuras e camadas.
                float big = Fbm(p, 4);
                float grain = Noise3(p * 9.0 + 3.7);
                half3 albedo = lerp(_RockDark.rgb, _RockLight.rgb, saturate(big * 1.5 - 0.25));
                albedo *= 0.82 + 0.36 * grain;
                float pits = step(0.9, Hash3(floor(p * 14.0)));
                albedo *= 1.0 - pits * 0.35;
                float band = smoothstep(0.35, 0.65, frac(p.y * 1.3 + big * 0.9));
                albedo = lerp(albedo, albedo * half3(1.12, 0.96, 0.84), _Bands * band);

                // Minerio: manchas (blotch) e/ou veios finos (linhas onde o ruido cruza o meio).
                float veinNoise = Fbm(p * 1.6 + 11.0, 3);
                float veins = 1.0 - smoothstep(0.0, 0.05, abs(veinNoise - 0.5));
                float blotch = smoothstep(0.52, 0.68, Fbm(p * 1.1 + 23.0, 3));
                float ore = saturate(lerp(blotch, veins + blotch * 0.35, _OreVeins)) * saturate(_OreAmount * 1.6);
                ore *= step(0.001, _OreAmount);
                float ore2 = smoothstep(0.58, 0.72, Fbm(p * 2.2 + 37.0, 2)) * _OreColor2.a * saturate(_OreAmount * 1.4);
                albedo = lerp(albedo, _OreColor.rgb, ore);
                albedo = lerp(albedo, _OreColor2.rgb, ore2 * 0.85);
                float metal = _OreMetal * max(ore, ore2 * 0.6);
                float smooth = lerp(0.1, _OreSmooth, max(ore, ore2 * 0.6));

                // Pontos brilhantes (ouro, platina): pontinhos que acendem com o sol e piscam de leve.
                half3 emission = 0;
                if (_Sparkle > 0.001)
                {
                    float3 cell = floor(p * 34.0);
                    float h = Hash3(cell + 7.0);
                    float3 f = frac(p * 34.0) - 0.5;
                    float dotMask = step(0.94, h) * (1.0 - smoothstep(0.08, 0.28, length(f)));
                    float lit = saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                    float twinkle = 0.55 + 0.45 * sin(_Time.y * 2.5 + h * 60.0);
                    emission += _OreColor.rgb * dotMask * lit * twinkle * _Sparkle * sun.color;
                    albedo = lerp(albedo, _OreColor.rgb, dotMask);
                }
                // Brilho proprio (Liborium): o minerio respira devagar.
                emission += _OreColor.rgb * ore * _OreGlow * (0.7 + 0.3 * sin(_Time.y * 1.3));

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.normalWS = n;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.fog;
                input.bakedGI = SampleSH(n);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.metallic = metal;
                s.smoothness = smooth;
                s.occlusion = 1.0;
                s.alpha = 1.0;
                s.emission = emission;
                half4 c = UniversalFragmentPBR(input, s);
                c.rgb = MixFog(c.rgb, i.fog);
                return c;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
