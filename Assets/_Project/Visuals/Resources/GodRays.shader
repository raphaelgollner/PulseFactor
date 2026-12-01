// Raios de luz do sol (pacote visual 3, 2026-12-01). Tres passos em 1/4 da resolucao, antes do pos-processamento
// (o bloom e o tonemapping tratam os raios junto com o resto):
//  0. mascara: so o ceu (profundidade no fundo) perto do sol; planetas, estacoes, naves e asteroides recortam;
//  1. borrao radial na direcao do sol (os recortes viram feixes);
//  2. soma dos feixes na imagem, com a cor do sol.
Shader "Hidden/PulseFactor/GodRays"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        TEXTURE2D_X(_DepthTex);
        TEXTURE2D_X(_RaysTex);
        float4 _SunPos;     // xy = sol na tela (0..1), z = aspecto (largura/altura)
        float4 _SunColor;   // rgb = cor * intensidade
        float _Radius;      // raio da mascara em torno do sol (fracao da altura da tela)
        float _Density, _Decay, _Weight;

        float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
        ENDHLSL

        Pass
        {
            Name "Mask"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float depth = SAMPLE_TEXTURE2D_X(_DepthTex, sampler_PointClamp, uv).r;
                #if UNITY_REVERSED_Z
                    float sky = depth <= 1e-6 ? 1.0 : 0.0;
                #else
                    float sky = depth >= 1.0 - 1e-6 ? 1.0 : 0.0;
                #endif
                float2 d = (uv - _SunPos.xy) * float2(_SunPos.z, 1.0);
                float fall = saturate(1.0 - length(d) / _Radius);
                // Um pouco do brilho do proprio ceu (nebulosa clara perto do sol rende mais feixe).
                float3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
                float glow = saturate(dot(c, float3(0.2126, 0.7152, 0.0722)));
                float m = sky * fall * fall * fall * (0.5 + 0.5 * glow);
                return half4(m, m, m, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Radial"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #define SAMPLES 48

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 delta = (uv - _SunPos.xy) * (_Density / SAMPLES);
                uv -= delta * Hash(input.texcoord * 913.0 + _Time.y); // ruido no comeco: sem degraus (o TAA alisa)
                float illum = 1.0, sum = 0.0;
                [unroll]
                for (int i = 0; i < SAMPLES; i++)
                {
                    uv -= delta;
                    sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).r * illum * _Weight;
                    illum *= _Decay;
                }
                return half4(sum, sum, sum, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Composite"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                half r = SAMPLE_TEXTURE2D_X(_RaysTex, sampler_LinearClamp, uv).r;
                c.rgb += _SunColor.rgb * r;
                return c;
            }
            ENDHLSL
        }
    }
}
