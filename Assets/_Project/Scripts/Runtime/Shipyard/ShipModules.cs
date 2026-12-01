using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    public enum ModuleKind { Generator, Shield, Hull, Engine, Cargo, Scanner }
    public enum SkillId { None, ShieldRecharge, WeaponOvercharge, EngineOvercharge }

    // Modulos em 3 tiers e skills (GDD 18.3, ALPHA 2). Comprados e instalados so em estaleiros; ficam na nave (cada
    // nave da frota guarda os seus). Tier 0 = o de fabrica. Numeros sao [decisoes do Claude] para o autor ajustar
    // jogando:
    //   Gerador  : carga e recarga do anel de energia +15 / +30 / +50 %
    //   Escudo   : capacidade +15 / +30 / +50 %, regeneracao +10 / +20 / +35 %
    //   Casco    : casco +15 / +30 / +50 %
    //   Motor    : velocidade maxima +5 / +10 / +15 %, aceleracao e propulsor (boost) +10 / +20 / +30 %
    //   Carga    : porao +15 / +30 / +50 %
    //   Scanner  : alcance +25 / +50 / +100 %
    // Precos por tier (nave P): 2.500 / 7.000 / 18.000 cr, x2,5 na M e x6 na G. Trocar de tier devolve 50% do que
    // foi pago no tier anterior (reembolso parcial de peca trocada, do backlog).
    // Skills (1 a 3 encaixes, conforme a classe; teclas 1/2/3): 6.000 cr cada, uma vez por nave.
    //   Recarga de Escudo   : +60% do escudo na hora; recarga 60 s.
    //   Sobrecarga de Armas : 8 s com dano +50% e energia recarregando 2x; recarga 45 s.
    //   Sobrecarga de Motor : 6 s com velocidade maxima 2x (boost 200%); recarga 40 s.
    public static class ShipModules
    {
        public const int MaxTier = 3;
        public static readonly ModuleKind[] Kinds = (ModuleKind[])Enum.GetValues(typeof(ModuleKind));
        public static readonly SkillId[] Skills = { SkillId.ShieldRecharge, SkillId.WeaponOvercharge, SkillId.EngineOvercharge };

        static readonly int[] TierPrice = { 0, 2500, 7000, 18000 };
        public const int SkillPrice = 6000;
        public const float RefundShare = 0.5f;

        public static float SizeFactor(DockSize size) => size switch { DockSize.M => 2.5f, DockSize.G => 6f, _ => 1f };

        public static int Price(int tier, DockSize size) => Mathf.RoundToInt(TierPrice[Mathf.Clamp(tier, 0, MaxTier)] * SizeFactor(size));
        public static int Refund(int tier, DockSize size) => Mathf.RoundToInt(Price(tier, size) * RefundShare);
        public static int SkillCost(DockSize size) => Mathf.RoundToInt(SkillPrice * Mathf.Sqrt(SizeFactor(size)));

        // Bonus principal do tier (fracao: 0,3 = +30%).
        public static float Bonus(ModuleKind kind, int tier)
        {
            tier = Mathf.Clamp(tier, 0, MaxTier);
            return kind switch
            {
                ModuleKind.Engine => new[] { 0f, 0.05f, 0.10f, 0.15f }[tier],
                ModuleKind.Scanner => new[] { 0f, 0.25f, 0.50f, 1.00f }[tier],
                _ => new[] { 0f, 0.15f, 0.30f, 0.50f }[tier],
            };
        }

        static float Secondary(ModuleKind kind, int tier) => kind switch
        {
            ModuleKind.Shield => new[] { 0f, 0.10f, 0.20f, 0.35f }[Mathf.Clamp(tier, 0, MaxTier)],
            ModuleKind.Engine => new[] { 0f, 0.10f, 0.20f, 0.30f }[Mathf.Clamp(tier, 0, MaxTier)],
            _ => Bonus(kind, tier),
        };

        // ---------- Registro da nave ----------

        public static int Tier(ShipRecord r, ModuleKind kind)
        {
            int i = (int)kind;
            return r != null && r.modules != null && i < r.modules.Count ? Mathf.Clamp(r.modules[i], 0, MaxTier) : 0;
        }

        public static void SetTier(ShipRecord r, ModuleKind kind, int tier)
        {
            r.modules ??= new List<int>();
            while (r.modules.Count < Kinds.Length) r.modules.Add(0);
            r.modules[(int)kind] = Mathf.Clamp(tier, 0, MaxTier);
        }

        public static bool HasSkill(ShipRecord r, SkillId s) => r?.skills != null && r.skills.Contains(s.ToString());

        // Skills ligadas, na ordem das teclas 1/2/3 (no maximo o numero de encaixes da classe).
        public static List<SkillId> Equipped(ShipRecord r, ShipClassDef def)
        {
            var list = new List<SkillId>();
            if (r?.skills == null) return list;
            int slots = def ? Mathf.Clamp(def.skillSlots, 1, 3) : 1;
            foreach (var id in r.skills)
                if (list.Count < slots && Enum.TryParse(id, out SkillId s) && s != SkillId.None) list.Add(s);
            return list;
        }

        // ---------- Atributos efetivos ----------

        static readonly Dictionary<(ShipClassDef, string), ShipClassDef> cache = new();

        // Copia da classe com os modulos aplicados (a mesma copia para a mesma combinacao). Sem modulo: a original.
        public static ShipClassDef Effective(ShipClassDef def, ShipRecord r)
        {
            if (!def) return def;
            bool any = false;
            foreach (var k in Kinds) if (Tier(r, k) > 0) any = true;
            if (!any) return def;
            string key = string.Join(",", r.modules);
            if (cache.TryGetValue((def, key), out var done) && done) return done;

            var e = UnityEngine.Object.Instantiate(def);
            e.name = def.name + "+" + key;
            float G(ModuleKind k) => 1f + Bonus(k, Tier(r, k));
            float S(ModuleKind k) => 1f + Secondary(k, Tier(r, k));
            e.energyCapacity = def.energyCapacity * G(ModuleKind.Generator);
            e.energyRecharge = def.energyRecharge * S(ModuleKind.Generator);
            e.shieldCapacity = def.shieldCapacity * G(ModuleKind.Shield);
            e.shieldRegen = def.shieldRegen * S(ModuleKind.Shield);
            e.hullMultiplier = G(ModuleKind.Hull);
            e.maxSpeed = def.maxSpeed * G(ModuleKind.Engine);
            e.acceleration = def.acceleration * S(ModuleKind.Engine);
            e.boostCapacity = def.boostCapacity * S(ModuleKind.Engine);
            e.cargoCapacity = Mathf.RoundToInt(def.cargoCapacity * G(ModuleKind.Cargo));
            e.scannerRange = def.scannerRange * G(ModuleKind.Scanner);
            e.baseClass = def;
            cache[(def, key)] = e;
            return e;
        }

        // Capacidade do porao com um tier de carga (para conferir se a carga cabe antes de trocar).
        public static int CargoWith(ShipClassDef def, int cargoTier) => Mathf.RoundToInt(def.cargoCapacity * (1f + Bonus(ModuleKind.Cargo, cargoTier)));

        // ---------- Skills ----------

        public static float Cooldown(SkillId s) => s switch { SkillId.ShieldRecharge => 60f, SkillId.WeaponOvercharge => 45f, SkillId.EngineOvercharge => 40f, _ => 0f };
        public static float Duration(SkillId s) => s switch { SkillId.WeaponOvercharge => 8f, SkillId.EngineOvercharge => 6f, _ => 0f };
    }
}
