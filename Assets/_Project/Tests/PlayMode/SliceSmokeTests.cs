#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    // Carrega a cena da fatia gerada por "PulseFactor/Generate Slice Content".
    public class SliceSmokeTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Slice.unity";

        GameBootstrap boot;

        [UnitySetUp]
        public IEnumerator Load()
        {
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true; // nao le nem grava o save do jogador
            GameBootstrap.SkipIntro = true; // sem a conversa de abertura (80 s)
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            boot = Object.FindAnyObjectByType<GameBootstrap>();
        }

        [UnityTest]
        public IEnumerator Scene_has_player_station_and_field()
        {
            yield return null;
            Assert.IsNotNull(boot.Player?.Ship, "nave do jogador");
            var sectors = boot.Player.Sectors;
            Assert.AreEqual("aster", sectors.Current.id);
            Assert.GreaterOrEqual(sectors.Stations.Count, 1);
            Assert.GreaterOrEqual(sectors.Fields.Count, 1);
            Assert.AreEqual(3, sectors.Gates.Count, "Aster liga com Nymora, Cinturao Interno e Nulus");
            Assert.AreEqual(4, sectors.Stations.Count, "Gollner + Apollo + Halden + Federal");
        }

        [UnityTest]
        public IEnumerator Every_sector_has_an_outpost_with_four_pads()
        {
            // Postos avancados de kit (2026-11-25): 2 P + M + G.
            Assert.AreEqual(7, boot.galaxy.sectors.Count, "Tau Ceti: sete setores");
            foreach (var sector in boot.galaxy.sectors)
                Assert.GreaterOrEqual(sector.stations.Count(p => p.def.dockSizes.Length == 4), 1, sector.id);
            var halden = boot.Player.Sectors.Stations.First(s => s.DisplayId == "halden_foundry");
            Assert.AreEqual(4, halden.Docks.Length);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Venera_has_Magna_station()
        {
            var sectors = boot.Player.Sectors;
            var venera = boot.galaxy.sectors.First(s => s.id == "venera");
            sectors.Jump(venera, "gate_venera_nymora");
            yield return null;
            Assert.IsTrue(sectors.Stations.Any(s => s.DisplayId == "magna"));
            Assert.AreEqual(6, sectors.Stations.First(s => s.DisplayId == "magna").Docks.Length, "4 P + M + G");
        }

        [UnityTest]
        public IEnumerator Apollo_has_one_pad_of_each_size()
        {
            yield return null;
            var apollo = boot.Player.Sectors.Stations.First(s => s.DisplayId == "apollo");
            // Posto novo (2026-11-25): duas P, uma M e uma G (a P unica fazia fila sem fim).
            CollectionAssert.AreEqual(new[] { DockSize.P, DockSize.P, DockSize.M, DockSize.G }, apollo.Docks.Select(d => d.size).ToArray());
        }

        [UnityTest]
        public IEnumerator Station_offers_contracts()
        {
            yield return null;
            var offers = boot.Player.Contracts.Offers("gollner");
            Assert.That(offers.Count, Is.InRange(3, 6));
        }

        [UnityTest]
        public IEnumerator Player_starts_outside_docking_range_but_can_dock_closer()
        {
            yield return null;
            var station = boot.Player.Sectors.Stations[0];
            var anchor = boot.Player.Ship.GetComponent<WorldAnchor>();
            Assert.Greater(WorldPosition.Distance(anchor.World, station.Position), 2000.0, "comeca fora do bloqueio de massa");
            boot.Player.Docking.RequestDock();
            Assert.AreEqual(DockingAutopilot.Phase.Free, boot.Player.Docking.Current, "longe demais para docar");
            anchor.SetWorld(station.Position + new Unity.Mathematics.double3(0, 200, -1500));
            yield return null;
            boot.Player.Docking.RequestDock();
            Assert.AreEqual(DockingAutopilot.Phase.Authorized, boot.Player.Docking.Current);
        }

        // Fase 3: docar na Gollner, comprar uma Hulker (M) e trocar de nave no mesmo GameObject.
        [UnityTest]
        public IEnumerator Buying_a_Hulker_switches_ship_and_pad()
        {
            yield return null;
            var player = boot.Player;
            var anchor = player.Ship.GetComponent<WorldAnchor>();
            // O jogo comeca fora do alcance de docagem.
            anchor.SetWorld(player.Sectors.Stations[0].Position + new Unity.Mathematics.double3(0, 200, -1500));
            yield return null;
            player.Docking.RequestDock();
            Assert.AreEqual(DockingAutopilot.Phase.Authorized, player.Docking.Current);
            anchor.SetWorld(FloatingOrigin.Instance.ToWorld(player.Docking.Dock.ApproachPoint.position));
            float timeout = 15f;
            while (player.Docking.Current != DockingAutopilot.Phase.Docked && (timeout -= Time.deltaTime) > 0) yield return null;
            Assert.AreEqual(DockingAutopilot.Phase.Docked, player.Docking.Current, "docou");

            var station = player.Docking.Station;
            var hulker = new ShipyardCatalog(station.Def).Models.First(m => m.id == "hulker");
            player.Wallet.Add(500000);
            long before = player.Wallet.Credits;
            var shipObject = player.Ship.gameObject;
            Assert.AreEqual(ShipyardError.None, player.Fleet.Buy(hulker.ToBlueprint(), "TESTE", station));
            timeout = 70f; // sem doca M livre: espera um NPC sair (max. 45 s)
            while (player.Fleet.Preparing && (timeout -= Time.deltaTime) > 0) yield return null;
            yield return null;

            Assert.AreSame(shipObject, player.Ship.gameObject, "mesmo GameObject");
            Assert.AreEqual(hulker.body, player.Visual.Blueprint.body);
            Assert.AreEqual(600, player.Ship.Cargo.Capacity);
            Assert.AreEqual(DockSize.M, player.Docking.Dock.size);
            Assert.AreEqual(DockingAutopilot.Phase.Docked, player.Docking.Current);
            Assert.AreEqual(2, player.Fleet.Fleet.Count);
            Assert.AreEqual(station.DisplayId, player.Fleet.Fleet.Stored[0].stationId);
            Assert.AreEqual(before - ShipPricing.ShipPrice(hulker.ToBlueprint()), player.Wallet.Credits);
            Assert.AreEqual("TESTE", player.ShipName);
        }

        // Fase 4A: NPCs com escudo/armas continuam nascendo e vivos (Aster nao tem piratas; Venera tem).
        [UnityTest]
        public IEnumerator Traffic_spawns_and_stays_alive_in_Aster()
        {
            yield return null;
            int start = Object.FindObjectsByType<NpcPilot>(FindObjectsSortMode.None).Length;
            Assert.Greater(start, 0, "trafego NPC nasceu");
            Assert.IsTrue(Object.FindObjectsByType<NpcShip>(FindObjectsSortMode.None).Any(n => n.Role == "npc_patrol"), "patrulha");
            float t = 0f;
            while (t < 4f) { t += Time.deltaTime; yield return null; }
            int alive = Object.FindObjectsByType<NpcPilot>(FindObjectsSortMode.None).Length;
            Assert.GreaterOrEqual(alive, start, "nenhuma nave sumiu em 4 s");
            foreach (var h in Object.FindObjectsByType<ShipHealth>(FindObjectsSortMode.None))
                Assert.IsTrue(h.Alive, h.name);
        }

        [UnityTest]
        public IEnumerator Pirates_stay_alive_in_Venera()
        {
            var sectors = boot.Player.Sectors;
            sectors.Jump(boot.galaxy.sectors.First(s => s.id == "venera"), "gate_venera_nymora");
            yield return null;
            int start = Object.FindObjectsByType<PiratePatrol>(FindObjectsSortMode.None).Length;
            Assert.Greater(start, 0);
            float t = 0f;
            while (t < 4f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(start, Object.FindObjectsByType<PiratePatrol>(FindObjectsSortMode.None).Length);
        }

        // Naves de modelo inteiro: telas do cockpit, olho do piloto e propulsores; estacao grande com plataformas.
        [UnityTest]
        public IEnumerator Whole_ship_and_big_station_are_ready()
        {
            yield return null;
            var visual = boot.Player.Visual;
            Assert.IsTrue(visual.Blueprint.body.wholeShip);
            Assert.AreEqual(3, visual.ScreenMounts.Count, "tres telas do cockpit (central, esquerda, direita)");
            Assert.IsNotNull(visual.EyePoint);
            Assert.Greater(visual.Thrusters.Count, 0);
            Assert.AreEqual(ShipSlots.Count(visual.Blueprint), visual.WeaponMounts.Count);
            Assert.AreEqual(visual.WeaponMounts.Count, boot.Player.Weapons.Loadout.slots.Length);
            var station = boot.Player.Sectors.Stations.First(s => s.DisplayId == "federal_aster");
            Assert.AreEqual(20, station.Docks.Length, "16 P + 4 M/G");
            Assert.AreEqual(16, station.Docks.Count(d => d.size == DockSize.P));
        }

        [UnityTest]
        public IEnumerator Pirates_spawn_far_from_station()
        {
            var sectors = boot.Player.Sectors;
            var venera = boot.galaxy.sectors.First(s => s.id == "venera");
            sectors.Jump(venera, "gate_venera_nymora");
            yield return null;
            var pirates = Object.FindObjectsByType<PiratePatrol>(FindObjectsSortMode.None);
            Assert.Greater(pirates.Length, 0);
            foreach (var p in pirates)
                foreach (var s in sectors.Stations)
                    Assert.Greater(WorldPosition.Distance(p.Position, s.Position), 50000.0);
        }

        [UnityTest]
        public IEnumerator Every_gate_leads_to_its_pair()
        {
            var sectors = boot.Player.Sectors;
            foreach (var sector in boot.galaxy.sectors)
            {
                foreach (var g in sector.gates)
                {
                    sectors.Jump(g.target, g.targetGateId);
                    yield return null;
                    Assert.AreEqual(g.target, sectors.Current);
                    Assert.IsNotNull(sectors.FindGate(g.targetGateId), g.targetGateId);
                }
            }
        }
    }
}
#endif
