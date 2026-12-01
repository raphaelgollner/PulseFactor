using NUnit.Framework;
using UnityEngine;

namespace PulseFactor.Tests
{
    // Overhaul de armas (2026-11-27): tamanhos, tiers somados, saves antigos e o loadout inicial.
    public class WeaponOverhaulTests
    {
        static WeaponDef Base(WeaponKind kind, float damage, float rate, float energy, int price)
        {
            var w = ScriptableObject.CreateInstance<WeaponDef>();
            w.id = kind == WeaponKind.PulseLaser ? "pulse_laser" : "autocannon";
            w.kind = kind; w.damage = damage; w.fireRate = rate; w.energyPerShot = energy; w.price = price;
            w.range = 1500f; w.projectileSpeed = 1100f;
            return w;
        }

        [TearDown] public void Clear() => WeaponCatalog.Register(null);

        [Test]
        public void Tier_and_size_bonuses_add_up()
        {
            Assert.That(WeaponRules.Bonus(DockSize.P, 0), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(WeaponRules.Bonus(DockSize.P, 2), Is.EqualTo(1.10f).Within(1e-5f));
            Assert.That(WeaponRules.Bonus(DockSize.M, 0), Is.EqualTo(1.05f).Within(1e-5f));
            Assert.That(WeaponRules.Bonus(DockSize.M, 2), Is.EqualTo(1.15f).Within(1e-5f), "somado, nao composto");
        }

        [Test]
        public void Variant_scales_damage_rate_range_energy_and_price()
        {
            WeaponCatalog.Register(new[] { Base(WeaponKind.PulseLaser, 9f, 4f, 3f, 1500) });
            var d = WeaponCatalog.Get(WeaponKind.PulseLaser, DockSize.M, 2);
            Assert.That(d.damage, Is.EqualTo(10.35f).Within(1e-3f));
            Assert.That(d.fireRate, Is.EqualTo(4.6f).Within(1e-3f));
            Assert.That(d.range, Is.EqualTo(1725f).Within(1e-2f));
            Assert.That(d.projectileSpeed, Is.EqualTo(1265f).Within(1e-2f));
            Assert.That(d.energyPerShot, Is.EqualTo(3.45f).Within(1e-3f));
            Assert.That(d.price, Is.EqualTo(1725));
            Assert.That(WeaponCatalog.Get(WeaponKind.PulseLaser, DockSize.P, 0).damage, Is.EqualTo(9f), "P MK-I = base");
        }

        [Test]
        public void Slot_sizes_accept_the_right_weapons()
        {
            Assert.That(WeaponRules.Fits(DockSize.P, DockSize.P));
            Assert.That(WeaponRules.Fits(DockSize.P, DockSize.M), Is.False);
            Assert.That(WeaponRules.Fits(DockSize.M, DockSize.P));
            Assert.That(WeaponRules.Fits(DockSize.M, DockSize.M));
        }

        [Test]
        public void Old_saves_move_to_the_new_weapons()
        {
            var saved = new[]
            {
                new WeaponSlot { kind = WeaponKind.Gatling, ammo = 300 },
                new WeaponSlot { kind = WeaponKind.BeamLaser, group = FireGroup.Secondary },
                new WeaponSlot { kind = WeaponKind.PulseLaser, size = DockSize.M, tier = 2 },
            };
            var l = WeaponLoadout.From(saved, 3, new[] { DockSize.P, DockSize.P, DockSize.P });
            Assert.That(l.slots[0].kind, Is.EqualTo(WeaponKind.Autocannon));
            Assert.That(l.slots[1].kind, Is.EqualTo(WeaponKind.PulseLaser));
            Assert.That(l.slots[1].group, Is.EqualTo(FireGroup.Secondary));
            Assert.That(l.slots[2].size, Is.EqualTo(DockSize.P), "arma M nao cabe no encaixe P");
            Assert.That(l.slots[2].tier, Is.EqualTo(2));
        }

        [Test]
        public void New_ship_starts_with_plasma_P_MK1_and_default_groups()
        {
            var l = WeaponLoadout.PlayerDefault(3);
            Assert.That(l.slots[0].kind, Is.EqualTo(WeaponKind.PulseLaser));
            Assert.That(l.slots[0].size, Is.EqualTo(DockSize.P));
            Assert.That(l.slots[0].tier, Is.EqualTo(0));
            Assert.That(l.slots[1].Empty && l.slots[2].Empty, "sem laser de mineracao de graca");
            Assert.That(l.slots[0].group, Is.EqualTo(FireGroup.Primary));
            Assert.That(l.slots[1].group, Is.EqualTo(FireGroup.Secondary));
            Assert.That(l.slots[2].group, Is.EqualTo(FireGroup.Tertiary), "terceiro encaixe no G");
        }

        [Test]
        public void Mining_lasers_add_up_and_scale_by_tier()
        {
            Assert.That(MiningSpec.Rate(0) + MiningSpec.Rate(0), Is.EqualTo(2f * MiningSpec.BaseRate).Within(1e-5f));
            Assert.That(MiningSpec.Rate(2), Is.EqualTo(MiningSpec.BaseRate * 1.1f).Within(1e-5f));
            Assert.That(WeaponRules.SizesOf(WeaponKind.MiningLaser), Is.EqualTo(new[] { DockSize.P }));
        }

        [Test]
        public void Model_names_follow_the_hardpoints_folder()
        {
            Assert.That(WeaponRules.ModelName(WeaponKind.PulseLaser, DockSize.P, 1), Is.EqualTo("Laser_Plasma_MKII_P"));
            Assert.That(WeaponRules.ModelName(WeaponKind.Autocannon, DockSize.M, 2), Is.EqualTo("Metralhadora_MKIII_M"));
            Assert.That(WeaponRules.ModelName(WeaponKind.MiningLaser, DockSize.P, 2), Is.EqualTo("Mining_Laser"));
        }

        [Test]
        public void Numbered_pad_copies_count_as_pads()
        {
            Assert.That(PrefabStationBuilder.BaseName("Landing_Area_P (2)"), Is.EqualTo("Landing_Area_P"));
            Assert.That(PrefabStationBuilder.BaseName("Landing_Area_M_G"), Is.EqualTo("Landing_Area_M_G"));
        }
    }
}
