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
        public Func<bool> CanEngage = () => true; // ex.: patrulha em dobra ou pousando nao entra em combate
        public Func<ShipHealth, bool> ShouldRetaliate = _ => true; // NpcLaw: ignora raspao do jogador
        public Func<ShipHealth, bool> ExtraHostile = _ => false;    // NpcLaw: jogador que passou do limite

        public ShipHealth Target { get; private set; }
        public bool Fleeing { get; private set; }
        public bool Engaged => (Target && Target.Alive || Fleeing) && CanEngage();

        ShipController ship;
        WeaponSystem weapons;
        ShipHealth self;
        float scanTimer, errorTimer;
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
                aimError = UnityEngine.Random.insideUnitSphere * Mathf.Clamp(dist * 0.005f, 0.5f, 6f);
            }
            aim = leadPoint + aimError;
            var toAim = aim - pos;

            // Perto demais: passa de lado e volta; senao, aproxima ate a distancia preferida.
            Vector3 facing = toAim.normalized;
            if (dist < PreferredDistance * 0.4f) facing = Vector3.Cross(toTarget.normalized, transform.up).normalized;
            input.aimDirection = facing;
            input.throttle = dist > PreferredDistance ? 1f : 0.35f;
            ship.Input = input;

            float range = def ? def.range : 1200f;
            // Os tiros saem dos encaixes direto para o ponto de mira; basta estar razoavelmente de frente.
            fire = dist < range && Vector3.Angle(transform.forward, toAim) < 20f;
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
            Impact.Spawn(pos, Vector3.up, 40f, 0.9f, new Color(1f, 0.55f, 0.2f));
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
