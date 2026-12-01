using NUnit.Framework;
using UnityEngine;

namespace PulseFactor.Tests
{
    // Modulos em 3 tiers e skills (ALPHA 2).
    public class ModuleTests
    {
        ShipClassDef def;

        [SetUp]
        public void SetUp()
        {
            def = ScriptableObject.CreateInstance<ShipClassDef>();
            def.maxSpeed = 200f;
            def.cargoCapacity = 40;
            def.shieldCapacity = 100f;
            def.energyCapacity = 100f;
            def.scannerRange = 5000;
            def.skillSlots = 2;
        }

        [Test]
        public void Stock_ship_uses_the_class_itself()
        {
            var r = new ShipRecord();
            Assert.AreSame(def, ShipModules.Effective(def, r));
            Assert.AreEqual(0, ShipModules.Tier(r, ModuleKind.Shield));
        }

        [Test]
        public void Tiers_raise_the_right_stats()
        {
            var r = new ShipRecord();
            ShipModules.SetTier(r, ModuleKind.Shield, 3);
            ShipModules.SetTier(r, ModuleKind.Cargo, 2);
            ShipModules.SetTier(r, ModuleKind.Engine, 1);
            ShipModules.SetTier(r, ModuleKind.Scanner, 3);
            var e = ShipModules.Effective(def, r);
            Assert.AreNotSame(def, e);
            Assert.AreSame(def, e.Base);
            Assert.AreEqual(150f, e.shieldCapacity, 0.01f);
            Assert.AreEqual(52, e.cargoCapacity);
            Assert.AreEqual(210f, e.maxSpeed, 0.01f);
            Assert.AreEqual(10000, e.scannerRange, 0.01);
            Assert.AreEqual(100f, e.energyCapacity, 0.01f, "gerador de fabrica");
            Assert.AreEqual(200f, def.maxSpeed, "a classe original nao muda");
            Assert.AreSame(e, ShipModules.Effective(def, r), "mesma combinacao, mesma copia");
        }

        [Test]
        public void Prices_scale_with_size_and_refund_half()
        {
            Assert.AreEqual(2500, ShipModules.Price(1, DockSize.P));
            Assert.AreEqual(17500, ShipModules.Price(2, DockSize.M));
            Assert.AreEqual(108000, ShipModules.Price(3, DockSize.G));
            Assert.AreEqual(3500, ShipModules.Refund(2, DockSize.P));
            Assert.AreEqual(0, ShipModules.Refund(0, DockSize.P));
        }

        [Test]
        public void Skills_equip_up_to_the_class_slots_in_order()
        {
            var r = new ShipRecord();
            r.skills.Add(SkillId.EngineOvercharge.ToString());
            r.skills.Add(SkillId.ShieldRecharge.ToString());
            r.skills.Add(SkillId.WeaponOvercharge.ToString());
            var eq = ShipModules.Equipped(r, def);
            Assert.AreEqual(2, eq.Count);
            Assert.AreEqual(SkillId.EngineOvercharge, eq[0]);
            Assert.AreEqual(SkillId.ShieldRecharge, eq[1]);
            Assert.IsTrue(ShipModules.HasSkill(r, SkillId.WeaponOvercharge));
        }
    }
}
