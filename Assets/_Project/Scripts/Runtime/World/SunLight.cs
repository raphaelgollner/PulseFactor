using UnityEngine;

namespace PulseFactor
{
    // Luz direcional que sempre vem do sol do setor em direcao a camera.
    [RequireComponent(typeof(CelestialBody))]
    public class SunLight : MonoBehaviour
    {
        Light sun;
        CelestialBody body;

        const float BaseIntensity = 2.1f;

        // Cor e forca do sol do setor (SkyDirector.Look, pacote visual 1).
        public static Color SectorColor = new(1f, 0.93f, 0.82f);
        public static float SectorScale = 1f;
        // Quanto do sol esta coberto agora (0..1): a luz de preenchimento sobe na sombra do planeta.
        public static float Shade;

        // Quanto do sol esta coberto por outro corpo, visto da camera (0 = nada, 1 = tudo), com penumbra suave.
        float Eclipse(WorldPosition from)
        {
            var toSun = body.Position.value - from.value;
            double sunDist = Unity.Mathematics.math.length(toSun);
            var dir = toSun / sunDist;
            double sunAngle = body.Radius / sunDist;
            float worst = 0f;
            foreach (var t in TargetRegistry.All)
            {
                if (t is not CelestialBody other || other == body || other.EmitsLight) continue;
                var toBody = other.Position.value - from.value;
                double along = Unity.Mathematics.math.dot(toBody, dir);
                if (along <= 0 || along > sunDist) continue;
                double apart = Unity.Mathematics.math.length(toBody - dir * along) / along; // angulo entre os centros
                double bodyAngle = other.Radius / along;
                double cover = (bodyAngle + sunAngle - apart) / (2 * sunAngle);  // 0 = encostado, 1 = sol todo dentro
                worst = Mathf.Max(worst, Mathf.Clamp01((float)cover));
            }
            return worst;
        }

        void Awake()
        {
            body = GetComponent<CelestialBody>();
            sun = new GameObject("SunLight").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.intensity = BaseIntensity;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            var origin = FloatingOrigin.Instance;
            if (!cam || !origin) return;
            var camWorld = origin.ToWorld(cam.transform.position);
            var toCam = camWorld - body.Position;
            sun.transform.rotation = Quaternion.LookRotation((Vector3)(Unity.Mathematics.float3)Unity.Mathematics.math.normalize(toCam));
            Shade = Eclipse(camWorld);
            sun.intensity = BaseIntensity * SectorScale * (1f - Shade);
            sun.color = SectorColor;
        }
    }
}
