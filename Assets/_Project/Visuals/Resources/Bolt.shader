// Tiro de energia / clarao: forma macia e aditiva a partir do UV de cada face (cubo esticado = raio luminoso;
// esfera ou quad = clarao redondo). Nucleo quase branco, borda na cor da arma. _Fade apaga o efeito (0..1).
Shader "PulseFactor/Bolt"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.6, 0.2, 1)
        _Fade ("Fade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Fade;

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
                float d = saturate(1.0 - length(i.uv - 0.5) * 2.0);
                float core = d * d * d * d;
                float3 col = lerp(_Color.rgb, float3(1, 1, 1), core * 0.75) * (1.0 + core * 2.0);
                return fixed4(col, d * d * _Fade);
            }
            ENDCG
        }
    }
}
