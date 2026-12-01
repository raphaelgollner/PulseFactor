// Brilho grande do propulsor (pedido do autor, 2026-11-26, referencia: bocais azuis enormes): disco que sempre
// encara a camera, com miolo branco, halo azul e raios leves. Aditivo e em HDR (passa de 1) para o bloom pegar.
// O eixo +Z do objeto aponta para tras da nave: de frente o brilho enfraquece (_Facing).
// Tambem serve para as luzes de navegacao das asas (_Rays = 0, _Facing = 0).
Shader "PulseFactor/ThrusterGlow"
{
    Properties
    {
        _Color ("Halo", Color) = (0.25, 0.55, 1, 1)
        _Core ("Miolo", Color) = (0.85, 0.95, 1, 1)
        _Intensity ("Intensidade", Float) = 1
        _Rays ("Raios", Float) = 1
        _Facing ("Enfraquece de frente", Float) = 1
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
            float _Intensity, _Rays, _Facing;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float face : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 center = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                float2 size = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));
                float3 view = mul(UNITY_MATRIX_V, float4(center, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_P, float4(view + float3(v.vertex.xy * size, 0), 1));
                o.uv = v.uv;
                float3 back = normalize(unity_ObjectToWorld._m02_m12_m22);
                float3 toCam = normalize(_WorldSpaceCameraPos - center);
                o.face = lerp(1, saturate(dot(back, toCam) * 0.75 + 0.25), _Facing);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2;
                float r = length(p);
                if (r >= 1) return 0;
                float core = exp(-r * r * 22);
                float halo = exp(-r * r * 3.5) * (1 - r);
                float rays = lerp(1, 0.9 + 0.1 * cos(atan2(p.y, p.x) * 28), _Rays * saturate(r * 2.5)); // raios bem leves (o autor achou a "estrela" forte)
                float3 c = _Core.rgb * core * 2.0 + _Color.rgb * halo * rays * 0.9;
                return float4(c * _Intensity * i.face, 1);
            }
            ENDCG
        }
    }
}
