using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Monta a fatia jogavel: origem flutuante, camera, nave do jogador, setor inicial e interface.
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Dados")]
        public GalaxyDef galaxy;
        public GameConfig config;
        public ShipModelDef startingShip;
        public List<BlockDef> catalog = new();
        public List<ResourceDef> resources = new();
        public List<ShipModelDef> smallTraders = new();
        public ShipModelDef mediumTrader;
        public List<CorporationDef> corporations = new();
        public List<WeaponDef> weapons = new();
        public List<GameObject> weaponModels = new(); // pasta Prefabs/Hardpoints (armas por tamanho e tier, marcador)
        public GameObject gatePrefab;

        [Header("Materiais")]
        public Material planetMaterial, sunMaterial, hullMaterial, lightMaterial, asteroidMaterial;
        public Material gateMaterial, portalMaterial, beamMaterial, starMaterial, dustMaterial;

        [Header("Asteroides (malha do kit em niveis de detalhe)")]
        public Mesh[] asteroidLods;
        public Material asteroidRockMaterial;

        [Header("Interface")]
        public PanelSettings screenPanel, terminalPanel, cockpitPanelBase;

        public PlayerContext Player { get; private set; }

        // Testes automaticos nao leem nem gravam o save do jogador.
        public static bool SkipSave;
        public static ShipModelDef OverrideShip; // testes: nave do jogador no lugar da inicial

        FloatingOrigin origin;
        bool quitting;
        SaveData loaded;

        void Start()
        {
            GraphicsOptions.ApplyAmbientOcclusion(); // SSAO conforme a opcao salva
            var save = SkipSave ? null : SaveSystem.Load(SaveSystem.DefaultPath);
            loaded = save;
            WeaponCatalog.Register(weapons);
            WeaponCatalog.RegisterModels(weaponModels);
            AsteroidLooks.Init(asteroidLods, asteroidRockMaterial); // rocha padrao; minerios por cima (AsteroidRock)
            origin = new GameObject("FloatingOrigin").AddComponent<FloatingOrigin>();
            var cam = SetupCamera();
            new GameObject("StarField").AddComponent<StarField>().Material = starMaterial;

            Player = BuildPlayer(cam, save);
            origin.Focus = Player.Ship.transform;
            Player.Ship.gameObject.AddComponent<ShipAudio>().Player = Player;

            var contracts = new GameObject("Contracts").AddComponent<ContractService>();
            contracts.Galaxy = galaxy;
            contracts.Resources = resources;
            contracts.Player = Player;
            Player.Contracts = contracts;
            LootCrate.Player = Player;
            contracts.RegisterStations();
            if (save != null) RestoreProgress(save, contracts);

            var dust = new GameObject("SpaceDust").AddComponent<SpaceDust>();
            dust.Ship = Player.Ship;
            dust.Warp = Player.Warp;
            dust.Material = dustMaterial;

            var sectors = new GameObject("Sectors").AddComponent<SectorManager>();
            sectors.Player = Player.Ship.transform;
            sectors.Context = new SectorBuildContext
            {
                Config = config, Catalog = catalog, Camera = cam,
                PlanetMaterial = planetMaterial, SunMaterial = sunMaterial, HullMaterial = hullMaterial,
                LightMaterial = lightMaterial, AsteroidMaterial = asteroidMaterial,
                GateMaterial = gateMaterial, PortalMaterial = portalMaterial,
                Reputation = contracts.Reputation, Economy = contracts.Economy, GatePrefab = gatePrefab,
                SmallTraders = smallTraders, MediumTrader = mediumTrader, Corporations = corporations,
                Clock = () => contracts.Clock.Seconds,
                CanRideOrbit = () => Player?.Warp == null || Player.Warp.Drive.State != WarpState.Active,
                // Dobra manual: a nave acompanha o alvo em orbita (a guiada ja faz isso pelo caminho).
                WarpTarget = () => Player?.Warp != null && Player.Warp.Drive.State == WarpState.Active && !Player.Warp.Drive.Guided ? Player.Warp.Target : null,
            };
            Player.Sectors = sectors;
            var sky = SkyDirector.Create(cam);
            var scatter = new GameObject("AsteroidScatter").AddComponent<AsteroidScatter>();
            scatter.Camera = cam;
            scatter.Sectors = sectors;
            sectors.Loaded += s => sky.Apply(s.id, s.sunDirection);
            // TAA: o pulo da origem do mundo teleporta tudo num quadro; sem zerar o historico ficaria um rastro.
            if (FloatingOrigin.Instance) FloatingOrigin.Instance.Rebased += _ => PostFx.ResetHistory();
            sectors.Loaded += s => MusicPlayer.PlaySector(s.id); // cada setor com as suas musicas

            var route = new GameObject("Route").AddComponent<RouteService>();
            route.Galaxy = galaxy;
            route.Sectors = sectors;
            Player.Route = route;
            Player.Warp.Route = route;
            // Destino escolhido no mapa vira o alvo da nave: antes um alvo antigo (ex.: a estacao de partida)
            // continuava marcado e a dobra ia para ele em vez do destino.
            route.Changed += () => SelectWaypoint(route);
            sectors.Loaded += _ => SelectWaypoint(route);
            if (save != null && !string.IsNullOrEmpty(save.routeTargetId))
                route.SetDestination(save.routeSectorId, save.routeTargetId);

            var savedSector = save != null ? galaxy.sectors.Find(s => s.id == save.sectorId) : null;
            sectors.Load(savedSector ? savedSector : galaxy.start, null);
            if (savedSector) PlaceAtSaved(save);
            else PlaceNearFirstStation(sectors, origin);

            BuildUi();
            // Abertura (jogo novo, ou interrompida antes de terminar).
            if (!SkipIntro && (save == null || !save.introDone)) StartIntro();
            else introDone = true;

            if (savedSector && !string.IsNullOrEmpty(save.dockedStationId))
            {
                var station = sectors.Stations.Find(s => s.DisplayId == save.dockedStationId);
                if (!Player.Docking.RestoreDocked(station, save.dockIndex))
                    Debug.Log("[PulseFactor] Sem doca livre para voltar docado; comecando perto da estacao.");
            }

            Player.Docking.Docked += () =>
            {
                Player.LastDockSectorId = sectors.Current ? sectors.Current.id : null;
                Player.LastDockStationId = Player.Docking.Station ? Player.Docking.Station.DisplayId : null;
            };
            Player.Docking.Docked += Save;
            Player.Docking.Undocked += Save;
            sectors.Loaded += _ => Save();
        }

        // ---------- Abertura ----------

        bool introDone;
        IntroSequence intro;

        // Testes automaticos pulam a abertura (como o SkipSave).
        public static bool SkipIntro;

        void StartIntro()
        {
            intro = new GameObject("Intro").AddComponent<IntroSequence>();
            intro.Player = Player;
            intro.Panels = cockpitPanels;
            intro.Pause = pauseMenu;
            intro.Finished = () => { introDone = true; Save(); };
            intro.Begin();
        }

        // ---------- Morte e seguro ----------

        DeathScreen deathScreen;
        CockpitPanels cockpitPanels;
        PauseMenu pauseMenu;

        void OnPlayerDied()
        {
            if (Player.Fines.Clear()) GameMessages.Post("msg.fines_cleared");
            Player.Combat.Player = Player;
            int cost = Insurance.Cost(Player.Fleet.ActiveValue());
            var outcome = Insurance.Decide(Player.Wallet.Credits, cost);
            var (sector, stationId) = RespawnPoint();
            string stationName = Loc.T("target." + stationId);
            string info = outcome == Insurance.Outcome.Paid
                ? Loc.T("death.insurance_paid", cost.ToString("N0"))
                : Loc.T("death.insurance_starter", cost.ToString("N0"), Loc.T("model." + startingShip.id));
            deathScreen.Show(info, Loc.T("death.cargo_lost"), stationName, () => Respawn(outcome, cost, sector, stationId));
        }

        void SelectWaypoint(RouteService route)
        {
            var w = route && route.HasRoute ? route.Waypoint : null;
            if (w != null && Player?.Targets) Player.Targets.Select(w);
        }

        // ---------- Socorro (tanque vazio) ----------

        // Com dinheiro: estacao mais proxima. Sem o valor todo: paga o que tem, deve o resto e vai para a estacao
        // com estaleiro mais proxima (no setor; senao, a primeira da galaxia que tenha). Chega docado com 25%.
        void CallRescue()
        {
            if (!Player.NeedsRescue) return;
            var here = Player.Ship.GetComponent<WorldAnchor>().World;
            var stations = Player.Sectors.Stations.FindAll(s => s);
            var info = stations.ConvertAll(s => (WorldPosition.Distance(here, s.Position), s.Def && s.Def.hasShipyard));
            int nearest = Rescue.Nearest(info, false);
            int fee = Rescue.Fee(nearest >= 0 ? info[nearest].Item1 : 0);
            bool canPay = Player.Wallet.Credits >= fee;
            var sector = Player.Sectors.Current;
            string stationId = nearest >= 0 ? stations[nearest].DisplayId : null;
            if (!canPay)
            {
                int yard = Rescue.Nearest(info, true);
                if (yard >= 0) stationId = stations[yard].DisplayId;
                else
                {
                    var fallback = galaxy.sectors.Find(s => s.stations.Exists(p => p.def && p.def.hasShipyard));
                    if (fallback)
                    {
                        sector = fallback;
                        stationId = fallback.stations.Find(p => p.def && p.def.hasShipyard).def.id;
                    }
                }
            }
            if (stationId == null || !sector) return;
            var (paid, debt) = Rescue.Split(Player.Wallet.Credits, fee);
            Player.Wallet.TrySpend(paid);
            if (debt > 0) Player.Debts.Add(stationId, sector.id, debt);

            Player.Docking.ResetToFree();
            Player.Warp.Drive.Cancel();
            Player.Ship.TranslationLocked = false;
            Player.Targets.Select(null);
            if (sector != Player.Sectors.Current) Player.Sectors.Load(sector, null);
            var station = Player.Sectors.Stations.Find(s => s && s.DisplayId == stationId);
            if (station)
            {
                var pos = station.Position + new double3(0, 200, -1500);
                Player.Ship.GetComponent<WorldAnchor>().SetWorld(pos);
                origin.Rebase(pos);
                Player.Docking.RestoreDocked(station, -1);
            }
            Player.Fuel.Tank.SetFraction(Mathf.Max(Player.Fuel.Tank.Fraction, Rescue.ArrivalFuel));
            string name = Loc.T("target." + stationId);
            if (debt > 0) GameMessages.Post("msg.rescue_debt", paid.ToString("N0"), debt.ToString("N0"), name);
            else GameMessages.Post("msg.rescue_paid", paid.ToString("N0"), name);
            Save();
        }

        (SectorDef sector, string stationId) RespawnPoint()
        {
            var sector = galaxy.sectors.Find(s => s.id == Player.LastDockSectorId);
            if (sector && sector.stations.Exists(p => p.def && p.def.id == Player.LastDockStationId))
                return (sector, Player.LastDockStationId);
            var start = galaxy.start;
            return (start, start.stations.Count > 0 ? start.stations[0].def.id : null);
        }

        void Respawn(Insurance.Outcome outcome, int cost, SectorDef sector, string stationId)
        {
            if (outcome == Insurance.Outcome.Paid)
            {
                Player.Wallet.TrySpend(cost);
                Player.Fleet.ClearCargo();
                GameMessages.Post("msg.insurance_paid", cost);
            }
            else
            {
                Player.Fleet.ReplaceWithStarter(startingShip);
                GameMessages.Post("msg.insurance_starter");
            }
            Player.Docking.ResetToFree();
            Player.Warp.Drive.Cancel();
            Player.Ship.TranslationLocked = false;
            Player.Targets.Select(null);
            Player.Sectors.Load(sector, null);
            var station = Player.Sectors.Stations.Find(s => s.DisplayId == stationId);
            if (station)
            {
                var pos = station.Position + new double3(0, 200, -1500);
                Player.Ship.GetComponent<WorldAnchor>().SetWorld(pos);
                origin.Rebase(pos);
            }
            Player.Combat.Revive();
            if (!station || !Player.Docking.RestoreDocked(station, -1))
            {
                UnityEngine.Cursor.lockState = CursorLockMode.Locked;
                UnityEngine.Cursor.visible = false;
            }
            Save();
        }

        void Update()
        {
            // Atalho de desenvolvimento: F10 = novo jogo.
            if (Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame)
            {
                SaveSystem.Delete(SaveSystem.DefaultPath);
                quitting = true; // nao regravar ao descarregar a cena
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        void OnDestroy()
        {
            NpcLaw.Offense -= OnOffense;
            JumpGate.PlayerCrossed -= OnGateToll;
        }

        // ---------- Lei: multa e reputacao ao atacar/destruir nave de corporacao ----------

        void OnOffense(NpcLaw law, bool destroyed)
        {
            if (Player == null || !law || string.IsNullOrEmpty(law.Corp)) return;
            string corp = law.Corp;
            int fine = destroyed ? LawRules.KillFine : LawRules.AssaultFine;
            int rep = destroyed ? LawRules.KillRepLoss : LawRules.AssaultRepLoss;
            string payAt = PayAtStation(corp, law.transform.position);
            Player.Fines.Add(corp, fine, payAt);
            Player.Contracts?.Reputation?.Change(corp, -rep);
            GameMessages.Post("msg.fine_applied", fine.ToString("N0"), payAt != null ? Loc.T("target." + payAt) : Loc.T("corp." + corp));
            GameMessages.Post("msg.rep_lost_law", Loc.T("corp." + corp), rep);
        }

        // Estacao da corporacao mais proxima no setor; senao, a primeira dela na galaxia.
        string PayAtStation(string corp, Vector3 near)
        {
            Station best = null;
            float bestDist = float.MaxValue;
            foreach (var s in Player.Sectors.Stations)
            {
                if (!s || s.Def == null || s.Def.CorpId != corp) continue;
                float d = Vector3.Distance(s.transform.position, near);
                if (d < bestDist) { bestDist = d; best = s; }
            }
            if (best) return best.DisplayId;
            foreach (var sector in galaxy.sectors)
                foreach (var p in sector.stations)
                    if (p.def && p.def.CorpId == corp) return p.def.id;
            return null;
        }

        void OnApplicationQuit()
        {
            Save();
            quitting = true;
        }

        public void Save()
        {
            if (SkipSave || quitting || Player == null || !Player.Ship || !Player.Sectors || !Player.Sectors.Current) return;
            var ship = Player.Ship;
            var pos = ship.transform.position;
            // Docado: grava o ponto de aproximacao da doca (fora da plataforma).
            if (Player.Docking.Current == DockingAutopilot.Phase.Docked && Player.Docking.Dock)
                pos = Player.Docking.Dock.ApproachPoint.position;
            var world = origin.ToWorld(pos);
            var rot = ship.transform.rotation;
            var c = Player.Contracts;
            var data = new SaveData
            {
                credits = Player.Wallet.Credits,
                clock = c.Clock.Seconds,
                sectorId = Player.Sectors.Current.id,
                px = world.value.x, py = world.value.y, pz = world.value.z,
                rx = rot.x, ry = rot.y, rz = rot.z, rw = rot.w,
                routeSectorId = Player.Route ? Player.Route.DestinationSectorId : null,
                routeTargetId = Player.Route ? Player.Route.DestinationId : null,
                shipName = Player.ShipName,
            };
            if (Player.Docking.Current == DockingAutopilot.Phase.Docked && Player.Docking.Station && Player.Docking.Dock)
            {
                data.dockedStationId = Player.Docking.Station.DisplayId;
                data.dockIndex = Player.Docking.Dock.index;
            }
            foreach (var kv in ship.Cargo.Contents)
                data.cargo.Add(new SaveData.CargoEntry { resourceId = kv.Key.id, count = kv.Value, reserved = ship.Cargo.Reserved(kv.Key) });
            foreach (var (corp, value) in c.Reputation.All)
                data.reputation.Add(new SaveData.RepEntry { corpId = corp, value = value });
            data.contracts.AddRange(c.Log.Active);
            data.hullFraction = Player.Health ? Player.Health.State.HullFraction : 1f;
            data.introDone = introDone;
            data.lastDockSectorId = Player.LastDockSectorId;
            data.lastDockStationId = Player.LastDockStationId;
            var fleet = Player.Fleet ? Player.Fleet.Fleet : null;
            if (fleet?.Active != null)
            {
                Player.Fleet.SyncWeapons();
                fleet.Active.name = Player.ShipName;
                data.activeShip = fleet.Active;
                data.fleet.AddRange(fleet.Stored);
            }
            data.stocks.AddRange(c.Economy.Snapshot());
            data.debts.AddRange(Player.Debts.All);
            data.fines.AddRange(Player.Fines.All);
            try { SaveSystem.Save(data, SaveSystem.DefaultPath); }
            catch (System.Exception e) { Debug.LogWarning("[PulseFactor] Falha ao salvar: " + e.Message); }
        }

        void RestoreProgress(SaveData save, ContractService contracts)
        {
            contracts.Clock.Seconds = save.clock;
            foreach (var r in save.reputation) contracts.Reputation.Set(r.corpId, r.value);
            foreach (var e in save.cargo)
            {
                var res = contracts.Res(e.resourceId);
                if (!res) { Debug.LogWarning("[PulseFactor] Recurso do save desconhecido: " + e.resourceId); continue; }
                Player.Ship.Cargo.Add(res, e.count);
                Player.Ship.Cargo.Reserve(res, e.reserved);
            }
            contracts.Log.Restore(save.contracts);
            contracts.Economy.Restore(save.stocks);
            Player.Debts.Load(save.debts);
            Player.Fines.Load(save.fines);
        }

        void PlaceAtSaved(SaveData save)
        {
            var pos = new WorldPosition(new double3(save.px, save.py, save.pz));
            Player.Ship.GetComponent<WorldAnchor>().SetWorld(pos);
            origin.Rebase(pos);
            Player.Ship.transform.rotation = new Quaternion(save.rx, save.ry, save.rz, save.rw);
        }

        Camera SetupCamera()
        {
            var cam = Camera.main;
            if (!cam)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
                cam.gameObject.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.005f, 0.008f, 0.015f);
            cam.gameObject.AddComponent<CameraRig>();
            PostFx.Create(cam);
            return cam;
        }

        PlayerContext BuildPlayer(Camera cam, SaveData save)
        {
            var bp = (OverrideShip ? OverrideShip : startingShip).ToBlueprint();
            // Nave em uso salva (fase 3: frota); pecas que nao existem mais voltam para a nave inicial.
            if (save?.activeShip != null && !string.IsNullOrEmpty(save.activeShip.body))
            {
                var saved = save.activeShip.ToBlueprint(id => catalog.Find(b => b && b.id == id));
                if (saved.body && BlockRules.IsValid(saved, out _)) bp = saved;
            }
            var go = ShipAssembler.Build(bp, null);
            go.name = "PlayerShip";
            var visual = go.GetComponent<AssembledShip>();

            go.AddComponent<Rigidbody>();
            var box = go.AddComponent<BoxCollider>();
            var bounds = visual.LocalBounds();
            box.center = bounds.center;
            box.size = bounds.size;

            var ship = go.AddComponent<ShipController>();
            ship.Initialize(bp.body.classDef);
            go.AddComponent<WorldAnchor>().dynamic = true;

            var input = go.AddComponent<PlayerShipInput>();
            input.Ship = ship;
            input.AimCamera = cam;
            var targets = go.AddComponent<TargetSelector>();
            targets.Input = input;
            var warp = go.AddComponent<WarpController>();
            warp.Input = input;
            warp.Targets = targets;
            var proximity = go.AddComponent<ProximityGuard>();
            proximity.Warp = warp;
            var docking = go.AddComponent<DockingAutopilot>();
            docking.Input = input;
            docking.Warp = warp;
            docking.Targets = targets;
            var boost = go.AddComponent<BoostController>();
            boost.Input = input;
            boost.Warp = warp;
            boost.Docking = docking;
            var laser = go.AddComponent<MiningLaser>();
            laser.Input = input;
            laser.Warp = warp;
            laser.BeamMaterial = beamMaterial;
            int slots = ShipSlots.Count(bp);
            var slotSizes = ShipSlots.Sizes(bp);
            var savedWeapons = save?.activeShip?.weapons;
            bool sameShip = save?.activeShip != null && bp.body && save.activeShip.body == bp.body.id;
            laser.Loadout = sameShip && savedWeapons != null && savedWeapons.Count > 0
                ? WeaponLoadout.From(savedWeapons, slots, slotSizes) : WeaponLoadout.PlayerDefault(slots, slotSizes);

            // Combate: escudo/casco, armas (travadas ate o jogador liberar com U) e morte.
            var health = go.AddComponent<ShipHealth>();
            health.Faction = ShipHealth.PlayerFaction;
            health.Setup(bp.body.classDef);
            if (save != null) health.State.SetHull(health.State.MaxHull * Mathf.Clamp(save.hullFraction, 0.05f, 1f));
            var weaponSystem = go.AddComponent<WeaponSystem>();
            weaponSystem.Loadout = laser.Loadout;
            weaponSystem.Configure(bp.body.classDef);
            weaponSystem.Trigger = input.FireHeld;
            weaponSystem.AimPoint = def => cam.transform.position + input.AimDirection * def.range;
            weaponSystem.Suppressed = () => docking.Current != DockingAutopilot.Phase.Free && docking.Current != DockingAutopilot.Phase.Authorized
                                            || warp.Drive.State != WarpState.Idle;
            weaponSystem.ShowVisuals = true;
            weaponSystem.RefreshVisuals();
            var combat = go.AddComponent<PlayerCombat>();
            var trails = go.AddComponent<EngineTrails>();
            trails.Suppressed = () => docking.Current != DockingAutopilot.Phase.Free && docking.Current != DockingAutopilot.Phase.Authorized
                                      || warp.Drive.State == WarpState.Active;
            trails.Boosting = () => boost.Active;
            trails.Lights = true;
            trails.FlameColor = ShipPaint.Thruster(bp);
            laser.Weapons = weaponSystem;

            // Combustivel (fase 5): gasta em voo livre; cada nave da frota guarda o seu.
            var skills = go.AddComponent<ShipSkills>();
            input.OnSkill += skills.Use;
            var fuel = go.AddComponent<ShipFuel>();
            fuel.Configure(bp.body.classDef.dockSize, sameShip ? save.activeShip.fuel : -1f);
            fuel.Input = input;
            fuel.Consuming = () => (docking.Current == DockingAutopilot.Phase.Free || docking.Current == DockingAutopilot.Phase.Authorized)
                                   && warp.Drive.State is WarpState.Idle or WarpState.Aligning;

            var rig = cam.GetComponent<CameraRig>();
            rig.Attach(go);
            rig.LookSource = input;
            // Volta na ultima visao usada em voo (V); a primeira vez e em terceira pessoa.
            rig.SetMode(PlayerPrefs.GetInt(ViewPrefKey, 1) == 0 ? CameraRig.Mode.Cockpit : CameraRig.Mode.ThirdPerson);

            return new PlayerContext
            {
                Ship = ship, Visual = visual, Input = input, Warp = warp, Proximity = proximity, Targets = targets,
                Docking = docking, Laser = laser, Boost = boost, CameraRig = rig, Config = config,
                Health = health, Weapons = weaponSystem, Combat = combat, Fuel = fuel, Skills = skills,
                LastDockSectorId = save?.lastDockSectorId, LastDockStationId = save?.lastDockStationId,
                Wallet = new Wallet(save != null ? save.credits : config.startingCredits),
                ShipName = save != null && !string.IsNullOrEmpty(save.shipName) ? PlayerContext.CleanShipName(save.shipName) : "PULSE-01",
            };
        }

        const string ViewPrefKey = "pulse.view"; // 0 = cockpit, 1 = terceira pessoa

        void PlaceNearFirstStation(SectorManager sectors, FloatingOrigin origin)
        {
            if (sectors.Stations.Count == 0) return;
            var station = sectors.Stations[0];
            // Jogo novo: fora do bloqueio de massa e do alcance de docagem (2 km); a abertura explica o "L".
            var pos = station.Position + new double3(0, 300, -3200);
            var anchor = Player.Ship.GetComponent<WorldAnchor>();
            anchor.SetWorld(pos);
            origin.Rebase(pos);
            Player.Ship.transform.rotation = Quaternion.LookRotation(station.transform.position - Player.Ship.transform.position);
            Player.Targets.Select(station);
        }

        void BuildUi()
        {
            var rig = Player.CameraRig;
            var hud = Doc("HUD", screenPanel, 0).AddComponent<ScreenHud>();
            hud.Player = Player;
            hud.gameObject.SetActive(true);

            var termGo = Doc("Terminal", terminalPanel, 10);
            var terminal = termGo.AddComponent<StationTerminal>();
            terminal.Player = Player;
            terminal.Resources = resources;
            termGo.SetActive(true);

            var mapGo = Doc("SystemMap", terminalPanel, 20);
            var map = mapGo.AddComponent<SystemMapView>();
            map.Galaxy = galaxy;
            map.Player = Player;
            mapGo.SetActive(true);

            var panels = cockpitPanels = new GameObject("CockpitPanels").AddComponent<CockpitPanels>();
            panels.Player = Player;
            panels.BaseSettings = cockpitPanelBase;
            panels.Galaxy = galaxy;
            panels.Hud = hud;
            // Paineis de terceira pessoa num documento acima do terminal: nenhum menu fechado rouba o clique.
            var shipPanelsGo = Doc("ShipPanels", terminalPanel, 15);
            shipPanelsGo.SetActive(true);
            var shipPanelsRoot = shipPanelsGo.GetComponent<UIDocument>().rootVisualElement;
            shipPanelsRoot.pickingMode = PickingMode.Ignore;
            UiTheme.Apply(shipPanelsRoot);
            panels.ScreenHost = shipPanelsRoot;
            panels.Build(Player.Visual);
            rig.Panels = panels;

            // Frota: compra, modificacao e troca de nave (estaleiro/armazenamento).
            var fleet = new GameObject("Fleet").AddComponent<FleetService>();
            fleet.Player = Player;
            fleet.Catalog = catalog;
            fleet.Panels = panels;
            Player.Fleet = fleet;
            bool savedFleet = loaded?.activeShip != null && !string.IsNullOrEmpty(loaded.activeShip.body)
                && loaded.activeShip.ToBlueprint(fleet.Block).body == Player.Visual.Blueprint.body;
            fleet.Init(savedFleet ? loaded.activeShip : null, loaded?.fleet);
            Player.Skills.Player = Player;
            fleet.ApplyModules(false); // modulos e skills da nave em uso (ALPHA 2)
            fleet.PreparingChanged += terminal.Refresh;
            Player.ShipChanged += () =>
            {
                Player.Ship.Cargo.Changed += terminal.Refresh;
                terminal.Refresh();
                Save();
            };

            var input = Player.Input;
            var docking = Player.Docking;
            input.OnToggleCamera += () =>
            {
                if (intro && intro.Running) return;
                if (docking.Current != DockingAutopilot.Phase.Free && docking.Current != DockingAutopilot.Phase.Authorized) return;
                rig.Toggle();
                PlayerPrefs.SetInt(ViewPrefKey, rig.CurrentMode == CameraRig.Mode.Cockpit ? 0 : 1);
            };
            // Pouso: a camera sai da nave e acompanha de fora; docado, a nave fica em cena atras dos menus.
            var flightView = rig.CurrentMode;
            docking.LandingStarted += () =>
            {
                flightView = rig.CurrentMode;
                // De dentro da cabine a camera nao viaja (atravessaria o casco): corta por tras do efeito de monitor.
                if (flightView == CameraRig.Mode.Cockpit)
                    hud.PlayViewSwitch("hud.cam_external", () => { if (docking.Current != DockingAutopilot.Phase.Free) rig.SetMode(CameraRig.Mode.Dock); });
                else rig.SetMode(CameraRig.Mode.Dock, true);
            };
            docking.Docked += () =>
            {
                input.SetDocked(true);
                if (rig.CurrentMode != CameraRig.Mode.Dock) rig.SetMode(CameraRig.Mode.Dock); // save carregado docado
                terminal.OpenWithWelcome();
            };
            docking.UndockStarted += () =>
            {
                if (flightView == CameraRig.Mode.Cockpit) hud.PlayViewSwitch("hud.cam_cockpit", () => rig.SetMode(flightView));
                else rig.SetMode(flightView);
            };
            docking.Undocked += () => input.SetDocked(false);
            Player.Health.Damaged += (amount, _) => rig.AddShake(Mathf.Clamp(amount / 60f, 0.15f, 0.6f));
            // Cabine tremendo (2026-11-28): tiro ou batida, inicio do pouso, decolagem e travessia do portal.
            Player.Health.Damaged += (amount, _) => rig.CockpitKick(Mathf.Clamp(amount / 40f, 0.3f, 1f));
            if (Player.Targets) Player.Targets.Changed += MiningLaser.Announce; // conteudo do asteroide marcado no feed
            docking.LandingStarted += () => rig.CockpitKick(0.45f);
            docking.UndockStarted += () => rig.CockpitRumble(0.55f, 2.8f);
            docking.Undocked += () => rig.CockpitKick(0.5f);
            Player.Sectors.Loaded += _ => rig.CockpitRumble(1f, 1.8f);
            // F: docado abre o terminal.
            input.OnInteract += () =>
            {
                if (docking.Current == DockingAutopilot.Phase.Docked) { if (!terminal.IsOpen) terminal.Open(); return; }
            };
            // 4 = painel externo, 5 = central, 6 = painel interno (de novo troca a aba, segurar fecha); 7/8 trocam a aba.
            // Docado so com o terminal minimizado (TAB).
            bool PanelsAllowed() => !map.IsOpen && (!intro || !intro.Running)
                                    && (docking.Current != DockingAutopilot.Phase.Docked || terminal.Minimized);
            panels.DockedViewing = () => terminal.Minimized;
            input.OnTerminalPrevTab += () => terminal.CycleTab(-1);
            input.OnTerminalNextTab += () => terminal.CycleTab(+1);
            input.OnTerminalMinimize += () =>
            {
                if (docking.Current != DockingAutopilot.Phase.Docked || !terminal.IsOpen) return;
                if (terminal.Minimized) { map.Close(); panels.Close(); }
                terminal.ToggleMinimized();
            };
            input.OnPanelLeft += () => { if (PanelsAllowed()) panels.Press(CockpitPanels.Side.Left); };
            input.OnPanelRight += () => { if (PanelsAllowed()) panels.Press(CockpitPanels.Side.Right); };
            input.OnRadarRange += panels.CycleRange;
            input.OnPanelCenter += () => { if (PanelsAllowed() && rig.CurrentMode == CameraRig.Mode.Cockpit) panels.Press(CockpitPanels.Side.Center); };
            input.OnMap += () =>
            {
                // Docado: o mapa abre por cima do terminal minimizado.
                if (docking.Current == DockingAutopilot.Phase.Docked && terminal.IsOpen && !terminal.Minimized) terminal.SetMinimized(true);
                panels.Close();
                map.Toggle();
            };
            input.OnToggleMarkers += () =>
            {
                ScreenHud.MarkersVisible = !ScreenHud.MarkersVisible;
                HudNotice.Show(ScreenHud.MarkersVisible ? "notice.markers_on" : "notice.markers_off", 2.5f);
            };
            input.OnClearTarget += () =>
            {
                Player.Targets.Select(null);
                Player.Route.Clear();
                GameMessages.Post("msg.target_cleared");
            };
            docking.Docked += () => Player.Route.ArrivedAt(docking.Station ? docking.Station.DisplayId : null);
            // Esc: fecha mapa / modo mouse; senao abre/fecha o menu (Continuar, Controles, Sair).
            var pauseGo = Doc("PauseMenu", terminalPanel, 40);
            var pause = pauseMenu = pauseGo.AddComponent<PauseMenu>();
            pause.ShouldLockCursorOnResume = () => docking.Current != DockingAutopilot.Phase.Docked && !map.IsOpen && !panels.MouseMode;
            panels.ShouldLockCursorOnClose = () => docking.Current != DockingAutopilot.Phase.Docked && !map.IsOpen && !pause.IsOpen;
            pause.BeforeQuit = Save;
            pause.CanRescue = () => Player != null && Player.NeedsRescue;
            pause.Rescue = () => Player?.RequestRescue?.Invoke();
            pauseGo.SetActive(true);

            var deathGo = Doc("DeathScreen", terminalPanel, 45);
            deathScreen = deathGo.AddComponent<DeathScreen>();
            deathGo.SetActive(true);
            Player.Combat.Player = Player;
            Player.Combat.Health = Player.Health;
            Player.Combat.Weapons = Player.Weapons;
            Player.Combat.Died += OnPlayerDied;
            Player.RequestRescue = CallRescue;
            // Sinais no radar (ALPHA 2): nave abandonada, pedido de socorro (pode ser emboscada), destrocos.
            var signals = gameObject.AddComponent<SignalService>();
            signals.Player = Player;
            signals.Res = Player.Contracts.Res;
            foreach (var r in resources) if (r && r.id != "scrap") signals.TradeGoods.Add(r.id);
            Player.Signals = signals;
            // Patrulhas escaneiam a carga atras de contrabando (Smoosh).
            var scan = Player.Ship.gameObject.AddComponent<ContrabandScan>();
            scan.Player = Player;
            scan.Resources = resources;
            var hunts = gameObject.AddComponent<HuntService>();
            hunts.Player = Player;
            Player.Sectors.Loaded += _ => hunts.SectorLoaded();
            // Eventos de setor (ALPHA 2): vento solar, detritos, invasao pirata, missao humanitaria.
            var events = gameObject.AddComponent<SectorEventService>();
            events.Player = Player;
            Player.Events = events;
            Player.Contracts.InCrisis = id => events.InCrisis(id, Player.Contracts.Clock.Seconds);
            Player.Sectors.Loaded += _ => events.SectorLoaded();
            Player.Docking.Docked += () => events.Docked(Player.Docking.Station);
            // Pedagio dos portais (ALPHA 2, design 9.2): 150 cr (P), 300 (M), 600 (G); sem credito vira multa da
            // Federacao, que administra os portais. [decisao do Claude]
            JumpGate.PlayerCrossed -= OnGateToll;
            JumpGate.PlayerCrossed += OnGateToll;
            var escorts = gameObject.AddComponent<EscortService>();
            escorts.Player = Player;
            Player.Sectors.Loaded += _ => escorts.SectorLoaded();
            Player.Ship.gameObject.AddComponent<PlayerAlerts>().Player = Player;
            NpcLaw.Offense += OnOffense;
            if (Player.Fuel) Player.Fuel.Emptied += () => HudNotice.Show("notice.fuel_empty", 10f);

            var debugGo = Doc("DebugMenu", terminalPanel, 50);
            var debug = debugGo.AddComponent<DebugMenu>();
            debug.Player = Player;
            debug.Galaxy = galaxy;
            debug.ShouldLockCursorOnClose = () => docking.Current != DockingAutopilot.Phase.Docked && !map.IsOpen && !pause.IsOpen;
            debugGo.SetActive(true);
            input.OnPause += () =>
            {
                if (pause.IsOpen) { pause.Close(); return; }
                if (map.IsOpen) { map.Close(); return; }
                if (panels.MouseMode) { panels.Close(); return; }
                pause.Open();
            };
            Player.Wallet.Changed += terminal.Refresh;
            Player.Ship.Cargo.Changed += terminal.Refresh;
            Player.Contracts.Log.Completed += _ => terminal.Refresh();
            Player.Contracts.Log.Failed += _ => terminal.Refresh();
        }

        public static int GateToll(DockSize size) => size switch { DockSize.M => 300, DockSize.G => 600, _ => 150 };

        void OnGateToll(JumpGate gate)
        {
            if (Player == null || !Player.Ship) return;
            int toll = GateToll(Player.Ship.ClassDef ? Player.Ship.ClassDef.dockSize : DockSize.P);
            if (Player.Wallet.TrySpend(toll)) GameMessages.Post("msg.gate_toll", toll);
            else
            {
                Player.Fines.Add("federation", toll, null);
                GameMessages.Post("msg.gate_toll_fine", toll);
            }
        }

        static GameObject Doc(string name, PanelSettings settings, int sortingOrder)
        {
            var go = new GameObject(name);
            go.SetActive(false); // o UIDocument precisa do PanelSettings antes do OnEnable
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = settings;
            doc.sortingOrder = sortingOrder;
            return go;
        }
    }
}
