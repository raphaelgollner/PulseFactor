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

            WorldsStationFactory.EnsureAll(); // estacoes novas do Sci-Fi Worlds (so as que faltam)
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
            "iron", "ice", "copper", "titanium", "cobalt", "platinum", "gold", "liborium",
            "water", "scrap", "rations", "solid_fuel", "construction", "medical",
            "energy_cells", "alloys", "ship_parts", "processors", "smoosh", "mush_water", "gregs",
        };

        // Ilegais (precos do autor, 2026-12-01): Smoosh; Mush Water (agua com alucinogenos); Gregs (alucinogeno muito
        // forte). Por enquanto so no Refugio de Kessel, sem estoque, ate existirem outros pontos de compra e venda.
        static readonly (string id, int price)[] Illegal = { ("smoosh", 750), ("mush_water", 350), ("gregs", 530) };

        static Dictionary<string, ResourceDef> LoadResources()
        {
            var dict = new Dictionary<string, ResourceDef>();
            foreach (var guid in AssetDatabase.FindAssets("t:ResourceDef", new[] { Root + "/Data/Resources" }))
            {
                var r = AssetDatabase.LoadAssetAtPath<ResourceDef>(AssetDatabase.GUIDToAssetPath(guid));
                dict[r.id] = r;
            }
            foreach (var (id, price) in Illegal)
            {
                if (dict.Count == 0) break;
                if (!dict.TryGetValue(id, out var r))
                {
                    r = ScriptableObject.CreateInstance<ResourceDef>();
                    r.id = id;
                    AssetDatabase.CreateAsset(r, $"{Root}/Data/Resources/Resource_{id}.asset");
                    dict[id] = r;
                }
                r.illegal = true;
                r.basePrice = price;
                EditorUtility.SetDirty(r);
            }
            if (dict.Count < Goods.Length) throw new System.InvalidOperationException("Rode 'PulseFactor/Generate Primitive Blocks' antes.");
            if (!AssetDatabase.LoadAssetAtPath<ShipModelDef>($"{Root}/Data/Ships/Model_pioneer.asset"))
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

            // Corpos e campos de cada setor. As estacoes entram mais abaixo (as do Sci-Fi Worlds); as do pre-alpha
            // sairam do projeto em 2026-12-01.
            // Venera: o planeta mais proximo da estrela, dourado; lua Calico.
            Body(venera, "venera", null, 1.1e7, 0, 0, new Color(0.85f, 0.65f, 0.35f));
            Body(venera, "calico", "venera", 2.4e6, 6e8, 200, new Color(0.72f, 0.64f, 0.55f));
            Field(venera, "venera_field", "venera", 2.5e7, 95, 120, 3000, 202, true,
                (r["copper"], 35), (r["ice"], 25), (r["iron"], 20), (r["titanium"], 12), (r["gold"], 4), (r["cobalt"], 3), (r["platinum"], 2));

            // Nymora: planeta violeta com duas luas, Kaelos (maior) e Lira (menor). Pesquisa da Nova.
            Body(nymora, "nymora", null, 1.3e7, 0, 0, new Color(0.55f, 0.46f, 0.72f));
            Body(nymora, "kaelos", "nymora", 4.6e6, 9e8, 140, new Color(0.7f, 0.7f, 0.74f));
            Body(nymora, "lira", "nymora", 2.2e6, 5e8, 300, new Color(0.62f, 0.58f, 0.66f));

            // Aster: habitavel, com anel; lua Luna. Setor inicial.
            Body(aster, "aster", null, 1.25e7, 0, 0, new Color(0.3f, 0.5f, 0.85f));
            Body(aster, "luna", "aster", 3.5e6, 8e8, 30, new Color(0.78f, 0.78f, 0.8f));
            BodyModel(aster, "aster", "Planets/earthlike01.obj", "Planets/Generated/aster_color.png", "Planets/Generated/aster_normal.png", "Planets/earthlike01_ring.png");
            Field(aster, "aster_field", "aster", 2.3e7, 3, 150, 3000, 101, false,
                (r["iron"], 35), (r["ice"], 25), (r["copper"], 20), (r["titanium"], 10), (r["platinum"], 4), (r["cobalt"], 2), (r["gold"], 2));

            // Cinturao Interno: campo denso em volta do Grande Asteroide.
            // Grande Asteroide (autor, 2026-12-01): rocha gigante de 15 km de raio (menor que as luas), halo de rochas
            // mineraveis e nevoa densa em volta (AsteroidScatter, SectorManager.AddRockFog).
            Body(cinturao, "cinturao", null, 1.5e4, 0, 0, new Color(0.45f, 0.42f, 0.4f));
            Field(cinturao, "cinturao_field_a", "cinturao", 5e5, 0, 260, 5000, 404, true,
                (r["iron"], 30), (r["titanium"], 20), (r["copper"], 20), (r["platinum"], 8), (r["cobalt"], 6), (r["gold"], 6), (r["liborium"], 1));
            Field(cinturao, "cinturao_field_b", "cinturao", 8e5, 150, 220, 5000, 505, true,
                (r["iron"], 25), (r["ice"], 25), (r["titanium"], 20), (r["cobalt"], 8), (r["platinum"], 6), (r["gold"], 4), (r["liborium"], 1.5f));

            // Centaurus: gigante gasoso sem anel, quatro luas.
            Body(centaurus, "centaurus", null, 1.05e8, 0, 0, new Color(0.88f, 0.76f, 0.55f));
            Body(centaurus, "kiron", "centaurus", 2.2e6, 2.6e8, 0, new Color(0.74f, 0.7f, 0.62f));
            Body(centaurus, "folo", "centaurus", 3.8e6, 4.2e8, 80, new Color(0.6f, 0.64f, 0.7f));
            Body(centaurus, "nesso", "centaurus", 3e6, 6.5e8, 170, new Color(0.72f, 0.6f, 0.55f));
            Body(centaurus, "eurito", "centaurus", 4.8e6, 9.5e8, 260, new Color(0.86f, 0.88f, 0.92f));
            Field(centaurus, "centaurus_field", "nesso", 1.2e7, 40, 150, 3500, 303, true,
                (r["titanium"], 30), (r["iron"], 25), (r["ice"], 25), (r["cobalt"], 6), (r["platinum"], 5), (r["gold"], 2));

            // Glacio: mundo gelado e sem vida.
            Body(glacio, "glacio", null, 8e6, 0, 0, new Color(0.76f, 0.86f, 0.95f));
            Field(glacio, "glacio_field", "glacio", 1.8e7, 100, 140, 3500, 606, false, // Glacio e da Magna (2026-11-30): sem piratas
                (r["ice"], 55), (r["iron"], 20), (r["titanium"], 12), (r["cobalt"], 6), (r["platinum"], 4));

            // Nulus: o mais distante e menor; lua Sulun.
            Body(nulus, "nulus", null, 4e6, 0, 0, new Color(0.5f, 0.36f, 0.32f));
            Body(nulus, "sulun", "nulus", 1.8e6, 2.2e8, 120, new Color(0.55f, 0.52f, 0.5f));
            Field(nulus, "nulus_field", "sulun", 5e6, 200, 180, 4000, 707, true,
                (r["titanium"], 28), (r["iron"], 25), (r["copper"], 15), (r["cobalt"], 10), (r["platinum"], 6), (r["gold"], 4), (r["liborium"], 1));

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

            // Estacoes do Sci-Fi Worlds (WorldsStationFactory) ate o autor fazer cada uma a mao (2026-12-01).
            foreach (var s in new[] { venera, nymora, aster, cinturao, centaurus, glacio, nulus }) s.stations.Clear();
            // Mapa do autor (2026-11-30): toda estacao principal orbita o planeta do setor (excecao: a Gollner, em
            // Luna). Cinturao Interno sem corporacao nem Federacao: so o Refugio de Kessel (e, depois, o entreposto
            // pirata "Restroom"). Os entrepostos ficam de fora ate o autor fazer cada um a mao.
            WorldsStation(aster, "luna_nova_station", "nova", "luna", 5e6, 0, 8, r, // Gollner
                Sell("iron", 1f), Sell("ice", 1f), Sell("medical", 0.95f), Sell("processors", 0.95f),
                Buy("copper", 1.25f), Buy("titanium", 1.3f), Buy("cobalt", 1.3f),
                Buy("ship_parts", 1.3f), Buy("construction", 1.25f), Buy("water", 1.3f));
            WorldsStation(aster, "aster_federal_station", "federation", "aster", 2.3e7, 300, 10, r, // Central da Federacao
                Sell("rations", 0.95f), Sell("medical", 1f), Sell("energy_cells", 0.95f), Sell("solid_fuel", 1f),
                Buy("ship_parts", 1.35f), Buy("alloys", 1.3f), Buy("processors", 1.3f), Buy("construction", 1.3f), Buy("iron", 1.25f), Buy("water", 1.25f),
                Buy("gold", 1.25f), Buy("ice", 1.1f));
            WorldsStation(venera, "venera_magna_station", "magna", "venera", 2.2e7, 90, 8, r, // Stellan
                Sell("copper", 1f), Sell("construction", 0.95f), Sell("alloys", 0.95f), Sell("ship_parts", 0.95f), Sell("solid_fuel", 0.95f),
                Buy("iron", 1.25f), Buy("ice", 1.3f), Buy("titanium", 1.35f), Buy("cobalt", 1.4f),
                Buy("scrap", 1.3f), Buy("processors", 1.3f), Buy("platinum", 1.25f), Buy("gold", 1.2f));
            WorldsStation(nymora, "nymora_nova_station", "nova", "nymora", 3e7, 320, 15, r, // Helix Research
                Sell("medical", 0.9f), Sell("processors", 0.95f), Sell("water", 0.95f),
                Buy("rations", 1.3f), Buy("energy_cells", 1.3f), Buy("ice", 1.3f), Buy("copper", 1.25f), Buy("cobalt", 1.3f), Buy("platinum", 1.3f));
            // Refugio de Kessel: carcaca tomada pelos Rogue$, agora no Cinturao, colada ao Grande Asteroide.
            WorldsStation(cinturao, "kessel_den", "pirates", "cinturao", 4.5e4, 0, 6, r,
                Sell("smoosh", 0.75f), Sell("mush_water", 0.75f), Sell("gregs", 0.75f), Sell("scrap", 0.8f), Sell("solid_fuel", 1.1f), Sell("iron", 0.9f), Sell("cobalt", 0.9f),
                Buy("medical", 1.5f), Buy("rations", 1.45f), Buy("ship_parts", 1.4f), Buy("energy_cells", 1.35f), Buy("ice", 1.3f));
            Faction("kessel_den", "rogues");
            WorldsStation(centaurus, "centaurus_atlas_station", "atlas", "centaurus", 1.55e8, 120, 18, r, // Alpha Legion
                Sell("ship_parts", 0.95f), Sell("energy_cells", 0.95f), Sell("rations", 0.95f), Sell("solid_fuel", 1f), Sell("medical", 1f),
                Buy("alloys", 1.3f), Buy("processors", 1.3f), Buy("construction", 1.3f), Buy("titanium", 1.3f), Buy("water", 1.25f), Buy("iron", 1.2f),
                Buy("liborium", 1.5f), Buy("ice", 1.1f));
            WorldsStation(glacio, "glacio_magna_station", "magna", "glacio", 1.4e7, 270, 20, r, // Aksel
                Sell("ice", 0.9f), Sell("water", 0.9f), Sell("titanium", 0.95f),
                Buy("rations", 1.35f), Buy("energy_cells", 1.3f), Buy("solid_fuel", 1.3f), Buy("medical", 1.3f), Buy("construction", 1.25f), Buy("platinum", 1.2f));
            // Nulus: as duas em volta do planeta, em polos opostos (nunca se encontram).
            WorldsStation(nulus, "nulus_federal_station", "federation", "nulus", 7e6, 0, -15, r, // Frontier
                Sell("energy_cells", 0.95f), Sell("scrap", 0.9f),
                Buy("rations", 1.35f), Buy("medical", 1.3f), Buy("ship_parts", 1.35f), Buy("solid_fuel", 1.3f), Buy("processors", 1.3f), Buy("ice", 1.1f));
            WorldsStation(nulus, "nulus_atlas_station", "atlas", "nulus", 7e6, 180, 15, r, // Bravo Legion
                Sell("cobalt", 0.95f), Sell("titanium", 0.95f), Sell("energy_cells", 1f),
                Buy("alloys", 1.3f), Buy("ship_parts", 1.35f), Buy("rations", 1.3f), Buy("medical", 1.3f), Buy("liborium", 1.5f), Buy("ice", 1.1f));

            venera.dominantCorporationId = "magna";
            nymora.dominantCorporationId = "nova";
            aster.dominantCorporationId = "nova";
            cinturao.dominantCorporationId = null; // sem corporacao e sem Federacao: territorio pirata
            cinturao.pirateSpawnScale = 1.5f; // campo denso do Cinturao: 50% mais piratas (autor, 2026-12-01)
            centaurus.dominantCorporationId = "atlas";
            glacio.dominantCorporationId = "magna";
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
            // Portal desativado para Epsilon Eridani (lore do autor, 2026-11-30: sistema 100% da Federacao), na borda
            // de Nulus, virado para fora do sistema.
            nulus.dormantGates = new List<GatePlacement>
            {
                new() { id = "gate_nulus_epsilon", at = new Placement { parentId = "nulus", distance = Scaled(nulus, "nulus", gateDistance[nulus]), angleDeg = nulus.mapAngleDeg } },
            };

            var galaxy = Asset<GalaxyDef>($"{WorldData}/Galaxy.asset");
            galaxy.sectors = new List<SectorDef> { venera, nymora, aster, cinturao, centaurus, glacio, nulus };
            galaxy.start = aster;
            foreach (var s in galaxy.sectors) EditorUtility.SetDirty(s);
            EditorUtility.SetDirty(galaxy);
            return galaxy;
        }

        // Faccao pirata dona do covil (lore de 2026-11-28): Rogue$ no Refugio de Kessel (contrabando), Marauders no
        // Covil Negro (mercenarios). A TechnoKrak3n nao tem covil: ela invade os sistemas federais que os outros tomam.
        static void Faction(string stationId, string factionId)
        {
            var def = AssetDatabase.LoadAssetAtPath<StationDef>($"{WorldData}/Station_{stationId}.asset");
            if (!def) return;
            def.factionId = factionId;
            EditorUtility.SetDirty(def);
        }

        // Estacao nova do Sci-Fi Worlds (WorldsStationFactory): so entra se o prefab ja foi gerado.
        static void WorldsStation(SectorDef s, string id, string corp, string parent, double dist, float angle, float elevation,
            Dictionary<string, ResourceDef> r, params (string res, bool sells, float mult)[] market)
        {
            string path = StationBuild.PrefabFor(id);
            if (!File.Exists(path)) { Debug.LogWarning("[PulseFactor] Estacao sem prefab (rode Generate Worlds Stations): " + id); return; }
            Station(s, id, corp, StationStyle.Prefab, ScienceDocks, parent, dist, angle, r, market);
            UsePrefab(id, path);
            Elevate(s, id, elevation);
        }

        static void UsePrefab(string stationId, string prefabPath)
        {
            var def = AssetDatabase.LoadAssetAtPath<StationDef>($"{WorldData}/Station_{stationId}.asset");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!def || !prefab) return;
            def.style = StationStyle.Prefab;
            def.prefab = prefab;
            def.dockSizes = PrefabStationBuilder.PadSizes(prefab).ToArray();
            EditorUtility.SetDirty(def);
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

        static readonly DockSize[] ScienceDocks = { DockSize.P, DockSize.P, DockSize.M };

        // A venda: as naves POLYGON com encaixe marcado (Hardpoint_Indicator) no prefab (pedido do autor, 2026-11-27)
        // e as cargueiras da Magna sem encaixe. Fase de testes: todo estaleiro vende todas; quem vende o que fica
        // para o autor decidir.
        static bool ForSale(ShipModelDef m)
        {
            var prefab = m.body ? m.body.prefab : null;
            if (!prefab) return false;
            if (m.body.classDef && m.body.classDef.shipClass == ShipClass.Cargo && prefab.name.StartsWith("Magna_")) return true;
            return prefab.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith(WeaponRules.IndicatorName));
        }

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
            // Magna vende as suas cargueiras (Cargox); todo estaleiro consome pecas (fase 2E).
            // Fase de testes (pedido do autor, 2026-11-28): toda estacao com estaleiro vende todas as naves POLYGON com
            // encaixe; quem vende o que fica para depois. As listas por estacao so dizem quem tem estaleiro.
            def.shipyardModels = !WorldsStationFactory.HasShipyard(id) ? new List<ShipModelDef>()
                : AssetDatabase.FindAssets("t:ShipModelDef", new[] { $"{Root}/Data/Ships" })
                    .Select(g => AssetDatabase.LoadAssetAtPath<ShipModelDef>(AssetDatabase.GUIDToAssetPath(g)))
                    .Where(m => m && ForSale(m)).OrderBy(m => m.body ? m.body.price : 0).ToList();
            def.hasShipyard = def.shipyardModels.Count > 0;
            def.market = market.Select(m => Entry(id, r[m.res], m.sells, m.mult, def.hasShipyard)).ToList();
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
            // Ilegais sem estoque por enquanto (pedido do autor, 2026-12-01): nem producao, ate haver outros pontos.
            if (res.illegal) { fill = 0f; rate = 0f; }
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
            // Rugosidade (2026-11-28, make_planets.py): <id>_rough.png ao lado do normal; mapa linear (nao sRGB).
            var roughPath = normalPath.Replace("_normal.png", "_rough.png");
            if (System.IO.File.Exists(roughPath))
            {
                if (AssetImporter.GetAtPath(roughPath) is TextureImporter ri && ri.sRGBTexture)
                {
                    ri.sRGBTexture = false;
                    ri.SaveAndReimport();
                }
                mat.SetTexture("_RoughMap", AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath));
            }
            mat.SetFloat("_Smoothness", 0.15f);
            PlanetLook(mat, id);
            EditorUtility.SetDirty(mat);

            body.mesh = mesh;
            body.material = mat;
            body.ring = ringFile != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{PrefabsDir}/{ringFile}") : null;
            EditorUtility.SetDirty(s);
        }

        // Pacote visual 2 (2026-12-01): nuvens, cidades e atmosfera de cada planeta principal. Luas ficam secas.
        // Luzes de cidade so em Aster: e o unico planeta habitado (autor, 2026-12-01).
        //   (cor da nuvem, opacidade, limiar, escala, cor das cidades, forca, cor da atmosfera, forca)
        static readonly Dictionary<string, (Color cloud, float alpha, float cover, float scale, Color city, float cities, Color atmo, float air)> Looks = new()
        {
            ["aster"] = (new Color(1f, 1f, 1f), 0.85f, 0.5f, 3.2f, new Color(1f, 0.72f, 0.38f), 1.4f, new Color(0.35f, 0.6f, 1f), 0.45f),
            ["venera"] = (new Color(1f, 0.8f, 0.55f), 0.75f, 0.42f, 2.2f, Color.black, 0f, new Color(1f, 0.6f, 0.3f), 0.5f),
            ["nymora"] = (new Color(0.7f, 0.92f, 0.5f), 0.42f, 0.54f, 2.8f, Color.black, 0f, new Color(0.55f, 0.95f, 0.45f), 0.4f),
            ["glacio"] = (new Color(0.92f, 0.97f, 1f), 0.6f, 0.56f, 3.6f, Color.black, 0f, new Color(0.6f, 0.85f, 1f), 0.35f),
            ["centaurus"] = (new Color(0.85f, 0.86f, 0.88f), 0.45f, 0.58f, 3f, Color.black, 0f, new Color(0.7f, 0.76f, 0.85f), 0.25f),
            ["nulus"] = (new Color(0.62f, 0.62f, 0.8f), 0.4f, 0.6f, 2.6f, Color.black, 0f, new Color(0.5f, 0.42f, 0.95f), 0.3f),
        };

        static void PlanetLook(Material mat, string id)
        {
            bool has = Looks.TryGetValue(id, out var l);
            mat.SetFloat("_CloudAlpha", has ? l.alpha : 0f);
            mat.SetFloat("_CityStrength", has ? l.cities : 0f);
            mat.SetFloat("_AtmoStrength", has ? l.air : 0f);
            if (!has) return;
            mat.SetColor("_CloudColor", l.cloud);
            mat.SetFloat("_CloudCover", l.cover);
            mat.SetFloat("_CloudScale", l.scale);
            mat.SetColor("_CityColor", l.city);
            mat.SetColor("_AtmoColor", l.atmo);
        }

        // Textura propria do Grande Asteroide: camadas, rocha mais escura e manchas de varios minerios (ferro, cobre
        // oxidado e pontos de ouro): a rocha-mae de onde saiu o cinturao.
        static Material GreatAsteroidMaterial(Shader shader)
        {
            var m = Asset<Material>($"{MatDir}/M_GreatAsteroid.mat", () => new Material(shader));
            m.shader = shader;
            m.SetColor("_RockLight", new Color(0.42f, 0.38f, 0.34f));
            m.SetColor("_RockDark", new Color(0.12f, 0.11f, 0.1f));
            m.SetFloat("_NoiseScale", 7f);
            m.SetFloat("_Bands", 0.8f);
            m.SetColor("_OreColor", new Color(0.55f, 0.22f, 0.1f));
            m.SetColor("_OreColor2", new Color(0.22f, 0.6f, 0.55f, 1f));
            m.SetFloat("_OreAmount", 0.4f);
            m.SetFloat("_OreVeins", 0.5f);
            m.SetFloat("_OreMetal", 0.35f);
            m.SetFloat("_OreSmooth", 0.4f);
            m.SetFloat("_Sparkle", 0f);
            m.SetFloat("_OreGlow", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Grande Asteroide: 6 rochas do pacote fundidas numa malha so, comprida no Y (o ScaledProxy mede o diametro
        // pelo Y, entao o maior eixo vale o raio do corpo). Salva como asset proprio; no editor a malha do pacote pode
        // ser lida mesmo sem Read/Write.
        static Mesh GreatAsteroidMesh(Mesh source)
        {
            var parts = new (Vector3 pos, Vector3 euler, Vector3 scale)[]
            {
                (new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0.62f, 1f, 0.7f)),
                (new Vector3(0.22f, 0.32f, 0.08f), new Vector3(30f, 70f, 10f), new Vector3(0.45f, 0.5f, 0.42f)),
                (new Vector3(-0.2f, -0.3f, 0.12f), new Vector3(-20f, 140f, 35f), new Vector3(0.5f, 0.55f, 0.45f)),
                (new Vector3(0.05f, 0.42f, -0.18f), new Vector3(60f, 15f, -25f), new Vector3(0.36f, 0.38f, 0.33f)),
                (new Vector3(-0.15f, 0.12f, -0.22f), new Vector3(10f, 210f, 50f), new Vector3(0.38f, 0.4f, 0.36f)),
                (new Vector3(0.18f, -0.4f, -0.08f), new Vector3(-45f, 300f, 20f), new Vector3(0.32f, 0.36f, 0.3f)),
            };
            var unit = 1f / Mathf.Max(source.bounds.size.x, source.bounds.size.y, source.bounds.size.z);
            var combine = parts.Select(p => new CombineInstance
            {
                mesh = source,
                transform = Matrix4x4.TRS(p.pos, Quaternion.Euler(p.euler), p.scale * unit) * Matrix4x4.Translate(-source.bounds.center),
            }).ToArray();
            var m = new Mesh { name = "GreatAsteroid" };
            m.CombineMeshes(combine, true, true);
            m.RecalculateNormals();
            m.RecalculateBounds();
            string path = $"{MatDir}/GreatAsteroid.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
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
            // Nave inicial: a Pioneer (POLYGON, da Atlas).
            boot.startingShip = AssetDatabase.LoadAssetAtPath<ShipModelDef>($"{Root}/Data/Ships/Model_pioneer.asset");
            boot.catalog = AssetDatabase.FindAssets("t:BlockDef", new[] { Root + "/Data/Ships/Blocks" })
                .Select(g => AssetDatabase.LoadAssetAtPath<BlockDef>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            boot.resources = Goods.Select(k => res[k]).ToList();
            // Portal do POLYGON (2026-11-27; o do kit saiu em 2026-12-01).
            boot.gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PolyGateFactory.PrefabPath);
            // Riscos da dobra: a poeira espacial (SpaceDust) de novo; o pacote "Free Warp Drive Effects" saiu (2026-11-28).
            boot.weaponModels = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Prefabs/Hardpoints" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).Where(g => g).ToList();
            boot.weapons = AssetDatabase.FindAssets("t:WeaponDef", new[] { Root + "/Data/Weapons" })
                .Select(g => AssetDatabase.LoadAssetAtPath<WeaponDef>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            // Trafego de carga com as cargueiras da Magna (2026-12-01; as naves antigas sairam do jogo).
            boot.smallTraders = new[] { "cargox_t1", "cargox_mule" }
                .Select(id => AssetDatabase.LoadAssetAtPath<ShipModelDef>($"{Root}/Data/Ships/Model_{id}.asset")).Where(m => m).ToList();
            boot.mediumTrader = AssetDatabase.LoadAssetAtPath<ShipModelDef>($"{Root}/Data/Ships/Model_cargox_t2.asset");
            boot.corporations = new[] { "nova", "magna", "atlas", "federation" }
                .Select(id => AssetDatabase.LoadAssetAtPath<CorporationDef>($"{WorldData}/Corp_{id}.asset")).Where(c => c).ToList();
            // Asteroides (2026-12-01): a rocha do POLYGON (SM_Env_Astroid_01, ja leve) nos tres niveis, com o material
            // do pacote em copia com instancing. A rocha do kit Creepy Cat saiu com o pacote.
            const string Rock = "Assets/PolygonSciFiSpace/Models/SM_Env_Astroid_01.fbx";
            var rockMesh = AssetDatabase.LoadAllAssetsAtPath(Rock).OfType<Mesh>().FirstOrDefault();
            boot.asteroidLods = rockMesh ? new[] { rockMesh, rockMesh, rockMesh } : new Mesh[0];
            var packRock = AssetDatabase.LoadAllAssetsAtPath(Rock).OfType<GameObject>().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true))
                .Select(r => r.sharedMaterial).FirstOrDefault(x => x);
            // Rocha padrao (2026-12-01): shader AsteroidRock (textura de rocha no shader; o minerio entra por cima no
            // jogo, por recurso). Sem o shader, a copia do material do pacote como antes.
            var rockShader = Shader.Find("PulseFactor/AsteroidRock");
            if (packRock || rockShader)
            {
                var rock = Asset<Material>($"{MatDir}/M_AsteroidRock.mat", () => rockShader ? new Material(rockShader) : new Material(packRock));
                if (rockShader) rock.shader = rockShader;
                else { rock.shader = packRock.shader; rock.CopyPropertiesFromMaterial(packRock); }
                rock.enableInstancing = true;
                EditorUtility.SetDirty(rock);
                boot.asteroidRockMaterial = rock;
                // Grande Asteroide (autor, 2026-12-01): o corpo principal do Cinturao e uma rocha gigante, nao um
                // planeta: a mesma rocha dos campos, sem atmosfera.
                var belt = galaxy.sectors.Find(s => s.id == "cinturao");
                var big = belt?.bodies.Find(b => b.id == "cinturao");
                if (big != null && rockMesh)
                {
                    big.mesh = GreatAsteroidMesh(rockMesh);
                    big.material = rockShader ? GreatAsteroidMaterial(rockShader) : rock;
                    big.rock = true;
                    EditorUtility.SetDirty(belt);
                }
            }
            if (boot.asteroidLods.Length == 0 || !boot.asteroidRockMaterial) Debug.LogWarning("[PulseFactor] Rocha do POLYGON nao encontrada: campos com esferas simples.");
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
