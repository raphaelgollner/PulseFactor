using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Escudo e casco de uma nave (jogador, NPC ou pirata). Faccao: "player", "pirate" ou id da corporacao.
    public class ShipHealth : MonoBehaviour
    {
        public const string PlayerFaction = "player";
        public const string PirateFaction = "pirate";
        // Faccoes que dominam os covis (guardas das estacoes piratas): neutras, so revidam quem ataca.
        public static readonly System.Collections.Generic.HashSet<string> DenFactions = new() { "rogues", "marauders", "technokraken" };
        public static bool IsDenFaction(string f) => !string.IsNullOrEmpty(f) && DenFactions.Contains(f);

        public static readonly List<ShipHealth> All = new();

        public string Faction;
        public Durability State { get; private set; } = new(100, 100, 12, 4);
        public bool Invulnerable;              // docado / em dobra

        public bool Alive => State != null && !State.Dead;
        public bool IsPlayer => Faction == PlayerFaction;

        // (dano no total, quem atirou)
        public event Action<float, ShipHealth> Damaged;
        public event Action<ShipHealth> Destroyed;

        public ShipHealth LastAttacker { get; private set; }

        // Acerto do jogador em outra nave (alvo, dano, era escudo, destruiu): som e marcador de acerto na mira.
        public static event Action<ShipHealth, float, bool, bool> PlayerHit;

        // Ajuste de dificuldade dos NPCs (piratas, 2026-11-28): multiplica escudo, casco e regeneracao e enche tudo.
        public void Scale(float shield, float hull, float regen, float delay = 1f)
        {
            State.Configure(State.MaxShield * shield, State.MaxHull * hull, State.ShieldRegen * regen, State.RegenDelay * delay);
            State.RestoreAll();
        }

        public void Setup(ShipClassDef def)
        {
            float shield = def ? def.shieldCapacity : 100f;
            float hull = (def && def.startingHull ? def.startingHull.baseHp : 100f) * (def ? def.hullMultiplier : 1f);
            State.Configure(shield, hull, def ? def.shieldRegen : 12f, def ? def.shieldRegenDelay : 4f);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update() => State.Tick(Time.deltaTime);

        public void TakeDamage(float amount, ShipHealth attacker) => TakeDamage(amount, attacker, null);

        public void TakeDamage(float amount, ShipHealth attacker, DamageType? type)
        {
            if (!Alive || Invulnerable || amount <= 0f) return;
            if (attacker && attacker != this) LastAttacker = attacker;
            bool shielded = State.Shield > 0f;
            if (type.HasValue) State.Apply(amount, type.Value); else State.Apply(amount);
            // Impacto em outras naves (o do jogador toca no ShipAudio); raio continuo da dano miudo por quadro e fica sem som.
            if (!IsPlayer && amount >= 2f) Sfx.PlayAt(shielded ? "hit_shield" : "hit_hull", transform.position, 0.55f, UnityEngine.Random.Range(0.92f, 1.08f));
            Damaged?.Invoke(amount, attacker);
            if (attacker && attacker.IsPlayer && !IsPlayer && amount >= 1f) PlayerHit?.Invoke(this, amount, shielded, State.Dead);
            if (State.Dead) Destroyed?.Invoke(attacker);
        }

        public Vector3 Velocity => TryGetComponent<Rigidbody>(out var rb) && !rb.isKinematic ? rb.linearVelocity : Vector3.zero;
    }

    // Quem e inimigo de quem (fase 4A: piratas contra todos; patrulhas contra piratas).
    // Na fase 4B entram os procurados pela lei.
    public static class Hostility
    {
        public static bool Hostile(ShipHealth a, ShipHealth b)
        {
            if (!a || !b || a == b) return false;
            if (ShipHealth.IsDenFaction(a.Faction) || ShipHealth.IsDenFaction(b.Faction)) return false; // guardas de covil
            bool pa = a.Faction == ShipHealth.PirateFaction, pb = b.Faction == ShipHealth.PirateFaction;
            return pa != pb;
        }
    }
}
