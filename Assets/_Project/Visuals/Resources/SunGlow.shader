// Brilho em volta do sol: disco aditivo com nucleo forte e halo largo (o bloom faz o resto).
Shader "PulseFactor/SunGlow"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.9, 0.7, 1)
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
                float d = length(i.uv - 0.5) * 2.0;
                float halo = pow(saturate(1.0 - d), 3.0);
                float core = exp(-d * d * 40.0);
                return fixed4(_Color.rgb * (halo * 0.35 + core * 1.5), 1);
            }
            ENDCG
        }
    }
}
