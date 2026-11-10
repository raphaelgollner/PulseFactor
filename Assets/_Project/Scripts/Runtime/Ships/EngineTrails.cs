using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Rastro azul atras de cada propulsor (cauda e naceles das asas): cresce com a velocidade para frente,
    // fica maior no Boost e some em dobra/docado. Acompanha a origem flutuante.
    [RequireComponent(typeof(ShipController), typeof(AssembledShip))]
    public class EngineTrails : MonoBehaviour
    {
        public Func<bool> Suppressed = () => false; // dobra, pouso, docado
        public Func<bool> Boosting = () => false;

        static readonly List<EngineTrails> all = new();
        static FloatingOrigin hookedTo;
        static Material material;

        ShipController ship;
        AssembledShip visual;
        readonly List<(TrailRenderer trail, float width)> trails = new();
        readonly List<ParticleSystem> flames = new();

        // Efeito de propulsor do kit (Particle_Afterburner); sem o kit, ficam so os rastros.
        public static GameObject FlameSmall, FlameBig;

        void Awake()
        {
            ship = GetComponent<ShipController>();
            visual = GetComponent<AssembledShip>();
        }

        void OnEnable() { all.Add(this); Hook(); }
        void OnDisable() => all.Remove(this);
        void Start() => Refresh();

        // Chamado tambem quando as pecas da nave mudam (estaleiro / troca de nave).
        public void Refresh()
        {
            foreach (var (t, _) in trails) if (t) Destroy(t.gameObject);
            trails.Clear();
            foreach (var f in flames) if (f) Destroy(f.gameObject);
            flames.Clear();
            if (!visual) return;
            foreach (var thruster in visual.Thrusters)
            {
                if (!thruster) continue;
                var go = new GameObject("EngineTrail");
                go.transform.SetParent(thruster, false);
                var t = go.AddComponent<TrailRenderer>();
                t.sharedMaterial = Material();
                t.time = 0.3f;
                t.minVertexDistance = 0.4f;
                t.numCapVertices = 2;
                t.alignment = LineAlignment.View;
                t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.receiveShadows = false;
                t.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
                t.colorGradient = Gradient();
                t.emitting = false;
                float width = Mathf.Max(0.3f, Mathf.Abs(thruster.lossyScale.x) * 0.9f);
                trails.Add((t, width));

                var flame = ship && ship.ClassDef && ship.ClassDef.dockSize != DockSize.P ? FlameBig : FlameSmall;
                if (flame)
                {
                    var fx = Instantiate(flame, thruster, false);
                    fx.transform.localPosition = Vector3.zero;
                    fx.transform.localRotation = Quaternion.identity;
                    foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        // O material do kit mostrava o quadrado de cada particula, enorme: disco suave e bem menor.
                        var main = ps.main;
                        main.startSizeMultiplier *= FlameSizeScale;
                        main.startColor = new Color(0.35f, 0.7f, 1f, 0.55f);
                        if (ps.TryGetComponent<ParticleSystemRenderer>(out var pr) && FlameMaterial()) pr.sharedMaterial = FlameMaterial();
                        flames.Add(ps);
                    }
                }
            }
        }

        void LateUpdate()
        {
            if (!ship || ship.Flight == null) return;
            bool off = Suppressed();
            bool boost = Boosting();
            float forward = Vector3.Dot(ship.Velocity, transform.forward);
            float max = ship.Flight.EffectiveMaxSpeed(ship.Cargo != null ? ship.Cargo.LoadFraction : 0f);
            float k = Mathf.Clamp01(forward / Mathf.Max(1f, max));
            bool emit = !off && forward > 6f;
            foreach (var flame in flames)
            {
                if (!flame) continue;
                var emission = flame.emission;
                emission.enabled = emit;
            }
            foreach (var (t, width) in trails)
            {
                if (!t) continue;
                if (off && t.positionCount > 0) t.Clear(); // dobra deixaria um risco de quilometros
                t.emitting = emit;
                t.time = Mathf.Lerp(0.1f, 0.55f, k) * (boost ? 1.7f : 1f);
                t.widthMultiplier = width * (boost ? 1.35f : 1f);
            }
        }

        const float FlameSizeScale = 0.25f;
        static Material flameMaterial;

        static Material FlameMaterial()
        {
            if (flameMaterial) return flameMaterial;
            var shader = Resources.Load<Shader>("EngineGlow");
            if (shader) flameMaterial = new Material(shader);
            return flameMaterial;
        }

        static Gradient Gradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.75f, 0.92f, 1f), 0f), new GradientColorKey(new Color(0.25f, 0.6f, 1f), 0.35f), new GradientColorKey(new Color(0.15f, 0.3f, 0.9f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.45f, 0.35f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static Material Material()
        {
            if (material) return material;
            var shader = Resources.Load<Shader>("EngineTrail");
            material = shader ? new Material(shader) : PadBuilder.Emissive(new Color(0.4f, 0.75f, 1f), 1.5f);
            return material;
        }

        // Rebase da origem: os pontos do rastro (coordenadas do mundo local) andam junto com o resto.
        static void Hook()
        {
            var origin = FloatingOrigin.Instance;
            if (!origin || hookedTo == origin) return;
            hookedTo = origin;
            origin.Rebased += offset =>
            {
                foreach (var e in all)
                foreach (var (t, _) in e.trails)
                {
                    if (!t || t.positionCount == 0) continue;
                    var points = new Vector3[t.positionCount];
                    t.GetPositions(points);
                    for (int i = 0; i < points.Length; i++) points[i] -= offset;
                    t.SetPositions(points);
                }
            };
        }
    }
}
