// Acabamento final da imagem (depois do pos-processamento do URP), feito para o PulseFactor:
//  - nitidez adaptativa (devolve o detalhe que o SMAA e o bloom amaciam, sem estourar bordas);
//  - halo quente nas luzes fortes (halation, como filme fotografico);
//  - granulacao fina animada nas sombras (sem faixas nos degrades da nebulosa).
Shader "Hidden/PulseFactor/Finish"
{
    Properties
    {
        _Sharpen ("Nitidez", Range(0, 1)) = 0.35
        _Halation ("Halo nas luzes", Range(0, 1)) = 0.25
        _Grain ("Granulacao", Range(0, 0.1)) = 0.018
        _Curve ("Curvatura da tela", Range(0, 0.2)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        Pass
        {
            Name "Finish"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Sharpen;
            float _Halation;
            float _Grain;
            float _Curve;

            float3 Tap(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb; }

            float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 px = _BlitTexture_TexelSize.xy;

                // Curvatura da tela: as laterais "dobram" de leve, como num monitor redondo; fora da tela = preto.
                float2 d = uv - 0.5;
                uv = 0.5 + d * (1.0 + _Curve * dot(d, d) * 4.0) / (1.0 + _Curve);
                float2 q = abs(uv - 0.5) * 2.0;
                float frame = _Curve > 0.0 ? smoothstep(1.0, 0.985, max(q.x, q.y)) : 1.0;

                float3 c = Tap(uv);
                float3 n = Tap(uv + float2(0, px.y));
                float3 s = Tap(uv - float2(0, px.y));
                float3 e = Tap(uv + float2(px.x, 0));
                float3 w = Tap(uv - float2(px.x, 0));

                // Nitidez adaptativa: menos forca onde o contraste local ja e alto.
                float3 mn = min(c, min(min(n, s), min(e, w)));
                float3 mx = max(c, max(max(n, s), max(e, w)));
                float3 amp = saturate(min(mn, 1.0 - mx) / max(mx, 1e-4));
                float3 k = -sqrt(amp) * lerp(0.0, 0.2, _Sharpen);
                float3 col = (c + (n + s + e + w) * k) / (1.0 + 4.0 * k);

                // Halation: brilho largo e avermelhado em volta do que e muito claro.
                float2 r = px * 6.0;
                float3 wide = (Tap(uv + float2(r.x, 0)) + Tap(uv - float2(r.x, 0)) + Tap(uv + float2(0, r.y)) + Tap(uv - float2(0, r.y))) * 0.25;
                float glow = saturate(Luma(wide) - 0.75) * 2.0;
                col += glow * float3(1.0, 0.45, 0.22) * _Halation * 0.35;

                // Granulacao: mais nas sombras, quase nada nas luzes.
                float g = Hash(uv * _ScreenParams.xy + frac(_Time.y * 7.13) * 91.7) - 0.5;
                col += g * _Grain * (1.0 - saturate(Luma(col) * 1.4));

                // Cantos escurecem um pouco junto com a curvatura.
                col *= frame * lerp(1.0, saturate(1.0 - dot(d, d) * 0.6), saturate(_Curve * 10.0));
                return half4(max(col, 0.0), 1.0);
            }
            ENDHLSL
        }
    }
}
