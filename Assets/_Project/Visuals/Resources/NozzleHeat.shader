// Saida do bocal (pedido do autor, 2026-11-26): disco preso na boca do propulsor, virado para tras. Frio, e escuro
// e quase opaco; com a aceleracao vai "acendendo" (vermelho, laranja, miolo quase branco), como metal esquentando.
// Pre-multiplicado: escurece o que esta atras quando frio e soma luz quando quente (HDR, o bloom pega).
Shader "PulseFactor/NozzleHeat"
{
    Properties
    {
        _Cold ("Frio", Color) = (0.1, 0.03, 0.02, 1)
        _Hot ("Quente", Color) = (1, 0.55, 0.25, 1)
        _Core ("Miolo", Color) = (1, 0.93, 0.82, 1)
        _Heat ("Calor 0..1,6", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Lighting Off
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Cold, _Hot, _Core;
            float _Heat;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv - 0.5) * 2;
                if (r >= 1) return 0;
                float edge = smoothstep(1, 0.8, r);
                float heat = saturate(_Heat);
                float extra = max(0, _Heat - 1); // Boost: passa do quente
                // Esquenta de fora para dentro do miolo: o centro acende primeiro.
                float glow = saturate(heat * 1.4 - r * 0.5);
                float3 col = lerp(_Cold.rgb, _Hot.rgb * (1.6 + extra * 2), glow);
                col += _Core.rgb * exp(-r * r * 5) * glow * glow * (1.8 + extra * 3);
                float alpha = edge * lerp(0.92, 0.55, glow);
                return float4(col * edge, alpha);
            }
            ENDCG
        }
    }
}
