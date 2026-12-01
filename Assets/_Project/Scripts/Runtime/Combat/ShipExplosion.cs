using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PulseFactor
{
    // Explosao de nave em camadas (pacote visual 6, 2026-12-01). Antes era um clarao so; agora:
    //  1. clarao principal com onda de choque (Impact) no tamanho da nave;
    //  2. explosoes menores em pontos do casco logo depois (a nave "estoura" em sequencia);
    //  3. destrocos: pecas do proprio casco saem girando, em brasa (laranja que esfria) e depois somem;
    //  4. faiscas rapidas e uma nuvem de fumaca escura que se espalha e fica alguns segundos.
    // Chamado antes de a nave ser destruida (as pecas sao copiadas dela).
    public class ShipExplosion : MonoBehaviour
    {
        const float DebrisLife = 7f, SmokeLife = 5f;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor"), BaseColorId = Shader.PropertyToID("_BaseColor");
        static Material smokeMat, sparkMat;

        class Piece
        {
            public Transform t;
            public Vector3 velocity, spin;
            public Renderer r;
            public MaterialPropertyBlock block;
            public Color baseColor;
        }

        readonly List<Piece> pieces = new();
        readonly List<(float at, Vector3 local, float size)> pops = new();
        Color tint;
        float age, life;

        public static void Spawn(GameObject ship, Vector3 velocity, Color tint)
        {
            if (!ship) return;
            var renderers = ship.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && r.name != "ShieldShell")
                .ToList();
            var pos = ship.transform.position;
            var b = new Bounds(pos, Vector3.one);
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float size = Mathf.Max(6f, b.extents.magnitude);

            Impact.Spawn(b.center, Vector3.up, Mathf.Max(40f, size * 2.4f), 0.9f, tint);

            var go = new GameObject("ShipExplosion");
            go.transform.position = b.center;
            var fx = go.AddComponent<ShipExplosion>();
            fx.tint = tint;
            fx.life = DebrisLife;
            var rng = new System.Random(ship.GetInstanceID());
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);

            // Estouros em sequencia pelo casco.
            for (int i = 0; i < 4; i++)
                fx.pops.Add((R(0.1f, 0.75f), new Vector3(R(-1f, 1f) * b.extents.x, R(-1f, 1f) * b.extents.y, R(-1f, 1f) * b.extents.z) * 0.7f, size * R(1.3f, 2.2f)));

            // Destrocos: as maiores pecas do casco (no maximo 10), copiadas so com malha e material.
            foreach (var r in renderers.OrderByDescending(r => r.bounds.size.sqrMagnitude).Take(10))
            {
                var piece = new GameObject("Debris");
                piece.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                piece.transform.localScale = r.transform.lossyScale;
                piece.transform.SetParent(go.transform, true);
                piece.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                var mr = piece.AddComponent<MeshRenderer>();
                mr.sharedMaterials = r.sharedMaterials;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var outward = (r.bounds.center - b.center);
                if (outward.sqrMagnitude < 0.01f) outward = Random.onUnitSphere;
                var m0 = r.sharedMaterial;
                fx.pieces.Add(new Piece
                {
                    t = piece.transform,
                    velocity = velocity * 0.8f + outward.normalized * R(6f, 22f) + Random.onUnitSphere * 4f,
                    spin = new Vector3(R(-90f, 90f), R(-90f, 90f), R(-90f, 90f)),
                    r = mr,
                    block = new MaterialPropertyBlock(),
                    baseColor = m0 && m0.HasProperty(BaseColorId) ? m0.GetColor(BaseColorId) : Color.white,
                });
            }

            fx.Particles(size, velocity);
            // As maiores pecas queimam: rastro de fumaca com brasas enquanto giram.
            foreach (var p in fx.pieces.Take(5)) fx.Trail(p.t, size);
            go.AddComponent<FollowsRebase>(); // fica no espaco local, como os tiros
        }

        static Material Puff(bool additive)
        {
            var shader = Resources.Load<Shader>("Puff");
            if (!shader) return null;
            var m = new Material(shader) { name = additive ? "Sparks" : "Smoke" };
            m.SetFloat("_SrcBlend", 1f);
            m.SetFloat("_DstBlend", additive ? 1f : 10f);
            m.SetFloat("_Billow", additive ? 0f : 0.9f);
            return m;
        }

        void Particles(float size, Vector3 velocity)
        {
            if (!smokeMat) smokeMat = Puff(false);
            if (!sparkMat) sparkMat = Puff(true);

            // Fumaca escura que se espalha devagar.
            var smoke = new GameObject("Smoke").AddComponent<ParticleSystem>();
            smoke.transform.SetParent(transform, false);
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = smoke.main;
            m.loop = false;
            m.duration = 0.5f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(SmokeLife * 0.6f, SmokeLife);
            m.startSpeed = new ParticleSystem.MinMaxCurve(size * 0.3f, size * 1.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.8f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(0.42f, 0.38f, 0.35f, 0.95f); // cinza quente: iluminado pelo sol, visivel contra a nebulosa
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.maxParticles = 60;
            var e = smoke.emission;
            e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, 36), new ParticleSystem.Burst(0.25f, 16) });
            var sh = smoke.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = size * 0.35f;
            var sz = smoke.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.4f));
            var rot = smoke.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var col = smoke.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            // Comeca quente (iluminada pelo fogo) e esfria para cinza escuro antes de sumir.
            g.SetKeys(new[] { new GradientColorKey(new Color(4f, 1.6f, 0.5f), 0f), new GradientColorKey(Color.white, 0.12f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.06f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var limit = smoke.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.drag = 0.6f;
            var sr = smoke.GetComponent<ParticleSystemRenderer>();
            sr.sharedMaterial = smokeMat;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.sortingFudge = 10f;
            smoke.Play();

            // Faiscas: riscos rapidos e quentes.
            var sparks = new GameObject("Sparks").AddComponent<ParticleSystem>();
            sparks.transform.SetParent(transform, false);
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var s = sparks.main;
            s.loop = false;
            s.duration = 0.3f;
            s.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.6f);
            s.startSpeed = new ParticleSystem.MinMaxCurve(size * 1.5f, size * 5f);
            s.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
            s.startColor = new Color(6f, 2.6f, 0.8f, 1f);
            s.simulationSpace = ParticleSystemSimulationSpace.Local;
            s.maxParticles = 120;
            var se = sparks.emission;
            se.rateOverTime = 0f;
            se.SetBursts(new[] { new ParticleSystem.Burst(0f, 70), new ParticleSystem.Burst(0.2f, 30) });
            var ssh = sparks.shape;
            ssh.shapeType = ParticleSystemShapeType.Sphere;
            ssh.radius = size * 0.3f;
            var sc = sparks.colorOverLifetime;
            sc.enabled = true;
            var sg = new Gradient();
            sg.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.15f), 1f) },
                       new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            sc.color = sg;
            var sl = sparks.limitVelocityOverLifetime;
            sl.enabled = true;
            sl.drag = 1.2f;
            var spr = sparks.GetComponent<ParticleSystemRenderer>();
            spr.renderMode = ParticleSystemRenderMode.Stretch;
            spr.velocityScale = 0.06f;
            spr.lengthScale = 2f;
            spr.sharedMaterial = sparkMat;
            spr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sparks.Play();
        }

        void Trail(Transform piece, float size)
        {
            var ps = new GameObject("Burn").AddComponent<ParticleSystem>();
            ps.transform.SetParent(piece, false);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = false;
            m.duration = 3.5f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            m.startSpeed = 0.5f;
            m.startSize = new ParticleSystem.MinMaxCurve(size * 0.3f, size * 0.6f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 120;
            var e = ps.emission;
            e.rateOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 30f, 1f, 0f));
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.5f;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.2f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            // Nasce em brasa (laranja forte) e vira fumaca cinza.
            g.SetKeys(new[] { new GradientColorKey(new Color(6f, 2.2f, 0.6f), 0f), new GradientColorKey(new Color(0.45f, 0.4f, 0.37f), 0.25f), new GradientColorKey(new Color(0.35f, 0.32f, 0.3f), 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.55f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = smokeMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float prev = age;
            age += dt;
            foreach (var (at, local, size) in pops)
                if (prev < at && age >= at) Impact.Spawn(transform.TransformPoint(local), Vector3.up, size, 0.45f, tint);

            // Brasa: laranja forte que esfria em ~4 s; o casco fica tostado.
            float heat = Mathf.Clamp01(1f - age / 4f);
            var ember = new Color(1f, 0.38f, 0.1f) * (heat * heat * 7f);
            float shrink = Mathf.Clamp01((life - age) / 1.2f);
            foreach (var p in pieces)
            {
                if (!p.t) continue;
                p.t.position += p.velocity * dt;
                p.t.Rotate(p.spin * dt, Space.Self);
                p.block.SetColor(EmissionId, ember);
                p.block.SetColor(BaseColorId, p.baseColor * Mathf.Lerp(0.4f, 0.6f, heat));
                p.r.SetPropertyBlock(p.block);
                if (shrink < 1f) p.t.localScale *= Mathf.Lerp(0.92f, 1f, shrink);
            }
            if (age >= life) Destroy(gameObject);
        }
    }
}
