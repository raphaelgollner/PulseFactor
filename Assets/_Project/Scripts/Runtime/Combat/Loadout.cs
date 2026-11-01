using System;
using System.Collections.Generic;

namespace PulseFactor
{
    public enum WeaponKind { None, MiningLaser, PulseLaser, BeamLaser, Autocannon, Gatling }
    public enum FireGroup { Primary, Secondary }

    [Serializable]
    public class WeaponSlot
    {
        public WeaponKind kind;
        public FireGroup group;
        public int ammo;                       // armas balisticas
        [NonSerialized] public float cooldown; // cadencia (nao vai para o save)
    }

    [Serializable]
    public class WeaponLoadout
    {
        public WeaponSlot[] slots;

        public WeaponLoadout(int slotCount)
        {
            slots = new WeaponSlot[slotCount];
            for (int i = 0; i < slotCount; i++) slots[i] = new WeaponSlot();
        }

        public int IndexOf(WeaponKind kind) => Array.FindIndex(slots, s => s.kind == kind);

        public bool HasAnyInGroup(FireGroup group) =>
            Array.Exists(slots, s => s.kind != WeaponKind.None && s.group == group);

        public bool HasInGroup(WeaponKind kind, FireGroup group) =>
            Array.Exists(slots, s => s.kind == kind && s.group == group);

        // Loadout salvo numa nave com outro numero de encaixes: copia o que cabe.
        public static WeaponLoadout From(IList<WeaponSlot> saved, int slotCount)
        {
            var l = new WeaponLoadout(slotCount);
            if (saved == null) return l;
            for (int i = 0; i < slotCount && i < saved.Count; i++)
                if (saved[i] != null) l.slots[i] = new WeaponSlot { kind = saved[i].kind, group = saved[i].group, ammo = saved[i].ammo };
            return l;
        }

        public List<WeaponSlot> ToList()
        {
            var list = new List<WeaponSlot>();
            foreach (var s in slots) list.Add(new WeaponSlot { kind = s.kind, group = s.group, ammo = s.ammo });
            return list;
        }

        // Nave nova do jogador: laser de mineracao no 1o encaixe; os outros com Laser de Pulso no secundario.
        public static WeaponLoadout PlayerDefault(int slotCount)
        {
            var l = new WeaponLoadout(slotCount);
            if (slotCount > 0) l.slots[0] = new WeaponSlot { kind = WeaponKind.MiningLaser, group = FireGroup.Primary };
            for (int i = 1; i < slotCount; i++) l.slots[i] = new WeaponSlot { kind = WeaponKind.PulseLaser, group = FireGroup.Secondary };
            return l;
        }

        // NPC armado: alterna entre as armas dadas, todas no primario, municao cheia.
        public static WeaponLoadout Npc(int slotCount, params WeaponKind[] kinds)
        {
            var l = new WeaponLoadout(slotCount);
            for (int i = 0; i < slotCount && kinds.Length > 0; i++)
            {
                var kind = kinds[i % kinds.Length];
                var def = WeaponCatalog.Get(kind);
                l.slots[i] = new WeaponSlot { kind = kind, group = FireGroup.Primary, ammo = def ? def.ammoCapacity : 0 };
            }
            return l;
        }

        public void RefillAmmo()
        {
            foreach (var s in slots)
            {
                var def = WeaponCatalog.Get(s.kind);
                s.ammo = def ? def.ammoCapacity : 0;
            }
        }
    }

    // Definicoes das armas carregadas pelo GameBootstrap (WeaponDef assets).
    public static class WeaponCatalog
    {
        static readonly Dictionary<WeaponKind, WeaponDef> defs = new();

        public static IEnumerable<WeaponDef> All => defs.Values;

        public static void Register(IEnumerable<WeaponDef> list)
        {
            defs.Clear();
            if (list == null) return;
            foreach (var d in list) if (d) defs[d.kind] = d;
        }

        public static WeaponDef Get(WeaponKind kind) => defs.TryGetValue(kind, out var d) ? d : null;
    }
}
