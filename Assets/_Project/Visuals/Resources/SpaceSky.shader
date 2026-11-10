// Ceu do setor: nebulosa procedural (ruido fractal com distorcao), faixa galactica e brilho em volta do sol.
// As cores vem do SkyDirector (uma paleta por setor).
Shader "PulseFactor/SpaceSky"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.004, 0.007, 0.016, 1)
        _ColorA ("Nebula A", Color) = (0.05, 0.25, 0.45, 1)
        _ColorB ("Nebula B", Color) = (0.5, 0.2, 0.08, 1)
        _Core ("Core", Color) = (1, 0.8, 0.6, 1)
        _SunColor ("Sun", Color) = (1, 0.9, 0.75, 1)
        _SunDir ("Sun dir", Vector) = (0, 0, 1, 0)
        _Band ("Band normal", Vector) = (0.2, 1, 0.1, 0)
        _Seed ("Seed", Vector) = (0, 0, 0, 0)
        _Density ("Density", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Deep, _ColorA, _ColorB, _Core, _SunColor;
            float4 _SunDir, _Band, _Seed;
            float _Density;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash (float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float vnoise (float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1, 0, 0)), f.x),
                                 lerp(hash(i + float3(0, 1, 0)), hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0, 0, 1)), hash(i + float3(1, 0, 1)), f.x),
                                 lerp(hash(i + float3(0, 1, 1)), hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float fbm (float3 p)
            {
                float a = 0.5, s = 0.0;
                for (int k = 0; k < 5; k++)
                {
                    s += a * vnoise(p);
                    p = p * 2.03 + 11.7;
                    a *= 0.5;
                }
                return s;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 p = d * 2.2 + _Seed.xyz;

                // Distorcao do dominio: da os veus e filamentos da nebulosa.
                float3 q = p + 1.4 * float3(fbm(p + 3.1), fbm(p + 17.3), fbm(p - 9.2));
                float n = fbm(q);
                float detail = fbm(q * 2.7 + 5.0);

                // Mais densa perto da faixa galactica, rala nos polos.
                float band = 1.0 - abs(dot(d, normalize(_Band.xyz)));
                float cover = saturate(_Density * (0.35 + 0.9 * band * band));
                float cloud = smoothstep(1.0 - cover, 1.25 - cover * 0.5, n + detail * 0.35);

                float mixAB = smoothstep(0.3, 0.7, fbm(p * 0.8 - 4.0));
                float3 col = lerp(_ColorA.rgb, _ColorB.rgb, mixAB) * cloud * (0.35 + 0.9 * detail);
                // Nucleos claros onde a nuvem e mais espessa; faixas escuras de poeira por cima.
                col += _Core.rgb * pow(saturate(cloud * n * 1.6 - 0.35), 3.0) * 1.4;
                col *= 1.0 - 0.55 * smoothstep(0.52, 0.8, fbm(q * 1.9 - 13.0));

                float s = saturate(dot(d, normalize(_SunDir.xyz)));
                col += _SunColor.rgb * (pow(s, 6.0) * 0.07 + pow(s, 48.0) * 0.22 + pow(s, 600.0) * 0.6);

                return fixed4(_Deep.rgb + col, 1);
            }
            ENDCG
        }
    }
}
