using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    public class CombatPlayTests
    {
        GameObject shooter, target;

        [TearDown]
        public void TearDown()
        {
            if (shooter) Object.Destroy(shooter);
            if (target) Object.Destroy(target);
            WeaponCatalog.Register(null);
        }

        static WeaponDef Pulse()
        {
            var w = ScriptableObject.CreateInstance<WeaponDef>();
            w.id = "pulse_laser"; w.kind = WeaponKind.PulseLaser;
            w.damage = 10; w.fireRate = 10; w.energyPerShot = 5; w.projectileSpeed = 800; w.range = 1000;
            return w;
        }

        [UnityTest]
        public IEnumerator Armed_weapon_damages_target_and_locked_does_not()
        {
            WeaponCatalog.Register(new[] { Pulse() });

            target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.transform.position = new Vector3(0, 0, 60);
            target.transform.localScale = Vector3.one * 8f;
            var health = target.AddComponent<ShipHealth>();
            health.Faction = ShipHealth.PirateFaction;

            shooter = ShipAssembler.Build(PlayModeFixtures.Blueprint(ShipClass.Assault), null);
            shooter.AddComponent<Rigidbody>();
            var ship = shooter.AddComponent<ShipController>();
            ship.Initialize(PlayModeFixtures.Blueprint(ShipClass.Assault).body.classDef);
            var weapons = shooter.AddComponent<WeaponSystem>();
            weapons.Loadout = WeaponLoadout.Npc(1, WeaponKind.PulseLaser);
            weapons.Trigger = _ => true;
            weapons.AimPoint = _ => target.transform.position;

            weapons.Armed = false; // travadas: nada sai
            for (int i = 0; i < 20; i++) yield return null;
            Assert.AreEqual(health.State.MaxShield, health.State.Shield, 0.01f);

            weapons.Armed = true;
            float t = 0f;
            while (t < 1f && health.State.Shield >= health.State.MaxShield) { t += Time.deltaTime; yield return null; }
            Assert.Less(health.State.Shield, health.State.MaxShield, "projetil acertou");
            Assert.Less(weapons.Energy.Energy, weapons.Energy.Capacity, "gastou carga");
        }

        [UnityTest]
        public IEnumerator Destroyed_pirate_drops_loot_crate()
        {
            target = new GameObject("Pirate");
            var health = target.AddComponent<ShipHealth>();
            health.Faction = ShipHealth.PirateFaction;
            target.AddComponent<NpcDeath>();
            var origin = new GameObject("Origin").AddComponent<FloatingOrigin>();
            yield return null;
            health.TakeDamage(10000f, null);
            yield return null;
            Assert.IsTrue(target == null, "nave destruida");
            Assert.IsNotNull(Object.FindAnyObjectByType<LootCrate>(), "conteiner de saque");
            foreach (var c in Object.FindObjectsByType<LootCrate>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            Object.Destroy(origin.gameObject);
        }
    }
}
