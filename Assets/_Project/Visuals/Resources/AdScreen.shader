// Tela de anuncio das estacoes (2026-11-27): tubo CRT dos anos 70, Cassette Futurism. Linhas de varredura,
// mascara RGB, pretos levantados (fosforo), faixa que rola, cintilacao, aberracao nas bordas e emissao HDR
// (o bloom faz o brilho). _Switch = troca de canal (estatica); _Glitch = tela pirata com defeito (linhas
// deslocadas, cor vazando, quedas de sinal).
Shader "PulseFactor/AdScreen"
{
    Properties
    {
        [MainTexture] _BaseMap("Ad", 2D) = "black" {}
        _Intensity("Intensity (HDR)", Float) = 1.6
        _Lines("Scanlines", Float) = 220
        _Switch("Channel Switch", Range(0, 1)) = 0
        _Glitch("Glitch", Range(0, 1)) = 0
        _Seed("Seed", Float) = 0
        _Turn("Turned mesh UV (Sci-Fi Worlds)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Intensity, _Lines, _Switch, _Glitch, _Seed, _Turn;
            CBUFFER_END

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            V vert(A i)
            {
                V o;
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            half4 frag(V i) : SV_Target
            {
                float t = _Time.y + _Seed * 17.0;
                // Molduras do Sci-Fi Worlds deitam o anuncio horizontal: U desce e V vai para a direita.
                float2 uv = _Turn > 0.5 ? float2(i.uv.y, 1.0 - i.uv.x) : i.uv;
                // Defeito: faixas horizontais pulam de lado em rajadas.
                float row = floor(uv.y * 36.0);
                float tick = floor(t * 9.0);
                float burst = step(0.82, hash(float2(floor(t * 1.3), _Seed)));
                float jump = step(1.0 - 0.22 * _Glitch * (0.35 + burst), hash(float2(row, tick)));
                uv.x += jump * (hash(float2(row + 3.0, tick)) - 0.5) * 0.18 * _Glitch;
                // Leve curvatura do tubo: as bordas puxam para dentro.
                float2 c = uv - 0.5;
                uv = 0.5 + c * (1.0 + 0.035 * dot(c, c));
                float edge = saturate(min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y)) * 40.0);
                // Cores separadas nas bordas (e muito mais na tela pirata).
                float ab = 0.0015 + 0.0025 * dot(c, c) * 4.0 + 0.012 * _Glitch * (0.3 + burst + jump);
                half3 col;
                col.r = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv + float2(ab, 0)).r;
                col.g = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).g;
                col.b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv - float2(ab, 0)).b;
                // Fosforo: pretos nunca sao pretos.
                col = col * 0.9 + half3(0.035, 0.03, 0.025);
                // Linhas de varredura e mascara RGB (somem de longe pelo mip, ficam como textura de perto).
                float scan = 0.78 + 0.22 * sin(uv.y * _Lines * 6.2832);
                float3 mask = 0.86 + 0.14 * cos(6.2832 * (uv.x * _Lines * 1.6 + float3(0, 0.333, 0.667)));
                col *= scan * mask;
                // Faixa clara que rola devagar e cintilacao da rede.
                float band = smoothstep(0.0, 0.08, frac(uv.y * 0.6 - t * 0.07)) * (1.0 - smoothstep(0.08, 0.16, frac(uv.y * 0.6 - t * 0.07)));
                col *= 1.0 + band * 0.12;
                col *= 0.97 + 0.03 * sin(t * 57.0);
                // Tela pirata: quedas de sinal e um vermelho vazando.
                float drop = step(0.93, hash(float2(tick, _Seed + 9.0))) * _Glitch;
                col = lerp(col, col * half3(1.25, 0.45, 0.4), drop * 0.8 + _Glitch * 0.12);
                // Troca de canal: estatica e um clarao.
                float n = hash(floor(i.uv * float2(320.0, 180.0)) + floor(t * 30.0));
                col = lerp(col, n.xxx * 0.9, saturate(_Switch * 1.2));
                col *= edge;
                col *= _Intensity;
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
