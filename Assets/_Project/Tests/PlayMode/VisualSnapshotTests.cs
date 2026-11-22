#if UNITY_EDITOR
using System.Collections;
using System.IO;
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
            yield return new WaitForSeconds(12f);
            yield return Shot("19_guided_travel", hud);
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

        // Camera numa textura, interface (o painel do documento) em outra, e as duas somadas num PNG.
        static IEnumerator Shot(string name, UIDocument ui)
        {
            yield return null;
            yield return null;
            var cam = Camera.main;
            var scene = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            var overlay = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32);
            var panel = ui ? ui.panelSettings : null;
            if (panel)
            {
                panel.clearColor = true;
                panel.colorClearValue = Color.clear;
                panel.targetTexture = overlay;
            }
            for (int i = 0; i < 4; i++) yield return null;

            cam.targetTexture = scene;
            cam.Render();
            cam.targetTexture = null;
            var frame = Read(scene);
            if (panel)
            {
                var top = Read(overlay);
                var a = frame.GetPixels();
                var b = top.GetPixels();
                for (int i = 0; i < a.Length; i++)
                {
                    float k = b[i].a;
                    a[i] = new Color(a[i].r * (1f - k) + b[i].r * k, a[i].g * (1f - k) + b[i].g * k, a[i].b * (1f - k) + b[i].b * k, 1f);
                }
                frame.SetPixels(a);
                frame.Apply();
                panel.targetTexture = null;
                panel.clearColor = false;
                Object.Destroy(top);
            }
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), frame.EncodeToPNG());
            Object.Destroy(frame);
            scene.Release();
            overlay.Release();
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
