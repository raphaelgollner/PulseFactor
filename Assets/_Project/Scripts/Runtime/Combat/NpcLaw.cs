using System;
using UnityEngine;

namespace PulseFactor
{
    // Nave de corporacao (comercial, escolta, patrulha): ignora tiros de raspao do jogador; passando de 25% da vida,
    // vira hostil, o grupo (lider e escoltas) ataca junto e cai a multa. Destruida pelo jogador: multa maior.
    [RequireComponent(typeof(ShipHealth))]
    public class NpcLaw : MonoBehaviour
    {
        // (nave, destruida?) — o GameBootstrap aplica multa e reputacao.
        public static event Action<NpcLaw, bool> Offense;

        public string Corp;
        readonly AggressionTracker tracker = new();
        ShipHealth health;
        CombatBrain brain;
        NpcPilot pilot;

        public bool HostileToPlayer => tracker.Hostile;

        void Awake()
        {
            health = GetComponent<ShipHealth>();
            health.Damaged += OnDamaged;
            health.Destroyed += OnDestroyed;
        }

        void Start()
        {
            pilot = GetComponent<NpcPilot>();
            brain = GetComponent<CombatBrain>();
            if (brain)
            {
                brain.ShouldRetaliate = by => !by || !by.IsPlayer || tracker.Hostile;
                brain.ExtraHostile = other => other.IsPlayer && tracker.Hostile;
            }
        }

        void OnDamaged(float amount, ShipHealth by)
        {
            if (!by || !by.IsPlayer) return;
            var s = health.State;
            if (!tracker.Hit(amount, Time.time, s.MaxShield + s.MaxHull)) return;
            Offense?.Invoke(this, false);
            RaiseGroup(by);
        }

        void OnDestroyed(ShipHealth killer)
        {
            if (killer && killer.IsPlayer) Offense?.Invoke(this, true);
        }

        void Update()
        {
            if (tracker.Forget(Time.time) && brain && brain.Target && brain.Target.IsPlayer) brain.Disengage();
        }

        // Atacado o grupo: lider e escoltas ficam hostis ao jogador (sem multa propria).
        void RaiseGroup(ShipHealth player)
        {
            Provoke(player);
            var leader = pilot ? (pilot.Leader ? pilot.Leader : pilot) : null;
            if (!leader) return;
            foreach (var p in FindObjectsByType<NpcPilot>(FindObjectsSortMode.None))
                if (p != pilot && (p == leader || p.Leader == leader) && p.TryGetComponent<NpcLaw>(out var law))
                    law.Provoke(player);
        }

        public void Provoke(ShipHealth player)
        {
            tracker.ForceHostile(Time.time);
            if (brain && player && player.Alive) brain.Attack(player);
        }
    }
}
