using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Projetil simples: anda em linha reta e testa colisao no trecho percorrido a cada quadro (sem collider proprio).
    // Fica fora da origem flutuante: quando a origem muda, todos os projeteis sao deslocados juntos.
    public class Projectile : MonoBehaviour
    {
        static readonly List<Projectile> live = new();
        static readonly Dictionary<Color, Material> materials = new();
        static readonly RaycastHit[] hits = new RaycastHit[8];
        static FloatingOrigin hookedTo; // origem atual (a cena pode ter sido recarregada)

        Vector3 velocity;
        float life, damage;
        ShipHealth owner;

        public static void Spawn(Vector3 position, Vector3 velocity, float damage, float lifetime, Color color, ShipHealth owner, float size = 1f)
        {
            Hook();
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "Projectile";
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
            go.transform.localScale = new Vector3(0.35f, 0.35f, 6f) * size;
            go.GetComponent<Renderer>().sharedMaterial = Material(color);
            var p = go.AddComponent<Projectile>();
            p.velocity = velocity;
            p.life = lifetime;
            p.damage = damage;
            p.owner = owner;
        }

        static Material Material(Color c)
        {
            if (!materials.TryGetValue(c, out var m) || !m) materials[c] = m = PadBuilder.Emissive(c, 3f);
            return m;
        }

        static void Hook()
        {
            var origin = FloatingOrigin.Instance;
            if (!origin || hookedTo == origin) return;
            hookedTo = origin;
            origin.Rebased += offset =>
            {
                foreach (var p in live) if (p) p.transform.position -= offset;
            };
        }

        void OnEnable() => live.Add(this);
        void OnDisable() => live.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            var from = transform.position;
            var step = velocity * dt;
            if (HitAlong(from, step, out var hit))
            {
                var target = hit.collider.GetComponentInParent<ShipHealth>();
                if (target) target.TakeDamage(damage, owner);
                Impact.Spawn(hit.point, velocity.normalized, 2.5f);
                Destroy(gameObject);
                return;
            }
            transform.position = from + step;
            life -= dt;
            if (life <= 0f) Destroy(gameObject);
        }

        bool HitAlong(Vector3 from, Vector3 step, out RaycastHit best)
        {
            best = default;
            float len = step.magnitude;
            if (len < 1e-4f) return false;
            int n = Physics.RaycastNonAlloc(from, step / len, hits, len, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (owner && hits[i].collider.transform.IsChildOf(owner.transform)) continue;
                if (hits[i].distance < bestDist) { bestDist = hits[i].distance; best = hits[i]; }
            }
            return bestDist < float.MaxValue;
        }
    }

    // Clarao curto no ponto de impacto / explosao (esfera que cresce e some).
    public class Impact : MonoBehaviour
    {
        static Material flash;
        float t, duration, size;

        public static void Spawn(Vector3 position, Vector3 normal, float size, float duration = 0.25f, Color? color = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "Impact";
            go.transform.position = position;
            if (color.HasValue) go.GetComponent<Renderer>().material = PadBuilder.Emissive(color.Value, 3f);
            else go.GetComponent<Renderer>().sharedMaterial = flash ? flash : flash = PadBuilder.Emissive(new Color(1f, 0.7f, 0.35f), 3f);
            var i = go.AddComponent<Impact>();
            i.size = size;
            i.duration = duration;
            go.transform.localScale = Vector3.one * size * 0.3f;
            // Explosoes maiores acompanham a origem flutuante.
            go.AddComponent<WorldAnchor>(); // registra a posicao atual no mundo ao ser ativado
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / duration;
            transform.localScale = Vector3.one * size * Mathf.Lerp(0.3f, 1f, k);
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
