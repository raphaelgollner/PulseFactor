#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace PulseFactor.Tests
{
    // Ferramenta, nao teste: tira fotos do jogo (camera + interface) em Logs/Snapshots para revisar o visual
    // sem abrir o editor. So roda quando chamada pelo nome (Explicit):
    //   Unity -batchmode -runTests -testPlatform PlayMode -testFilter VisualSnapshotTests
    [Explicit]
    public class VisualSnapshotTests
    {
        const string SlicePath = "Assets/_Project/Scenes/Slice.unity";
        const string MenuPath = "Assets/_Project/Scenes/MainMenu.unity";
        const int Width = 1600, Height = 900;

        static string Folder => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "Snapshots");

        [UnityTest]
        public IEnumerator Capture_game_views()
        {
            if (!File.Exists(SlicePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(SlicePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var rig = player.CameraRig;
            var ship = player.Ship.transform;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();

            rig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return Shot("1_third_person_station", hud);

            // De frente para o planeta do setor.
            var planet = GameObject.Find("aster");
            if (planet) ship.rotation = Quaternion.LookRotation(planet.GetComponent<ScaledProxy>().Visual.position - ship.position);
            rig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return Shot("2_third_person_planet", hud);

            // Um pouco de combate parado na frente da nave: tiros e uma explosao.
            var ahead = ship.position + ship.forward * 70f;
            for (int i = -2; i <= 2; i++)
                Projectile.Spawn(ahead + ship.right * (i * 6f) + ship.up * 4f, ship.forward * 0.01f, 0f, 30f, i % 2 == 0 ? new Color(1f, 0.5f, 0.15f) : new Color(0.3f, 0.7f, 1f), null);
            Impact.Spawn(ahead + ship.forward * 60f - ship.right * 25f, Vector3.up, 40f, 3f, new Color(1f, 0.55f, 0.2f));
            yield return new WaitForSeconds(0.9f);
            yield return Shot("3_combat_effects", hud);

            rig.SetMode(CameraRig.Mode.Cockpit);
            yield return Shot("4_cockpit", hud);

            // Docado: camera de fora e terminal aberto.
            var station = player.Sectors.Stations[0];
            Assert.IsTrue(player.Docking.RestoreDocked(station, -1), "doca livre para a foto");
            yield return new WaitForSeconds(3f);
            var terminal = Object.FindAnyObjectByType<StationTerminal>().GetComponent<UIDocument>();
            yield return Shot("5_docked_terminal", terminal);

            // Fase 5: aba Servicos com combustivel gasto, e o painel central com a fita de combustivel.
            player.Fuel.Tank.SetFraction(0.2f);
            var term = Object.FindAnyObjectByType<StationTerminal>();
            var select = typeof(StationTerminal).GetMethod("SelectTab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var tabType = typeof(StationTerminal).GetNestedType("Tab", System.Reflection.BindingFlags.NonPublic);
            select.Invoke(term, new[] { System.Enum.Parse(tabType, "Services") });
            yield return null;
            yield return Shot("5b_terminal_services", terminal);

            // Menu de desenvolvimento (F9) com os atalhos de teste.
            var debug = Object.FindAnyObjectByType<DebugMenu>();
            player.Fines.Add("nova", 500, station.DisplayId);
            debug.Open();
            yield return null;
            yield return Shot("5c_debug_menu", debug.GetComponent<UIDocument>());
            debug.Close();
        }

        // Uma nave modular (pacote HiRez) em terceira pessoa e no cockpit.
        [UnityTest]
        public IEnumerator Capture_modular_ship()
        {
            var model = UnityEditor.AssetDatabase.LoadAssetAtPath<ShipModelDef>("Assets/_Project/Data/Ships/Model_lancer.asset");
            if (!File.Exists(SlicePath) || !model) Assert.Ignore("Cena ou naves modulares ainda nao geradas");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(SlicePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            player.Fleet.ReplaceWithStarter(model);
            yield return null;
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return Shot("7_modular_third_person", hud);
            player.CameraRig.SetMode(CameraRig.Mode.Cockpit);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("8_modular_cockpit", hud);
        }

        // Estacoes montadas com o kit: chegando em terceira pessoa e docado.
        [UnityTest]
        public IEnumerator Capture_kit_stations()
        {
            if (!File.Exists(SlicePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(SlicePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            var visits = new[] { ("venera", "helix_institute", 420.0), ("cinturao", "meridian_depot", 480.0), ("centaurus", "ptolemy_ring", 1500.0) };
            foreach (var (sectorId, stationId, distance) in visits)
            {
                var sector = boot.galaxy.sectors.Find(s => s.id == sectorId);
                player.Sectors.Load(sector, null);
                yield return null;
                var station = player.Sectors.Stations.Find(s => s.DisplayId == stationId);
                if (!station) continue;
                var pos = station.Position + new Unity.Mathematics.double3(distance * 0.5, distance * 0.45, -distance);
                player.Ship.GetComponent<WorldAnchor>().SetWorld(pos);
                FloatingOrigin.Instance.Rebase(pos);
                yield return null;
                player.Ship.transform.rotation = Quaternion.LookRotation(station.transform.position - player.Ship.transform.position);
                player.Targets.Select(station);
                player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                yield return Shot("9_station_" + stationId, hud);
            }
            // Docado na ultima (o anel).
            var ring = player.Sectors.Stations.Find(s => s.DisplayId == "ptolemy_ring");
            if (ring && player.Docking.RestoreDocked(ring, -1))
            {
                yield return new WaitForSeconds(3f);
                yield return Shot("9_station_ring_docked", Object.FindAnyObjectByType<StationTerminal>().GetComponent<UIDocument>());
            }
        }

        // Mapa de Tau Ceti: sistema, com rota, e o zoom num setor com estacoes elevadas.
        [UnityTest]
        public IEnumerator Capture_map()
        {
            yield return LoadSlice();
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var map = Object.FindAnyObjectByType<SystemMapView>();
            var doc = map.GetComponent<UIDocument>();
            player.Route.SetDestination("centaurus", "ptolemy_ring");
            map.Open();
            yield return new WaitForSeconds(0.5f);
            yield return Shot("10_map_system", doc);            map.ShowSector(boot.galaxy.sectors.Find(s => s.id == "aster"));
            yield return new WaitForSeconds(0.8f);
            yield return Shot("11_map_sector_aster", doc);
            map.ShowSector(boot.galaxy.sectors.Find(s => s.id == "centaurus"), "ptolemy_ring");
            yield return new WaitForSeconds(0.8f);
            yield return Shot("12_map_sector_centaurus", doc);
            map.Close();
        }

        // Paineis: radar e painel interno em terceira pessoa; painel externo aberto no cockpit.
        [UnityTest]
        public IEnumerator Capture_panels()
        {
            yield return LoadSlice();
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            var panels = Object.FindAnyObjectByType<CockpitPanels>();
            GameMessages.Post("msg.route_set", "Magna");
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            panels.SetOpen(CockpitPanels.Side.Right);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("13_third_person_panels", hud);
            panels.SetOpen(CockpitPanels.Side.None);
            player.CameraRig.SetMode(CameraRig.Mode.Cockpit);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("14_cockpit_radar", hud);
            panels.SetTab(CockpitPanels.Side.Left, (int)CockpitPanels.LeftTab.Contacts);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("15_cockpit_left_panel", hud);
            panels.SetTab(CockpitPanels.Side.Right, (int)CockpitPanels.RightTab.Status);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("16_cockpit_right_panel", hud);
            panels.SetOpen(CockpitPanels.Side.Center);
            yield return new WaitForSeconds(1f);
            yield return Shot("16b_cockpit_center_focus", hud);
            // Fase 5: caixa de alerta no lugar do radar (armisticio).
            CriticalAlerts.Flash("alert.armistice", false, 10f);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("16c_cockpit_alert", hud);
            CriticalAlerts.Clear();
            panels.Close();
        }

        // Dobra guiada: alinhando, carregando e viajando.
        [UnityTest]
        public IEnumerator Capture_guided_warp()
        {
            yield return LoadSlice();
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            var target = player.Sectors.Stations.Find(s => s.DisplayId == "federal_aster");
            var ship = player.Ship.transform;
            var start = target.Position + new Unity.Mathematics.double3(0, 0, -2e6);
            player.Ship.GetComponent<WorldAnchor>().SetWorld(start);
            FloatingOrigin.Instance.Rebase(start);
            yield return null;
            ship.rotation = Quaternion.LookRotation(target.transform.position - ship.position);
            player.Targets.Select(target);
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            player.Warp.StartGuided();
            yield return new WaitForSeconds(2.5f);
            yield return Shot("17_guided_aligning", hud);
            yield return new WaitForSeconds(6f);
            yield return Shot("18_guided_charging", hud);
            player.CameraRig.SetMode(CameraRig.Mode.Cockpit);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("18b_guided_cockpit", hud);
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return new WaitForSeconds(12f);
            yield return Shot("19_guided_travel", hud);
        }

        // Asteroides: campo do Cinturao (rocha do kit com LOD) e rochas soltas em Aster.
        [UnityTest]
        public IEnumerator Capture_asteroids()
        {
            yield return LoadSlice();
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            var belt = boot.galaxy.sectors.Find(s => s.id == "cinturao");
            player.Sectors.Jump(belt, belt.gates[0].id);
            yield return null;
            var field = player.Sectors.Fields[0];
            var pos = field.Center + new Unity.Mathematics.double3(0, 400, -3500);
            player.Ship.GetComponent<WorldAnchor>().SetWorld(pos);
            FloatingOrigin.Instance.Rebase(pos);
            yield return null;
            var ship = player.Ship.transform;
            ship.rotation = Quaternion.LookRotation(field.Center.ToLocal(FloatingOrigin.Instance.Origin) - ship.position);
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("20_asteroid_field", hud);
            // Espaco aberto do Cinturao: as rochas soltas.
            var open = field.Center + new Unity.Mathematics.double3(2e5, 0, 2e5);
            player.Ship.GetComponent<WorldAnchor>().SetWorld(open);
            FloatingOrigin.Instance.Rebase(open);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("21_loose_asteroids", hud);
        }

        // Tema Terminal CRT: HUD, mapa, terminal docado e cabine, em fosforo verde e ambar.
        [UnityTest]
        public IEnumerator Capture_crt_theme()
        {
            string theme = PlayerPrefs.GetString("pulse.ui_theme", ""), phosphor = PlayerPrefs.GetString("pulse.ui_phosphor", "");
            UiTheme.Set("crt");
            foreach (var ph in UiTheme.Phosphors)
            {
                UiTheme.SetPhosphor(ph);
                yield return LoadSlice();
                var boot = Object.FindAnyObjectByType<GameBootstrap>();
                var player = boot.Player;
                var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
                GameMessages.Post("msg.route_set", "Magna");
                player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                yield return new WaitForSeconds(0.5f);
                yield return Shot($"30_crt_{ph}_hud", hud);
                var panels = Object.FindAnyObjectByType<CockpitPanels>();
                player.CameraRig.SetMode(CameraRig.Mode.Cockpit);
                yield return new WaitForSeconds(0.4f);
                yield return Shot($"31_crt_{ph}_cockpit", hud);
                panels.SetTab(CockpitPanels.Side.Right, (int)CockpitPanels.RightTab.Status);
                yield return new WaitForSeconds(0.8f);
                yield return Shot($"32_crt_{ph}_cockpit_panel", hud);
                panels.Close();
                var map = Object.FindAnyObjectByType<SystemMapView>();
                player.Route.SetDestination("centaurus", "ptolemy_ring");
                map.Open();
                yield return new WaitForSeconds(0.5f);
                yield return Shot($"33_crt_{ph}_map", map.GetComponent<UIDocument>());
                map.ShowSector(boot.galaxy.sectors.Find(s => s.id == "aster"));
                yield return new WaitForSeconds(0.8f);
                yield return Shot($"34_crt_{ph}_map_sector", map.GetComponent<UIDocument>());
                map.Close();
                player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                Assert.IsTrue(player.Docking.RestoreDocked(player.Sectors.Stations[0], -1), "doca livre");
                yield return new WaitForSeconds(3f);
                yield return Shot($"35_crt_{ph}_terminal", Object.FindAnyObjectByType<StationTerminal>().GetComponent<UIDocument>());
            }
            if (File.Exists(MenuPath))
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(MenuPath, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                yield return null;
                yield return Shot("36_crt_amber_menu", Object.FindAnyObjectByType<MainMenu>().GetComponent<UIDocument>());
            }
            PlayerPrefs.SetString("pulse.ui_theme", theme);
            PlayerPrefs.SetString("pulse.ui_phosphor", phosphor);
        }

        // Planetas com as texturas geradas, vistos do lado do sol; e o sol de frente (reflexo de lente).
        [UnityTest]
        public IEnumerator Capture_planets()
        {
            yield return LoadSlice();
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            foreach (var id in new[] { "aster", "venera", "nymora", "centaurus", "glacio", "nulus" })
            {
                var sector = boot.galaxy.sectors.Find(s => s.id == id);
                player.Sectors.Jump(sector, sector.gates[0].id);
                yield return null;
                var body = Object.FindObjectsByType<CelestialBody>(FindObjectsSortMode.None).First(b => b.Id == id);
                var sun = ((Vector3)sector.sunDirection).normalized;
                var dir = (sun + Vector3.Cross(sun, Vector3.up).normalized * 0.8f).normalized;
                var pos = body.Position + (Unity.Mathematics.double3)(Unity.Mathematics.float3)(dir * (float)(body.Radius * 3.2));
                player.Ship.GetComponent<WorldAnchor>().SetWorld(pos);
                FloatingOrigin.Instance.Rebase(pos);
                yield return null;
                var ship = player.Ship.transform;
                // A nave volta para a mira do jogador: aponta para o corpo a cada quadro e encaixa a camera.
                for (int f = 0; f < 40; f++)
                {
                    ship.rotation = Quaternion.LookRotation(body.Position.ToLocal(FloatingOrigin.Instance.Origin) - ship.position);
                    player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                    yield return null;
                }
                yield return Shot("40_planet_" + id, null);
                if (id == "centaurus")
                {
                    ship.rotation = Quaternion.LookRotation(sun + Vector3.up * 0.05f);
                    yield return new WaitForSeconds(0.4f);
                    yield return Shot("41_sun_flare", null);
                }
                if (id == "aster")
                {
                    // Lua de perto (textura 4K).
                    var moon = Object.FindObjectsByType<CelestialBody>(FindObjectsSortMode.None).First(b => b.Id == "luna");
                    var mpos = moon.Position + (Unity.Mathematics.double3)(Unity.Mathematics.float3)(dir * (float)(moon.Radius * 1.6));
                    player.Ship.GetComponent<WorldAnchor>().SetWorld(mpos);
                    FloatingOrigin.Instance.Rebase(mpos);
                    yield return null;
                    for (int f = 0; f < 40; f++)
                    {
                        ship.rotation = Quaternion.LookRotation(moon.Position.ToLocal(FloatingOrigin.Instance.Origin) - ship.position);
                        player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                        yield return null;
                    }
                    yield return Shot("40b_moon_luna", null);
                }
            }
        }

        // Tela de carregamento (boot CRT) entre o menu e o jogo; confere que ela some depois que o jogo montou.
        [UnityTest]
        public IEnumerator Capture_loading_screen()
        {
            if (!File.Exists(MenuPath)) Assert.Ignore("Cena MainMenu ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            typeof(MainMenu).GetField("noticeShown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, true);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(MenuPath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            LoadingScreen.Load(MainMenu.GameScene);
            float start = Time.realtimeSinceStartup;
            for (int i = 0; i < 12; i++) yield return null;
            var doc = GameObject.Find("LoadingScreen").GetComponent<UIDocument>();
            yield return Shot("60_loading_early", doc);
            for (int i = 0; i < 40 && LoadingScreen.Busy; i++) yield return null;
            if (LoadingScreen.Busy) yield return Shot("61_loading_late", doc);
            while (LoadingScreen.Busy && Time.realtimeSinceStartup - start < 60f) yield return null;
            Assert.IsFalse(LoadingScreen.Busy, "a tela de carregamento sumiu");
            Assert.IsNotNull(Object.FindAnyObjectByType<GameBootstrap>(), "o jogo carregou");
        }

        // Identidade cassette futurism: menu principal, pausa, manual de voo, terminal com logo, mapa e HUD.
        [UnityTest]
        public IEnumerator Capture_identity()
        {
            string theme = PlayerPrefs.GetString("pulse.ui_theme", ""), phosphor = PlayerPrefs.GetString("pulse.ui_phosphor", "");
            UiTheme.Set("crt");
            UiTheme.SetPhosphor("amber");
            if (File.Exists(MenuPath))
            {
                typeof(MainMenu).GetField("noticeShown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, true);
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(MenuPath, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                yield return null;
                yield return Shot("50_id_main_menu", Object.FindAnyObjectByType<MainMenu>().GetComponent<UIDocument>());
            }
            yield return LoadSlice();
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("51_id_hud_station", hud);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            yield return Shot("52_id_pause", pause.GetComponent<UIDocument>());
            pause.Close();
            pause.OpenAt(PauseMenu.Page.HowTo);
            yield return Shot("53_id_manual", pause.GetComponent<UIDocument>());
            pause.Close();
            var map = Object.FindAnyObjectByType<SystemMapView>();
            map.ShowSector(boot.galaxy.sectors.Find(s => s.id == "aster"), "gollner");
            yield return new WaitForSeconds(0.8f);
            yield return Shot("54_id_map_station", map.GetComponent<UIDocument>());
            map.Close();
            // Guia de pouso: pede doca perto da estacao e olha para a plataforma concedida.
            var gollner = player.Sectors.Stations[0];
            var near = gollner.Position + new Unity.Mathematics.double3(0, 400, -1500);
            player.Ship.GetComponent<WorldAnchor>().SetWorld(near);
            FloatingOrigin.Instance.Rebase(near);
            yield return null;
            player.Docking.RequestDock();
            yield return null;
            if (player.Docking.Dock)
            {
                player.Ship.transform.rotation = Quaternion.LookRotation(player.Docking.Dock.transform.position - player.Ship.transform.position);
                yield return new WaitForSeconds(0.6f);
                yield return Shot("56_id_dock_guide", hud);
            }
            player.Docking.ResetToFree();
            Assert.IsTrue(player.Docking.RestoreDocked(gollner, -1), "doca livre");
            var terminalDoc = Object.FindAnyObjectByType<StationTerminal>().GetComponent<UIDocument>();
            yield return new WaitForSeconds(2.1f);
            yield return Shot("57_id_welcome", terminalDoc);
            yield return new WaitForSeconds(1.6f);
            yield return Shot("55_id_terminal", terminalDoc);
            PlayerPrefs.SetString("pulse.ui_theme", theme);
            PlayerPrefs.SetString("pulse.ui_phosphor", phosphor);
        }

        static IEnumerator LoadSlice()
        {
            if (!File.Exists(SlicePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(SlicePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Capture_main_menu()
        {
            if (!File.Exists(MenuPath)) Assert.Ignore("Cena MainMenu ainda nao gerada");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(MenuPath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var menu = Object.FindAnyObjectByType<MainMenu>().GetComponent<UIDocument>();
            yield return Shot("6_main_menu", menu);
        }

        // Configuracoes em abas (ALPHA 1): idioma, grafico e audio.
        [UnityTest]
        public IEnumerator Capture_settings()
        {
            if (!File.Exists(MenuPath)) Assert.Ignore("Cena MainMenu ainda nao gerada");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(MenuPath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var menu = Object.FindAnyObjectByType<MainMenu>();
            var notice = menu.GetComponent<UIDocument>().rootVisualElement.Q(className: "pause-overlay");
            if (notice != null) notice.style.display = DisplayStyle.None;
            var options = typeof(MainMenu).GetField("options", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(menu);
            typeof(MainMenu).GetMethod("Show", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(menu, new[] { options });
            string[] names = { "80_settings_language", "81_settings_graphics", "82_settings_audio" };
            for (int i = 0; i < names.Length; i++)
            {
                SettingsTabs.Show(i);
                yield return null;
                yield return Shot(names[i], menu.GetComponent<UIDocument>());
            }
        }

        // ALPHA 1 (post e pagina): estacoes de cada corporacao vistas de fora e o terminal em cada aba (estaleiro).
        [UnityTest]
        public IEnumerator Capture_alpha1()
        {
            if (!File.Exists(SlicePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(SlicePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            var visits = new[] { "magna", "gollner", "cinturao_central", "centaurus_ii_yard", "federal_aster", "apollo", "halden_foundry", "sentinela_base" };
            foreach (var id in visits)
            {
                var found = boot.galaxy.FindStation(id);
                if (found == null) continue;
                if (player.Sectors.Current != found.Value.sector) { player.Sectors.Load(found.Value.sector, null); yield return null; }
                var station = player.Sectors.Stations.Find(s => s.DisplayId == id);
                if (!station) continue;
                var size = 0f;
                foreach (var r in station.GetComponentsInChildren<MeshRenderer>()) size = Mathf.Max(size, r.bounds.size.magnitude);
                double d = Mathf.Clamp(size * 0.75f, 250f, 1400f);
                var pos = station.Position + new Unity.Mathematics.double3(d * 0.55, d * 0.4, -d);
                player.Ship.GetComponent<WorldAnchor>().SetWorld(pos);
                FloatingOrigin.Instance.Rebase(pos);
                yield return null;
                player.Ship.transform.rotation = Quaternion.LookRotation(station.transform.position - player.Ship.transform.position);
                player.Targets.Select(station);
                player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("70_corp_" + id, hud);
            }

            // Docado na estacao federal (tem estaleiro): terminal aberto direto, aba por aba.
            var aster = boot.galaxy.FindStation("federal_aster");
            if (aster != null && player.Sectors.Current != aster.Value.sector) { player.Sectors.Load(aster.Value.sector, null); yield return null; }
            var federal = player.Sectors.Stations.Find(s => s.DisplayId == "federal_aster");
            if (federal && player.Docking.RestoreDocked(federal, -1))
            {
                yield return new WaitForSeconds(2f);
                var term = Object.FindAnyObjectByType<StationTerminal>();
                term.Open();
                var doc = term.GetComponent<UIDocument>();
                var select = typeof(StationTerminal).GetMethod("SelectTab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var tabType = typeof(StationTerminal).GetNestedType("Tab", System.Reflection.BindingFlags.NonPublic);
                foreach (var (tab, file) in new[] { ("Market", "71_terminal_market"), ("Contracts", "72_terminal_contracts"), ("Services", "73_terminal_services"),
                             ("Shipyard", "74_terminal_shipyard"), ("Storage", "75_terminal_storage") })
                {
                    select.Invoke(term, new[] { System.Enum.Parse(tabType, tab) });
                    yield return new WaitForSeconds(tab == "Shipyard" ? 1.5f : 0.3f);
                    yield return Shot(file, doc);
                }
            }
        }

        // Camera numa textura, interface (o painel do documento) em outra, e as duas somadas num PNG.
        static IEnumerator Shot(string name, UIDocument ui)
        {
            // Os paineis de terceira pessoa ficam num documento proprio (ShipPanels): entram na foto junto.
            var extra = GameObject.Find("ShipPanels");
            var docs = new System.Collections.Generic.List<UIDocument> { ui };
            if (extra && ui && extra.GetComponent<UIDocument>().panelSettings != ui.panelSettings) docs.Add(extra.GetComponent<UIDocument>());
            yield return ShotMany(name, docs);
        }

        // Camera numa textura, cada interface (painel do documento) em outra, e tudo somado num PNG.
        static IEnumerator ShotMany(string name, System.Collections.Generic.List<UIDocument> uis)
        {
            yield return null;
            yield return null;
            var cam = Camera.main;
            var scene = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            var overlays = new System.Collections.Generic.List<(PanelSettings panel, RenderTexture rt)>();
            foreach (var ui in uis)
            {
                var panel = ui ? ui.panelSettings : null;
                if (!panel || overlays.Exists(o => o.panel == panel)) continue;
                var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                panel.clearColor = true;
                panel.colorClearValue = Color.clear;
                panel.targetTexture = rt;
                overlays.Add((panel, rt));
            }
            for (int i = 0; i < 4; i++) yield return null;

            cam.targetTexture = scene;
            cam.Render();
            cam.targetTexture = null;
            var frame = Read(scene);
            var a = frame.GetPixels();
            // Ordem dos paineis: o de menor sortingOrder embaixo.
            overlays.Sort((x, y) => x.panel.sortingOrder.CompareTo(y.panel.sortingOrder));
            foreach (var (panel, rt) in overlays)
            {
                var top = Read(rt);
                var b = top.GetPixels();
                for (int i = 0; i < a.Length; i++)
                {
                    float k = b[i].a;
                    a[i] = new Color(a[i].r * (1f - k) + b[i].r * k, a[i].g * (1f - k) + b[i].g * k, a[i].b * (1f - k) + b[i].b * k, 1f);
                }
                panel.targetTexture = null;
                panel.clearColor = false;
                Object.Destroy(top);
                rt.Release();
            }
            frame.SetPixels(a);
            frame.Apply();
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), frame.EncodeToPNG());
            Object.Destroy(frame);
            scene.Release();
            yield return null;
        }

        static Texture2D Read(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }
    }
}
#endif
