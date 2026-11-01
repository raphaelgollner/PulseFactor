using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Armas de uma nave (jogador ou NPC): grupos de fogo, carga de energia, municao, projeteis e raio continuo.
    // Quem controla diz quando cada grupo esta pressionado (Trigger) e para onde mirar (AimPoint).
    [RequireComponent(typeof(ShipController))]
    public class WeaponSystem : MonoBehaviour
    {
        public WeaponLoadout Loadout;
        public EnergyPool Energy = new(100f, 25f, 0.6f);
        public bool Armed;                      // travamento de armas (jogador: tecla U)
        public float DamageScale = 1f;          // NPCs batem mais fraco
        public float AimErrorDeg;               // imprecisao dos NPCs
        public Func<FireGroup, bool> Trigger;
        public Func<WeaponDef, Vector3> AimPoint;
        public Func<bool> Suppressed = () => false; // em dobra / docado

        public event Action Fired;

        ShipController ship;
        ShipHealth health;
        AssembledShip visual;
        readonly Dictionary<int, LineRenderer> beams = new();
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake()
        {
            ship = GetComponent<ShipController>();
            health = GetComponent<ShipHealth>();
            visual = GetComponent<AssembledShip>();
        }

        public void Configure(ShipClassDef def)
        {
            Energy.Configure(def ? def.energyCapacity : 100f, def ? def.energyRecharge : 25f, 0.6f);
            Energy.Fill();
        }

        // Primeira arma de projetil equipada (velocidade usada no ponto de antecipacao).
        public WeaponDef PrimaryProjectileWeapon()
        {
            if (Loadout == null) return null;
            foreach (var s in Loadout.slots)
            {
                var d = WeaponCatalog.Get(s.kind);
                if (d && !d.beam) return d;
            }
            return null;
        }

        public bool HasCombatWeapon()
        {
            if (Loadout == null) return false;
            foreach (var s in Loadout.slots) if (WeaponCatalog.Get(s.kind)) return true;
            return false;
        }

        // Qualquer coisa nos encaixes (inclui o laser de mineracao, que tambem respeita o travamento).
        public bool HasAnyWeapon() => Loadout != null && System.Array.Exists(Loadout.slots, s => s.kind != WeaponKind.None);

        public Vector3 MountPosition(int index) => Mount(Mathf.Max(0, index));

        void Update()
        {
            float dt = Time.deltaTime;
            Energy.Tick(dt);
            if (Loadout == null) return;
            bool blocked = !Armed || Suppressed();
            bool fired = false;
            for (int i = 0; i < Loadout.slots.Length; i++)
            {
                var slot = Loadout.slots[i];
                var def = WeaponCatalog.Get(slot.kind);
                if (!def) { Beam(i, false); continue; } // vazio ou laser de mineracao
                bool pressed = !blocked && Trigger != null && Trigger(slot.group);
                if (!pressed) { WeaponLogic.Idle(slot, dt); Beam(i, false); continue; }

                var mount = Mount(i);
                var target = AimPoint != null ? AimPoint(def) : mount + transform.forward * def.range;
                var dir = (target - mount).normalized;
                if (dir == Vector3.zero) dir = transform.forward;

                if (def.beam)
                {
                    bool on = WeaponLogic.Beam(def, Energy, dt);
                    Beam(i, on, mount, dir, def, dt);
                    fired |= on;
                }
                else if (WeaponLogic.Fire(def, slot, Energy, dt) > 0)
                {
                    float spread = def.spreadDeg + AimErrorDeg;
                    if (spread > 0f)
                        dir = Quaternion.Euler(UnityEngine.Random.Range(-spread, spread), UnityEngine.Random.Range(-spread, spread), 0f) * dir;
                    var velocity = dir * def.projectileSpeed + ship.Velocity;
                    Projectile.Spawn(mount + dir * 2f, velocity, def.damage * DamageScale, def.Lifetime, def.color, health,
                        def.kind == WeaponKind.Autocannon ? 1.6f : def.kind == WeaponKind.Gatling ? 0.6f : 1f);
                    fired = true;
                }
            }
            if (fired) Fired?.Invoke();
        }

        Vector3 Mount(int index)
        {
            if (visual && visual.WeaponMounts.Count > 0)
            {
                var m = visual.WeaponMounts[index % visual.WeaponMounts.Count];
                if (m) return m.position;
            }
            return transform.position + transform.forward * 4f - transform.up * 0.6f;
        }

        void Beam(int index, bool on, Vector3 from = default, Vector3 dir = default, WeaponDef def = null, float dt = 0f)
        {
            beams.TryGetValue(index, out var line);
            if (!on)
            {
                if (line) line.enabled = false;
                return;
            }
            if (!line)
            {
                line = new GameObject("Beam" + index).AddComponent<LineRenderer>();
                line.transform.SetParent(transform, false);
                line.positionCount = 2;
                line.useWorldSpace = true;
                line.startWidth = 0.5f;
                line.endWidth = 0.25f;
                line.sharedMaterial = PadBuilder.Emissive(def.color, 3f);
                beams[index] = line;
            }
            var end = from + dir * def.range;
            if (RaycastIgnoringSelf(from, dir, def.range, out var hit))
            {
                end = hit.point;
                var target = hit.collider.GetComponentInParent<ShipHealth>();
                if (target) target.TakeDamage(def.damage * DamageScale * dt, health);
            }
            line.enabled = true;
            line.SetPosition(0, from);
            line.SetPosition(1, end);
        }

        bool RaycastIgnoringSelf(Vector3 from, Vector3 dir, float range, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(from, dir, hits, range, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < bestDist) { bestDist = hits[i].distance; best = hits[i]; }
            }
            return bestDist < float.MaxValue;
        }

        void OnDisable()
        {
            foreach (var b in beams.Values) if (b) b.enabled = false;
        }
    }
}
