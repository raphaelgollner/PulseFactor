// Chama do propulsor (pedido do autor, 2026-11-26, referencia: Elite Dangerous): feixe quente que sai do bocal
// para tras, com miolo branco no bocal e cor da luz do propulsor sumindo no comprimento. O feixe gira em volta
// do proprio eixo para encarar a camera; olhando bem pelo eixo ele some (o brilho do bocal cobre).
// Objeto: +Z = para tras, escala z = comprimento, escala x = largura no bocal. Malha: x -0,5..0,5, y 0..1.
Shader "PulseFactor/ThrusterPlume"
{
    Properties
    {
        _Color ("Chama", Color) = (1, 0.55, 0.25, 1)
        _Core ("Miolo", Color) = (1, 0.93, 0.82, 1)
        _Intensity ("Intensidade", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Lighting Off
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Color, _Core;
            float _Intensity;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float side : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 origin = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                float3 axisW = unity_ObjectToWorld._m02_m12_m22;
                float len = length(axisW);
                float3 axis = axisW / max(len, 1e-4);
                float width = length(unity_ObjectToWorld._m00_m10_m20);
                float3 toCam = normalize(_WorldSpaceCameraPos - origin);
                float3 across = cross(axis, toCam);
                float sinA = length(across);
                float3 side = sinA > 1e-4 ? across / sinA : float3(1, 0, 0);
                float t = v.vertex.y;
                float s = v.vertex.x * 2;
                float w = width * lerp(1.0, 0.45, t);
                float3 wp = origin + axis * (t * len) + side * (s * 0.5 * w);
                o.pos = UnityWorldToClipPos(wp);
                o.uv = float2(s, t);
                o.side = saturate(sinA * 1.6);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float s = i.uv.x, t = i.uv.y;
                float across = exp(-s * s * (2.5 + 5 * t));
                float along = exp(-t * 2.4) * (1 - t);
                float core = exp(-t * 9) * exp(-s * s * 10);
                float3 c = _Color.rgb * across * along * 1.6 + _Core.rgb * core * 2.4;
                return float4(c * _Intensity * i.side, 1);
            }
            ENDCG
        }
    }
}
