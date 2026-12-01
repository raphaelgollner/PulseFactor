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
        DamageType type;
        ShipHealth owner;

        public static void Spawn(Vector3 position, Vector3 velocity, float damage, float lifetime, Color color, ShipHealth owner, float size = 1f, DamageType type = DamageType.Ballistic) =>
            Spawn(position, velocity, damage, lifetime, color, owner, new Vector3(0.55f, 0.55f, 11f) * size, type);

        // "bolt" = tamanho visivel do tiro em metros (largura, altura, comprimento). Com o shader de brilho a borda e
        // macia, entao o cubo e o dobro da largura visivel.
        public static void Spawn(Vector3 position, Vector3 velocity, float damage, float lifetime, Color color, ShipHealth owner, Vector3 bolt, DamageType type = DamageType.Ballistic)
        {
            Hook();
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "Projectile";
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
            // Com o shader de brilho a borda e macia, entao o cubo e mais largo do que o tiro parece.
            go.transform.localScale = BoltShader() ? new Vector3(bolt.x * 2f, bolt.y * 2f, bolt.z) : new Vector3(bolt.x * 0.65f, bolt.y * 0.65f, bolt.z * 0.55f);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = Material(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var p = go.AddComponent<Projectile>();
            p.velocity = velocity;
            p.life = lifetime;
            p.damage = damage;
            p.type = type;
            p.owner = owner;
        }

        static Shader boltShader;
        static bool boltLooked;

        public static Shader BoltShader()
        {
            if (!boltLooked) { boltLooked = true; boltShader = Resources.Load<Shader>("Bolt"); }
            return boltShader;
        }

        // Material aditivo de brilho na cor dada (tiros e claroes); sem o shader, o emissivo simples.
        public static Material Glow(Color c, float intensity)
        {
            if (!BoltShader()) return PadBuilder.Emissive(c, intensity);
            var m = new Material(boltShader);
            m.SetColor("_Color", new Color(c.r, c.g, c.b, 1f) * intensity);
            return m;
        }

        static Material Material(Color c)
        {
            if (!materials.TryGetValue(c, out var m) || !m) materials[c] = m = Glow(c, 2.2f);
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
                if (target)
                {
                    bool shielded = target.State.Shield > 0f;
                    target.TakeDamage(damage, owner, type);
                    if (shielded) ShieldShell.Hit(target, hit.point);
                }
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

    // Clarao curto no ponto de impacto / explosao: disco de brilho que cresce e apaga; explosoes grandes
    // ganham onda de choque e uma luz que ilumina o que esta em volta.
    public class Impact : MonoBehaviour
    {
        const float BigSize = 20f;
        static readonly int FadeId = Shader.PropertyToID("_Fade"), RadiusId = Shader.PropertyToID("_Radius");
        static readonly Dictionary<Color, Material> flashes = new();
        static Shader ringShader;
        static bool ringLooked;

        float t, duration, size;
        Renderer body, ring;
        Light glow;
        float glowIntensity;
        MaterialPropertyBlock block;

        static Material Flash(Color c)
        {
            if (!flashes.TryGetValue(c, out var m) || !m) flashes[c] = m = Projectile.Glow(c, 3f);
            return m;
        }

        public static void Spawn(Vector3 position, Vector3 normal, float size, float duration = 0.25f, Color? color = null)
        {
            // Quad virado para a camera: o brilho do shader e calculado pelo UV (numa esfera nao funcionaria).
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "Impact";
            go.transform.position = position;
            go.AddComponent<Billboard>();
            var tint = color ?? new Color(1f, 0.7f, 0.35f);
            var i = go.AddComponent<Impact>();
            i.body = go.GetComponent<Renderer>();
            i.body.sharedMaterial = Flash(tint);
            i.body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            i.size = size;
            i.duration = duration;
            i.block = new MaterialPropertyBlock();
            go.transform.localScale = Vector3.one * size * 0.6f;
            if (size >= BigSize) i.AddBlast(tint);
            // Acompanha o pulo da origem flutuante no espaco local, como os tiros (um WorldAnchor prendia o clarao
            // no mundo e, perto de estacao, ele escapava com o referencial em orbita).
            go.AddComponent<FollowsRebase>();
        }

        void AddBlast(Color tint)
        {
            if (!ringLooked) { ringLooked = true; ringShader = Resources.Load<Shader>("Shockwave"); }
            if (ringShader)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(quad.GetComponent<Collider>());
                quad.name = "Shockwave";
                quad.transform.SetParent(transform, false);
                quad.transform.localScale = Vector3.one * 3f; // em vezes o clarao (ja virado para a camera pelo pai)
                ring = quad.GetComponent<Renderer>();
                ring.sharedMaterial = new Material(ringShader);
                ring.sharedMaterial.SetColor("_Color", Color.Lerp(tint, Color.white, 0.3f));
                ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = tint;
            glow.range = size * 8f;
            glow.intensity = glowIntensity = 60f;
            glow.shadows = LightShadows.None;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float fade = (1f - k) * (1f - k);
            transform.localScale = Vector3.one * size * 2f * Mathf.Lerp(0.3f, 1f, Mathf.Sqrt(k)); // disco: diametro
            block.SetFloat(FadeId, fade);
            body.SetPropertyBlock(block);
            if (ring)
            {
                block.SetFloat(RadiusId, Mathf.Lerp(0.1f, 0.95f, Mathf.Sqrt(k)));
                ring.SetPropertyBlock(block);
            }
            if (glow) glow.intensity = glowIntensity * fade;
            if (t >= duration) Destroy(gameObject);
        }
    }
}
