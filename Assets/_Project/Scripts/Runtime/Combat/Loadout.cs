using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Armas (overhaul de 2026-11-27): Laser de Plasma (PulseLaser), Metralhadora (Autocannon) e o laser de
    // mineracao, cada um em MK-I, MK-II e MK-III e nos tamanhos P e M (mineracao so P). BeamLaser e Gatling sairam
    // do jogo e so existem para ler saves antigos (viram Laser de Plasma e Metralhadora).
    public enum WeaponKind { None, MiningLaser, PulseLaser, BeamLaser, Autocannon, Gatling }

    // Grupo 1 = botao esquerdo, Grupo 2 = botao direito.
    public enum FireGroup { Primary, Secondary, Tertiary } // Tertiary: tecla G (2026-11-28)

    [Serializable]
    public class WeaponSlot
    {
        public WeaponKind kind;
        public FireGroup group;
        public int ammo;                       // armas balisticas
        public int tier;                       // 0 = MK-I, 1 = MK-II, 2 = MK-III
        public DockSize size;                  // tamanho da arma instalada (P ou M)
        [NonSerialized] public float cooldown; // cadencia (nao vai para o save)
        [NonSerialized] public int barrel;     // cano da vez (armas de cano duplo alternam)

        public bool Empty => kind == WeaponKind.None;
    }

    [Serializable]
    public class WeaponLoadout
    {
        public WeaponSlot[] slots;
        [NonSerialized] public DockSize[] sizes; // tamanho de cada encaixe da nave (P aceita P; M aceita P e M)

        public WeaponLoadout(int slotCount, DockSize[] slotSizes = null)
        {
            slots = new WeaponSlot[slotCount];
            for (int i = 0; i < slotCount; i++) slots[i] = new WeaponSlot();
            sizes = new DockSize[slotCount];
            for (int i = 0; i < slotCount; i++) sizes[i] = slotSizes != null && i < slotSizes.Length ? slotSizes[i] : DockSize.P;
        }

        public DockSize SlotSize(int index) => sizes != null && index >= 0 && index < sizes.Length ? sizes[index] : DockSize.P;

        public bool Fits(int index, DockSize weaponSize) => WeaponRules.Fits(SlotSize(index), weaponSize);

        public int IndexOf(WeaponKind kind) => Array.FindIndex(slots, s => s.kind == kind);

        public bool HasAnyInGroup(FireGroup group) =>
            Array.Exists(slots, s => s.kind != WeaponKind.None && s.group == group);

        public bool HasInGroup(WeaponKind kind, FireGroup group) =>
            Array.Exists(slots, s => s.kind == kind && s.group == group);

        // Grupo padrao do encaixe (decisao do autor, 2026-11-27): encaixe 1 no botao esquerdo, encaixe 2 no direito,
        // encaixe 3 no G (2026-11-28) e o resto no esquerdo. O jogador muda no painel da nave.
        public static FireGroup DefaultGroup(int index) => index switch { 1 => FireGroup.Secondary, 2 => FireGroup.Tertiary, _ => FireGroup.Primary };

        // Loadout salvo numa nave com outro numero de encaixes: copia o que cabe; arma antiga vira a nova.
        public static WeaponLoadout From(IList<WeaponSlot> saved, int slotCount, DockSize[] slotSizes = null)
        {
            var l = new WeaponLoadout(slotCount, slotSizes);
            if (saved == null) return l;
            for (int i = 0; i < slotCount && i < saved.Count; i++)
            {
                var s = saved[i];
                if (s == null) continue;
                var kind = WeaponRules.Migrate(s.kind);
                var size = kind == WeaponKind.MiningLaser ? DockSize.P : s.size == DockSize.G ? DockSize.M : s.size;
                if (!l.Fits(i, size)) size = DockSize.P;
                // Save de antes do G: o terceiro encaixe no esquerdo (o padrao antigo) passa para o G.
                var group = i == 2 && s.group == FireGroup.Primary && saved.Count > 1 && saved[1] != null && saved[1].group == FireGroup.Secondary
                    ? FireGroup.Tertiary : s.group;
                l.slots[i] = new WeaponSlot { kind = kind, group = group, ammo = s.ammo, tier = Mathf.Clamp(s.tier, 0, 2), size = size };
            }
            return l;
        }

        public List<WeaponSlot> ToList()
        {
            var list = new List<WeaponSlot>();
            foreach (var s in slots) list.Add(new WeaponSlot { kind = s.kind, group = s.group, ammo = s.ammo, tier = s.tier, size = s.size });
            return list;
        }

        // Nave nova do jogador: Laser de Plasma P MK-I no encaixe 1, o resto vazio (o laser de mineracao e comprado).
        public static WeaponLoadout PlayerDefault(int slotCount, DockSize[] slotSizes = null)
        {
            var l = new WeaponLoadout(slotCount, slotSizes);
            for (int i = 0; i < slotCount; i++) l.slots[i].group = DefaultGroup(i);
            if (slotCount > 0) l.slots[0].kind = WeaponKind.PulseLaser;
            return l;
        }

        // NPC armado: alterna entre as armas dadas, todas no primario, municao cheia.
        public static WeaponLoadout Npc(int slotCount, params WeaponKind[] kinds)
        {
            var l = new WeaponLoadout(slotCount);
            for (int i = 0; i < slotCount && kinds.Length > 0; i++)
            {
                var kind = WeaponRules.Migrate(kinds[i % kinds.Length]);
                var def = WeaponCatalog.Get(kind);
                l.slots[i] = new WeaponSlot { kind = kind, group = FireGroup.Primary, ammo = def ? def.ammoCapacity : 0 };
            }
            return l;
        }

        // NPC com as armas novas: uma familia por encaixe, do tamanho do encaixe, MK-I ou MK-II (MK-III raro).
        public static WeaponLoadout NpcTiered(DockSize[] sizes, System.Random rng, params WeaponKind[] kinds)
        {
            var l = new WeaponLoadout(sizes.Length, sizes);
            for (int i = 0; i < sizes.Length && kinds.Length > 0; i++)
            {
                var kind = WeaponRules.Migrate(kinds[rng.Next(kinds.Length)]);
                double roll = rng.NextDouble();
                int tier = roll < 0.6 ? 0 : roll < 0.92 ? 1 : 2;
                var size = sizes[i] == DockSize.P ? DockSize.P : DockSize.M;
                var def = WeaponCatalog.Get(kind, size, tier);
                l.slots[i] = new WeaponSlot { kind = kind, size = size, tier = tier, group = FireGroup.Primary, ammo = def ? def.ammoCapacity : 0 };
            }
            return l;
        }

        public void RefillAmmo()
        {
            foreach (var s in slots)
            {
                var def = WeaponCatalog.Get(s);
                s.ammo = def ? def.ammoCapacity : 0;
            }
        }
    }

    // Regras puras do overhaul: tamanhos, tiers e o bonus de cada um.
    public static class WeaponRules
    {
        public const int Tiers = 3;

        // Encaixe P so aceita arma P; encaixe M (e G) aceita P e M.
        public static bool Fits(DockSize slot, DockSize weapon) => weapon == DockSize.P || slot != DockSize.P && weapon == DockSize.M;

        // +5% por tier e +5% no tamanho M, somados (decisao do autor, 2026-11-27): P MK-I = base, M MK-III = +15%.
        public static float Bonus(DockSize size, int tier) => 1f + 0.05f * Mathf.Clamp(tier, 0, Tiers - 1) + (size == DockSize.M ? 0.05f : 0f);

        public static string Roman(int tier) => tier switch { 1 => "II", 2 => "III", _ => "I" };

        public static WeaponKind Migrate(WeaponKind kind) => kind switch
        {
            WeaponKind.BeamLaser => WeaponKind.PulseLaser,
            WeaponKind.Gatling => WeaponKind.Autocannon,
            _ => kind,
        };

        // Familias a venda (o Canhao de Ions ficou para depois).
        public static readonly WeaponKind[] ForSale = { WeaponKind.MiningLaser, WeaponKind.PulseLaser, WeaponKind.Autocannon };

        // Tamanhos que a familia tem: mineracao so P.
        public static DockSize[] SizesOf(WeaponKind kind) => kind == WeaponKind.MiningLaser ? new[] { DockSize.P } : new[] { DockSize.P, DockSize.M };

        // Nome do prefab na pasta Hardpoints: Laser_Plasma_MKII_P, Metralhadora_MKI_M, Mining_Laser.
        public static string ModelName(WeaponKind kind, DockSize size, int tier) => kind switch
        {
            WeaponKind.MiningLaser => "Mining_Laser",
            WeaponKind.PulseLaser => $"Laser_Plasma_MK{Roman(tier)}_{size}",
            WeaponKind.Autocannon => $"Metralhadora_MK{Roman(tier)}_{size}",
            _ => null,
        };

        public const string IndicatorName = "Hardpoint_Indicator";
    }

    // Laser de mineracao: nao e arma de combate (sem WeaponDef). Dois lasers juntos somam a velocidade.
    public static class MiningSpec
    {
        public const float BaseRate = 2f;      // unidades por segundo no MK-I
        public const float Range = 800f;
        public const int BasePrice = 800;

        public static float Rate(int tier) => BaseRate * WeaponRules.Bonus(DockSize.P, tier);
        public static int Price(int tier) => Mathf.RoundToInt(BasePrice * WeaponRules.Bonus(DockSize.P, tier));
    }

    // Definicoes das armas carregadas pelo GameBootstrap (WeaponDef assets) e os modelos da pasta Hardpoints.
    public static class WeaponCatalog
    {
        static readonly Dictionary<WeaponKind, WeaponDef> defs = new();
        static readonly Dictionary<(WeaponKind, DockSize, int), WeaponDef> variants = new();
        static readonly Dictionary<string, GameObject> models = new();

        public static IEnumerable<WeaponDef> All => defs.Values;

        public static void Register(IEnumerable<WeaponDef> list)
        {
            defs.Clear();
            foreach (var v in variants.Values)
                if (v) { if (Application.isPlaying) UnityEngine.Object.Destroy(v); else UnityEngine.Object.DestroyImmediate(v); }
            variants.Clear();
            if (list == null) return;
            foreach (var d in list)
                if (d && d.kind != WeaponKind.BeamLaser && d.kind != WeaponKind.Gatling) defs[d.kind] = d;
        }

        public static void RegisterModels(IEnumerable<GameObject> list)
        {
            models.Clear();
            if (list == null) return;
            foreach (var m in list) if (m) models[m.name] = m;
        }

        public static GameObject Model(string name) => name != null && models.TryGetValue(name, out var m) ? m : null;
        public static GameObject Model(WeaponKind kind, DockSize size, int tier) => Model(WeaponRules.ModelName(kind, size, tier));
        public static GameObject Indicator => Model(WeaponRules.IndicatorName);

        // Base (P MK-I).
        public static WeaponDef Get(WeaponKind kind) => defs.TryGetValue(WeaponRules.Migrate(kind), out var d) ? d : null;

        public static WeaponDef Get(WeaponSlot slot) => slot == null ? null : Get(slot.kind, slot.size, slot.tier);

        // Variante com o bonus do tamanho e do tier (copia em memoria, uma por combinacao).
        public static WeaponDef Get(WeaponKind kind, DockSize size, int tier)
        {
            kind = WeaponRules.Migrate(kind);
            var b = Get(kind);
            if (!b) return null;
            size = size == DockSize.G ? DockSize.M : size;
            tier = Mathf.Clamp(tier, 0, WeaponRules.Tiers - 1);
            var key = (kind, size, tier);
            if (variants.TryGetValue(key, out var v) && v) return v;
            v = UnityEngine.Object.Instantiate(b);
            v.name = b.name + $"_{size}_MK{WeaponRules.Roman(tier)}";
            float k = WeaponRules.Bonus(size, tier);
            v.damage = b.damage * k;
            v.fireRate = b.fireRate * k;
            v.range = b.range * k;
            v.projectileSpeed = b.projectileSpeed * k;
            v.energyPerShot = b.energyPerShot * k;
            v.price = Mathf.RoundToInt(b.price * k);
            var model = Model(kind, size, tier);
            if (model) v.visualPrefab = model;
            variants[key] = v;
            return v;
        }

        // Preco de uma arma (mineracao inclusa).
        public static int Price(WeaponKind kind, DockSize size, int tier) => kind == WeaponKind.MiningLaser
            ? MiningSpec.Price(tier) : Get(kind, size, tier) is { } d ? d.price : 0;

        // "Laser de Plasma P MK-II".
        public static string Name(WeaponKind kind, DockSize size, int tier)
        {
            if (kind == WeaponKind.None) return Loc.T("shipyard.slot_empty");
            string family = kind == WeaponKind.MiningLaser ? Loc.T("panel.weapon_mining") : Get(kind) is { } d ? Loc.T("weapon." + d.id) : kind.ToString();
            return $"{family} {size} MK-{WeaponRules.Roman(tier)}";
        }

        public static string Name(WeaponSlot s) => s == null ? "" : Name(s.kind, s.size, s.tier);
    }
}
