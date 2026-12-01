using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Propulsores como foguetes de verdade (pedidos do autor, 2026-11-26, referencia: Elite Dangerous):
    //  - saida do bocal: disco preso na boca do motor, escuro e opaco parado, "acendendo" com a aceleracao (calor);
    //  - chama presa ao bocal, que cresce com o calor;
    //  - na nave do jogador, uma luz da cor da chama em cada bocal ilumina o casco (Lights).
    // Sem rastro (o autor pediu para testar sem: jato e esteira sairam). Tudo some em dobra/docado.
    [RequireComponent(typeof(ShipController), typeof(AssembledShip))]
    public class EngineTrails : MonoBehaviour
    {
        public Func<bool> Suppressed = () => false; // dobra, pouso, docado
        public Func<bool> Boosting = () => false;
        public bool Lights; // so a nave do jogador: luz pontual em cada bocal
        public Color FlameColor = Flame; // cor dos propulsores (customizacao: ambar ou ciano)

        // Cor da luz do propulsor (laranja quente, como a referencia) e do miolo.
        public static readonly Color Flame = new(1f, 0.58f, 0.28f), FlameCore = new(1f, 0.93f, 0.82f);

        static readonly Dictionary<Color, Material> heatMaterials = new(), plumeMaterials = new();
        static Mesh plumeMesh;
        static readonly int IntensityId = Shader.PropertyToID("_Intensity"), HeatId = Shader.PropertyToID("_Heat");

        class Engine
        {
            public Transform holder;
            public MeshRenderer heat, plume;
            public Light light;
            public float size;
        }

        ShipController ship;
        AssembledShip visual;
        readonly List<Engine> engines = new();
        MaterialPropertyBlock mpb;
        float heat; // 0 frio .. 1 quente .. 1,6 no Boost (suavizado: esquenta e esfria devagar)

        void Awake()
        {
            ship = GetComponent<ShipController>();
            visual = GetComponent<AssembledShip>();
            mpb = new MaterialPropertyBlock();
        }

        void Start() => Refresh();

        // Chamado tambem quando as pecas da nave mudam (estaleiro / troca de nave).
        public void Refresh()
        {
            foreach (var e in engines) if (e.holder) Destroy(e.holder.gameObject);
            engines.Clear();
            if (!visual) return;
            foreach (var thruster in visual.Thrusters)
            {
                if (!thruster) continue;
                // Tamanho do motor: escala do marcador (as naves novas gravam o tamanho do motor nela).
                float size = Mathf.Max(0.8f, Mathf.Abs(thruster.lossyScale.x));
                var e = new Engine { size = size };

                e.holder = new GameObject("EngineFx").transform;
                e.holder.SetParent(thruster, false);
                e.holder.position = thruster.position - transform.forward * 0.03f; // logo atras da boca do motor
                e.holder.rotation = Quaternion.LookRotation(-transform.forward, transform.up); // +Z = para tras
                int layer = thruster.gameObject.layer;

                e.heat = Quad(e.holder, "EngineGlow", HeatMaterial(FlameColor), layer);
                e.heat.transform.localScale = Vector3.one * size * NozzleScale;
                e.plume = Quad(e.holder, "EnginePlume", PlumeMaterial(FlameColor), layer);
                e.plume.GetComponent<MeshFilter>().sharedMesh = PlumeMesh();

                if (Lights)
                {
                    e.light = e.holder.gameObject.AddComponent<Light>();
                    e.light.type = LightType.Point;
                    e.light.color = FlameColor;
                    e.light.range = size * 7f;
                    e.light.shadows = LightShadows.None;
                }
                engines.Add(e);
            }
        }

        static MeshRenderer Quad(Transform parent, string name, Material material, int layer)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediate(quad.GetComponent<Collider>()); // colisor concavo sob corpo dinamico da erro no mesmo quadro
            quad.name = name;
            quad.layer = layer;
            quad.transform.SetParent(parent, false);
            var r = quad.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        void LateUpdate()
        {
            if (!ship || ship.Flight == null) return;
            bool off = Suppressed();
            bool boost = Boosting();
            float forward = Vector3.Dot(ship.Velocity, transform.forward);
            float max = ship.Flight.EffectiveMaxSpeed(ship.Cargo != null ? ship.Cargo.LoadFraction : 0f);
            float k = Mathf.Clamp01(forward / Mathf.Max(1f, max));

            // Calor: o acelerador (ou a velocidade de cruzeiro) esquenta o motor; solto, esfria devagar.
            float target = off ? 0f : boost ? 1.6f : Mathf.Max(Mathf.Clamp01(ship.Input.throttle), k * 0.75f);
            float rate = target > heat ? HeatUp : CoolDown;
            heat = Mathf.MoveTowards(heat, target, rate * Time.deltaTime);
            float flame = Mathf.Clamp01(heat); // fracao do tamanho maximo da chama (o Boost passa disso)

            foreach (var e in engines)
            {
                if (!e.heat) continue;
                e.heat.GetPropertyBlock(mpb);
                mpb.SetFloat(HeatId, heat);
                e.heat.SetPropertyBlock(mpb);

                float length = e.size * PlumeMax * flame * (boost ? 1.25f : 1f);
                e.plume.enabled = length > 0.05f;
                if (e.plume.enabled)
                {
                    e.plume.GetPropertyBlock(mpb);
                    mpb.SetFloat(IntensityId, flame * PlumeIntensity * (boost ? 1.3f : 1f));
                    e.plume.SetPropertyBlock(mpb);
                    e.plume.transform.localScale = new Vector3(e.size * NozzleScale, e.size * NozzleScale, length);
                }

                if (e.light)
                {
                    e.light.enabled = heat > 0.05f;
                    e.light.intensity = heat * 3f;
                }

            }
        }

        const float HeatUp = 0.9f, CoolDown = 0.6f; // por segundo
        const float NozzleScale = 0.36f; // diametro da boca do motor, em vezes o tamanho do motor (0,6 passava da boca)
        const float PlumeMax = 3.5f;     // chama no maximo, em vezes o tamanho do motor (mais no Boost)
        const float PlumeIntensity = 1.2f;

        // Miolo quase branco puxado para a cor da chama (ambar ou ciano).
        static Color CoreOf(Color flame) => Color.Lerp(Color.white, flame, 0.18f);

        static Material HeatMaterial(Color flame)
        {
            if (heatMaterials.TryGetValue(flame, out var m) && m) return m;
            var shader = Resources.Load<Shader>("NozzleHeat");
            m = shader ? new Material(shader) : PadBuilder.Emissive(flame, 2f);
            m.SetColor("_Hot", flame);
            m.SetColor("_Core", flame == Flame ? FlameCore : CoreOf(flame));
            return heatMaterials[flame] = m;
        }

        static Material PlumeMaterial(Color flame)
        {
            if (plumeMaterials.TryGetValue(flame, out var m) && m) return m;
            var shader = Resources.Load<Shader>("ThrusterPlume");
            m = shader ? new Material(shader) : PadBuilder.Emissive(flame, 2f);
            m.SetColor("_Color", flame);
            m.SetColor("_Core", flame == Flame ? FlameCore : CoreOf(flame));
            return plumeMaterials[flame] = m;
        }

        // Faixa de x -0,5..0,5 e y 0..1; o shader a estica ao longo do eixo e a gira para a camera.
        static Mesh PlumeMesh()
        {
            if (plumeMesh) return plumeMesh;
            plumeMesh = new Mesh { name = "PlumeStrip" };
            const int segments = 8;
            var v = new Vector3[(segments + 1) * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float y = i / (float)segments;
                v[i * 2] = new Vector3(-0.5f, y, 0f);
                v[i * 2 + 1] = new Vector3(0.5f, y, 0f);
                if (i == segments) continue;
                int b = i * 2, ti = i * 6;
                tris[ti] = b; tris[ti + 1] = b + 2; tris[ti + 2] = b + 1;
                tris[ti + 3] = b + 1; tris[ti + 4] = b + 2; tris[ti + 5] = b + 3;
            }
            plumeMesh.vertices = v;
            plumeMesh.triangles = tris;
            plumeMesh.bounds = new Bounds(new Vector3(0f, 0f, 0.5f), new Vector3(2f, 2f, 2f)); // o shader desloca ate z = 1
            return plumeMesh;
        }

    }
}
