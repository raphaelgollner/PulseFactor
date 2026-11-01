using UnityEngine;

namespace PulseFactor
{
    // Escudo e casco (regra pura). O escudo absorve primeiro e regenera depois de alguns segundos sem dano;
    // o casco so volta com reparo na estacao.
    public class Durability
    {
        public float MaxShield { get; private set; }
        public float MaxHull { get; private set; }
        public float Shield { get; private set; }
        public float Hull { get; private set; }
        public float ShieldRegen { get; private set; }   // por segundo
        public float RegenDelay { get; private set; }    // segundos sem dano antes de regenerar

        float sinceHit;

        public Durability(float maxShield, float maxHull, float shieldRegen, float regenDelay)
        {
            MaxHull = 1f;
            Hull = 1f;
            Configure(maxShield, maxHull, shieldRegen, regenDelay);
            Shield = MaxShield;
            Hull = MaxHull;
            sinceHit = regenDelay;
        }

        public bool Dead => Hull <= 0f;
        public float ShieldFraction => MaxShield > 0 ? Shield / MaxShield : 0f;
        public float HullFraction => MaxHull > 0 ? Hull / MaxHull : 0f;

        // Troca de nave/modulo: novos maximos, mantendo a proporcao do casco atual.
        public void Configure(float maxShield, float maxHull, float shieldRegen, float regenDelay)
        {
            float hullRatio = MaxHull > 0 ? Hull / MaxHull : 1f;
            MaxShield = Mathf.Max(0, maxShield);
            MaxHull = Mathf.Max(1, maxHull);
            ShieldRegen = shieldRegen;
            RegenDelay = regenDelay;
            Shield = Mathf.Min(Shield, MaxShield);
            Hull = Mathf.Clamp(MaxHull * hullRatio, 0, MaxHull);
        }

        // Retorna o dano que chegou ao casco.
        public float Apply(float amount)
        {
            if (amount <= 0 || Dead) return 0f;
            sinceHit = 0f;
            float absorbed = Mathf.Min(Shield, amount);
            Shield -= absorbed;
            float toHull = amount - absorbed;
            Hull = Mathf.Max(0, Hull - toHull);
            return toHull;
        }

        public void Tick(float dt)
        {
            if (dt <= 0 || Dead) return;
            float before = sinceHit;
            sinceHit += dt;
            float regenTime = sinceHit - Mathf.Max(before, RegenDelay);
            if (regenTime > 0) Shield = Mathf.Min(MaxShield, Shield + ShieldRegen * regenTime);
        }

        public void SetHull(float hull) => Hull = Mathf.Clamp(hull, 0, MaxHull);
        public void RepairHull() => Hull = MaxHull;
        public void RestoreAll() { Hull = MaxHull; Shield = MaxShield; sinceHit = RegenDelay; }
    }

    // Carga das armas de energia (anel laranja): gasta ao atirar, recarrega depois de um pequeno atraso.
    public class EnergyPool
    {
        public float Capacity { get; private set; }
        public float Recharge { get; private set; }
        public float Delay { get; private set; }
        public float Energy { get; private set; }

        float sinceUse;

        public EnergyPool(float capacity, float recharge, float delay)
        {
            Configure(capacity, recharge, delay);
            Energy = Capacity;
            sinceUse = delay;
        }

        public float Fraction => Capacity > 0 ? Energy / Capacity : 0f;

        public void Configure(float capacity, float recharge, float delay)
        {
            Capacity = Mathf.Max(1, capacity);
            Recharge = recharge;
            Delay = delay;
            Energy = Mathf.Min(Energy, Capacity);
        }

        public bool TryUse(float amount)
        {
            if (amount > Energy + 1e-4f) return false;
            Energy = Mathf.Max(0, Energy - amount);
            sinceUse = 0f;
            return true;
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            float before = sinceUse;
            sinceUse += dt;
            float t = sinceUse - Mathf.Max(before, Delay);
            if (t > 0) Energy = Mathf.Min(Capacity, Energy + Recharge * t);
        }

        public void Fill() => Energy = Capacity;
    }
}
