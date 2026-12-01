// Centro do portal de salto (2026-11-28): disco aditivo com nucleo forte, bracos de vortice girando e borda
// suave ate a abertura. Visto dos dois lados; o bloom faz o resto.
Shader "PulseFactor/GateCore"
{
    Properties
    {
        _Color ("Color", Color) = (0.45, 0.9, 1.3, 1)
        _Intensity ("Intensity", Float) = 1.6
        _Spin ("Spin (rad/s)", Float) = 0.35
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Intensity, _Spin;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                float d = length(p);
                if (d > 1.0) return 0;
                float a = atan2(p.y, p.x);
                float t = _Time.y * _Spin;
                // Bracos em espiral (o angulo torce com a distancia) e um segundo jogo mais lento ao contrario.
                float arms = 0.5 + 0.5 * sin(a * 3.0 + d * 9.0 - t * 6.0);
                float arms2 = 0.5 + 0.5 * sin(a * 5.0 - d * 6.0 + t * 3.5);
                float edge = smoothstep(1.0, 0.55, d);                  // some na borda da abertura
                float core = exp(-d * d * 9.0);                         // nucleo forte
                float body = (0.4 + 0.35 * arms + 0.25 * arms2) * pow(1.0 - d, 1.4) * 0.7; // bracos discretos: o centro manda
                float pulse = 0.85 + 0.15 * sin(_Time.y * 2.0);
                float k = (core * 2.4 + body) * edge * pulse * _Intensity;
                return fixed4(_Color.rgb * k, 1);
            }
            ENDCG
        }
    }
}
