// Onda de choque de explosao: anel fino aditivo num quad virado para a camera. _Radius (0..1) e o raio do anel
// dentro do quad e _Fade apaga o efeito.
Shader "PulseFactor/Shockwave"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.7, 0.4, 1)
        _Radius ("Radius", Range(0, 1)) = 0.5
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
            float _Radius, _Fade;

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
                float r = length(i.uv - 0.5) * 2.0;
                float ring = smoothstep(_Radius - 0.05, _Radius, r) * (1.0 - smoothstep(_Radius, _Radius + 0.015, r));
                return fixed4(_Color.rgb, ring * _Fade * 0.5);
            }
            ENDCG
        }
    }
}
