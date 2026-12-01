using System;
using UnityEngine;

namespace PulseFactor
{
    // IA de combate dos NPCs armados (piratas, patrulhas, escoltas): procura inimigos por perto, persegue,
    // mira com antecipacao e atira; quem leva tiro revida. Piratas fogem com o casco baixo.
    // Enquanto Engaged, o piloto normal (PiratePatrol / NpcPilot) nao mexe nos controles.
    [RequireComponent(typeof(ShipController), typeof(WeaponSystem), typeof(ShipHealth))]
    public class CombatBrain : MonoBehaviour
    {
        public float AggroRange = 2500f;
        public float DisengageRange = 6000f;
        public float PreferredDistance = 450f;
        public bool FleesWhenDamaged;           // piratas
        public float Inaccuracy = 1f;           // erro de mira (piratas 3x, playtest 2026-11-28)
        // Padroes de grupo (piratas, 2026-11-28): atacam perto do lider, se espalham por alguns segundos e voltam.
        public bool Patterns;
        public Transform Leader;
        public Vector3 FormationOffset;
        public Func<bool> CanEngage = () => true; // ex.: patrulha em dobra ou pousando nao entra em combate
        public Func<ShipHealth, bool> ShouldRetaliate = _ => true; // NpcLaw: ignora raspao do jogador
        public Func<ShipHealth, bool> ExtraHostile = _ => false;    // NpcLaw: jogador que passou do limite

        public ShipHealth Target { get; private set; }
        public bool Fleeing { get; private set; }
        public bool Engaged => (Target && Target.Alive || Fleeing) && CanEngage();

        ShipController ship;
        WeaponSystem weapons;
        ShipHealth self;
        float scanTimer, errorTimer, phaseTimer;
        bool scattering;
        Vector3 scatterDir;
        bool fire;
        Vector3 aim, aimError;

        void Awake()
        {
            ship = GetComponent<ShipController>();
            weapons = GetComponent<WeaponSystem>();
            self = GetComponent<ShipHealth>();
            self.Damaged += OnDamaged;
            weapons.Trigger = _ => fire;
            weapons.AimPoint = _ => aim;
        }

        // Revida contra quem atirou (mesmo que nao seja inimigo natural).
        void OnDamaged(float amount, ShipHealth by)
        {
            if (by && by != self && by.Alive && by.Faction != self.Faction && CanEngage() && ShouldRetaliate(by)) Target = by;
        }

        void Update()
        {
            scanTimer -= Time.deltaTime;
            if (scanTimer <= 0f)
            {
                scanTimer = 0.5f;
                Scan();
            }

            if (!Engaged)
            {
                fire = false;
                weapons.Armed = false;
                return;
            }
            weapons.Armed = true;

            if (!Target || !Target.Alive)
            {
                Fleeing = false;
                return;
            }

            var pos = transform.position;
            var targetPos = Target.transform.position;
            var toTarget = targetPos - pos;
            float dist = toTarget.magnitude;
            var input = ship.Input;

            if (FleesWhenDamaged && !Fleeing && self.State.HullFraction < 0.25f) Fleeing = true;
            if (Fleeing)
            {
                fire = false;
                input.aimDirection = -toTarget.normalized;
                input.throttle = 1f;
                ship.Input = input;
                if (dist > DisengageRange) { Fleeing = false; Target = null; }
                return;
            }

            // Antecipacao com a primeira arma de projetil; erro de mira que muda devagar.
            var def = weapons.PrimaryProjectileWeapon();
            float speed = def ? def.projectileSpeed : 1000f;
            if (!Ballistics.Lead(pos, ship.Velocity, targetPos, Target.Velocity, speed, out var leadPoint, out _))
                leadPoint = targetPos;
            errorTimer -= Time.deltaTime;
            if (errorTimer <= 0f)
            {
                errorTimer = 0.7f;
                aimError = UnityEngine.Random.insideUnitSphere * Mathf.Clamp(dist * 0.005f * Inaccuracy, 0.5f * Inaccuracy, 6f * Inaccuracy);
            }
            aim = leadPoint + aimError;
            var toAim = aim - pos;

            // Perto demais: passa de lado e volta; senao, aproxima ate a distancia preferida.
            Vector3 facing = toAim.normalized;
            if (dist < PreferredDistance * 0.4f) facing = Vector3.Cross(toTarget.normalized, transform.up).normalized;
            input.aimDirection = facing;
            input.throttle = dist > PreferredDistance ? 1f : 0.35f;
            if (Patterns && UpdatePattern(toTarget, dist, ref input)) { ship.Input = input; fire = false; return; }
            ship.Input = input;

            float range = def ? def.range : 1200f;
            // Os tiros saem dos encaixes direto para o ponto de mira; basta estar razoavelmente de frente.
            fire = dist < range && Vector3.Angle(transform.forward, toAim) < 20f;
        }

        // Ciclo do grupo: ataque (8 a 12 s, perto do lider) -> espalha (3 a 5 s, cada um para um lado, sem atirar)
        // -> volta. Devolve true enquanto espalha (o ataque normal fica parado).
        bool UpdatePattern(Vector3 toTarget, float dist, ref FlightInput input)
        {
            phaseTimer -= Time.deltaTime;
            if (phaseTimer <= 0f)
            {
                scattering = !scattering;
                phaseTimer = scattering ? UnityEngine.Random.Range(3f, 5f) : UnityEngine.Random.Range(8f, 12f);
                if (scattering)
                {
                    var side = Vector3.Cross(toTarget.normalized, UnityEngine.Random.onUnitSphere).normalized;
                    scatterDir = (side + transform.forward * 0.3f).normalized;
                }
            }
            if (scattering)
            {
                input.aimDirection = scatterDir;
                input.throttle = 1f;
                return true;
            }
            // Atacando: ala longe do lider puxa de volta para a formacao (sem deixar de mirar).
            if (Leader && Leader != transform)
            {
                var spot = Leader.TransformPoint(FormationOffset);
                var toSpot = spot - transform.position;
                if (toSpot.magnitude > 180f)
                {
                    input.aimDirection = Vector3.Slerp(input.aimDirection, toSpot.normalized, 0.5f).normalized;
                    input.throttle = 1f;
                }
            }
            return false;
        }

        public void Attack(ShipHealth target)
        {
            if (target && target != self && target.Alive && CanEngage()) Target = target;
        }

        public void Disengage()
        {
            Target = null;
            Fleeing = false;
        }

        void Scan()
        {
            if (Target && (!Target.Alive || Vector3.Distance(Target.transform.position, transform.position) > DisengageRange))
                Target = null;
            if (Target || !CanEngage()) return;
            float best = AggroRange;
            foreach (var other in ShipHealth.All)
            {
                if (!other.Alive || other.Invulnerable || !(Hostility.Hostile(self, other) || ExtraHostile(other))) continue;
                float d = Vector3.Distance(other.transform.position, transform.position);
                if (d < best) { best = d; Target = other; }
            }
        }
    }

    // Morte de NPC: explosao, saque (piratas) e aviso quando foi o jogador.
    [RequireComponent(typeof(ShipHealth))]
    public class NpcDeath : MonoBehaviour
    {
        public int LootSeed;

        // (nave, quem destruiu) — contratos de caca e permissao de abate.
        public static event System.Action<NpcDeath, ShipHealth> Died;

        void Awake() => GetComponent<ShipHealth>().Destroyed += OnDestroyed;

        void OnDestroyed(ShipHealth killer)
        {
            Died?.Invoke(this, killer);
            var health = GetComponent<ShipHealth>();
            var pos = transform.position;
            ShipExplosion.Spawn(gameObject, health.Velocity, new Color(1f, 0.55f, 0.2f)); // em camadas (pacote visual 6)
            Sfx.PlayAt("explosion", pos, 1f, UnityEngine.Random.Range(0.9f, 1.1f), 6000f);
            if (health.Faction == ShipHealth.PirateFaction)
            {
                LootCrate.Spawn(pos, LootTable.Pirate(new System.Random(LootSeed)));
                if (killer && killer.IsPlayer) GameMessages.Post("msg.pirate_down");
            }
            else if (TryGetComponent<NpcShip>(out var npc) && npc.Role == "npc_trader")
            {
                // Nave de carga: solta 20% da capacidade em produtos comerciais (fase 5).
                var ship = GetComponent<ShipController>();
                int capacity = ship && ship.ClassDef ? ship.ClassDef.cargoCapacity : 50;
                LootCrate.Spawn(pos, LootTable.Cargo(new System.Random(LootSeed + npc.Id.GetHashCode()), capacity));
                if (killer && killer.IsPlayer) GameMessages.Post("msg.ship_down");
            }
            else if (killer && killer.IsPlayer) GameMessages.Post("msg.ship_down");
            Destroy(gameObject);
        }
    }
}
