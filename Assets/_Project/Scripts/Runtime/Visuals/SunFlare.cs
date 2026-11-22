using UnityEngine;
using UnityEngine.Rendering;

namespace PulseFactor
{
    // Reflexo de lente do sol (Lens Flare do SRP), montado em codigo: brilho no disco, risco anamorfico,
    // fantasmas hexagonais ao longo do eixo e um halo largo. Some quando o sol fica atras de algo (oclusao).
    public static class SunFlare
    {
        static LensFlareDataSRP data;

        public static void Attach(Transform sunVisual)
        {
            data ??= Build();
            var flare = sunVisual.gameObject.AddComponent<LensFlareComponentSRP>();
            flare.lensFlareData = data;
            flare.intensity = 1f;
            flare.scale = 1f;
            flare.attenuationByLightShape = false;
            flare.maxAttenuationDistance = 1e7f;
            flare.maxAttenuationScale = 1e7f;
            flare.distanceAttenuationCurve = AnimationCurve.Constant(0f, 1f, 1f);
            flare.scaleByDistanceCurve = AnimationCurve.Constant(0f, 1f, 1f);
            flare.radialScreenAttenuationCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.6f));
            flare.useOcclusion = true;
            flare.occlusionRadius = 0.02f;
            flare.sampleCount = 16;
            flare.allowOffScreen = false;
        }

        static LensFlareDataSRP Build()
        {
            var d = ScriptableObject.CreateInstance<LensFlareDataSRP>();
            d.name = "SunFlare";
            var warm = new Color(1f, 0.82f, 0.6f);
            d.elements = new[]
            {
                // Brilho no disco do sol.
                Element(SRPLensFlareType.Circle, 0f, 2.6f, Vector2.one, 0.55f, warm, 0.08f),
                // Risco anamorfico horizontal.
                Element(SRPLensFlareType.Circle, 0f, 2.2f, new Vector2(14f, 0.05f), 0.4f, new Color(0.7f, 0.85f, 1f), 1f),
                // Fantasmas ao longo do eixo sol -> centro da tela.
                Ghost(0.55f, 0.35f, new Color(0.5f, 0.8f, 1f), 0.12f),
                Ghost(0.9f, 0.18f, new Color(1f, 0.6f, 0.35f), 0.16f),
                Ghost(1.35f, 0.55f, new Color(0.55f, 1f, 0.7f), 0.08f),
                Ghost(1.8f, 0.9f, new Color(0.7f, 0.6f, 1f), 0.06f),
                // Halo largo em volta do sol.
                Ring(0f, 5f, 0.12f, new Color(1f, 0.75f, 0.5f), 0.06f),
            };
            return d;
        }

        static LensFlareDataElementSRP Element(SRPLensFlareType type, float position, float scale, Vector2 size, float intensity, Color tint, float fallOff)
        {
            var e = new LensFlareDataElementSRP
            {
                flareType = type,
                position = position,
                uniformScale = scale,
                sizeXY = size,
                localIntensity = intensity,
                tint = tint,
                blendMode = SRPLensFlareBlendMode.Additive,
                fallOff = fallOff,
                modulateByLightColor = false,
                visible = true,
            };
            return e;
        }

        static LensFlareDataElementSRP Ghost(float position, float scale, Color tint, float intensity)
        {
            var e = Element(SRPLensFlareType.Polygon, position, scale, Vector2.one, intensity, tint, 0.85f);
            e.sideCount = 6;
            e.sdfRoundness = 0.3f;
            return e;
        }

        static LensFlareDataElementSRP Ring(float position, float scale, float thickness, Color tint, float intensity)
        {
            var e = Element(SRPLensFlareType.Ring, position, scale, Vector2.one, intensity, tint, 1f);
            e.ringThickness = thickness;
            return e;
        }
    }
}
