using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Regras puras de disparo.
    public static class WeaponLogic
    {
        // Avanca a cadencia e dispara se houver carga/municao. Retorna quantos tiros saem neste passo (0 ou 1).
        public static int Fire(WeaponDef def, WeaponSlot slot, EnergyPool pool, float dt, bool infiniteAmmo = false)
        {
            if (def == null || slot == null) return 0;
            slot.cooldown -= dt;
            if (slot.cooldown > 0f) return 0;
            if (def.UsesAmmo && !infiniteAmmo && slot.ammo <= 0) { slot.cooldown = 0f; return 0; }
            if (def.UsesEnergy && (pool == null || !pool.TryUse(def.energyPerShot))) { slot.cooldown = 0f; return 0; }
            if (def.UsesAmmo && !infiniteAmmo) slot.ammo--;
            slot.cooldown = def.fireRate > 0 ? 1f / def.fireRate : 0.2f;
            return 1;
        }

        // Raio continuo: gasta energia por segundo; false = sem carga (o raio apaga).
        public static bool Beam(WeaponDef def, EnergyPool pool, float dt) =>
            def != null && (!def.UsesEnergy || (pool != null && pool.TryUse(def.energyPerShot * dt)));

        // Gatilho solto: a cadencia continua correndo ate zerar.
        public static void Idle(WeaponSlot slot, float dt)
        {
            if (slot != null && slot.cooldown > 0f) slot.cooldown = Mathf.Max(0f, slot.cooldown - dt);
        }
    }

    public static class Ballistics
    {
        // Ponto para onde mirar para acertar um alvo em movimento com um projetil de velocidade constante
        // (que herda a velocidade de quem atira).
        public static bool Lead(Vector3 shooter, Vector3 shooterVel, Vector3 target, Vector3 targetVel, float speed,
            out Vector3 aimPoint, out float time)
        {
            var d = target - shooter;
            var v = targetVel - shooterVel;
            float a = Vector3.Dot(v, v) - speed * speed;
            float b = 2f * Vector3.Dot(d, v);
            float c = Vector3.Dot(d, d);
            time = -1f;
            if (Mathf.Abs(a) < 1e-4f)
            {
                if (Mathf.Abs(b) > 1e-4f) time = -c / b;
            }
            else
            {
                float disc = b * b - 4f * a * c;
                if (disc >= 0f)
                {
                    float s = Mathf.Sqrt(disc);
                    float t1 = (-b - s) / (2f * a), t2 = (-b + s) / (2f * a);
                    float lo = Mathf.Min(t1, t2), hi = Mathf.Max(t1, t2);
                    time = lo > 0 ? lo : hi;
                }
            }
            if (time <= 0f) { aimPoint = target; return false; }
            aimPoint = target + v * time;
            return true;
        }
    }

    // Seguro estilo Elite: ~10% do valor da nave; sem dinheiro, volta na nave inicial.
    public static class Insurance
    {
        public enum Outcome { Paid, StarterShip }
        public const float Rate = 0.1f;

        public static int Cost(int shipValue) => Mathf.RoundToInt(shipValue * Rate);
        public static Outcome Decide(long credits, int cost) => credits >= cost ? Outcome.Paid : Outcome.StarterShip;
    }

    public struct LootItem
    {
        public string resourceId;
        public int count;
    }

    public static class LootTable
    {
        static readonly string[] Extras = { "iron", "copper", "titanium", "cobalt", "rations", "solid_fuel", "energy_cells", "ship_parts", "processors" };

        static readonly string[] Goods = { "rations", "energy_cells", "ship_parts", "processors", "solid_fuel" };

        // Nave de carga destruida: 20% da capacidade, em ate 3 produtos comerciais.
        public static List<LootItem> Cargo(System.Random rng, int capacity)
        {
            int total = System.Math.Max(1, (int)System.Math.Round(capacity * 0.2));
            int kinds = System.Math.Min(total, 1 + rng.Next(3));
            var list = new List<LootItem>();
            for (int i = 0; i < kinds; i++)
            {
                int share = i == kinds - 1 ? total : System.Math.Max(1, total / (kinds - i) + rng.Next(-1, 2));
                share = System.Math.Min(share, total - (kinds - 1 - i));
                total -= share;
                list.Add(new LootItem { resourceId = Goods[rng.Next(Goods.Length)], count = share });
            }
            return list;
        }

        // Pirata: sempre sucata, e as vezes algo de valor.
        public static List<LootItem> Pirate(System.Random rng)
        {
            var list = new List<LootItem> { new() { resourceId = "scrap", count = rng.Next(3, 9) } };
            if (rng.NextDouble() < 0.6)
                list.Add(new LootItem { resourceId = Extras[rng.Next(Extras.Length)], count = rng.Next(1, 5) });
            return list;
        }
    }
}
