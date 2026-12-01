// Particula macia das explosoes (pacote visual 6, 2026-12-01): disco com borda suave e um ruido de "nuvem" que gira
// com a particula. Mesmo shader para a fumaca (mistura normal) e para as faiscas/brasas (aditiva), pela mistura.
Shader "PulseFactor/Puff"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 10
        _Billow ("Nuvem (0 = disco liso)", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _SrcBlend, _DstBlend, _Billow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color;
                o.uv = i.uv;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv.xy * 2.0 - 1.0;
                float d = length(p);
                float a = smoothstep(1.0, 0.15, d);
                float n = Noise(p * 3.0 + 7.3) * 0.6 + Noise(p * 7.0 + 1.1) * 0.4;
                a *= lerp(1.0, saturate(n * 2.2 - 0.55) * 1.4, _Billow);
                a *= i.color.a;
                return half4(i.color.rgb * a, a);
            }
            ENDHLSL
        }
    }
}
