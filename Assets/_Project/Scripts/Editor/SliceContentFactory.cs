using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace PulseFactor.EditorTools
{
    // Gera o conteudo da fatia 1: os 7 setores de Tau Ceti, estacoes, campos, materiais, textos, UI e a cena Slice.
    // Rode depois de "Generate Primitive Blocks". Idempotente.
    public static class SliceContentFactory
    {
        const string Root = "Assets/_Project";
        const string WorldData = Root + "/Data/World";
        const string MatDir = Root + "/Materials";
        const string UiDir = Root + "/UI";
        const string LocDir = Root + "/Localization";
        const string ScenePath = Root + "/Scenes/Slice.unity";
        const string MenuScenePath = Root + "/Scenes/MainMenu.unity";

        [MenuItem("PulseFactor/Generate Slice Content")]
        public static void Generate()
        {
            foreach (var d in new[] { WorldData, MatDir, UiDir, LocDir, Root + "/Scenes" }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();

            var res = LoadResources();
            BuildCorporations();
            var config = Asset<GameConfig>($"{Root}/Data/GameConfig.asset");
            config.testMode = false; // fase 2: economia real
            config.startingCredits = 0; // os 1.000 cr chegam no fim da abertura (Sable)
            EditorUtility.SetDirty(config);

            var galaxy = BuildGalaxy(res);
            var mats = BuildMaterials();
            BuildLocalization();
            var panels = BuildPanelSettings();
            BuildScene(galaxy, config, res, mats, panels);

            // Salvar e validar ANTES de abrir outra cena: trocar de cena descarrega os assets que so a Slice usava.
            AssetDatabase.SaveAssets();
            if (!galaxy.Validate(out var errors)) Debug.LogError("[PulseFactor] Galaxia invalida: " + string.Join("; ", errors));
            BuildMenuScene(mats, panels);
            AssetDatabase.SaveAssets();
            Debug.Log("[PulseFactor] Conteudo gerado. A cena MainMenu ficou aberta: de Play para comecar pelo menu.");
        }

        // ---------- Recursos ----------

        // Ordem da lista do mercado: minerios primeiro, depois produtos.
        static readonly string[] Goods =
        {
            "iron", "ice", "coal", "copper", "titanium", "cobalt",
            "water", "scrap", "rations", "solid_fuel", "construction", "medical",
            "energy_cells", "alloys", "ship_parts", "processors",
        };

        static Dictionary<string, ResourceDef> LoadResources()
        {
            var dict = new Dictionary<string, ResourceDef>();
            foreach (var guid in AssetDatabase.FindAssets("t:ResourceDef", new[] { Root + "/Data/Resources" }))
            {
                var r = AssetDatabase.LoadAssetAtPath<ResourceDef>(AssetDatabase.GUIDToAssetPath(guid));
                dict[r.id] = r;
            }
            if (dict.Count < Goods.Length) throw new System.InvalidOperationException("Rode 'PulseFactor/Generate Primitive Blocks' antes.");
            if (!AssetDatabase.LoadAssetAtPath<ShipModelDef>($"{Root}/Data/Ships/Model_rapidfire_starter.asset"))
                throw new System.InvalidOperationException("Naves novas ainda nao geradas: rode 'PulseFactor/Generate Primitive Blocks' antes (depois que o Unity terminar de compilar).");
            return dict;
        }

        // ---------- Mundo ----------

        // Sistema Tau Ceti (2026-11-22): sete setores, cada um com o nome do seu corpo principal; a estrela fica
        // no centro do mapa e nao e setor. Planetas enormes, Centaurus gigante; distancias bem maiores.
        static GalaxyDef BuildGalaxy(Dictionary<string, ResourceDef> r)
        {
            // Posicao no mapa do sistema (fracao do raio, angulo): vizinhos no mapa sao os ligados por portal.
            var venera = Sector("venera", 0.17f, 250f);
            var nymora = Sector("nymora", 0.29f, 110f);
            var aster = Sector("aster", 0.42f, 35f);
            var cinturao = Sector("cinturao", 0.53f, 305f); // Cinturao Interno
            var centaurus = Sector("centaurus", 0.65f, 215f);
            var glacio = Sector("glacio", 0.77f, 145f);
            var nulus = Sector("nulus", 0.87f, 350f);

            // Venera: o planeta mais proximo da estrela, dourado; lua Calico.
            Body(venera, "venera", null, 1.1e7, 0, 0, new Color(0.85f, 0.65f, 0.35f));
            Body(venera, "calico", "venera", 2.4e6, 6e8, 200, new Color(0.72f, 0.64f, 0.55f));
            Station(venera, "magna", "magna", StationStyle.Industrial, Standard, "venera", 2.2e7, 90, r,
                Sell("copper", 1f), Sell("construction", 0.95f), Sell("alloys", 0.95f), Sell("ship_parts", 0.95f), Sell("solid_fuel", 0.95f),
                Buy("iron", 1.25f), Buy("ice", 1.3f), Buy("titanium", 1.35f), Buy("cobalt", 1.4f),
                Buy("scrap", 1.3f), Buy("processors", 1.3f));
            Elevate(venera, "magna", 8);
            Station(venera, "ignis_refinery", "magna", StationStyle.IndustrialOutpost, IndustrialDocks, "venera", 2.8e7, 200, r,
                Sell("alloys", 0.9f), Sell("solid_fuel", 0.9f), Sell("construction", 0.95f),
                Buy("iron", 1.3f), Buy("coal", 1.35f), Buy("titanium", 1.3f), Buy("scrap", 1.3f), Buy("water", 1.25f));
            Elevate(venera, "ignis_refinery", -12);
            Station(venera, "bastiao_post", "federation", StationStyle.MilitaryOutpost, MilitaryDocks, "calico", 3.4e6, 0, r,
                Sell("scrap", 0.9f), Sell("energy_cells", 1f),
                Buy("rations", 1.35f), Buy("medical", 1.3f), Buy("ship_parts", 1.35f), Buy("solid_fuel", 1.3f), Buy("alloys", 1.3f));
            Elevate(venera, "bastiao_post", 6);
            Field(venera, "venera_field", "venera", 2.5e7, 95, 120, 3000, 202, true,
                (r["copper"], 35), (r["ice"], 30), (r["iron"], 20), (r["titanium"], 10), (r["cobalt"], 5));

            // Nymora: planeta violeta com duas luas, Kaelos (maior) e Lira (menor). Pesquisa da Nova.
            Body(nymora, "nymora", null, 1.3e7, 0, 0, new Color(0.55f, 0.46f, 0.72f));
            Body(nymora, "kaelos", "nymora", 4.6e6, 9e8, 140, new Color(0.7f, 0.7f, 0.74f));
            Body(nymora, "lira", "nymora", 2.2e6, 5e8, 300, new Color(0.62f, 0.58f, 0.66f));
            KitStation(nymora, KitStationFactory.InstituteId, "nova", "nymora", 3e7, 320, r,
                Sell("medical", 0.9f), Sell("processors", 0.95f), Sell("water", 0.95f),
                Buy("rations", 1.3f), Buy("energy_cells", 1.3f), Buy("ice", 1.3f), Buy("copper", 1.25f), Buy("cobalt", 1.3f));
            Elevate(nymora, KitStationFactory.InstituteId, 15);
            Station(nymora, "kepler_lab", "nova", StationStyle.ScienceOutpost, ScienceDocks, "lira", 3e6, 60, r,
                Sell("medical", 0.9f), Sell("processors", 0.95f), Sell("water", 0.95f),
                Buy("energy_cells", 1.3f), Buy("copper", 1.3f), Buy("cobalt", 1.35f), Buy("ice", 1.25f), Buy("rations", 1.25f));
            Elevate(nymora, "kepler_lab", -6);

            // Aster: habitavel, com anel; lua Luna. Setor inicial.
            Body(aster, "aster", null, 1.25e7, 0, 0, new Color(0.3f, 0.5f, 0.85f));
            Body(aster, "luna", "aster", 3.5e6, 8e8, 30, new Color(0.78f, 0.78f, 0.8f));
            Station(aster, "gollner", "nova", StationStyle.Ring, Standard, "aster", 2e7, 0, r,
                Sell("iron", 1f), Sell("ice", 1f), Sell("coal", 1f), Sell("medical", 0.95f), Sell("processors", 0.95f),
                Buy("copper", 1.25f), Buy("titanium", 1.3f), Buy("cobalt", 1.3f),
                Buy("ship_parts", 1.3f), Buy("construction", 1.25f), Buy("water", 1.3f));
            Station(aster, "apollo", "nova", StationStyle.Outpost, Outpost, "luna", 5e6, 0, r,
                Sell("copper", 0.9f), Sell("titanium", 0.95f), Sell("water", 0.9f), Sell("scrap", 0.9f),
                Buy("ice", 1.35f), Buy("coal", 1.3f), Buy("iron", 1.2f),
                Buy("rations", 1.3f), Buy("medical", 1.3f), Buy("energy_cells", 1.3f), Buy("solid_fuel", 1.3f));
            PlaceApolloFacingGollner(aster);
            FederalStation(aster, r);
            Elevate(aster, FederalStationId, 10);
            BodyModel(aster, "aster", "Planets/earthlike01.obj", "Planets/Generated/aster_color.png", "Planets/Generated/aster_normal.png", "Planets/earthlike01_ring.png");
            Station(aster, "halden_foundry", "magna", StationStyle.IndustrialOutpost, IndustrialDocks, "luna", 5e6, 180, r,
                Sell("construction", 0.9f), Sell("alloys", 0.95f), Sell("scrap", 0.9f),
                Buy("iron", 1.3f), Buy("titanium", 1.3f), Buy("coal", 1.3f), Buy("energy_cells", 1.25f), Buy("rations", 1.25f));
            Elevate(aster, "halden_foundry", -8);
            Field(aster, "aster_field", "aster", 2.3e7, 3, 150, 3000, 101, false,
                (r["iron"], 35), (r["ice"], 25), (r["coal"], 20), (r["copper"], 12), (r["titanium"], 5), (r["cobalt"], 3));

            // Cinturao Interno: campo denso em volta do Grande Asteroide.
            Body(cinturao, "cinturao", null, 4e4, 0, 0, new Color(0.45f, 0.42f, 0.4f));
            Station(cinturao, "cinturao_central", "atlas", StationStyle.Ring, Standard, "cinturao", 4.5e4, 0, r,
                Sell("iron", 0.9f), Sell("cobalt", 0.9f), Sell("rations", 0.95f), Sell("energy_cells", 0.95f),
                Buy("ice", 1.3f), Buy("coal", 1.3f), Buy("copper", 1.3f),
                Buy("ship_parts", 1.35f), Buy("medical", 1.3f), Buy("solid_fuel", 1.3f));
            KitStation(cinturao, KitStationFactory.DepotId, "atlas", "cinturao", 8e5, 180, r,
                Sell("solid_fuel", 0.9f), Sell("construction", 0.95f), Sell("alloys", 0.95f), Sell("rations", 1.05f),
                Buy("iron", 1.3f), Buy("coal", 1.3f), Buy("copper", 1.3f), Buy("titanium", 1.3f), Buy("scrap", 1.3f), Buy("ice", 1.25f));
            Elevate(cinturao, KitStationFactory.DepotId, 6);
            Station(cinturao, "atlas7_scrapyard", "atlas", StationStyle.IndustrialOutpost, IndustrialDocks, "cinturao", 3e5, 90, r,
                Sell("scrap", 0.8f), Sell("iron", 0.9f), Sell("alloys", 0.95f),
                Buy("energy_cells", 1.3f), Buy("rations", 1.3f), Buy("water", 1.3f), Buy("solid_fuel", 1.25f));
            Elevate(cinturao, "atlas7_scrapyard", -4);
            Field(cinturao, "cinturao_field_a", "cinturao", 5e5, 0, 260, 5000, 404, true,
                (r["iron"], 30), (r["cobalt"], 20), (r["titanium"], 15), (r["coal"], 20), (r["copper"], 15));
            Field(cinturao, "cinturao_field_b", "cinturao", 8e5, 150, 220, 5000, 505, true,
                (r["iron"], 25), (r["cobalt"], 25), (r["titanium"], 20), (r["ice"], 30));

            // Centaurus: gigante gasoso sem anel, quatro luas. Sede da Federacao.
            Body(centaurus, "centaurus", null, 1.05e8, 0, 0, new Color(0.88f, 0.76f, 0.55f));
            Body(centaurus, "kiron", "centaurus", 2.2e6, 2.6e8, 0, new Color(0.74f, 0.7f, 0.62f));
            Body(centaurus, "folo", "centaurus", 3.8e6, 4.2e8, 80, new Color(0.6f, 0.64f, 0.7f));
            Body(centaurus, "nesso", "centaurus", 3e6, 6.5e8, 170, new Color(0.72f, 0.6f, 0.55f));
            Body(centaurus, "eurito", "centaurus", 4.8e6, 9.5e8, 260, new Color(0.86f, 0.88f, 0.92f));
            Station(centaurus, "centaurus_ii_yard", "federation", StationStyle.Ring, Standard, "folo", 6e6, 0, r,
                Sell("titanium", 1f), Sell("coal", 1f), Sell("energy_cells", 1f),
                Buy("iron", 1.3f), Buy("copper", 1.3f),
                Buy("ship_parts", 1.35f), Buy("alloys", 1.3f), Buy("construction", 1.3f), Buy("processors", 1.3f));
            Elevate(centaurus, "centaurus_ii_yard", 4);
            KitStation(centaurus, KitStationFactory.RingId, "federation", "centaurus", 1.55e8, 120, r,
                Sell("ship_parts", 0.95f), Sell("energy_cells", 0.95f), Sell("rations", 0.95f), Sell("solid_fuel", 1f), Sell("medical", 1f),
                Buy("alloys", 1.3f), Buy("processors", 1.3f), Buy("construction", 1.3f), Buy("titanium", 1.3f), Buy("water", 1.25f), Buy("iron", 1.2f));
            Elevate(centaurus, KitStationFactory.RingId, 18);
            Station(centaurus, "orion_institute", "nova", StationStyle.ScienceOutpost, ScienceDocks, "eurito", 7e6, 0, r,
                Sell("medical", 0.95f), Sell("processors", 0.9f),
                Buy("titanium", 1.3f), Buy("cobalt", 1.3f), Buy("water", 1.3f), Buy("energy_cells", 1.3f), Buy("construction", 1.25f));
            Elevate(centaurus, "orion_institute", -10);
            Field(centaurus, "centaurus_field", "nesso", 1.2e7, 40, 150, 3500, 303, true,
                (r["titanium"], 30), (r["cobalt"], 20), (r["iron"], 25), (r["ice"], 25));

            // Glacio: mundo frio e sem vida; so o observatorio.
            Body(glacio, "glacio", null, 8e6, 0, 0, new Color(0.76f, 0.86f, 0.95f));
            Station(glacio, "vega_observatory", "atlas", StationStyle.ScienceOutpost, ScienceDocks, "glacio", 1.4e7, 270, r,
                Sell("processors", 0.95f), Sell("medical", 0.95f), Sell("water", 0.9f),
                Buy("ice", 1.3f), Buy("cobalt", 1.35f), Buy("copper", 1.3f), Buy("energy_cells", 1.3f));
            Elevate(glacio, "vega_observatory", 20);
            Field(glacio, "glacio_field", "glacio", 1.8e7, 100, 140, 3500, 606, false,
                (r["ice"], 55), (r["iron"], 20), (r["cobalt"], 15), (r["titanium"], 10));

            // Nulus: o mais distante e menor; lua Sulun. Posto militar da Federacao.
            Body(nulus, "nulus", null, 4e6, 0, 0, new Color(0.5f, 0.36f, 0.32f));
            Body(nulus, "sulun", "nulus", 1.8e6, 2.2e8, 120, new Color(0.55f, 0.52f, 0.5f));
            Station(nulus, "sentinela_base", "federation", StationStyle.MilitaryOutpost, MilitaryDocks, "nulus", 7e6, 0, r,
                Sell("energy_cells", 0.95f), Sell("scrap", 0.9f),
                Buy("rations", 1.35f), Buy("medical", 1.3f), Buy("ship_parts", 1.35f), Buy("solid_fuel", 1.3f), Buy("processors", 1.3f));
            Elevate(nulus, "sentinela_base", -15);
            Field(nulus, "nulus_field", "sulun", 5e6, 200, 180, 4000, 707, true,
                (r["cobalt"], 30), (r["titanium"], 30), (r["iron"], 25), (r["copper"], 15));

            // Planetas e luas com as texturas geradas (Docs/Art/make_planets.py); sem textura, a lua do projeto tingida.
            const string Gen = "Planets/Generated";
            foreach (var s in new[] { venera, nymora, aster, centaurus, glacio, nulus })
                foreach (var b in s.bodies)
                {
                    if (b.id == "aster") continue; // textura propria
                    if (File.Exists($"{PrefabsDir}/{Gen}/{b.id}_color.png"))
                        BodyModel(s, b.id, "Moons/moon1.obj", $"{Gen}/{b.id}_color.png", $"{Gen}/{b.id}_normal.png", null);
                    else if (!string.IsNullOrEmpty(b.parentId))
                        BodyModel(s, b.id, "Moons/moon1.obj", "Moons/moon1_texture.png", "Moons/moon1_normal.png", null, b.color);
                }

            venera.dominantCorporationId = "magna";
            nymora.dominantCorporationId = "nova";
            aster.dominantCorporationId = "nova";
            cinturao.dominantCorporationId = "atlas";
            centaurus.dominantCorporationId = "federation";
            glacio.dominantCorporationId = "atlas";
            nulus.dominantCorporationId = "federation";

            // Portais entre setores vizinhos no mapa; cada portal fica do lado do setor de destino.
            var gateDistance = new Dictionary<SectorDef, double>
            {
                [venera] = 1.6e8, [nymora] = 1.8e8, [aster] = 2.2e8, [cinturao] = 3e6,
                [centaurus] = 1.4e9, [glacio] = 1.2e8, [nulus] = 9e7,
            };
            void Gate(SectorDef a, SectorDef b) => Link(a, b, gateDistance[a], gateDistance[b]);
            Gate(venera, nymora);
            Gate(venera, cinturao);
            Gate(venera, centaurus);
            Gate(nymora, aster);
            Gate(nymora, glacio);
            Gate(aster, cinturao);
            Gate(aster, nulus);
            Gate(cinturao, centaurus);
            Gate(cinturao, nulus);
            Gate(centaurus, glacio);

            var galaxy = Asset<GalaxyDef>($"{WorldData}/Galaxy.asset");
            galaxy.sectors = new List<SectorDef> { venera, nymora, aster, cinturao, centaurus, glacio, nulus };
            galaxy.start = aster;
            foreach (var s in galaxy.sectors) EditorUtility.SetDirty(s);
            EditorUtility.SetDirty(galaxy);
            return galaxy;
        }

        static void Elevate(SectorDef s, string stationId, float degrees)
        {
            var p = s.stations.Find(x => x.def && x.def.id == stationId);
            if (p == null) return; // estacao de kit ainda nao gerada
            p.at = new Placement { parentId = p.at.parentId, distance = p.at.distance, angleDeg = p.at.angleDeg, elevationDeg = degrees };
        }

        // Escala geral das distancias (playtest 2026-10-31: -20%). Tamanhos dos corpos nao mudam.
        const double DistanceScale = 1.0; // 0,8 no teste anterior; voltou ao original
        const double StationOrbitFactor = 1.0; // 1,2 no teste anterior; voltou ao original

        // Distancia escalada, sem nunca entrar no corpo-pai (ex.: estacao colada no asteroide do Cinturao).
        static double Scaled(SectorDef s, string parentId, double dist)
        {
            var parent = s.bodies.Find(b => b.id == parentId);
            double scaled = dist * DistanceScale;
            return parent != null && scaled < parent.radius * 1.05 ? dist : scaled;
        }

        // Setor na sua posicao do mapa; o sol fica na direcao da estrela (centro do mapa), mais perto e maior
        // nos setores internos.
        static SectorDef Sector(string id, float mapOrbit, float mapAngleDeg)
        {
            var s = Asset<SectorDef>($"{WorldData}/Sector_{id}.asset");
            s.id = id;
            s.mapOrbit = mapOrbit;
            s.mapAngleDeg = mapAngleDeg;
            var toStar = -s.MapPosition.normalized;
            s.sunDirection = new Vector3(toStar.x, 0.18f, toStar.y);
            s.sunDistance = 3e11 * mapOrbit;
            s.sunRadius = 7e8;
            s.bodies = new List<SolarSystemDef.Body>();
            s.stations = new List<StationPlacement>();
            s.fields = new List<FieldPlacement>();
            s.gates = new List<GatePlacement>();
            return s;
        }

        static void Body(SectorDef s, string id, string parent, double radius, double orbit, float angle, Color color) =>
            s.bodies.Add(new SolarSystemDef.Body { id = id, parentId = parent, radius = radius, orbitDistance = MoonOrbit(s, parent, orbit) * DistanceScale, orbitAngleDeg = angle, color = color });

        // Luas muito longe (mais de 20 raios do planeta) chegam a 15% da distancia (playtest 2026-11-25): o planeta
        // fica grande no ceu, como a Terra nas fotos tiradas da Lua, e a lua anda menos. As de Centaurus ja estao perto.
        public const double MoonCompression = 0.15;
        static double MoonOrbit(SectorDef s, string parent, double orbit)
        {
            var p = string.IsNullOrEmpty(parent) ? null : s.bodies.Find(b => b.id == parent);
            if (p == null || p.radius <= 0) return orbit;
            double ratio = orbit / p.radius;
            return ratio > 20 ? orbit * MoonCompression : orbit;
        }

        static readonly DockSize[] Standard = { DockSize.P, DockSize.P, DockSize.P, DockSize.P, DockSize.M, DockSize.M, DockSize.G };
        static readonly DockSize[] Outpost = { DockSize.P, DockSize.M, DockSize.G };
        static readonly DockSize[] IndustrialDocks = { DockSize.P, DockSize.M, DockSize.G };
        static readonly DockSize[] ScienceDocks = { DockSize.P, DockSize.P, DockSize.M };
        static readonly DockSize[] MilitaryDocks = { DockSize.P, DockSize.P, DockSize.M };

        // Estaleiros (fase 3): naves vendidas em cada um. Outposts militares: so Assault P.
        static readonly string[] KitShips = { "rapidfire_starter", "rapidfire_cargo", "type_a", "type_c", "cruise_explorer", "cruise_velocity", "cruise_combat_mk1", "cruise_combat_mk2", "hulker" };
        // Mais as naves modulares que ja foram geradas.
        static string[] AllShips => KitShips.Concat(ModularShipFactory.GeneratedIds()).ToArray();
        static readonly string[] MilitaryShips = { "rapidfire_cargo", "type_a" };

        static string[] ShipyardModels(string id, StationStyle style) => id switch
        {
            "gollner" or "cinturao_central" or KitStationFactory.RingId => AllShips,
            "centaurus_ii_yard" => new[] { "cruise_explorer", "cruise_velocity", "cruise_combat_mk1", "cruise_combat_mk2", "type_a" },
            FederalStationId => AllShips,
            _ => style == StationStyle.MilitaryOutpost ? MilitaryShips : new string[0],
        };

        static (string res, bool sells, float mult) Sell(string res, float mult) => (res, true, mult);
        static (string res, bool sells, float mult) Buy(string res, float mult) => (res, false, mult);

        // Cada recurso: a estacao vende OU compra, com o seu multiplicador de preco.
        static void Station(SectorDef s, string id, string corp, StationStyle style, DockSize[] docks, string parent, double dist, float angle,
            Dictionary<string, ResourceDef> r, params (string res, bool sells, float mult)[] market)
        {
            var def = Asset<StationDef>($"{WorldData}/Station_{id}.asset");
            def.id = id;
            def.corporationId = corp;
            def.corporation = AssetDatabase.LoadAssetAtPath<CorporationDef>($"{WorldData}/Corp_{corp}.asset");
            def.style = style;
            def.dockSizes = docks;
            // Magna fabrica Pecas de Naves e nao tem estaleiro; todo estaleiro consome pecas (fase 2E).
            def.shipyardModels = ShipyardModels(id, style)
                .Select(m => AssetDatabase.LoadAssetAtPath<ShipModelDef>($"{Root}/Data/Ships/Model_{m}.asset")).Where(m => m).ToList();
            def.hasShipyard = def.shipyardModels.Count > 0;
            def.market = market.Select(m => Entry(id, r[m.res], m.sells, m.mult, def.hasShipyard)).ToList();
            // Estacao montada com o kit por corporacao (2026-11-25), se ja foi gerada: substitui a blocagem.
            var corpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CorpStationFactory.PrefabPath(id));
            if (corpPrefab)
            {
                def.style = StationStyle.Prefab;
                def.prefab = corpPrefab;
                def.dockSizes = PrefabStationBuilder.PadSizes(corpPrefab).ToArray();
            }
            EditorUtility.SetDirty(def);
            // Estacoes 20% mais afastadas do corpo que orbitam (playtest 2026-10-31).
            s.stations.Add(new StationPlacement { def = def, at = new Placement { parentId = parent, distance = Scaled(s, parent, dist * StationOrbitFactor), angleDeg = angle } });
        }

        // Estoque: produtos baratos tem mais volume. Produtor repoe tudo em ~2 h de jogo; consumidor esvazia em ~3 h
        // (estaleiro consome pecas de naves 2x mais rapido). Estoque inicial varia por estacao.
        static MarketEntry Entry(string stationId, ResourceDef res, bool sells, float mult, bool shipyard)
        {
            int capacity = Mathf.Clamp(Mathf.RoundToInt(6000f / res.basePrice / 10f) * 10, 40, 600);
            float rate = sells ? capacity / 2f : capacity / 3f;
            if (!sells && shipyard && res.id == "ship_parts") rate *= 2f;
            float jitter = StableHash(stationId + res.id) % 1000 / 1000f;
            float fill = sells ? 0.55f + 0.3f * jitter : 0.1f + 0.4f * jitter;
            return new MarketEntry
            {
                resource = res, sells = sells, buys = !sells, priceMultiplier = mult,
                capacity = capacity, startStock = Mathf.RoundToInt(capacity * fill), ratePerHour = rate,
            };
        }

        static int StableHash(string s)
        {
            unchecked
            {
                int h = 17;
                foreach (var c in s) h = h * 31 + c;
                return h & 0x7fffffff;
            }
        }

        const string PrefabsDir = Root + "/Prefabs";
        const string FederalStationId = "federal_aster";

        // Estacao montada com pecas do kit (PulseFactor/Generate Kit Stations); so entra se o prefab existir.
        static void KitStation(SectorDef sector, string id, string corp, string parent, double dist, float angle,
            Dictionary<string, ResourceDef> r, params (string res, bool sells, float mult)[] market)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KitStationFactory.PrefabPath(id));
            if (!prefab) return;
            var docks = PrefabStationBuilder.PadSizes(prefab).ToArray();
            Station(sector, id, corp, StationStyle.Prefab, docks, parent, dist, angle, r, market);
            var def = sector.stations.Find(p => p.def.id == id).def;
            if (!def.prefab || !AssetDatabase.GetAssetPath(def.prefab).StartsWith(CorpStationFactory.OutFolder)) def.prefab = prefab;
            EditorUtility.SetDirty(def);
        }

        // Estacao grande montada a mao, em orbita de Aster. As docas vem das plataformas do prefab.
        static void FederalStation(SectorDef aster, Dictionary<string, ResourceDef> r)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/Stations/Large_Station_Federation.prefab");
            if (!prefab) { Debug.LogError("[PulseFactor] Prefab da estacao grande nao encontrado."); return; }
            var docks = PrefabStationBuilder.PadSizes(prefab).ToArray();
            Station(aster, FederalStationId, "federation", StationStyle.Prefab, docks, "aster", 2.3e7, 300, r,
                Sell("rations", 0.95f), Sell("medical", 1f), Sell("energy_cells", 0.95f), Sell("solid_fuel", 1f),
                Buy("ship_parts", 1.35f), Buy("alloys", 1.3f), Buy("processors", 1.3f), Buy("construction", 1.3f), Buy("iron", 1.25f), Buy("water", 1.25f));
            var def = aster.stations.Find(p => p.def.id == FederalStationId).def;
            if (!def.prefab || !AssetDatabase.GetAssetPath(def.prefab).StartsWith(CorpStationFactory.OutFolder)) def.prefab = prefab;
            EditorUtility.SetDirty(def);
            Debug.Log($"[PulseFactor] Estacao federal: {docks.Length} plataformas.");
        }

        // Modelo proprio de um corpo celeste: malha + textura de cor e normal (mapa de rugosidade fica para depois).
        static void Sharpen(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter t) return;
            if (t.maxTextureSize >= 4096 && t.anisoLevel >= 8 && t.mipmapEnabled) return;
            t.maxTextureSize = 4096;
            t.anisoLevel = 8;
            t.mipmapEnabled = true;
            t.SaveAndReimport();
        }

        static void BodyModel(SectorDef s, string id, string meshFile, string colorFile, string normalFile, string ringFile) =>
            BodyModel(s, id, meshFile, colorFile, normalFile, ringFile, Color.white);

        static void BodyModel(SectorDef s, string id, string meshFile, string colorFile, string normalFile, string ringFile, Color tint)
        {
            var body = s.bodies.Find(b => b.id == id);
            var mesh = AssetDatabase.LoadAllAssetsAtPath($"{PrefabsDir}/{meshFile}").OfType<Mesh>().FirstOrDefault();
            var color = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PrefabsDir}/{colorFile}");
            if (body == null || !mesh || !color) { Debug.LogWarning("[PulseFactor] Modelo de corpo celeste incompleto: " + meshFile); return; }

            string normalPath = $"{PrefabsDir}/{normalFile}";
            if (AssetImporter.GetAtPath(normalPath) is TextureImporter importer && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            // Nitidez de perto (2026-11-25): ate 4K, filtro anisotropico; o mipmap reduz com a distancia.
            Sharpen($"{PrefabsDir}/{colorFile}");
            Sharpen(normalPath);
            // So o sol ilumina planetas e luas (2026-11-25): o lado da noite fica escuro.
            var planetShader = Shader.Find("PulseFactor/Planet") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = Asset<Material>($"{MatDir}/M_Body_{id}.mat", () => new Material(planetShader));
            if (mat.shader != planetShader) mat.shader = planetShader;
            mat.SetTexture("_BaseMap", color);
            mat.SetColor("_BaseColor", tint);
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);

            body.mesh = mesh;
            body.material = mat;
            body.ring = ringFile != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{PrefabsDir}/{ringFile}") : null;
            EditorUtility.SetDirty(s);
        }

        static T Asset<T>(string path, System.Func<T> create) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a) return a;
            a = create();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static void Field(SectorDef s, string id, string parent, double dist, float angle, int count, float radius, int seed, bool pirates,
            params (ResourceDef res, float weight)[] composition)
        {
            var def = Asset<AsteroidFieldDef>($"{WorldData}/Field_{id}.asset");
            def.id = id; def.count = count; def.radius = radius; def.seed = seed;
            def.composition = composition.Select(c => new AsteroidFieldDef.Composition { resource = c.res, weight = c.weight }).ToList();
            EditorUtility.SetDirty(def);
            s.fields.Add(new FieldPlacement { def = def, pirates = pirates, at = new Placement { parentId = parent, distance = Scaled(s, parent, dist), angleDeg = angle } });
        }

        // Portal de a para b e de volta: cada um na direcao do outro setor no mapa do sistema.
        static void Link(SectorDef a, SectorDef b, double distA, double distB)
        {
            string gateA = $"gate_{a.id}_{b.id}", gateB = $"gate_{b.id}_{a.id}";
            var dir = b.MapPosition - a.MapPosition;
            float angleA = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float angleB = angleA + 180f;
            string parentA = a.bodies[0].id, parentB = b.bodies[0].id;
            a.gates.Add(new GatePlacement { id = gateA, target = b, targetGateId = gateB, at = new Placement { parentId = parentA, distance = Scaled(a, parentA, distA), angleDeg = angleA } });
            b.gates.Add(new GatePlacement { id = gateB, target = a, targetGateId = gateA, at = new Placement { parentId = parentB, distance = Scaled(b, parentB, distB), angleDeg = angleB } });
        }

        // Ajuste individual (playtest 2026-10-31): o Apollo fica do lado de Aster I voltado para a Gollner,
        // um pouco acima do bloqueio de dobra da lua, para a rota direta nao cruzar a zona da lua.
        const double ApolloDistance = 4.6e6; // m do centro de Luna (raio 3,5e6; bloqueio 3,85e6; alerta 4,2e6)

        static void PlaceApolloFacingGollner(SectorDef aster)
        {
            var bodies = aster.BodyPositions();
            var gollner = aster.stations.Find(p => p.def.id == "gollner");
            var apollo = aster.stations.Find(p => p.def.id == "apollo");
            var toGollner = SectorDef.Resolve(gollner.at, bodies).value - bodies[apollo.at.parentId];
            float angle = (float)math.degrees(math.atan2(toGollner.z, toGollner.x));
            apollo.at = new Placement { parentId = apollo.at.parentId, distance = ApolloDistance, angleDeg = angle };
            apollo.faceTowardStationId = "gollner";
        }

        static void BuildCorporations()
        {
            void Corp(string id, Color color)
            {
                var c = Asset<CorporationDef>($"{WorldData}/Corp_{id}.asset");
                c.id = id;
                c.color = color;
                EditorUtility.SetDirty(c);
            }
            Corp("nova", new Color(0.4f, 0.8f, 1f));
            Corp("magna", new Color(1f, 0.7f, 0.15f));
            Corp("atlas", new Color(0.85f, 0.25f, 0.25f));
            Corp("federation", new Color(0.9f, 0.9f, 0.95f));
            foreach (var old in new[] { "Station_aster_orbital", "Station_venera_hub" })
                AssetDatabase.DeleteAsset($"{WorldData}/{old}.asset");
        }

        // ---------- Materiais ----------

        class Mats { public Material planet, sun, hull, light, asteroid, gate, portal, beam, star, dust; }

        static Mats BuildMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            return new Mats
            {
                planet = Mat("M_Planet", lit, Color.white, m => m.SetFloat("_Smoothness", 0.1f)),
                sun = Mat("M_Sun", unlit, new Color(1f, 0.9f, 0.7f) * 6f, null),
                hull = Mat("M_StationHull", lit, new Color(0.55f, 0.57f, 0.6f), m => { m.SetFloat("_Smoothness", 0.4f); m.SetFloat("_Metallic", 0.3f); }),
                light = Mat("M_DockLight", unlit, new Color(0.2f, 0.9f, 1f) * 3f, null),
                asteroid = Mat("M_Asteroid", lit, new Color(0.36f, 0.33f, 0.3f), m => m.SetFloat("_Smoothness", 0.05f)),
                gate = Mat("M_GateRing", lit, new Color(0.38f, 0.4f, 0.46f), m => { m.SetFloat("_Metallic", 0.7f); m.SetFloat("_Smoothness", 0.55f); }),
                portal = Mat("M_GatePortal", unlit, new Color(0.3f, 0.6f, 1f, 0.22f), Transparent),
                beam = Mat("M_MiningBeam", unlit, new Color(1f, 0.55f, 0.15f) * 4f, null),
                star = Mat("M_Stars", particles, Color.white, null),
                dust = Mat("M_SpaceDust", particles, Color.white, m =>
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 2f); // aditivo
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.renderQueue = (int)RenderQueue.Transparent;
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)BlendMode.One);
                    m.SetFloat("_ZWrite", 0f);
                }),
            };
        }

        static void Transparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        }

        static Material Mat(string name, Shader shader, Color color, System.Action<Material> setup)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            setup?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- Localizacao ----------

        static void BuildLocalization()
        {
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (!settings)
            {
                settings = Asset<LocalizationSettings>($"{LocDir}/LocalizationSettings.asset");
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }

            var pt = EnsureLocale("pt-BR");
            EnsureLocale("en");

            var selectors = settings.GetStartupLocaleSelectors();
            if (!selectors.OfType<SpecificLocaleSelector>().Any())
                selectors.Add(new SpecificLocaleSelector { LocaleId = pt.Identifier });
            EditorUtility.SetDirty(settings);

            var collection = LocalizationEditorSettings.GetStringTableCollection(Loc.Table)
                             ?? LocalizationEditorSettings.CreateStringTableCollection(Loc.Table, LocDir);
            foreach (var locale in LocalizationEditorSettings.GetLocales())
                if (!collection.ContainsTable(locale.Identifier)) collection.AddNewTable(locale.Identifier);

            var ptTable = (StringTable)collection.GetTable(new LocaleIdentifier("pt-BR"));
            var enTable = (StringTable)collection.GetTable(new LocaleIdentifier("en"));
            foreach (var kv in LocalizationSeed.Strings)
            {
                Set(ptTable, kv.Key, kv.Value.pt);
                Set(enTable, kv.Key, kv.Value.en);
            }
            EditorUtility.SetDirty(ptTable);
            EditorUtility.SetDirty(enTable);
            EditorUtility.SetDirty(collection.SharedData);
        }

        static Locale EnsureLocale(string code)
        {
            var id = new LocaleIdentifier(code);
            var existing = LocalizationEditorSettings.GetLocale(id);
            if (existing) return existing;
            var locale = Locale.CreateLocale(id);
            AssetDatabase.CreateAsset(locale, $"{LocDir}/Locale_{code}.asset");
            LocalizationEditorSettings.AddLocale(locale);
            return locale;
        }

        static void Set(StringTable table, string key, string value)
        {
            var e = table.GetEntry(key);
            if (e != null) e.Value = value;
            else table.AddEntry(key, value);
        }

        // ---------- UI ----------

        class Panels { public PanelSettings screen, terminal, cockpit; }

        static Panels BuildPanelSettings()
        {
            string themePath = $"{UiDir}/PulseTheme.tss";
            if (!File.Exists(themePath))
            {
                File.WriteAllText(themePath, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(themePath);
            }
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);

            // Ordem entre paineis diferentes e do PanelSettings: HUD embaixo, terminal/menus por cima.
            PanelSettings P(string name, bool screenSpace, int order)
            {
                var p = Asset<PanelSettings>($"{UiDir}/{name}.asset");
                p.themeStyleSheet = theme;
                p.sortingOrder = order;
                if (screenSpace)
                {
                    p.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                    p.referenceResolution = new Vector2Int(1920, 1080);
                    p.match = 0.5f;
                }
                else
                {
                    p.scaleMode = PanelScaleMode.ConstantPixelSize;
                    p.scale = 1f;
                }
                EditorUtility.SetDirty(p);
                return p;
            }

            return new Panels { screen = P("Panel_Screen", true, 0), terminal = P("Panel_Terminal", true, 10), cockpit = P("Panel_Cockpit", false, 0) };
        }

        // ---------- Cena ----------

        static void BuildScene(GalaxyDef galaxy, GameConfig config, Dictionary<string, ResourceDef> res, Mats m, Panels panels)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();

            var boot = new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
            boot.galaxy = galaxy;
            boot.config = config;
            // Nave inicial: a Pioneer (pacote HiRez, cockpit editado pelo autor); sem o pacote, a Rapid Fire Starter.
            boot.startingShip = AssetDatabase.LoadAssetAtPath<ShipModelDef>($"{Root}/Data/Ships/Model_pioneer.asset")
                ?? AssetDatabase.LoadAssetAtPath<ShipModelDef>($"{Root}/Data/Ships/Model_rapidfire_starter.asset");
            boot.catalog = AssetDatabase.FindAssets("t:BlockDef", new[] { Root + "/Data/Ships/Blocks" })
                .Select(g => AssetDatabase.LoadAssetAtPath<BlockDef>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            boot.resources = Goods.Select(k => res[k]).ToList();
            boot.gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/JumpGate/JumpGate_01.prefab");
            const string KitFx = "Assets/_Creepy_Cat/_3D Scifi Kit Vol 3/Prefabs/Fx";
            boot.thrusterFlameSmall = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitFx}/Particle_Afterburner_Small.prefab");
            boot.thrusterFlameBig = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitFx}/Particle_Afterburner.prefab");
            boot.weapons = AssetDatabase.FindAssets("t:WeaponDef", new[] { Root + "/Data/Weapons" })
                .Select(g => AssetDatabase.LoadAssetAtPath<WeaponDef>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            boot.smallTraders = new[] { "type_c", "rapidfire_cargo" }
                .Select(id => AssetDatabase.LoadAssetAtPath<ShipModelDef>($"{Root}/Data/Ships/Model_{id}.asset")).Where(m => m).ToList();
            boot.mediumTrader = AssetDatabase.LoadAssetAtPath<ShipModelDef>($"{Root}/Data/Ships/Model_hulker.asset");
            boot.corporations = new[] { "nova", "magna", "atlas", "federation" }
                .Select(id => AssetDatabase.LoadAssetAtPath<CorporationDef>($"{WorldData}/Corp_{id}.asset")).Where(c => c).ToList();
            // Asteroides: a rocha do kit em tres niveis (perto, meio, longe) e um material proprio com instancing.
            const string KitMeshes = "Assets/_Creepy_Cat/_3D Scifi Kit Vol 3/Meshes";
            boot.asteroidLods = new[] { "Medium", "Low", "Small" }
                .Select(l => AssetDatabase.LoadAllAssetsAtPath($"{KitMeshes}/Asteroid_01_{l}.FBX").OfType<Mesh>().FirstOrDefault())
                .Where(x => x).ToArray();
            var kitRock = AssetDatabase.LoadAssetAtPath<Material>($"{KitMeshes}/Materials/Asteroid_01_Dif.mat");
            if (kitRock)
            {
                var rock = Asset<Material>($"{MatDir}/M_AsteroidRock.mat", () => new Material(kitRock));
                rock.CopyPropertiesFromMaterial(kitRock);
                rock.shader = kitRock.shader;
                rock.enableInstancing = true;
                EditorUtility.SetDirty(rock);
                boot.asteroidRockMaterial = rock;
            }
            if (boot.asteroidLods.Length == 0 || !boot.asteroidRockMaterial) Debug.LogWarning("[PulseFactor] Asteroides do kit nao encontrados: campos com esferas simples.");
            boot.planetMaterial = m.planet; boot.sunMaterial = m.sun; boot.hullMaterial = m.hull; boot.lightMaterial = m.light;
            boot.asteroidMaterial = m.asteroid; boot.gateMaterial = m.gate; boot.portalMaterial = m.portal;
            boot.beamMaterial = m.beam; boot.starMaterial = m.star; boot.dustMaterial = m.dust;
            boot.screenPanel = panels.screen; boot.terminalPanel = panels.terminal; boot.cockpitPanelBase = panels.cockpit;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.09f, 0.11f);
            RenderSettings.skybox = null;

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // Menu principal: camera escura com estrelas e o UIDocument do menu. Abre primeiro no build.
        static void BuildMenuScene(Mats m, Panels panels)
        {
            // Trocar de cena descarrega os assets da Slice: guardar os caminhos e recarregar depois.
            string panelPath = AssetDatabase.GetAssetPath(panels.terminal);
            string starPath = AssetDatabase.GetAssetPath(m.star);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
            var star = AssetDatabase.LoadAssetAtPath<Material>(starPath);
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.005f, 0.008f, 0.015f);
            cam.farClipPlane = 100000f;
            cam.gameObject.AddComponent<AudioListener>();
            new GameObject("StarField").AddComponent<StarField>().Material = star;

            var menu = new GameObject("MainMenu");
            menu.SetActive(false);
            var doc = menu.AddComponent<UIDocument>();
            doc.panelSettings = panel;
            menu.AddComponent<MainMenu>();
            if (!panel) Debug.LogError("[PulseFactor] Menu principal sem PanelSettings: " + panelPath);
            menu.SetActive(true);
            EditorSceneManager.SaveScene(scene, MenuScenePath);

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath && s.path != MenuScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            scenes.Insert(0, new EditorBuildSettingsScene(MenuScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            EditorSceneManager.OpenScene(MenuScenePath);
        }

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }
    }
}
