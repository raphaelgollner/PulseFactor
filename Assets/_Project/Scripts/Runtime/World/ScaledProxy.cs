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
        public Quaternion Tilt = Quaternion.identity; // inclinacao fixa do modelo (Grande Asteroide deitado)

        // Modelo leve tambem de longe (Grande Asteroide: a esfera do nivel leve nao tinha a forma da rocha e saia
        // maior que ela; a rocha ja tem poucos triangulos).
        public void KeepModelFar() => lowMesh = fullMesh;
        public float DrawnRadius { get; private set; }

        CelestialBody body;
        float meshUnit = 1f; // diametro da malha = 1 / meshUnit (esfera primitiva: 1)

        // LOD por tamanho na tela (raio em pixels): modelo completo perto, esfera leve longe,
        // nada abaixo de ~1 pixel (o icone do HUD ja marca o corpo).
        public const float LowDetailPixels = 40f, HiddenPixels = 0.8f, ShellPixels = 3f;
        public enum Detail { Full, Low, Hidden }
        public Detail CurrentDetail { get; private set; } = Detail.Full;
        public float PixelRadius { get; private set; }
        MeshFilter filter;
        MeshRenderer visualRenderer;
        Mesh fullMesh, lowMesh;
        readonly System.Collections.Generic.List<Renderer> shells = new();

        void Awake()
        {
            body = GetComponent<CelestialBody>();
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = "Visual";
            sphere.transform.SetParent(transform, false);
            if (Material) sphere.GetComponent<Renderer>().sharedMaterial = Material;
            Visual = sphere.transform;
            filter = sphere.GetComponent<MeshFilter>();
            visualRenderer = sphere.GetComponent<MeshRenderer>();
            // Corpos ficam a 40 km da camera, fora da distancia de sombra: sem custo de sombra.
            visualRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            visualRenderer.receiveShadows = false;
            fullMesh = filter.sharedMesh;
            lowMesh = LowSphere(1f);
        }

        public void SetMaterial(Material m)
        {
            Material = m;
            if (Visual) Visual.GetComponent<Renderer>().sharedMaterial = m;
        }

        // Modelo proprio do corpo (normalizado pelo tamanho da malha) e anel opcional.
        public void SetModel(Mesh mesh, Material material, Texture2D ring)
        {
            filter.sharedMesh = fullMesh = mesh;
            meshUnit = 1f / Mathf.Max(mesh.bounds.size.y, 1e-3f);
            lowMesh = LowSphere(1f / meshUnit);
            SetMaterial(material);
            if (!ring) return;
            float r = mesh.bounds.extents.y;
            var go = new GameObject("Ring");
            go.transform.SetParent(Visual, false);
            go.transform.localRotation = Quaternion.Euler(18f, 0f, 8f);
            go.AddComponent<MeshFilter>().sharedMesh = RingMesh(r * 1.3f, r * 2.2f, 128);
            var m = PadBuilder.Transparent(Color.white);
            m.SetTexture("_BaseMap", ring);
            var ringRenderer = go.AddComponent<MeshRenderer>();
            ringRenderer.sharedMaterial = m;
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shells.Add(ringRenderer);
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
            shells.Add(r);
            return r;
        }

        // Esfera UV leve (24 x 16) com o mesmo diametro do modelo; a textura do modelo continua valendo
        // de longe (o corpo ocupa poucos pixels).
        static Mesh LowSphere(float diameter)
        {
            const int lon = 24, lat = 16;
            float r = diameter * 0.5f;
            var v = new Vector3[(lon + 1) * (lat + 1)];
            var n = new Vector3[v.Length];
            var uv = new Vector2[v.Length];
            for (int y = 0; y <= lat; y++)
                for (int x = 0; x <= lon; x++)
                {
                    float a = x * Mathf.PI * 2f / lon, b = Mathf.PI * y / lat;
                    var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                    int i = y * (lon + 1) + x;
                    v[i] = d * r;
                    n[i] = d;
                    uv[i] = new Vector2(1f - (float)x / lon, 1f - (float)y / lat);
                }
            var t = new int[lon * lat * 6];
            int k = 0;
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x, b = a + lon + 1;
                    t[k++] = a; t[k++] = a + 1; t[k++] = b;
                    t[k++] = a + 1; t[k++] = b + 1; t[k++] = b;
                }
            var mesh = new Mesh { name = "BodyLow", vertices = v, normals = n, uv = uv, triangles = t };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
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
                // Distancia desenhada cresce (devagar) com a real, em vez de todos os corpos ficarem a 40 km: assim
                // a lua mais perto fica na frente do planeta mais longe (revisao 10-31: lua "dentro" do planeta).
                // Ate ~94 km (o plano de corte da camera e 100 km). O tamanho na tela continua o mesmo.
                double drawn = ProxyDistance * (1.0 + 0.08 * math.log(dist / ProxyDistance));
                double f = drawn / dist;
                Visual.position = cam.transform.position + (Vector3)(float3)(delta * f);
                DrawnRadius = (float)(body.Radius * f);
            }
            else
            {
                Visual.position = body.Position.ToLocal(origin);
                DrawnRadius = (float)body.Radius;
            }
            Visual.localScale = Vector3.one * (DrawnRadius * 2f * meshUnit);
            Visual.localRotation = Quaternion.Euler(0f, body.SpinDegrees, 0f) * Tilt;
            ApplyDetail(cam, dist);
        }

        void ApplyDetail(Camera cam, double dist)
        {
            double angular = dist > body.Radius ? math.asin(body.Radius / dist) : math.PI / 2;
            float halfFov = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            PixelRadius = (float)(angular / halfFov) * cam.pixelHeight * 0.5f;
            if (body.EmitsLight) return; // a estrela e o brilho dela ficam sempre
            var want = PixelRadius < HiddenPixels ? Detail.Hidden : PixelRadius < LowDetailPixels ? Detail.Low : Detail.Full;
            if (want != CurrentDetail || visualRenderer.enabled == (want == Detail.Hidden))
            {
                CurrentDetail = want;
                visualRenderer.enabled = want != Detail.Hidden;
                if (want != Detail.Hidden) filter.sharedMesh = want == Detail.Low ? lowMesh : fullMesh;
            }
            bool shellsOn = PixelRadius >= ShellPixels;
            foreach (var r in shells) if (r && r.enabled != shellsOn) r.enabled = shellsOn;
        }
    }
}
