using NUnit.Framework;
using UnityEngine;

namespace PulseFactor.Tests
{
    public class CombatTests
    {
        // Fase 5: energia bate mais no escudo, balistica no casco.
        [Test]
        public void Energy_hits_shield_harder()
        {
            var d = new Durability(100, 100, 0, 4);
            d.Apply(20, DamageType.Energy);
            Assert.AreEqual(70f, d.Shield, 0.001f);
            Assert.AreEqual(100f, d.Hull, 0.001f);
        }

        [Test]
        public void Ballistic_hits_hull_harder()
        {
            var d = new Durability(0, 100, 0, 4);
            d.Apply(20, DamageType.Ballistic);
            Assert.AreEqual(70f, d.Hull, 0.001f);
        }

        [Test]
        public void Leftover_converts_by_ratio()
        {
            var b = new Durability(6, 100, 0, 4);
            b.Apply(30, DamageType.Ballistic); // 6 de escudo consomem 10 do tiro; 20 * 1,5 = 30 no casco
            Assert.AreEqual(0f, b.Shield, 0.001f);
            Assert.AreEqual(70f, b.Hull, 0.001f);
        }

        [Test]
        public void Infinite_ammo_never_runs_out()
        {
            var w = Weapon(WeaponKind.Gatling, ammo: 1000);
            var slot = new WeaponSlot { kind = WeaponKind.Gatling, ammo = 0 };
            Assert.AreEqual(1, WeaponLogic.Fire(w, slot, null, 1f, infiniteAmmo: true));
            Assert.AreEqual(0, slot.ammo);
        }

        [Test]
        public void Player_ammo_decrements()
        {
            var w = Weapon(WeaponKind.Autocannon, ammo: 1000);
            var slot = new WeaponSlot { kind = WeaponKind.Autocannon, ammo = 1000 };
            Assert.AreEqual(1, WeaponLogic.Fire(w, slot, null, 1f));
            Assert.AreEqual(999, slot.ammo);
        }

        static WeaponDef Weapon(WeaponKind kind, float damage = 10, float rate = 5, float energy = 0, int ammo = 0, bool beam = false)
        {
            var w = ScriptableObject.CreateInstance<WeaponDef>();
            w.kind = kind;
            w.damage = damage;
            w.fireRate = rate;
            w.energyPerShot = energy;
            w.ammoCapacity = ammo;
            w.beam = beam;
            return w;
        }

        [Test]
        public void Shield_absorbs_before_hull()
        {
            var d = new Durability(100, 100, 10, 3);
            d.Apply(130);
            Assert.AreEqual(0, d.Shield, 0.001);
            Assert.AreEqual(70, d.Hull, 0.001);
            Assert.IsFalse(d.Dead);
            d.Apply(70);
            Assert.IsTrue(d.Dead);
        }

        [Test]
        public void Shield_regenerates_only_after_delay()
        {
            var d = new Durability(100, 100, 20, 3);
            d.Apply(50);
            d.Tick(2.9f);
            Assert.AreEqual(50, d.Shield, 0.001);
            d.Tick(1f); // 0,9 s depois do atraso
            Assert.Greater(d.Shield, 50);
            d.Tick(100f);
            Assert.AreEqual(100, d.Shield, 0.001);
            Assert.AreEqual(100, d.Hull, 0.001, "casco nao regenera");
        }

        [Test]
        public void Hull_never_regenerates_but_repairs()
        {
            var d = new Durability(0, 100, 0, 0);
            d.Apply(40);
            d.Tick(1000f);
            Assert.AreEqual(60, d.Hull, 0.001);
            d.RepairHull();
            Assert.AreEqual(100, d.Hull, 0.001);
        }

        [Test]
        public void Energy_weapon_drains_pool_and_respects_cadence()
        {
            var w = Weapon(WeaponKind.PulseLaser, rate: 5, energy: 30);
            var pool = new EnergyPool(100, 20, 0.5f);
            var slot = new WeaponSlot { kind = WeaponKind.PulseLaser };
            Assert.AreEqual(1, WeaponLogic.Fire(w, slot, pool, 0.2f));
            Assert.AreEqual(70, pool.Energy, 0.001);
            Assert.AreEqual(0, WeaponLogic.Fire(w, slot, pool, 0.1f), "cadencia 5/s");
            Assert.AreEqual(1, WeaponLogic.Fire(w, slot, pool, 0.1f));
            Assert.AreEqual(1, WeaponLogic.Fire(w, slot, pool, 0.2f));
            Assert.AreEqual(0, WeaponLogic.Fire(w, slot, pool, 0.2f), "sem carga");
        }

        [Test]
        public void Energy_recharges_after_delay()
        {
            var pool = new EnergyPool(100, 20, 0.5f);
            pool.TryUse(60);
            pool.Tick(0.4f);
            Assert.AreEqual(40, pool.Energy, 0.001);
            pool.Tick(1.1f); // 1 s depois do atraso
            Assert.AreEqual(60, pool.Energy, 0.5);
            Assert.AreEqual(0.6f, pool.Fraction, 0.01f);
        }

        [Test]
        public void Ballistic_weapon_uses_ammo_not_energy()
        {
            var w = Weapon(WeaponKind.Autocannon, rate: 10, ammo: 2);
            var pool = new EnergyPool(100, 20, 0.5f);
            var slot = new WeaponSlot { kind = WeaponKind.Autocannon, ammo = 2 };
            Assert.AreEqual(1, WeaponLogic.Fire(w, slot, pool, 1f));
            Assert.AreEqual(1, WeaponLogic.Fire(w, slot, pool, 1f));
            Assert.AreEqual(0, WeaponLogic.Fire(w, slot, pool, 1f));
            Assert.AreEqual(0, slot.ammo);
            Assert.AreEqual(100, pool.Energy, 0.001);
        }

        [Test]
        public void Lead_point_hits_moving_target()
        {
            var shooter = Vector3.zero;
            var target = new Vector3(0, 0, 1000);
            var targetVel = new Vector3(100, 0, 0);
            float speed = 1000;
            Assert.IsTrue(Ballistics.Lead(shooter, Vector3.zero, target, targetVel, speed, out var aim, out float t));
            // Onde o alvo estara quando o projetil chegar.
            var hit = target + targetVel * t;
            Assert.Less(Vector3.Distance(aim, hit), 0.5f);
            Assert.AreEqual(Vector3.Distance(shooter, hit) / speed, t, 0.001f);
        }

        [Test]
        public void Lead_fails_when_target_is_faster_and_fleeing()
        {
            Assert.IsFalse(Ballistics.Lead(Vector3.zero, Vector3.zero, new Vector3(0, 0, 100), new Vector3(0, 0, 500), 300, out _, out _));
        }

        [Test]
        public void Insurance_costs_ten_percent_or_falls_back_to_starter()
        {
            Assert.AreEqual(1450, Insurance.Cost(14500));
            Assert.AreEqual(Insurance.Outcome.Paid, Insurance.Decide(2000, 1450));
            Assert.AreEqual(Insurance.Outcome.StarterShip, Insurance.Decide(1000, 1450));
        }

        [Test]
        public void Loot_always_has_something_and_is_deterministic()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var a = LootTable.Pirate(new System.Random(seed));
                var b = LootTable.Pirate(new System.Random(seed));
                Assert.Greater(a.Count, 0);
                Assert.AreEqual(a.Count, b.Count);
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(a[i].resourceId, b[i].resourceId);
                    Assert.Greater(a[i].count, 0);
                }
            }
        }
    }
}
