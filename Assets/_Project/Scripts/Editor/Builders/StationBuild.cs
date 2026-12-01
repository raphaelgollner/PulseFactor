using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Logica do Station Builder (sem janela). Refeito em 2026-11-27 so com o pacote POLYGON Sci-Fi Space (pedido
    // do autor): pecas por categoria, "All" com todos os prefabs do pacote e as pecas prontas da Apollo nova
    // (pousos P e M/G com as luzes ambar da marcacao, refletor no poste, giroflex). Salvar faz como a Apollo:
    // casco com o detalhe Cassette Futurism, so as luzes do jogo, casca de colisao por fora em cubos de 4 m e malhas
    // juntadas; pintura do tema de corporacao opcional.
    public static class StationBuild
    {
        public const string RootName = "StationBuild";
        public const string ScenePath = "Assets/_Project/Scenes/Builders/StationBuilder.unity";
        public const string OutFolder = "Assets/_Project/Prefabs/Stations/Built";
        public const string SourceFolder = OutFolder + "/Source";

        public static readonly string[] Categories = { BuilderCore.AllCategory, "Plataformas", "Estrutura", "Equipamentos", "Luzes", "Carga", "Ambiente", "Naves", "Props", "Letreiros", "Anúncios", "Módulos (Pod)", "Sucata", "Comércio" };
        public static readonly string[] ThemeNames = { "Sem pintura", "Magna", "Nova", "Atlas", "Federação", "Piratas (carcaça)" };

        public static int ThemeIndex;
        public static CorpStationFactory.Theme Theme => ThemeIndex <= 0 ? null : CorpStationFactory.Themes[ThemeIndex - 1];

        static List<PaletteItem> palette;

        public static List<PaletteItem> Palette()
        {
            if (palette != null && palette.All(i => i.prefab || i.create != null)) return palette;
            var list = new List<PaletteItem>();
            GameObject Thumb(string name) => ShipBuild.Prefabs().Where(p => Path.GetFileNameWithoutExtension(p) == name).Select(AssetDatabase.LoadAssetAtPath<GameObject>).FirstOrDefault();
            void Gen(string id, string label, string cat, string thumb, string note, System.Func<Transform, GameObject> create) =>
                list.Add(new PaletteItem { id = "station:gen:" + id, label = label, category = cat, thumbOf = Thumb(thumb), note = note, create = create });

            Gen("pad_p", "Pouso P (48 m)", "Plataformas", "SM_Bld_Landing_Platform_01",
                "Plataforma de pouso P (48 m) com as luzes âmbar da marcação. O jogo cria a doca pelo nome Landing_Area_P; " +
                "a coluna de 160 m acima dela fica sem colisão.", p => PolyStationFactory.Pad(p, false));
            Gen("pad_mg", "Pouso M/G (84 m)", "Plataformas", "SM_Bld_Landing_Platform_01",
                "Plataforma de pouso M/G (84 m) com luzes. As M_G alternam M e G na estação.", p => PolyStationFactory.Pad(p, true));
            Gen("pad_g", "Pouso G (140 m)", "Plataformas", "SM_Bld_Landing_Platform_01",
                "Plataforma de pouso G (140 m) com luzes, só para naves G (Landing_Area_G).", PolyStationFactory.PadG);
            Gen("flood", "Refletor no poste", "Luzes", "SM_Prop_Light_Panel_02",
                "Poste de 16 m com painel de luz e holofote branco, mirando 30 m à frente (gire o suporte para apontar).", PolyStationFactory.FloodLight);
            Gen("beacon", "Giroflex", "Luzes", "SM_Prop_Light_Small_08", "Lâmpada vermelha com luz, como as das antenas da Apollo.", PolyStationFactory.BeaconLight);

            // Paineis de anuncio prontos (AdBoards.SavePanels): horizontal e vertical por corporacao, Federacao e piratas.
            foreach (var g in AdBoards.PanelGroups)
                foreach (bool vertical in new[] { false, true })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdBoards.PanelPath(g.id, vertical));
                    if (!prefab) continue;
                    list.Add(new PaletteItem
                    {
                        id = $"station:ad:{g.id}:{(vertical ? "v" : "h")}", label = $"Anúncio {g.label} ({(vertical ? "vertical" : "horizontal")})",
                        category = "Anúncios", prefab = prefab,
                        note = "Painel de anúncio com tela CRT que troca os anúncios do grupo, luz de fundo e colisor. A tela fica virada para -Z (gire para apontar).",
                    });
                }

            // Paineis pequenos de parede (comida, cargueiros, minerio, terminais animados...).
            foreach (var g in AdBoards.SmallGroups)
                foreach (bool vertical in new[] { false, true })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdBoards.SmallPanelPath(g.id, vertical));
                    if (!prefab) continue;
                    list.Add(new PaletteItem
                    {
                        id = $"station:adsmall:{g.id}:{(vertical ? "v" : "h")}", label = $"Painel {g.label} ({(vertical ? "vertical" : "horizontal")})",
                        category = "Anúncios", prefab = prefab,
                        note = g.terminal ? "Terminal animado (quadros a cada 0,5 s), ~4 m. Tela virada para -Z." : "Painel de parede (~4 m) que troca os anúncios do grupo. Tela virada para -Z.",
                    });
                }

            // Molduras do Sci-Fi Worlds com os nossos anuncios (AdBoards.SaveWorldsFrames).
            // Um item por moldura; o ciclo de anuncios (Federacao, Nova, comercio, piratas...) e escolhido no inspetor.
            foreach (var f in AdBoards.WorldsFrames)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdBoards.WorldsAdPath(f.frame));
                if (!prefab) continue;
                list.Add(new PaletteItem
                {
                    id = $"station:adworlds:{f.frame}", label = $"{f.label} ·W",
                    category = "Anúncios", prefab = prefab,
                    note = (f.spin != "" ? "Moldura do Sci-Fi Worlds com os nossos anúncios; gira devagar." : "Moldura do Sci-Fi Worlds com os nossos anúncios.") +
                           " Troque o ciclo de anúncios no inspetor (Ad Board > Cycle).",
                });
            }

            // POLYGON Sci-Fi Worlds (2026-11-28): modulos Pod, plataformas, predios corporativos, sucata, comercio,
            // letreiros, luzes e rochas. Personagens, armas de mao, plantas e chao de planeta ficam de fora.
            foreach (var path in WorldsPrefabs())
            {
                string name = Path.GetFileNameWithoutExtension(path);
                var cat = WorldsCategory(name);
                if (cat == null) continue;
                list.Add(new PaletteItem
                {
                    id = "station:worlds:" + name, label = (name.StartsWith("SM_") ? name.Substring(3) : name).Replace("_", " ") + " ·W",
                    category = cat, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                });
            }

            foreach (var path in ShipBuild.Prefabs())
            {
                string name = Path.GetFileNameWithoutExtension(path);
                list.Add(new PaletteItem
                {
                    id = "station:poly:" + name, label = name.StartsWith("SM_") ? name.Substring(3).Replace("_", " ") : name.Replace("_", " "),
                    category = Category(name, path) ?? "", prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                });
            }
            palette = list;
            BuilderCore.Register(list);
            return list;
        }

        static bool Has(string n, params string[] keys) => keys.Any(k => n.Contains(k));

        public const string WorldsPack = "Assets/PolygonSciFiWorlds/Prefabs";

        public static IEnumerable<string> WorldsPrefabs() => AssetDatabase.IsValidFolder(WorldsPack)
            ? AssetDatabase.FindAssets("t:Prefab", new[] { WorldsPack }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Where(p => !p.Contains("/Characters/") && !p.Contains("/Weapons/") && !p.Contains("/FX/") && !p.Contains("/Generic/") && !p.Contains("/Decal/"))
                .OrderBy(p => Path.GetFileName(p))
            : Enumerable.Empty<string>();

        // Categoria de uma peca do Sci-Fi Worlds (null = fica de fora).
        static string WorldsCategory(string n)
        {
            if (n.StartsWith("SM_Bld_Pod")) return "Módulos (Pod)";
            if (Has(n, "Scav", "Junk")) return "Sucata";
            if (Has(n, "Vendor", "Vending", "Syncola")) return "Comércio";
            if (Has(n, "LaunchPad")) return "Plataformas";
            if (Has(n, "SM_Bld_Light", "SM_Prop_Light", "Lamp")) return "Luzes";
            if (Has(n, "Banner", "Billboard", "Poster", "Symbol", "Holosign", "Monitor", "Sign")) return "Letreiros";
            if (Has(n, "Crate", "Cardboard", "Barrel", "Container")) return "Carga";
            if (Has(n, "Antenna", "Satellite", "Tether", "Cable", "Drill", "Hydroponic", "Tank", "Generator", "Pipe")) return "Equipamentos";
            if (n.StartsWith("SM_Bld_")) return "Estrutura";
            if (n.StartsWith("SM_Env_") && Has(n, "Rock", "Asteroid", "Floating", "Crater", "Artifact", "Cliff", "Core", "Blob")) return "Ambiente";
            if (n.StartsWith("SM_Veh_")) return "Naves";
            if (n.StartsWith("SM_Prop_") && !Has(n, "Skeleton", "Alien")) return "Props";
            return null;
        }

        // Categoria de estacao de um prefab do pacote (null = so em "All").
        static string Category(string n, string path)
        {
            if (Has(n, "Landing_Platform", "Hangar")) return "Plataformas";
            if (path.Contains("/Signs/") || n.StartsWith("SM_Sign")) return "Letreiros";
            if (n.StartsWith("SM_Bld_")) return "Estrutura";
            if (Has(n, "SM_Prop_Light")) return "Luzes";
            if (Has(n, "Crate", "Container", "Barrel", "Cargo", "SM_Prop_Detail_Box", "Oxygen_Tank", "Battery")) return "Carga";
            if (Has(n, "Antenna", "Satellite", "Dish", "Turret", "Solar", "Tank", "Generator", "Radar", "SpaceWalk_Tube", "Pipe", "Hose", "Missile")) return "Equipamentos";
            if (n.StartsWith("SM_Env_")) return "Ambiente";
            if (n.StartsWith("SM_Ship_") || n.StartsWith("SM_Veh_")) return "Naves";
            if (n.StartsWith("SM_Prop_")) return "Props";
            return null;
        }

        // ---------- Salvar ----------

        public class Report
        {
            public string path, error;
            public int padsP, padsM, padsG, colliders, lights;
            public Vector3 size;
            public override string ToString() => error ?? $"Salva em {path}\nTamanho {size.x:0} x {size.y:0} x {size.z:0} m · " +
                $"pousos P {padsP}, M {padsM}, G {padsG} · caixas de colisão {colliders} · luzes {lights}" +
                (padsP + padsM + padsG == 0 ? "\nATENÇÃO: sem plataforma de pouso, nenhuma nave consegue docar." : "");
        }

        // Nome do arquivo de cada estacao do jogo (pedido do autor, 2026-12-01): corporacao_nome-da-estacao_localizacao.
        // A chave e o id da estacao nos dados do mundo; estacao fora da tabela usa o proprio id como nome.
        public static readonly Dictionary<string, string> FileNames = new()
        {
            ["luna_nova_station"] = "nova_estacao-gollner_luna",
            ["aster_federal_station"] = "federacao_central-da-federacao_aster",
            ["venera_magna_station"] = "magna_estacao-stellan_venera",
            ["nymora_nova_station"] = "nova_helix-research_nymora",
            ["kessel_den"] = "rogues_refugio-de-kessel_cinturao",
            ["centaurus_atlas_station"] = "atlas_alpha-legion_centaurus",
            ["glacio_magna_station"] = "magna_estacao-aksel_glacio",
            ["nulus_federal_station"] = "federacao_estacao-frontier_nulus",
            ["nulus_atlas_station"] = "atlas_bravo-legion_nulus",
        };

        public static string FileName(string id)
        {
            id = BuilderCore.Safe(id, lower: true);
            return FileNames.TryGetValue(id, out var name) ? name : id;
        }

        public static string PrefabFor(string id) => $"{OutFolder}/{FileName(id)}.prefab";
        public static string SourceFor(string id) => $"{SourceFolder}/{FileName(id)}.prefab";

        // Renomeia os prefabs (e as fontes) do padrao antigo "Station_<id>" para os nomes da tabela (mantem as
        // referencias: o Unity move o asset com o mesmo GUID).
        [MenuItem("PulseFactor/Estacoes: renomear prefabs para os nomes do jogo")]
        public static void RenameToGameNames()
        {
            foreach (var folder in new[] { OutFolder, SourceFolder })
                foreach (var file in System.IO.Directory.GetFiles(folder, "Station_*.prefab"))
                {
                    string old = file.Replace('\\', '/');
                    string id = System.IO.Path.GetFileNameWithoutExtension(old).Substring("Station_".Length);
                    string err = AssetDatabase.MoveAsset(old, $"{folder}/{FileName(id)}.prefab");
                    Debug.Log($"[StationBuild] {old} -> {FileName(id)} {(string.IsNullOrEmpty(err) ? "ok" : err)}");
                }
            AssetDatabase.SaveAssets();
        }

        // Lampadas do pacote (paineis de luz, luzes de detalhe, luzes pequenas) ganham uma luz pontual de verdade
        // (2026-11-27). As das plataformas de pouso ja tem a sua; o giroflex tambem. Nome "LampLight" (o SaveTo mantem).
        public static int AddLampLights(GameObject root)
        {
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                string name = r.name;
                bool lamp = name.StartsWith("SM_Prop_Light_Panel") || name.StartsWith("SM_Prop_Detail_Lights") || name.StartsWith("SM_Prop_Light_Small")
                            || name.StartsWith("SM_Prop_Light_Strip") || name.StartsWith("SM_Prop_Lamp");
                if (!lamp) continue;
                bool skip = false;
                for (var p = r.transform; p && p != root.transform; p = p.parent)
                    if (p.name.StartsWith("Landing_Area") || p.name.StartsWith("Flood") || p.name.StartsWith("Beacon") || p.GetComponent<Light>() || p.GetComponent<BeaconSpin>()
                        || p.Find("LampLight")) { skip = true; break; } // ja tem a luz posta no construtor
                if (skip || r.GetComponentInChildren<Light>(true)) continue;
                var b = r.bounds;
                var go = new GameObject("LampLight");
                go.transform.SetParent(r.transform, true);
                go.transform.position = b.center;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.86f, 0.66f);
                l.range = Mathf.Clamp(b.size.magnitude * 3f, 8f, 30f);
                l.intensity = 4f;
                l.shadows = LightShadows.None;
                n++;
            }
            return n;
        }

        public static Report Save(GameObject root, string id)
        {
            id = BuilderCore.Safe(id, lower: true);
            if (string.IsNullOrEmpty(id)) return new Report { error = "Dê um id para a estação (ex.: minha_estacao)." };
            if (BuilderCore.Parts(root).childCount == 0) return new Report { error = "A montagem está vazia." };
            Directory.CreateDirectory(OutFolder);
            var (clone, _) = BuilderCore.CloneForSave(root);
            clone.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            string path = PrefabFor(id);
            AddLampLights(clone);
            PolyStationFactory.HullDetail(clone);
            // Malhas combinadas com prefixo proprio (nao sobrescreve as das estacoes por corporacao).
            CorpStationFactory.SaveTo(clone, "built_" + id, Theme, Theme != null, path, 4f, 200);
            // Tema pirata: cerco de asteroides e neblina vermelha em volta (padrao das estacoes piratas, 2026-11-28).
            if (Theme != null && Theme.id == "pirates")
            {
                var contents = PrefabUtility.LoadPrefabContents(path);
                PirateDenFactory.Surroundings(contents, id.Sum(c => (int)c) * 31 + id.Length); // semente estavel por id
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                PrefabUtility.UnloadPrefabContents(contents);
            }
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var pads = PrefabStationBuilder.PadSizes(saved);
            var report = new Report
            {
                path = path,
                size = BuilderCore.BoundsOf(saved.transform).size,
                padsP = pads.Count(s => s == DockSize.P),
                padsM = pads.Count(s => s == DockSize.M),
                padsG = pads.Count(s => s == DockSize.G),
                colliders = saved.GetComponentsInChildren<Collider>(true).Count(c => !c.isTrigger),
                lights = saved.GetComponentsInChildren<Light>(true).Length,
            };
            BuilderCore.SaveSource(root, SourceFor(id));
            AssetDatabase.SaveAssets();
            Debug.Log("[StationBuilder] " + report);
            return report;
        }
    }
}
