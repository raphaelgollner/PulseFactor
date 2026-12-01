#ifndef PULSE_HULL_DETAIL_INCLUDED
#define PULSE_HULL_DETAIL_INCLUDED

// Detalhe de casco projetado (ver HullDetail.shader). Fora do CBUFFER do Lit: o material sai do SRP Batcher,
// o que e aceitavel para as poucas naves e estacoes que usam.
TEXTURE2D(_DetailNormal);
SAMPLER(sampler_DetailNormal);
float _DetailTiling;
float _DetailStrength;
float _DetailCavity;
float _DetailMinBright;
float _DetailMaxSat;

half3 HullDetailTS(float2 uv)
{
    return UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, uv), _DetailStrength);
}

// Triplanar no espaco do objeto com mistura "whiteout" (Ben Golus). Devolve a normal do objeto perturbada.
float3 HullDetailNormalOS(float3 positionOS, float3 normalOS)
{
    float3 p = positionOS * _DetailTiling;
    float3 blend = pow(abs(normalOS), 6.0);
    blend /= max(blend.x + blend.y + blend.z, 1e-4);

    half3 tx = HullDetailTS(p.zy);
    half3 ty = HullDetailTS(p.xz);
    half3 tz = HullDetailTS(p.xy);
    tx = half3(tx.xy + normalOS.zy, abs(tx.z) * normalOS.x);
    ty = half3(ty.xy + normalOS.xz, abs(ty.z) * normalOS.y);
    tz = half3(tz.xy + normalOS.xy, abs(tz.z) * normalOS.z);
    return normalize(tx.zyx * blend.x + ty.xzy * blend.y + tz.xyz * blend.z);
}

// So no casco: cor da paleta clara e pouco saturada, sem brilho proprio (telas, luzes e listras coloridas ficam lisas).
half HullDetailMask(half3 albedo, half3 emission)
{
    half mx = max(albedo.r, max(albedo.g, albedo.b));
    half mn = min(albedo.r, min(albedo.g, albedo.b));
    half sat = (mx - mn) / max(mx, 1e-3);
    half bright = smoothstep(_DetailMinBright, _DetailMinBright + 0.08, mx);
    half grey = 1.0 - smoothstep(_DetailMaxSat, _DetailMaxSat + 0.12, sat);
    half glow = saturate(dot(emission, half3(1, 1, 1)) * 4.0);
    return bright * grey * (1.0 - glow);
}

void HullPassFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

    // Detalhe projetado.
    // A mascara olha a textura sem a cor da pintura (_BaseColor), senao uma nave vermelha perderia o detalhe.
    half3 paletteColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
    half mask = HullDetailMask(paletteColor, surfaceData.emission);
    if (mask > 0.001)
    {
        float3 positionOS = TransformWorldToObject(inputData.positionWS);
        float3 normalOS = normalize(TransformWorldToObjectNormal(inputData.normalWS));
        float3 detailOS = HullDetailNormalOS(positionOS, normalOS);
        float3 detailWS = normalize(TransformObjectToWorldNormal(detailOS));
        inputData.normalWS = normalize(lerp(inputData.normalWS, detailWS, mask));
        // Frisos e cantos um pouco mais escuros (quanto mais a normal desvia, mais fundo).
        half bend = saturate((1.0 - dot(detailOS, normalOS)) * 6.0);
        surfaceData.albedo *= 1.0 - bend * _DetailCavity * mask;
    }

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

    InitializeBakedGIData(input, inputData);

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent(_Surface));

    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
