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

        // Troca de visao (2026-11-28): terceira pessoa, cabine e de volta, para conferir a camera da cabine.
        [UnityTest]
        public IEnumerator Capture_view_toggle()
        {
            GameBootstrap.OverrideShip = UnityEditor.AssetDatabase.LoadAssetAtPath<ShipModelDef>("Assets/_Project/Data/Ships/Model_heavy_duty_daddy.asset");
            yield return LoadSlice();
            GameBootstrap.OverrideShip = null;
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return Shot("vt_1_third", hud);
            player.CameraRig.SetMode(CameraRig.Mode.Cockpit);
            yield return new WaitForSeconds(1f);
            yield return Shot("vt_2_cockpit", hud);
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return new WaitForSeconds(1f);
            yield return Shot("vt_3_third_again", hud);
            // Docada (camera externa), como no print do autor.
            var station = player.Sectors.Stations[0];
            player.CameraRig.SetMode(CameraRig.Mode.Cockpit);
            yield return null;
            Assert.IsTrue(player.Docking.RestoreDocked(station, -1));
            yield return new WaitForSeconds(9f);
            var term = Object.FindAnyObjectByType<StationTerminal>();
            if (term && term.IsOpen && !term.Minimized) term.ToggleMinimized();
            yield return new WaitForSeconds(0.5f);
            yield return Shot("vt_4_docked", hud);
            var extra = new System.Text.StringBuilder();
            foreach (var r in player.Ship.GetComponentsInChildren<Renderer>())
                if (r.enabled && r.gameObject.layer == 0 && r.name != "Magna_Heavy_Duty_Daddy_Model") { extra.Append(r.name).Append(" | "); r.enabled = false; }
            Debug.Log("[ViewToggle] desenhados alem do casco: " + extra);
            yield return Shot("vt_5_docked_hull_only", hud);
            int stuck = 0;
            int layer = LayerMask.NameToLayer(CockpitCamera.LayerName);
            foreach (var t in player.Ship.GetComponentsInChildren<Transform>(true)) if (t.gameObject.layer == layer) stuck++;
            Debug.Log($"[ViewToggle] pecas presas na camada da cabine: {stuck}");
        }

        // Cabine olhando Aster de varios angulos (2026-11-28: o planeta sumia atras do ceu conforme a direcao; agora a
        // cabine tem camera propria).
        [UnityTest]
        public IEnumerator Capture_cockpit_planet()
        {
            if (!File.Exists(SlicePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(SlicePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var ship = player.Ship.transform;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            var planet = GameObject.Find("aster").GetComponent<ScaledProxy>();
            player.CameraRig.SetMode(CameraRig.Mode.Cockpit);
            foreach (var yaw in new[] { 0f, 12f, 24f, -18f })
            {
                var body = ship.GetComponent<Rigidbody>();
                if (body) { body.isKinematic = true; body.angularVelocity = Vector3.zero; }
                var rot = Quaternion.LookRotation(planet.Visual.position - ship.position) * Quaternion.Euler(-6f, yaw, 0f);
                ship.rotation = rot;
                if (body) body.rotation = rot;
                yield return Shot($"cockpit_planet_{yaw:0}", hud);
            }
        }

        // Fumaca volumetrica do Refugio de Kessel (2026-11-28): de fora e de dentro (cabine).
        [UnityTest]
        public IEnumerator Capture_pirate_smoke()
        {
            yield return LoadSlice();
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            var glacio = boot.galaxy.sectors.First(s => s.id == "cinturao"); // o Refugio mudou para o Cinturao (2026-11-30)
            player.Sectors.Jump(glacio, glacio.gates[0].id);
            yield return null;
            var den = player.Sectors.Stations.First(st => st && st.DisplayId == "kessel_den");
            var anchor = player.Ship.GetComponent<WorldAnchor>();
            var body = player.Ship.GetComponent<Rigidbody>();
            if (body) body.isKinematic = true;
            int n = 0;
            foreach (var (offset, mode) in new[] { (new Vector3(0f, 250f, -1400f), CameraRig.Mode.ThirdPerson), (new Vector3(300f, 40f, -700f), CameraRig.Mode.ThirdPerson),
                         (new Vector3(-150f, 10f, -380f), CameraRig.Mode.Cockpit) })
            {
                var at = den.transform.TransformPoint(offset);
                anchor.SetWorld(FloatingOrigin.Instance.ToWorld(at));
                yield return null;
                var rot = Quaternion.LookRotation(den.transform.position - player.Ship.transform.position);
                player.Ship.transform.rotation = rot;
                if (body) body.rotation = rot;
                player.CameraRig.SetMode(mode);
                yield return new WaitForSeconds(0.3f);
                yield return Shot($"pirate_smoke_{n++}", hud);
            }
        }

        // Uma nave do POLYGON (2026-12-01: a Duval Light; as do pacote HiRez sairam) em terceira pessoa e no cockpit.
        [UnityTest]
        public IEnumerator Capture_modular_ship()
        {
            var model = UnityEditor.AssetDatabase.LoadAssetAtPath<ShipModelDef>("Assets/_Project/Data/Ships/Model_duval_light.asset");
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

        // Apollo nova (pecas POLYGON, 2026-11-26): chegando, docada na plataforma P e na M.
        // Portais (2026-11-30): ativo de frente, um anuncio do GateAds e o portal desativado de Nulus (Epsilon Eridani).
        [UnityTest]
        public IEnumerator Capture_gates()
        {
            yield return LoadSlice();
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            var gate = player.Sectors.Gates.First(g => g);
            var eye = new GameObject("GateEye").transform;
            eye.SetParent(gate.transform, false);
            eye.localRotation = Quaternion.Euler(0f, 180f, 0f);
            yield return LookAtScreen(player, eye, 3500f);
            yield return Shot("95a_gate_active", hud);
            var ad = gate.GetComponentsInChildren<AdScreen>().First(a => a.GetComponentInParent<AdBoard>());
            yield return LookAtScreen(player, ad.transform, 260f);
            yield return Shot("95b_gate_ad", hud);
            Object.Destroy(eye.gameObject);
            var nulus = boot.galaxy.sectors.First(s => s.id == "nulus");
            player.Sectors.Jump(nulus, nulus.gates[0].id);
            yield return null;
            var dormant = Object.FindObjectsByType<JumpGate>(FindObjectsSortMode.None).First(g => g.Dormant);
            eye = new GameObject("GateEye").transform;
            eye.SetParent(dormant.transform, false);
            eye.localRotation = Quaternion.Euler(0f, 180f, 0f);
            yield return LookAtScreen(player, eye, 3500f);
            yield return Shot("95c_gate_dormant", hud);
            Object.Destroy(eye.gameObject);
        }

        // Pacotes visuais (2026-12-01): a estacao principal de cada setor com a nave na frente, o sol de lado, e o
        // planeta. PF_SHOT_TAG prefixa os arquivos para comparar antes e depois.
        [UnityTest]
        public IEnumerator Capture_visual_pass()
        {
            yield return LoadSlice();
            string tag = System.Environment.GetEnvironmentVariable("PF_SHOT_TAG") ?? "vis";
            if (System.Environment.GetEnvironmentVariable("PF_NO_TAA") == "1") GraphicsOptions.TemporalAA = false;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var ship = player.Ship.transform;
            var only = System.Environment.GetEnvironmentVariable("PF_SECTORS");
            foreach (var id in (only ?? "aster,venera,glacio,cinturao,nulus").Split(','))
            {
                var sector = boot.galaxy.sectors.Find(s => s.id == id);
                player.Sectors.Jump(sector, sector.gates[0].id);
                yield return null;
                yield return null;
                var station = player.Sectors.Stations.FirstOrDefault(s => s && s.DisplayId == id + "_federal_station") ?? player.Sectors.Stations.FirstOrDefault(s => s);
                if (!station) continue;
                var bounds = new Bounds(station.transform.position, Vector3.zero);
                foreach (var r in station.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
                var sun = ((Vector3)sector.sunDirection).normalized;
                var side = Vector3.Cross(sun, Vector3.up).normalized;
                var dir = (sun + side * 0.6f + Vector3.up * 0.3f).normalized;
                // Pela posicao de mundo da estacao (o transform da nave ainda nao acompanha o salto neste quadro).
                var off = bounds.center - station.transform.position + dir * Mathf.Max(400f, bounds.extents.magnitude * 1.5f);
                var world = station.GetComponent<WorldAnchor>().World + new Unity.Mathematics.double3(off.x, off.y, off.z);
                player.Ship.GetComponent<WorldAnchor>().SetWorld(world);
                FloatingOrigin.Instance.Rebase(world);
                yield return null;
                bounds = new Bounds(station.transform.position, Vector3.zero);
                foreach (var r in station.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
                for (int f = 0; f < 30; f++)
                {
                    ship.rotation = Quaternion.LookRotation(bounds.center - ship.position) * Quaternion.Euler(4f, 14f, 0f);
                    player.Ship.GetComponent<Rigidbody>().rotation = ship.rotation;
                    player.Ship.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                    player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                    yield return null;
                }
                var sunLight = RenderSettings.sun;
                Debug.Log($"[VisPass] {id}: estacao {station.DisplayId} raio {bounds.extents.magnitude:0} dist {(bounds.center - ship.position).magnitude:0} sol {(sunLight ? sunLight.intensity : -1):0.00} {(sunLight ? sunLight.color : Color.clear)}");
                yield return Shot($"{tag}_{id}_station", null);
                // Contra o sol, com a estacao na frente dele: raios de luz recortados pela estrutura.
                if (System.Environment.GetEnvironmentVariable("PF_RAYS") == "1")
                {
                    var back = -sun * Mathf.Max(500f, bounds.extents.magnitude * 2.2f) + Vector3.up * bounds.extents.magnitude * 0.15f;
                    var rw = station.GetComponent<WorldAnchor>().World + new Unity.Mathematics.double3(back.x, back.y, back.z);
                    player.Ship.GetComponent<WorldAnchor>().SetWorld(rw);
                    FloatingOrigin.Instance.Rebase(rw);
                    yield return null;
                    for (int f = 0; f < 30; f++)
                    {
                        ship.rotation = Quaternion.LookRotation(sun);
                        player.Ship.GetComponent<Rigidbody>().rotation = ship.rotation;
                        player.Ship.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                        player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                        yield return null;
                    }
                    yield return Shot($"{tag}_{id}_rays", null);
                    GraphicsOptions.SunRays = false;
                    yield return Shot($"{tag}_{id}_rays_off", null);
                    GraphicsOptions.SunRays = true;
                }
                // Contra o sol: o casco pega a cor do ceu nos reflexos.
                ship.rotation = Quaternion.LookRotation((-sun + Vector3.Cross(sun, Vector3.up).normalized * 0.9f).normalized);
                player.Ship.GetComponent<Rigidbody>().rotation = ship.rotation;
                for (int f = 0; f < 20; f++) { player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson); yield return null; }
                yield return Shot($"{tag}_{id}_ship", null);
            }
            // Planetas vistos de lado (metade dia, metade noite): terminador, por do sol e luzes de cidade.
            foreach (var id in (System.Environment.GetEnvironmentVariable("PF_PLANETS") ?? "aster,centaurus").Split(','))
            {
                var sector = boot.galaxy.sectors.Find(s => s.id == id);
                player.Sectors.Jump(sector, sector.gates[0].id);
                yield return null;
                var body = Object.FindObjectsByType<CelestialBody>(FindObjectsSortMode.None).First(b => b.Id == id);
                var sun = ((Vector3)sector.sunDirection).normalized;
                var dir = (Vector3.Cross(sun, Vector3.up).normalized + sun * 0.15f).normalized;
                var pos = body.Position + (Unity.Mathematics.double3)(Unity.Mathematics.float3)(dir * (float)(body.Radius * 2.6));
                player.Ship.GetComponent<WorldAnchor>().SetWorld(pos);
                FloatingOrigin.Instance.Rebase(pos);
                yield return null;
                for (int f = 0; f < 40; f++)
                {
                    ship.rotation = Quaternion.LookRotation(body.Position.ToLocal(FloatingOrigin.Instance.Origin) - ship.position);
                    player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                    yield return null;
                }
                yield return Shot($"{tag}_{id}_terminator", null);
                if (body.Rock)
                {
                    // Dentro do halo, perto de uma rocha: quantas viraram asteroides e quantas tem minerio.
                    var halo = Object.FindObjectsByType<Asteroid>(FindObjectsSortMode.None).Where(x => x.name == "HaloAsteroid").ToList();
                    Debug.Log($"[Halo] {id}: {halo.Count} asteroides do halo por perto, {halo.Count(x => x.HasResource)} com minerio"); var fog = GameObject.Find("RockFog"); var sc = Object.FindAnyObjectByType<AsteroidScatter>(); Debug.Log($"[Halo] nevoa {(fog ? fog.transform.position + " escala " + fog.transform.lossyScale.x + " ativa " + fog.GetComponent<Renderer>().enabled + " dust " + GraphicsOptions.FieldDust : "nenhuma")} cam {Camera.main.transform.position} far {Camera.main.farClipPlane} rochas {(sc ? sc.RockCount : -1)} halo0 {(halo.Count > 0 ? halo[0].transform.position.ToString() : "-")}");
                    var inner = body.Position + (Unity.Mathematics.double3)(Unity.Mathematics.float3)(dir * (float)(body.Radius * 1.5));
                    player.Ship.GetComponent<WorldAnchor>().SetWorld(inner);
                    FloatingOrigin.Instance.Rebase(inner);
                    for (int f = 0; f < 40; f++)
                    {
                        ship.rotation = Quaternion.LookRotation(body.Position.ToLocal(FloatingOrigin.Instance.Origin) - ship.position);
                        player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                        yield return null;
                    }
                    halo = Object.FindObjectsByType<Asteroid>(FindObjectsSortMode.None).Where(x => x.name == "HaloAsteroid").ToList();
                    Debug.Log($"[Halo] {id} a 1,5 raio: {halo.Count} asteroides do halo por perto, {halo.Count(x => x.HasResource)} com minerio");
                    yield return Shot($"{tag}_{id}_halo", null);
                    var fogR = GameObject.Find("RockFog").GetComponent<Renderer>(); fogR.enabled = false;
                    yield return Shot($"{tag}_{id}_halo_nofog", null);
                    fogR.enabled = true;
                }
            }
        }

        // Nave a uma distancia da tela, de frente para ela (a tela olha para -Z local).
        static IEnumerator LookAtScreen(PlayerContext player, Transform screen, float dist)
        {
            var ship = player.Ship.transform;
            var at = screen.position - screen.forward * dist + Vector3.down * 10f;
            var delta = at - ship.position;
            var world = player.Ship.GetComponent<WorldAnchor>().World + new Unity.Mathematics.double3(delta.x, delta.y, delta.z);
            player.Ship.GetComponent<WorldAnchor>().SetWorld(world);
            FloatingOrigin.Instance.Rebase(world);
            yield return null;
            ship.rotation = Quaternion.LookRotation(screen.position - ship.position);
            player.Ship.GetComponent<Rigidbody>().rotation = ship.rotation;
            player.Ship.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            yield return new WaitForSeconds(1.5f);
        }

        // Covil pirata com as telas vandalizadas (2026-11-27).
        [UnityTest]
        public IEnumerator Capture_pirate_ads()
        {
            yield return LoadSlice();
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            var glacio = Object.FindAnyObjectByType<GameBootstrap>().galaxy.sectors.First(s => s.id == "cinturao"); // Refugio no Cinturao (2026-11-30)
            player.Sectors.Jump(glacio, glacio.gates[0].id);
            yield return null;
            var den = player.Sectors.Stations.First(st => st && st.DisplayId == "kessel_den");
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            var screens = den.GetComponentsInChildren<AdScreen>();
            yield return LookAtScreen(player, screens[0].transform, 140f);
            yield return Shot("98_pirate_ad", hud);
            yield return LookAtScreen(player, screens[^1].transform, 90f);
            yield return Shot("98b_pirate_ad_vertical", hud);

            // Boas-vindas do covil (playtest ALPHA 2): comeca federal, e invadida e abre o terminal vermelho.
            Assert.IsTrue(player.Docking.RestoreDocked(den, 0), "doca livre no covil");
            var terminalDoc = Object.FindAnyObjectByType<StationTerminal>().GetComponent<UIDocument>();
            var term = Object.FindAnyObjectByType<StationTerminal>();
            if (!term.IsOpen) term.OpenWithWelcome();
            yield return new WaitForSecondsRealtime(1.9f);
            yield return Shot("99a_pirate_welcome_federal", terminalDoc);
            yield return new WaitForSecondsRealtime(1.4f);
            yield return Shot("99b_pirate_welcome_hacked", terminalDoc);
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Shot("99c_pirate_welcome_name", terminalDoc);
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Shot("99d_pirate_terminal_red", terminalDoc);
            player.Docking.Undock();
            // O Covil Negro saiu do jogo (2026-11-30): o entreposto pirata "Restroom" vira depois.
        }

        // Telas de terminal ambar da cabine (2026-11-27): olhando para os consoles laterais e a moldura da esquerda.
        [UnityTest]
        public IEnumerator Capture_cockpit_terminals()
        {
            yield return LoadSlice();
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            player.CameraRig.SetMode(CameraRig.Mode.Cockpit);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("99a_cockpit_front", hud);
            var cam = player.CameraRig.transform;
            player.CameraRig.enabled = false;
            var ship = player.Ship.transform;
            foreach (var (name, pitch, yaw) in new[] { ("99b_cockpit_left", 35f, -70f), ("99c_cockpit_right", 35f, 70f), ("99d_cockpit_frame", 30f, -38f) })
            {
                cam.rotation = ship.rotation * Quaternion.Euler(pitch, yaw, 0f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(name, hud);
            }
            player.CameraRig.enabled = true;
        }

        // Pouso em primeira pessoa (2026-11-27): a camera nao atravessa a cabine; corta por tras do efeito de monitor
        // (linha, tela ambar com o nome da camera, abre ja de fora). Na decolagem volta para a cabine do mesmo jeito.
        [UnityTest]
        public IEnumerator Capture_view_switch()
        {
            yield return LoadSlice();
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            var apollo = player.Sectors.Stations.Find(s => s.DisplayId == "apollo");
            var near = apollo.Position + new Unity.Mathematics.double3(0, 300, -900);
            player.Ship.GetComponent<WorldAnchor>().SetWorld(near);
            FloatingOrigin.Instance.Rebase(near);
            yield return null;
            player.CameraRig.SetMode(CameraRig.Mode.Cockpit);
            player.Docking.RequestDock();
            yield return null;
            Assert.IsNotNull(player.Docking.Dock, "doca concedida");
            var pad = player.Docking.Dock.transform;
            var above = pad.position + pad.up * 40f;
            player.Ship.GetComponent<WorldAnchor>().SetWorld(FloatingOrigin.Instance.ToWorld(above));
            player.Ship.transform.rotation = Quaternion.LookRotation(pad.forward, pad.up);
            player.Ship.GetComponent<Rigidbody>().rotation = player.Ship.transform.rotation;
            float t0 = Time.unscaledTime;
            while (player.Docking.Current != DockingAutopilot.Phase.Landing && Time.unscaledTime - t0 < 5f) yield return null;
            Assert.AreEqual(DockingAutopilot.Phase.Landing, player.Docking.Current, "pouso comecou");
            yield return new WaitForSecondsRealtime(0.12f);
            yield return Shot("98a_switch_line", hud);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(CameraRig.Mode.Dock, player.CameraRig.CurrentMode, "cortou para a camera de fora");
            yield return Shot("98b_switch_screen", hud);
            yield return new WaitForSecondsRealtime(0.32f);
            yield return Shot("98c_switch_open", hud);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("98d_switch_landing", hud);
        }

        // Propulsores (2026-11-26): chama, brilho e esteira com a nave acelerando; lampejo das luzes das asas.
        [UnityTest]
        public IEnumerator Capture_thrusters()
        {
            yield return LoadSlice();
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            var hud = Object.FindAnyObjectByType<ScreenHud>().GetComponent<UIDocument>();
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("89_thrusters_cold", hud); // parado: boca do motor escura
            player.Ship.ThrottleOverride = 1f;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("89b_thrusters_heating", hud); // esquentando: chama abaixo de 50%, sem rastro
            yield return new WaitForSeconds(2.4f);
            yield return Shot("90_thrusters_behind", hud);
            // Curva para a direita: o jato e a esteira devem fazer curva (ficam no espaco), a chama segue o bocal.
            player.Ship.AimOverride = (player.Ship.transform.forward + player.Ship.transform.right * 1.2f).normalized;
            yield return new WaitForSeconds(1.2f);
            yield return Shot("90b_thrusters_turning", hud);
            player.Ship.AimOverride = null;
            player.CameraRig.SetMode(CameraRig.Mode.Showcase);
            yield return new WaitForSeconds(9f); // a vitrine gira ate ficar de lado/atras
            yield return Shot("91_thrusters_side", hud);
            yield return new WaitForSeconds(2.5f);
            yield return Shot("92_thrusters_rear_side", hud);
            // Espera um lampejo das luzes das asas.
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                bool flash = false;
                foreach (var r in player.Ship.GetComponentsInChildren<MeshRenderer>())
                    if (r.name == "NavGlow" && r.enabled) flash = true;
                if (flash) break;
                yield return null;
            }
            yield return Shot("93_nav_lights", hud);
            player.Ship.ThrottleOverride = null;
            // Riscos da dobra (poeira esticada com cores), ligados a forca so para a foto.
            var streaks = Object.FindAnyObjectByType<SpaceDust>();
            if (streaks)
            {
                streaks.PreviewWarp = true;
                player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                yield return new WaitForSeconds(1.5f);
                yield return Shot("94_warp_streaks", hud);
                player.CameraRig.SetMode(CameraRig.Mode.Cockpit);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("95_warp_streaks_cockpit", hud);
            }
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
            yield return new WaitForSeconds(1.5f);
            var scatter = Object.FindAnyObjectByType<AsteroidScatter>();
            Debug.Log($"[Snapshot] rochas soltas: {(scatter ? scatter.RockCount : -1)} · pronto {AsteroidLooks.Ready}");
            yield return Shot("21_loose_asteroids", hud);
        }

        // Pacote visual 4 (2026-12-01): poeira dos campos de asteroides, de fora (de lado para o sol) e de dentro
        // (olhando para o sol), com e sem a poeira.
        [UnityTest]
        public IEnumerator Capture_field_dust()
        {
            yield return LoadSlice();
            string tag = System.Environment.GetEnvironmentVariable("PF_SHOT_TAG") ?? "dust";
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var ship = player.Ship.transform;
            foreach (var sector in boot.galaxy.sectors.Where(s => s.fields.Count > 0).Take(3))
            {
                foreach (bool on in new[] { true, false })
                {
                    GraphicsOptions.FieldDust = on;
                    player.Sectors.Jump(sector, sector.gates[0].id);
                    yield return null;
                    var field = player.Sectors.Fields[0];
                    var sun = ((Vector3)sector.sunDirection).normalized;
                    var side = Vector3.Cross(sun, Vector3.up).normalized;
                    float rad = field.Def.radius;
                    foreach (var (name, offset, look) in new[]
                             {
                                 ("out", side * rad * 1.9f + Vector3.up * rad * 0.25f, (Vector3?)null),
                                 ("in", -sun * rad * 0.3f, (Vector3?)sun),
                             })
                    {
                        var pos = field.Center + new Unity.Mathematics.double3(offset.x, offset.y, offset.z);
                        player.Ship.GetComponent<WorldAnchor>().SetWorld(pos);
                        FloatingOrigin.Instance.Rebase(pos);
                        yield return null;
                        for (int f = 0; f < 30; f++)
                        {
                            var dir = look ?? field.Center.ToLocal(FloatingOrigin.Instance.Origin) - ship.position;
                            ship.rotation = Quaternion.LookRotation(dir);
                            player.Ship.GetComponent<Rigidbody>().rotation = ship.rotation;
                            player.Ship.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                            yield return null;
                        }
                        yield return Shot($"{tag}_{sector.id}_{name}_{(on ? "on" : "off")}", null);
                    }
                }
            }
            GraphicsOptions.FieldDust = true;
        }

        // Pacote visual 5 (2026-12-01): impactos no escudo da nave do jogador (onda de hexagonos).
        [UnityTest]
        public IEnumerator Capture_shield_hits()
        {
            yield return LoadSlice();
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var ship = player.Ship.transform;
            var open = player.Ship.GetComponent<WorldAnchor>().World + new Unity.Mathematics.double3(0, 3000, 0);
            player.Ship.GetComponent<WorldAnchor>().SetWorld(open);
            FloatingOrigin.Instance.Rebase(open);
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return new WaitForSeconds(0.5f);
            ShieldShell.Hit(player.Health, ship.position + ship.right * 30f + ship.up * 3f);
            yield return new WaitForSeconds(0.05f);
            yield return Shot("96a_shield_hit", null);
            yield return new WaitForSeconds(0.25f);
            ShieldShell.Hit(player.Health, ship.position - ship.right * 30f + ship.forward * 10f);
            yield return Shot("96b_shield_wave", null);
            yield return new WaitForSeconds(0.2f);
            ShieldShell.Hit(player.Health, ship.position + ship.up * 30f - ship.forward * 5f);
            yield return Shot("96c_shield_three", null);
        }

        // Pacote visual 6 (2026-12-01): explosao de nave em camadas, em 4 momentos. A explosao e da propria nave do
        // jogador (copias do casco); a camera recua para ver de fora.
        [UnityTest]
        public IEnumerator Capture_ship_explosion()
        {
            yield return LoadSlice();
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var ship = player.Ship.transform;
            var anchor = player.Ship.GetComponent<WorldAnchor>();
            var open = anchor.World + new Unity.Mathematics.double3(0, 3000, 0);
            anchor.SetWorld(open);
            FloatingOrigin.Instance.Rebase(open);
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return new WaitForSeconds(0.3f);
            var forward = ship.forward;
            ShipExplosion.Spawn(player.Ship.gameObject, Vector3.zero, new Color(1f, 0.55f, 0.2f));
            var back = anchor.World + new Unity.Mathematics.double3(forward.x, forward.y - 0.12f, forward.z) * -150.0;
            anchor.SetWorld(back);
            FloatingOrigin.Instance.Rebase(back);
            foreach (var (wait, name) in new[] { (0.12f, "97a_explosion_flash"), (0.45f, "97b_explosion_pops"), (1.2f, "97c_explosion_debris"), (2.5f, "97d_explosion_smoke") })
            {
                yield return new WaitForSeconds(wait);
                var ex = GameObject.Find("ShipExplosion");
                Debug.Log($"[ExplosionShot] {name}: explosao {(ex ? ex.transform.position.ToString() : "nenhuma")} nave {ship.position} cam {Camera.main.transform.position} fwd {Camera.main.transform.forward}");
                yield return Shot(name, null);
            }
        }

        // Rochas com minerio (2026-12-01): uma de cada recurso, mais a rocha padrao, em fila na frente da nave.
        [UnityTest]
        public IEnumerator Capture_ore_rocks()
        {
            yield return LoadSlice();
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            var ship = player.Ship.transform;
            // Venera: longe dos planetas, sol forte e sem eclipse.
            var venera = boot.galaxy.sectors.Find(s => s.id == "venera");
            player.Sectors.Jump(venera, venera.gates[0].id);
            yield return null;
            player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
            var sun = ((Vector3)venera.sunDirection).normalized;
            for (int f = 0; f < 30; f++)
            {
                ship.rotation = Quaternion.LookRotation((Vector3.Cross(sun, Vector3.up).normalized * 0.8f - sun).normalized);
                player.Ship.GetComponent<Rigidbody>().rotation = ship.rotation;
                player.Ship.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                player.CameraRig.SetMode(CameraRig.Mode.ThirdPerson);
                yield return null;
            }
            Debug.Log($"[Ore] sombra do sol {SunLight.Shade:0.00}");
            var cam = Camera.main.transform;
            var ids = new[] { null, "iron", "copper", "gold", "platinum", "cobalt", "titanium", "ice", "liborium" };
            var rocks = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < ids.Length; i++)
            {
                var res = ids[i] == null ? null : boot.resources.Find(r => r && r.id == ids[i]);
                var go = new GameObject("OreRock_" + (ids[i] ?? "none"));
                AsteroidLooks.Dress(go, true, AsteroidLooks.MaterialFor(res));
                int row = i / 3, col = i % 3;
                go.transform.position = cam.position + cam.forward * 120f + cam.right * ((col - 1) * 30f) + cam.up * ((1 - row) * 22f);
                go.transform.localScale = Vector3.one * 20f;
                go.transform.rotation = Quaternion.Euler(i * 37f, i * 71f, 0f);
                rocks.Add(go);
            }
            var sunL = RenderSettings.sun;
            Debug.Log($"[Ore] sol {(sunL ? sunL.intensity + " " + sunL.transform.forward : "nenhum")} cam {cam.forward}");
            yield return null;
            yield return Shot("98_ore_rocks", null);
            foreach (var r in rocks) Object.Destroy(r);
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
            // Depois do aviso: o menu com os links do canto superior direito.
            Click(menu.rootVisualElement.Query<Button>().ToList().Find(b => b.text == Loc.T("menu.prealpha_ok")));
            yield return null;
            yield return Shot("6b_main_menu_links", menu);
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
        // Estaleiro novo (2026-11-27): DISPONIVEIS, ARMAMENTOS (encaixe, arma escolhida, confirmacao) e CUSTOMIZACAO.
        [UnityTest]
        public IEnumerator Capture_shipyard_overhaul()
        {
            LogAssert.ignoreFailingMessages = true; // "Screen position out of view frustum" do SendMouseEvents no batch
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(SlicePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            player.Wallet.Add(50000);
            var federal = player.Sectors.Stations.Find(s => s.DisplayId == "federal_aster");
            Assert.IsTrue(federal && player.Docking.RestoreDocked(federal, -1), "docou na federal");
            var term = Object.FindAnyObjectByType<StationTerminal>();
            // Espera a tela de boas-vindas abrir o terminal sozinha (senao ela volta para o MERCADO no meio das fotos).
            for (float t = 0f; t < 15f && !term.IsOpen; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            if (!term.IsOpen) term.Open();
            var doc = term.GetComponent<UIDocument>();
            var select = typeof(StationTerminal).GetMethod("SelectTab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var tabType = typeof(StationTerminal).GetNestedType("Tab", System.Reflection.BindingFlags.NonPublic);
            select.Invoke(term, new[] { System.Enum.Parse(tabType, "Shipyard") });
            yield return new WaitForSeconds(1.5f);
            yield return Shot("77a_shipyard_buy", doc);
            Button Find(string text) => doc.rootVisualElement.Query<Button>().ToList().Find(x => x.text == text);
            var weapons = Find(Loc.T("shipyard.mode_weapons"));
            Assert.IsNotNull(weapons, "aba ARMAMENTOS");
            Click(weapons);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("77b_shipyard_armaments", doc);
            var item = doc.rootVisualElement.Query<Button>(className: "list-item").ToList().Find(x => x.Q<Label>(className: "list-item-name")?.text.Contains("MK-II") == true);
            Assert.IsNotNull(item, "arma MK-II na lista");
            Click(item);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("77c_shipyard_weapon_picked", doc);
            Click(Find(Loc.T("shipyard.buy")));
            yield return new WaitForSeconds(0.4f);
            yield return Shot("77d_shipyard_weapon_confirm", doc);
            Click(Find(Loc.T("shipyard.confirm")));
            yield return new WaitForSeconds(1.2f);
            yield return Shot("77e_shipyard_weapon_bought", doc);
            Assert.AreEqual(1, player.Weapons.Loadout.slots[0].tier, "comprou MK-II");
            Click(Find(Loc.T("shipyard.mode_modify")));
            yield return null;
            Click(Find(Loc.T("shipyard.paint_custom")));
            yield return new WaitForSeconds(1.5f);
            yield return Shot("77f_shipyard_customization", doc);
        }

        [UnityTest]
        public IEnumerator Capture_alpha1()
        {
            if (!File.Exists(SlicePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            // So fotos: o "Screen position out of view frustum" do sistema de mouse da Unity (camera trocando de
            // tamanho no meio da troca de cena) nao derruba o teste.
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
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
                foreach (var (tab, file) in new[] { ("Market", "71_terminal_market"), ("Trade", "71b_terminal_trade"), ("Contracts", "72_terminal_contracts"), ("Services", "73_terminal_services"),
                             ("Shipyard", "74_terminal_shipyard"), ("Modules", "74b_terminal_modules"), ("Storage", "75_terminal_storage") })
                {
                    select.Invoke(term, new[] { System.Enum.Parse(tabType, tab) });
                    yield return new WaitForSeconds(tab == "Shipyard" ? 1.5f : 0.3f);
                    yield return Shot(file, doc);
                    if (tab == "Trade")
                    {
                        // Sub-aba SISTEMA, ordenada pelo preco de venda.
                        var sysTab = doc.rootVisualElement.Query<Button>().ToList().Find(b => b.text == Loc.T("trade.system"));
                        Click(sysTab);
                        yield return null;
                        var sellCol = doc.rootVisualElement.Query<Button>(className: "trade-sort").ToList().Find(b => b.text.StartsWith(Loc.T("trade.col_sell")));
                        Click(sellCol);
                        yield return new WaitForSeconds(0.3f);
                        yield return Shot("71c_terminal_trade_system", doc);
                    }
                }
                // Terminal minimizado (TAB) com o mapa aberto por cima.
                term.SetMinimized(true);
                var map = Object.FindAnyObjectByType<SystemMapView>();
                map.Open();
                yield return new WaitForSeconds(0.6f);
                yield return Shot("76_terminal_minimized_map", map.GetComponent<UIDocument>());
                map.Close();
                term.SetMinimized(false);
            }
        }

        // Camera numa textura, interface (o painel do documento) em outra, e as duas somadas num PNG.
        static void Click(Button b)
        {
            if (b == null) return;
            using var e = NavigationSubmitEvent.GetPooled();
            e.target = b;
            b.SendEvent(e);
        }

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
            // Varias vezes: o antisserrilhado temporal (TAA) precisa de alguns quadros de historico.
            for (int i = 0; i < 8; i++) cam.Render();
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
