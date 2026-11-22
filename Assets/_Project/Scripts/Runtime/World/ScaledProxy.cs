using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Desenha um corpo celeste distante a no maximo ProxyDistance da camera,
    // reduzido na mesma proporcao (mesmo tamanho angular).
    [RequireComponent(typeof(CelestialBody))]
    public class ScaledProxy : MonoBehaviour
    {
        public const float ProxyDistance = 40000f;

        public Camera Camera;
        public Material Material;

        public Transform Visual { get; private set; }
        public float DrawnRadius { get; private set; }

        CelestialBody body;
        float meshUnit = 1f; // diametro da malha = 1 / meshUnit (esfera primitiva: 1)

        void Awake()
        {
            body = GetComponent<CelestialBody>();
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = "Visual";
            sphere.transform.SetParent(transform, false);
            if (Material) sphere.GetComponent<Renderer>().sharedMaterial = Material;
            Visual = sphere.transform;
        }

        public void SetMaterial(Material m)
        {
            Material = m;
            if (Visual) Visual.GetComponent<Renderer>().sharedMaterial = m;
        }

        // Modelo proprio do corpo (normalizado pelo tamanho da malha) e anel opcional.
        public void SetModel(Mesh mesh, Material material, Texture2D ring)
        {
            Visual.GetComponent<MeshFilter>().sharedMesh = mesh;
            meshUnit = 1f / Mathf.Max(mesh.bounds.size.y, 1e-3f);
            SetMaterial(material);
            if (!ring) return;
            float r = mesh.bounds.extents.y;
            var go = new GameObject("Ring");
            go.transform.SetParent(Visual, false);
            go.transform.localRotation = Quaternion.Euler(18f, 0f, 8f);
            go.AddComponent<MeshFilter>().sharedMesh = RingMesh(r * 1.3f, r * 2.2f, 128);
            var m = PadBuilder.Transparent(Color.white);
            m.SetTexture("_BaseMap", ring);
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        // Halo de atmosfera em volta do corpo (casca aditiva; ver Atmosphere.shader).
        public void AddAtmosphere(Color color)
        {
            var shader = Resources.Load<Shader>("Atmosphere");
            if (!shader) return;
            var shell = Shell(PrimitiveType.Sphere, "Atmosphere", 1.035f / meshUnit);
            var m = new Material(shader);
            m.SetColor("_Color", color);
            shell.sharedMaterial = m;
        }

        // Brilho do sol: disco aditivo bem maior que a estrela, sempre de frente para a camera.
        public void AddGlow(Color color)
        {
            var shader = Resources.Load<Shader>("SunGlow");
            if (!shader) return;
            var quad = Shell(PrimitiveType.Quad, "Glow", 9f / meshUnit);
            var m = new Material(shader);
            m.SetColor("_Color", color);
            quad.sharedMaterial = m;
            quad.gameObject.AddComponent<Billboard>();
        }

        Renderer Shell(PrimitiveType type, string name, float scale)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(Visual, false);
            go.transform.localScale = Vector3.one * scale;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        // Coroa plana: U vai de dentro para fora (a textura do anel e uma faixa radial).
        static Mesh RingMesh(float inner, float outer, int segments)
        {
            var v = new Vector3[(segments + 1) * 2];
            var uv = new Vector2[v.Length];
            var tris = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = dir * inner;
                v[i * 2 + 1] = dir * outer;
                uv[i * 2] = new Vector2(0f, 0.5f);
                uv[i * 2 + 1] = new Vector2(1f, 0.5f);
                if (i == segments) break;
                int k = i * 6, b = i * 2;
                tris[k] = b; tris[k + 1] = b + 1; tris[k + 2] = b + 2;
                tris[k + 3] = b + 1; tris[k + 4] = b + 3; tris[k + 5] = b + 2;
            }
            var mesh = new Mesh { name = "PlanetRing", vertices = v, uv = uv, triangles = tris };
            mesh.RecalculateNormals();
            return mesh;
        }

        void LateUpdate() => UpdateProxy();

        public void UpdateProxy()
        {
            var cam = Camera ? Camera : Camera.main;
            if (!cam) return;
            var origin = FloatingOrigin.Instance ? FloatingOrigin.Instance.Origin : default;
            var camWorld = WorldPosition.FromLocal(cam.transform.position, origin);

            double3 delta = body.Position - camWorld;
            double dist = math.length(delta);
            if (dist > ProxyDistance)
            {
                double f = ProxyDistance / dist;
                Visual.position = cam.transform.position + (Vector3)(float3)(delta * f);
                DrawnRadius = (float)(body.Radius * f);
            }
            else
            {
                Visual.position = body.Position.ToLocal(origin);
                DrawnRadius = (float)body.Radius;
            }
            Visual.localScale = Vector3.one * (DrawnRadius * 2f * meshUnit);
        }
    }
}
