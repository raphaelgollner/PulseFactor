// Fumaca volumetrica das estacoes piratas (pedido do autor, 2026-11-28): uma esfera em volta da estacao percorrida
// por raios (raymarching) com ruido 3D animado. Mais densa embaixo, rala no meio (perto da estacao) e sumindo na
// borda. Para na geometria (textura de profundidade da camera). Funciona de dentro e de fora (desenha as faces de
// tras). Cor propria com um brilho mais quente no miolo.
// Pacote visual 4 (2026-12-01): tambem a poeira dos campos de asteroides. A esfera pode ser achatada (elipsoide,
// pela escala do objeto), _Bottom controla o "mais denso embaixo" (0 = igual em cima e embaixo) e _SunScatter faz a
// poeira acender olhando contra o sol (espalhamento para frente). Os valores padrao mantem a fumaca pirata igual.
Shader "PulseFactor/FogVolume"
{
    Properties
    {
        _Color ("Smoke color", Color) = (0.55, 0.08, 0.05, 1)
        _GlowColor ("Glow color", Color) = (1.0, 0.25, 0.12, 1)
        _Density ("Density (per m)", Float) = 0.004
        _NoiseScale ("Noise scale (1/m)", Float) = 0.008
        _Hole ("Clear center (0-1 of radius)", Float) = 0.25
        _Drift ("Drift speed (m/s)", Float) = 6
        _Bottom ("Denser at the bottom (0-1)", Float) = 0.55
        _SunScatter ("Glow toward the sun", Float) = 0
        _Absorb ("How much it hides what is behind (0-1)", Float) = 1
        _Steps ("Raymarch steps", Float) = 36
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Front
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            fixed4 _Color, _GlowColor;
            float _Density, _NoiseScale, _Hole, _Drift, _Bottom, _SunScatter, _Absorb, _Steps;
            float4 _MainLightPosition, _MainLightColor; // URP: luz principal (o sol)
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 screen : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            float hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash(i + float3(0, 0, 0)), hash(i + float3(1, 0, 0)), f.x),
                                 lerp(hash(i + float3(0, 1, 0)), hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0, 0, 1)), hash(i + float3(1, 0, 1)), f.x),
                                 lerp(hash(i + float3(0, 1, 1)), hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float fbm(float3 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 4; k++) { v += a * noise(p); p = p * 2.03 + 11.7; a *= 0.5; }
                return v;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 ro = _WorldSpaceCameraPos;
                float3 rd = normalize(i.world - ro);
                // Entrada e saida do raio no volume, no espaco do objeto (esfera de raio 0,5; com escala nao
                // uniforme vira elipsoide). t continua em metros do mundo (rd do mundo tem tamanho 1).
                float3 ro_o = mul(unity_WorldToObject, float4(ro, 1.0)).xyz;
                float3 rd_o = mul((float3x3)unity_WorldToObject, rd);
                float qa = dot(rd_o, rd_o);
                float qb = dot(ro_o, rd_o);
                float h = qb * qb - qa * (dot(ro_o, ro_o) - 0.25);
                if (h <= 0.0) discard;
                h = sqrt(h);
                float t0 = max((-qb - h) / qa, 0.0), t1 = (-qb + h) / qa;
                float sun = pow(saturate(dot(rd, normalize(_MainLightPosition.xyz))), 6.0) * _SunScatter;
                float3 sunTint = 1.0 + _MainLightColor.rgb * sun;

                // Para na geometria da cena.
                float raw = SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen));
                float eye = LinearEyeDepth(raw);
                float3 fwd = -UNITY_MATRIX_V[2].xyz;
                t1 = min(t1, eye / max(dot(rd, fwd), 1e-3));
                if (t1 <= t0) discard;

                int STEPS = (int)clamp(_Steps, 8, 64); // nevoa grande do Grande Asteroide usa menos passos (FPS)
                float dt = (t1 - t0) / STEPS;
                float t = t0 + dt * hash(float3(i.screen.xy / max(i.screen.w, 1e-4) * 913.0, _Time.y));
                float3 drift = float3(1.0, 0.15, 0.6) * _Time.y * _Drift;
                float trans = 1.0;
                float3 col = 0;
                [loop]
                for (int s = 0; s < 64; s++)
                {
                    float3 p = ro + rd * t;
                    float3 q = (ro_o + rd_o * t) * 2.0;      // -1..1 dentro do volume
                    float rad = length(q);
                    float shape = saturate(1.0 - rad) * smoothstep(_Hole, _Hole + 0.2, rad);
                    shape *= saturate(1.0 - _Bottom * 0.45 - q.y * _Bottom); // mais densa embaixo (pirata: 0,75 - 0,55 y)
                    float n = fbm((p + drift) * _NoiseScale);
                    float d = saturate(n * 1.8 - 0.5) * shape * _Density;
                    if (d > 1e-6)
                    {
                        float a = 1.0 - exp(-d * dt);
                        float3 smoke = lerp(_Color.rgb, _GlowColor.rgb, saturate((1.0 - rad) * 1.4 - 0.2) * n);
                        col += trans * a * smoke * sunTint;
                        trans *= 1.0 - a;
                        if (trans < 0.02) break;
                    }
                    t += dt;
                    if (s + 1 >= STEPS) break;
                }
                // Poeira de campo: quase so soma luz (nao apaga o sol nem as estrelas atras); fumaca pirata: cobre.
                return fixed4(col, (1.0 - trans) * _Absorb);
            }
            ENDCG
        }
    }
}
