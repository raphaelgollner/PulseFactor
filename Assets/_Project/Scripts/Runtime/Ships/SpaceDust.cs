using UnityEngine;

namespace PulseFactor
{
    // Poeira espacial que passa pela camera e estica com a velocidade (sensacao de movimento).
    // O sistema vive num ponto que segue a nave sem girar, e as particulas recebem -velocidade.
    // Dobra: a poeira vira os riscos de luz (efeito de antes do pacote de dobra, de volta em 2026-11-28), com uma
    // camada menor de riscos vermelhos, verdes e azuis somada aos brancos.
    public class SpaceDust : MonoBehaviour
    {
        [SerializeField] float radius = 140f;
        [SerializeField] float fullAlphaSpeed = 120f;
        [SerializeField] float warpVisualSpeed = 2500f;
        [SerializeField] float colorRate = 60f;    // riscos coloridos por segundo na dobra (os brancos: 320)

        public bool PreviewWarp; // fotos: liga os riscos sem estar em dobra
        ParticleSystem colors;
        ParticleSystem.VelocityOverLifetimeModule colorVelocity;
        ParticleSystem.EmissionModule colorEmission;

        public ShipController Ship;
        public WarpController Warp;
        public Material Material;

        ParticleSystem ps;
        ParticleSystemRenderer dustRenderer;
        bool hidden;
        ParticleSystem.VelocityOverLifetimeModule velocity;
        ParticleSystem.MainModule main;

        void Start()
        {
            ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            main = ps.main;
            main.loop = true;
            main.startLifetime = 2.5f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.maxParticles = 900;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new Color(0.8f, 0.9f, 1f, 0f);

            var emission = ps.emission;
            emission.rateOverTime = 120f; // menos poluicao visual (2026-11-28; era 320)

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;

            var r = dustRenderer = GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 1f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (Material) r.sharedMaterial = Material;

            ps.Play();
            BuildColors(r.sharedMaterial);
        }

        float stationCheck;
        bool nearStation;

        bool NearStation()
        {
            stationCheck -= Time.deltaTime;
            if (stationCheck > 0f) return nearStation;
            stationCheck = 0.5f;
            nearStation = false;
            var origin = FloatingOrigin.Instance;
            if (origin == null) return false;
            var me = origin.ToWorld(Ship.transform.position);
            foreach (var t in TargetRegistry.All)
                if (t.Kind == TargetKind.Station && WorldPosition.Distance(me, t.Position) < MassSource.StationLock(t)) { nearStation = true; break; }
            return nearStation;
        }

        // Riscos coloridos: mesmo formato e velocidade dos brancos, menos quantidade; so emitem na dobra.
        void BuildColors(Material material)
        {
            var go = new GameObject("WarpColors");
            go.transform.SetParent(transform, false);
            colors = go.AddComponent<ParticleSystem>();
            colors.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = colors.main;
            m.loop = true;
            m.startLifetime = 2.5f;
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            m.maxParticles = 300;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            var g = new Gradient { mode = GradientMode.Fixed };
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.3f, 0.28f), 0.33f), new GradientColorKey(new Color(0.35f, 1f, 0.45f), 0.66f),
                              new GradientColorKey(new Color(0.35f, 0.55f, 1f), 1f) },
                      new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.85f, 1f) });
            m.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
            colorEmission = colors.emission;
            colorEmission.rateOverTime = 0f;
            var shape = colors.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            colorVelocity = colors.velocityOverLifetime;
            colorVelocity.enabled = true;
            colorVelocity.space = ParticleSystemSimulationSpace.Local;
            var cr = go.GetComponent<ParticleSystemRenderer>();
            cr.renderMode = ParticleSystemRenderMode.Stretch;
            cr.velocityScale = 0.04f;
            cr.lengthScale = 1f;
            cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (material) cr.sharedMaterial = material;
            colors.Play();
        }

        void LateUpdate()
        {
            if (!Ship || ps == null) return;
            transform.SetPositionAndRotation(Ship.transform.position, Quaternion.identity);

            bool warping = PreviewWarp || Warp && Warp.Drive.State == WarpState.Active;
            Vector3 v = warping ? Ship.transform.forward * warpVisualSpeed : Ship.Velocity;
            // Dentro do bloqueio de massa (estacao, planeta) nao tem poeira nenhuma (autor, 2026-11-28 e 2026-12-01:
            // docado ou quase parado as pedrinhas ainda passavam pela tela). So fora do bloqueio; na dobra, os riscos.
            bool locked = !warping && (Warp && Warp.MassLocked || NearStation());
            if (locked != hidden)
            {
                hidden = locked;
                dustRenderer.enabled = !locked;
                if (locked) ps.Clear(true);
            }
            if (locked) return;

            velocity.x = -v.x;
            velocity.y = -v.y;
            velocity.z = -v.z;
            if (colors)
            {
                colorVelocity.x = -v.x;
                colorVelocity.y = -v.y;
                colorVelocity.z = -v.z;
                colorEmission.rateOverTime = warping ? colorRate : 0f;
            }

            // So aparece com a nave em movimento.
            float a = Mathf.Clamp01(v.magnitude / fullAlphaSpeed) * 0.8f;
            main.startColor = new Color(0.8f, 0.9f, 1f, a);
        }
    }
}
