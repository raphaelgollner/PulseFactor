using UnityEngine;

namespace PulseFactor
{
    // Impacto no escudo (pacote visual 5, 2026-12-01; shader ShieldHit): casca do tamanho da nave, criada no primeiro
    // tiro que o escudo segura, que acende so durante as ondas e depois se apaga. O raio continuo chama a cada quadro:
    // um impacto novo no maximo a cada 0,12 s.
    public class ShieldShell : MonoBehaviour
    {
        const float Life = 0.9f, MinGap = 0.12f;
        static Shader shader;
        static readonly int HitsId = Shader.PropertyToID("_Hits"), ColorId = Shader.PropertyToID("_Color");

        readonly Vector4[] hits = new Vector4[4];   // xyz = ponto na casca, w = idade do impacto (s)
        readonly float[] started = { -100f, -100f, -100f, -100f };
        Transform shell;
        MeshRenderer view;
        Material material;
        int next;
        float last = -10f;

        // Chamado com o ponto do impacto quando o escudo ainda tinha carga.
        public static void Hit(ShipHealth target, Vector3 point)
        {
            if (!target || !target.Alive) return;
            var s = target.GetComponent<ShieldShell>();
            if (!s) s = target.gameObject.AddComponent<ShieldShell>();
            s.Add(point);
        }

        void Add(Vector3 point)
        {
            if (Time.time - last < MinGap) return;
            if (!shell && !Build()) return;
            last = Time.time;
            var local = shell.InverseTransformPoint(point);
            if (local.sqrMagnitude < 1e-6f) local = Vector3.forward;
            var v = local.normalized * 0.5f; // casca = esfera de raio 0,5 no espaco dela
            hits[next] = new Vector4(v.x, v.y, v.z, 0f);
            started[next] = Time.time;
            next = (next + 1) % hits.Length;
            view.enabled = true;
            Refresh();
        }

        bool Build()
        {
            if (!shader) shader = Resources.Load<Shader>("ShieldHit");
            if (!shader) return false;
            // Caixa da nave no espaco dela (os cantos de cada renderer), sem as luzes e efeitos soltos.
            var b = new Bounds();
            bool any = false;
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (r.GetComponent<ShieldShell>() || r.name == "ShieldShell") continue;
                var lb = r.localBounds;
                for (int c = 0; c < 8; c++)
                {
                    var corner = lb.center + Vector3.Scale(lb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    var p = transform.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            if (!any) return false;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.name = "ShieldShell";
            shell = go.transform;
            shell.SetParent(transform, false);
            shell.localPosition = b.center;
            shell.localRotation = Quaternion.identity;
            // Folga em volta do casco; nunca fina demais (naves achatadas).
            var size = b.size * 1.25f;
            float min = Mathf.Max(size.x, size.y, size.z) * 0.35f;
            shell.localScale = new Vector3(Mathf.Max(size.x, min), Mathf.Max(size.y, min), Mathf.Max(size.z, min));
            view = go.GetComponent<MeshRenderer>();
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            material = new Material(shader) { name = "ShieldHit" };
            var pirate = TryGetComponent<ShipHealth>(out var h) && h.Faction == ShipHealth.PirateFaction;
            material.SetColor(ColorId, pirate ? new Color(1.6f, 0.45f, 0.25f) : new Color(0.3f, 0.95f, 1.5f));
            for (int i = 0; i < hits.Length; i++) hits[i] = new Vector4(0f, 0f, 0f, 100f);
            material.SetVectorArray(HitsId, hits);
            view.sharedMaterial = material;
            view.enabled = false;
            return true;
        }

        // A idade de cada impacto vai pronta para o shader (o relogio do shader nao bate com o Time do jogo em
        // todas as cameras).
        void Refresh()
        {
            for (int i = 0; i < hits.Length; i++) hits[i].w = Time.time - started[i];
            material.SetVectorArray(HitsId, hits);
        }

        void LateUpdate()
        {
            if (!view || !view.enabled) return;
            if (Time.time - last > Life + 0.1f) { view.enabled = false; return; }
            Refresh();
        }

        void OnDestroy()
        {
            if (material) Destroy(material);
        }
    }
}
