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

        // Menu F9: teleporte para outro setor, saindo perto do portal de chegada (pedido do autor, 2026-11-26).
        [UnityTest]
        public IEnumerator Debug_teleport_goes_to_sector_near_gate()
        {
            yield return null;
            var debug = Object.FindAnyObjectByType<DebugMenu>();
            Assert.IsNotNull(debug.Galaxy, "menu recebe a galaxia");
            var target = debug.Galaxy.sectors.First(s => s.id != "aster" && s.gates.Count > 0);
            typeof(DebugMenu).GetMethod("Teleport", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(debug, new object[] { target });
            yield return null;
            var sectors = boot.Player.Sectors;
            Assert.AreEqual(target.id, sectors.Current.id);
            var gate = sectors.FindGate(target.gates[0].id);
            Assert.IsNotNull(gate);
            float d = Vector3.Distance(gate.transform.position, boot.Player.Ship.transform.position);
            Assert.Less(d, 6000f, "aparece perto do portal");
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
            // Estacoes refeitas com o Sci-Fi Worlds (2026-11-28): uma por setor; Aster tem duas (Nova em Luna, Federacao).
            Assert.AreEqual(2, sectors.Stations.Count, "Nova Luna + Federal Aster");
            Assert.AreEqual("luna_nova_station", sectors.Stations[0].DisplayId, "o jogo comeca na da Nova");
        }

        [UnityTest]
        public IEnumerator Every_sector_has_a_big_shipyard_station()
        {
            // 2026-11-28: uma estacao grande com estaleiro por setor, montada com o Sci-Fi Worlds, no planeta principal.
            Assert.AreEqual(7, boot.galaxy.sectors.Count, "Tau Ceti: sete setores");
            // Mapa do autor (2026-11-30): duas em Aster e em Nulus; o Cinturao so tem a carcaca pirata (sem estaleiro).
            foreach (var sector in boot.galaxy.sectors)
            {
                Assert.AreEqual(sector.id is "aster" or "nulus" ? 2 : 1, sector.stations.Count, sector.id);
                if (sector.id == "cinturao") continue;
                foreach (var p in sector.stations)
                {
                    Assert.IsTrue(p.def.hasShipyard, p.def.id + " tem estaleiro");
                    Assert.IsTrue(p.def.style == StationStyle.Prefab && p.def.prefab, p.def.id + " montada no builder");
                    Assert.GreaterOrEqual(p.def.dockSizes.Length, 5, p.def.id + " varias plataformas");
                    Assert.IsTrue(p.def.dockSizes.Contains(DockSize.M), p.def.id + " recebe nave M");
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Venera_has_Magna_station()
        {
            var sectors = boot.Player.Sectors;
            var venera = boot.galaxy.sectors.First(s => s.id == "venera");
            sectors.Jump(venera, "gate_venera_nymora");
            yield return null;
            var magna = sectors.Stations.First(s => s.DisplayId == "venera_magna_station");
            Assert.GreaterOrEqual(magna.Docks.Length, 5);
        }

        [UnityTest]
        public IEnumerator Luna_station_has_pads_for_P_and_M()
        {
            yield return null;
            var luna = boot.Player.Sectors.Stations.First(s => s.DisplayId == "luna_nova_station");
            Assert.GreaterOrEqual(luna.Docks.Count(d => d.size == DockSize.P), 4);
            Assert.GreaterOrEqual(luna.Docks.Count(d => d.size != DockSize.P), 1);
        }

        [UnityTest]
        public IEnumerator Station_offers_contracts()
        {
            yield return null;
            var offers = boot.Player.Contracts.Offers(boot.Player.Sectors.Stations[0].DisplayId);
            Assert.That(offers.Count, Is.InRange(3, 6));
        }

        [UnityTest]
        public IEnumerator Player_starts_outside_docking_range_but_can_dock_closer()
        {
            yield return null;
            var station = boot.Player.Sectors.Stations[0];
            var anchor = boot.Player.Ship.GetComponent<WorldAnchor>();
            Assert.Greater(WorldPosition.Distance(anchor.World, station.Position), (double)DockingService.DefaultRange, "comeca fora do alcance do pedido de docagem");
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
            // Compra de uma nave M (2026-12-01: a Cargox T2; a Hulker saiu com as naves antigas).
            var hulker = UnityEditor.AssetDatabase.LoadAssetAtPath<ShipModelDef>("Assets/_Project/Data/Ships/Model_cargox_t2.asset");
            player.Wallet.Add(500000);
            long before = player.Wallet.Credits;
            var shipObject = player.Ship.gameObject;
            Assert.AreEqual(ShipyardError.None, player.Fleet.Buy(hulker.ToBlueprint(), "TESTE", station));
            timeout = 70f; // sem doca M livre: espera um NPC sair (max. 45 s)
            while (player.Fleet.Preparing && (timeout -= Time.deltaTime) > 0) yield return null;
            yield return null;

            Assert.AreSame(shipObject, player.Ship.gameObject, "mesmo GameObject");
            Assert.AreEqual(hulker.body, player.Visual.Blueprint.body);
            Assert.AreEqual(hulker.body.classDef.cargoCapacity, player.Ship.Cargo.Capacity);
            Assert.AreEqual(DockSize.M, player.Docking.Dock.size);
            Assert.AreEqual(DockingAutopilot.Phase.Docked, player.Docking.Current);
            Assert.AreEqual(2, player.Fleet.Fleet.Count);
            Assert.AreEqual(station.DisplayId, player.Fleet.Fleet.Stored[0].stationId);
            Assert.AreEqual(before - ShipPricing.ShipPrice(hulker.ToBlueprint()), player.Wallet.Credits);
            Assert.AreEqual("TESTE", player.ShipName);
        }

        // ALPHA 2: modulos e skills comprados no estaleiro mudam a nave na hora e a skill funciona em voo.
        [UnityTest]
        public IEnumerator Modules_and_skills_change_the_ship()
        {
            yield return null;
            var player = boot.Player;
            var gollner = player.Sectors.Stations[0];
            Assert.IsTrue(player.Docking.RestoreDocked(gollner, -1), "docou");
            yield return null;
            player.Wallet.Add(200000);
            float shield = player.Health.State.MaxShield;
            int cargo = player.Ship.Cargo.Capacity;
            Assert.AreEqual(ShipyardError.None, player.Fleet.BuyModule(ModuleKind.Shield, 2));
            Assert.AreEqual(ShipyardError.None, player.Fleet.BuyModule(ModuleKind.Cargo, 1));
            Assert.AreEqual(shield * 1.3f, player.Health.State.MaxShield, 0.5f, "escudo +30%");
            Assert.Greater(player.Ship.Cargo.Capacity, cargo, "porao maior");
            long before = player.Wallet.Credits;
            Assert.AreEqual(ShipyardError.None, player.Fleet.BuyModule(ModuleKind.Shield, 1));
            Assert.Greater(player.Wallet.Credits, before, "voltar para T1 devolve dinheiro");
            Assert.AreEqual(ShipyardError.None, player.Fleet.BuySkill(SkillId.ShieldRecharge));
            Assert.AreEqual(1, player.Skills.Equipped.Count);

            // Em voo: escudo zerado, a tecla 1 devolve 60%.
            player.Docking.Undock();
            float t = 20f;
            while (player.Docking.Current != DockingAutopilot.Phase.Free && (t -= Time.deltaTime) > 0) yield return null;
            player.Health.State.SetShield(0f);
            player.Skills.Use(0);
            Assert.AreEqual(player.Health.State.MaxShield * 0.6f, player.Health.State.Shield, 1f, "recarga de escudo");
            Assert.Greater(player.Skills.CooldownLeft(SkillId.ShieldRecharge), 50f);
            // Salva os modulos com a nave.
            Assert.AreEqual(1, ShipModules.Tier(player.Fleet.Fleet.Active, ModuleKind.Shield));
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
            // 2026-11-28: nada de enxame ao chegar; os piratas aparecem um de cada vez (5% a cada 10 min na zona do campo).
            Assert.AreEqual(0, Object.FindObjectsByType<PiratePatrol>(FindObjectsSortMode.None).Length, "sem piratas ao chegar");
            var spawner = Object.FindAnyObjectByType<PirateSpawner>();
            Assert.IsNotNull(spawner.SpawnOneNear(spawner.Field.Center));
            yield return null;
            float t = 0f;
            while (t < 4f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(1, Object.FindObjectsByType<PiratePatrol>(FindObjectsSortMode.None).Length, "um pirata, vivo");
        }

        // ALPHA 2: escolta de comboio (Venera tem piratas) e sinais no radar.
        [UnityTest]
        public IEnumerator Escort_convoy_and_radar_signals()
        {
            var player = boot.Player;
            player.Sectors.Jump(boot.galaxy.sectors.First(s => s.id == "venera"), "gate_venera_nymora");
            yield return null;
            var station = player.Sectors.Stations.First(s => s);
            var c = player.Contracts.DebugEscort(station.DisplayId);
            Assert.IsNotNull(c, "escolta disponivel em Venera");
            Assert.AreEqual(ContractType.Escort, c.type);
            var escorts = Object.FindAnyObjectByType<EscortService>();
            var anchor = player.Ship.GetComponent<WorldAnchor>();
            var meet = EscortService.Rendezvous(station, c.id);
            anchor.SetWorld(meet + new Unity.Mathematics.double3(0, 200, -3000));
            FloatingOrigin.Instance.Rebase(anchor.World);
            float t = 4f;
            while (!escorts.Started(c.id) && (t -= Time.deltaTime) > 0) yield return null;
            Assert.IsTrue(escorts.Started(c.id), "comboio apareceu");
            Assert.AreEqual(EscortRules.ConvoySize, escorts.ConvoyAlive(c.id));

            // Sinal de destrocos ao lado: chegando, viram conteineres de sucata.
            var signals = player.Signals;
            player.Ship.Stop();
            var here = FloatingOrigin.Instance.ToWorld(player.Ship.transform.position) + new Unity.Mathematics.double3(0, 0, 150);
            var signal = signals.Spawn(SignalKind.Debris, here);
            Assert.IsNotNull(signal);
            yield return null;
            // A nave chega perto do sinal (como quem voou ate ele).
            anchor.SetWorld(signal.Position + new Unity.Mathematics.double3(0, 0, -120));
            FloatingOrigin.Instance.Rebase(anchor.World);
            // Em batch os quadros sao longos e a nave ainda deslizava quilometros: fica parada ao lado do sinal.
            for (int f = 0; f < 60 && signal && !signal.Resolved; f++)
            {
                player.Ship.Stop();
                player.Ship.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                anchor.SetWorld(signal.Position + new Unity.Mathematics.double3(0, 0, -120));
                yield return null;
            }
            Assert.IsTrue(signal.Resolved, $"sinal resolvido ao chegar (dist {(signal ? Vector3.Distance(player.Ship.transform.position, signal.transform.position) : -1f):0} m, nave {anchor.World}, sinal {(signal ? signal.Position.ToString() : "destruido")})");
            yield return null;
            int crates = 0;
            foreach (var target in TargetRegistry.All) if (target.DisplayId == "loot_crate") crates++;
            Assert.GreaterOrEqual(crates, 3, "conteineres de sucata");
        }

        // Cinturao Interno sem controle (2026-11-30): so o Refugio de Kessel (carcaca tomada pelos Rogue$), que vende
        // Smoosh. Quem compra vira com o entreposto pirata "Restroom", que o autor ainda vai fazer.
        [UnityTest]
        public IEnumerator Inner_belt_has_the_pirate_den()
        {
            var belt = boot.galaxy.sectors.First(s => s.id == "cinturao");
            Assert.IsTrue(string.IsNullOrEmpty(belt.dominantCorporationId), "sem controle");
            var dens = boot.galaxy.sectors.SelectMany(s => s.stations).Where(s => s.def.CorpId == "pirates").Select(s => s.def).ToList();
            Assert.AreEqual(1, dens.Count);
            Assert.AreEqual("kessel_den", belt.stations.Single().def.id);
            Assert.IsFalse(dens[0].hasShipyard, "carcaca sem estaleiro");
            Assert.IsTrue(dens[0].style == StationStyle.Prefab && dens[0].prefab, "montada com pecas POLYGON");
            var smoosh = dens[0].market.FirstOrDefault(m => m.resource && m.resource.id == "smoosh" && m.sells);
            Assert.IsNotNull(smoosh, "vende Smoosh");
            Assert.IsTrue(smoosh.resource.illegal);
            boot.Player.Sectors.Jump(belt, belt.gates[0].id);
            yield return null;
            var den = boot.Player.Sectors.Stations.First(st => st && st.DisplayId == "kessel_den");
            Assert.GreaterOrEqual(den.Docks.Length, 4, "carcaca grande, com varias plataformas");
            var ads = den.GetComponentsInChildren<AdScreen>();
            Assert.GreaterOrEqual(ads.Length, 2, "telas na carcaca");
            Assert.IsTrue(ads.All(a => a.glitchy), "telas piratas com defeito");
            var board = boot.Player.Contracts.Offers("kessel_den");
            Assert.IsFalse(board.Any(c => c.type is ContractType.Hunt or ContractType.Escort), "covil nao paga caca nem escolta");
        }

        // Nulus (2026-11-30): Frontier e Bravo Legion em polos opostos; portal desativado para Epsilon Eridani.
        [UnityTest]
        public IEnumerator Nulus_has_opposite_stations_and_a_dormant_gate()
        {
            var nulus = boot.galaxy.sectors.First(s => s.id == "nulus");
            var frontier = nulus.stations.First(s => s.def.id == "nulus_federal_station");
            var bravo = nulus.stations.First(s => s.def.id == "nulus_atlas_station");
            Assert.AreEqual("atlas", bravo.def.CorpId);
            Assert.AreEqual(180f, Mathf.Abs(Mathf.DeltaAngle(frontier.at.angleDeg, bravo.at.angleDeg)), 0.01f, "polos opostos");
            Assert.AreEqual(1, nulus.dormantGates.Count);
            Assert.IsFalse(boot.galaxy.sectors.SelectMany(s => s.gates).Any(g => g.id == "gate_nulus_epsilon"), "fora da rede");
            boot.Player.Sectors.Jump(nulus, nulus.gates[0].id);
            yield return null;
            var dormant = Object.FindObjectsByType<JumpGate>(FindObjectsSortMode.None).Single(g => g.Dormant);
            Assert.AreEqual("gate_nulus_epsilon", dormant.DisplayId);
            Assert.IsFalse(boot.Player.Sectors.Gates.Contains(dormant), "trafego nao usa");
            Assert.IsTrue(dormant.GetComponentsInChildren<Spin>().All(s => !s.enabled), "parado");
        }

        // Planetas e luas com modelo proprio mostram a textura deles (2026-12-01: duas vezes o material simples
        // colorido tomou o lugar da textura no SectorManager.BuildBody).
        [UnityTest]
        public IEnumerator Bodies_with_models_keep_their_textured_material()
        {
            foreach (var sector in boot.galaxy.sectors)
            {
                boot.Player.Sectors.Jump(sector, sector.gates[0].id);
                yield return null;
                foreach (var b in sector.bodies.Where(b => b.mesh && b.material))
                {
                    var proxy = Object.FindObjectsByType<ScaledProxy>(FindObjectsSortMode.None).First(p => p.GetComponent<CelestialBody>().Id == b.id);
                    Assert.AreSame(b.material, proxy.Visual.GetComponent<Renderer>().sharedMaterial, $"{sector.id}/{b.id}: material do modelo");
                }
            }
        }

        // Telas de anuncio (molduras do Worlds) nas estacoes novas; o estaleiro da Magna vende as Cargox.
        [UnityTest]
        public IEnumerator Ad_screens_and_magna_cargo_ships()
        {
            yield return null;
            var luna = boot.Player.Sectors.Stations.FirstOrDefault(st => st && st.DisplayId == "luna_nova_station");
            var ads = luna.GetComponentsInChildren<AdScreen>();
            Assert.GreaterOrEqual(ads.Length, 4, "telas na estacao da Nova");
            Assert.IsTrue(ads.All(a => !a.glitchy && a.ads.Length > 0 && a.ads.All(t => t)));
            var magna = boot.galaxy.sectors.SelectMany(s => s.stations).Select(p => p.def).First(d => d.id == "venera_magna_station");
            Assert.IsTrue(magna.hasShipyard, "Magna tem estaleiro");
            // Fase de testes (2026-11-28): todo estaleiro vende todas as naves POLYGON com encaixe marcado.
            var ids = magna.shipyardModels.Select(m => m.id).ToList();
            foreach (var id in new[] { "pioneer", "cargox_t1", "cargox_t2", "cargox_mule", "duval_light", "duval_heavy", "heavy_duty_daddy", "venon", "killmonger" })
                Assert.Contains(id, ids);
            // Com encaixe marcado, ou cargueira desarmada da Magna (2026-11-30: Cargox T1 e Mule).
            Assert.IsTrue(magna.shipyardModels.All(m => m.body.prefab.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith(WeaponRules.IndicatorName))
                || (m.body.classDef.shipClass == ShipClass.Cargo && m.body.prefab.name.StartsWith("Magna_"))), "so naves prontas");
            Assert.AreEqual(DockSize.M, magna.shipyardModels.First(m => m.id == "cargox_t2").body.size);
        }

        // ALPHA 2: eventos de setor.
        [UnityTest]
        public IEnumerator Sector_events_run()
        {
            var player = boot.Player;
            var events = player.Events;
            yield return null;
            // Missao humanitaria (Aster): o mural da estacao so tem pedidos de ajuda.
            Assert.IsTrue(events.Begin(SectorEventKind.Humanitarian));
            var offers = player.Contracts.Offers(events.CurrentStationId);
            Assert.Greater(offers.Count, 0);
            foreach (var o in offers) CollectionAssert.Contains(ContractGenerator.AidGoods, o.resourceId);

            // Venera: invasao pirata e vento solar.
            player.Sectors.Jump(boot.galaxy.sectors.First(s => s.id == "venera"), "gate_venera_nymora");
            yield return null;
            int before = Object.FindObjectsByType<InvasionTag>(FindObjectsSortMode.None).Length;
            Assert.IsTrue(events.Begin(SectorEventKind.Invasion));
            yield return null;
            Assert.AreEqual(before + 6, Object.FindObjectsByType<InvasionTag>(FindObjectsSortMode.None).Length, "dois grupos de 3");
            Assert.IsTrue(events.Begin(SectorEventKind.SolarWind));
            var anchor = player.Ship.GetComponent<WorldAnchor>();
            anchor.SetWorld(events.SolarCenter);
            FloatingOrigin.Instance.Rebase(anchor.World);
            for (int f = 0; f < 5; f++) yield return null;
            Assert.Greater(SectorEventService.Interference, 0f, "interferencia dentro da zona");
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
            var station = boot.Player.Sectors.Stations.First(s => s.DisplayId == "aster_federal_station");
            Assert.GreaterOrEqual(station.Docks.Length, 6, "varias P e M/G");
            Assert.GreaterOrEqual(station.Docks.Count(d => d.size == DockSize.P), 4);
        }

        [UnityTest]
        public IEnumerator Pirates_spawn_5_to_10km_from_the_player()
        {
            var sectors = boot.Player.Sectors;
            var venera = boot.galaxy.sectors.First(s => s.id == "venera");
            sectors.Jump(venera, "gate_venera_nymora");
            yield return null;
            var spawner = Object.FindAnyObjectByType<PirateSpawner>();
            var at = spawner.Field.Center; // jogador no meio do campo
            for (int i = 0; i < 5; i++)
            {
                var p = spawner.SpawnOneNear(at);
                double d = WorldPosition.Distance(p.Position, at);
                Assert.That(d, Is.InRange(PirateSpawner.MinFromPlayer - 1, PirateSpawner.MaxFromPlayer + 1));
                foreach (var s in sectors.Stations) Assert.Greater(WorldPosition.Distance(p.Position, s.Position), 30000.0, "longe das estacoes");
            }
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
