// Halo de atmosfera: casca um pouco maior que o planeta, aditiva, mais forte no limbo e do lado iluminado.
Shader "PulseFactor/Atmosphere"
{
    Properties
    {
        _Color ("Color", Color) = (0.35, 0.6, 1, 1)
        _Intensity ("Intensity", Float) = 0.6
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Back
        ZWrite Off
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Intensity;
            float4 _MainLightPosition; // URP: direcao ate a luz principal

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.v = WorldSpaceViewDir(v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float f = saturate(dot(n, normalize(i.v)));
                // Zero na borda de fora da casca, pico no limbo do planeta, quase nada no centro do disco.
                float glow = smoothstep(0.0, 0.26, f) * pow(1.0 - f, 4.5);
                float lit = saturate(dot(n, normalize(_MainLightPosition.xyz)) * 1.4 + 0.12); // lado da noite quase sem halo
                return fixed4(_Color.rgb * (glow * lit * _Intensity), 1);
            }
            ENDCG
        }
    }
}
