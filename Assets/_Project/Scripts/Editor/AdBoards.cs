using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Telas de anuncio nas estacoes POLYGON (pedido do autor, 2026-11-27): so na Apollo e nos covis piratas.
    // Moldura limpa 16:9 / 9:16 (as telas do pacote sao 4:3 e cheias de botoes), tela CRT (PulseFactor/AdScreen)
    // que troca de anuncio, luz de fundo plana na cor do anuncio. Grandes para ler da cabine: 48 m (le o titulo
    // a ~120 m). Ficam na borda da estacao, de frente para fora, longe da direcao das plataformas.
    // Piratas: anuncios da Federacao vandalizados, molduras tortas e enferrujadas, tela com defeito.
    // Os anuncios saem de Docs/Art (make_ads.py, ad_styles.py, vandal_ads.py) e sao copiados para
    // Assets/PolygonSciFiSpace/PulseFactor/Ads (fora do git: tem renders das pecas do pacote).
    public static class AdBoards
    {
        const string Src = "Docs/Art/Ads";
        const string TexFolder = "Assets/PolygonSciFiSpace/PulseFactor/Ads";
        const string MatFolder = "Assets/_Project/Materials/Ads";

        public static readonly string[] ApolloWide = { "style_nova_apollo", "style_magna_cargox", "style_fed_safety", "style_nova_pioneer", "style_atlas_striker", "style_fed_jumpnet", "style_fed_contraband" };
        public static readonly string[] ApolloTall = { "style_v_nova", "style_v_fed", "style_v_magna", "style_v_atlas", "style_v_fed_gate" };
        public static readonly string[] PirateWide = { "vandal_fed_safety", "vandal_pirate_smoosh", "vandal_fed_contraband", "vandal_fed_jumpnet" };
        public static readonly string[] PirateTall = { "vandal_v_fed", "vandal_v_fed_gate" };
        // Portal de salto: versao "outdoor" (titulo enorme, para ler de longe) e as verticais.
        public static readonly string[] GateWide = { "outdoor_fed_jumpnet", "outdoor_magna", "outdoor_fed_safety", "outdoor_nova", "outdoor_atlas" };
        public static readonly string[] GateTall = { "style_v_fed_gate", "style_v_magna", "style_v_fed", "style_v_nova", "style_v_atlas" };

        public struct Set
        {
            public string[] wide, tall;
            public int wideCount, tallCount;
            public float width;
            public bool pirate;
            public int seed;
            public string plate; // placa da corporacao da estacao (opcional)
        }

        public static Set Apollo => new() { wide = ApolloWide, tall = ApolloTall, wideCount = 3, tallCount = 2, width = 48f, seed = 3, plate = "style_plate_nova" };
        public static Set Pirates(int seed) => new() { wide = PirateWide, tall = PirateTall, wideCount = 2, tallCount = 1, width = 40f, pirate = true, seed = seed };

        // ---------- Paineis soltos (Station Builder, 2026-11-27) ----------

        // So o painel (moldura, tela CRT que troca os anuncios com estatica, luz de fundo e colisor), sem pernas nem
        // suportes: um horizontal (16:9) e um vertical (9:16) por grupo. Ficam na categoria "Anuncios" do builder.
        public const string PanelFolder = "Assets/PolygonSciFiSpace/PulseFactor/AdPanels";
        public const float PanelWidth = 20f, PanelTallWidth = 10f;

        public static readonly (string id, string label, string[] wide, string[] tall, bool pirate)[] PanelGroups =
        {
            ("nova", "Nova", new[] { "style_nova_apollo", "style_nova_pioneer", "outdoor_nova" }, new[] { "style_v_nova" }, false),
            ("magna", "Magna", new[] { "style_magna_cargox", "outdoor_magna" }, new[] { "style_v_magna" }, false),
            ("atlas", "Atlas", new[] { "style_atlas_striker", "outdoor_atlas" }, new[] { "style_v_atlas" }, false),
            ("federation", "Federação", new[] { "style_fed_safety", "style_fed_jumpnet", "style_fed_contraband", "outdoor_fed_jumpnet", "outdoor_fed_safety" },
                new[] { "style_v_fed", "style_v_fed_gate" }, false),
            ("pirates", "Piratas", PirateWide, PirateTall, true),
        };

        public static string PanelPath(string group, bool vertical) => $"{PanelFolder}/AdPanel_{group}_{(vertical ? "V" : "H")}.prefab";

        [MenuItem("PulseFactor/Generate Ad Panels")]
        public static void SavePanels()
        {
            Directory.CreateDirectory(PanelFolder);
            int n = 0;
            foreach (var g in PanelGroups)
                foreach (bool vertical in new[] { false, true })
                {
                    var root = new GameObject($"AdPanel_{g.id}_{(vertical ? "V" : "H")}");
                    if (Panel(root.transform, vertical ? PanelTallWidth : PanelWidth, vertical, vertical ? g.tall : g.wide, g.pirate, n))
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, PanelPath(g.id, vertical));
                        n++;
                    }
                    Object.DestroyImmediate(root);
                }
            AssetDatabase.SaveAssets();
            Debug.Log($"[AdBoards] {n} paineis em {PanelFolder}");
        }

        // Moldura (caixa escura com friso), tela e colisor no proprio objeto; a tela olha para -Z (frente do painel).
        static bool Panel(Transform board, float w, bool vertical, string[] names, bool pirate, int index, float interval = -1f, bool frames = false)
        {
            var list = names.Select(n => (n, Tex(n))).Where(x => x.Item2).ToArray();
            if (list.Length == 0) { Debug.LogWarning("[AdBoards] Sem anuncios para " + board.name); return false; }
            float h = vertical ? w * 16f / 9f : w * 9f / 16f;
            var dark = pirate ? Mat("AdFrame_Rust", "Universal Render Pipeline/Lit", new Color(0.24f, 0.15f, 0.1f), 0.1f)
                : Mat("AdFrame_Dark", "Universal Render Pipeline/Lit", new Color(0.13f, 0.14f, 0.16f), 0.35f);
            var trim = pirate ? Mat("AdFrame_TrimRed", "Universal Render Pipeline/Unlit", new Color(0.55f, 0.1f, 0.05f))
                : Mat("AdFrame_Trim", "Universal Render Pipeline/Unlit", new Color(0.95f, 0.62f, 0.2f));
            float t = w < 8f ? Mathf.Max(0.1f, w * 0.035f) : Mathf.Max(0.4f, w * 0.03f); // paineis pequenos: moldura fina
            Box(board, new Vector3(0f, 0f, t * 0.5f), new Vector3(w + t * 1.6f, h + t * 1.6f, t), dark);
            Box(board, new Vector3(0f, -h / 2f - t, -0.05f), new Vector3(w + t * 1.6f, t * 0.35f, t * 0.5f), trim);
            Box(board, new Vector3(0f, h / 2f + t, -0.05f), new Vector3(w + t * 1.6f, t * 0.35f, t * 0.5f), trim);
            var hit = board.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(0f, 0f, t * 0.5f);
            hit.size = new Vector3(w + t * 1.6f, h + t * 1.6f, t * 1.5f);
            Face(board, w, h, list, ScreenMat(pirate), pirate, interval > 0f ? interval : pirate ? 14f : 18f, index * 1.7f);
            if (frames && board.GetComponentInChildren<AdScreen>() is { } screen) { screen.frames = true; screen.offset = 0f; }
            else
            {
                // Ciclo no inspetor (2026-11-28): vazio = os anuncios do grupo; escolha um ciclo para trocar.
                board.gameObject.AddComponent<AdBoard>();
                foreach (var s in board.GetComponentsInChildren<AdScreen>()) { s.vertical = vertical; s.orientationKnown = true; }
            }
            return true;
        }

        // ---------- Paineis pequenos de parede (2026-11-28, Docs/Art/small_ads.py) ----------

        // ~4 x 2,25 m (horizontal) e 2,25 x 4 m (vertical). Terminais: 6 quadros trocando a cada 0,5 s.
        public const float SmallWidth = 4f, SmallTallWidth = 2.25f;

        public static readonly (string id, string label, string[] ads, bool terminal, bool pirate)[] SmallGroups =
        {
            ("nova", "Nova", new[] { "corp_nova" }, false, false),
            ("magna", "Magna", new[] { "corp_magna" }, false, false),
            ("atlas", "Atlas", new[] { "corp_atlas" }, false, false),
            ("federation", "Federação", new[] { "corp_fed" }, false, false),
            ("food", "Comida e bebida", new[] { "food_cola", "food_noodles", "food_coffee" }, false, false),
            ("haulers", "Cargueiros", new[] { "hauler_tons", "hauler_sleep", "hauler_safe" }, false, false),
            ("ore", "Minério", new[] { "ore_buy", "ore_sell" }, false, false),
            ("term_log", "Terminal: log", new[] { "term_log" }, true, false),
            ("term_graph", "Terminal: gráfico", new[] { "term_graph" }, true, false),
            ("term_sys", "Terminal: sistema", new[] { "term_sys" }, true, false),
            // Covis piratas (2026-11-28, Docs/Art/vandal_small.py): moldura enferrujada e tela com defeito.
            ("pirate_corps", "Pirata: corporações pichadas", new[] { "vandal_corp_nova", "vandal_corp_magna", "vandal_corp_atlas", "vandal_corp_fed" }, false, true),
            ("pirate_life", "Pirata: comida, cargueiros e minério pichados", new[] { "vandal_food_cola", "vandal_food_noodles", "vandal_food_coffee",
                "vandal_hauler_tons", "vandal_hauler_sleep", "vandal_hauler_safe", "vandal_ore_buy", "vandal_ore_sell" }, false, true),
            ("pirate_factions", "Pirata: Rogue$, Marauders e TechnoKrak3n", new[] { "faction_rogues", "faction_marauders", "faction_technokraken" }, false, true),
            ("pirate_term_log", "Pirata: terminal log invadido", new[] { "hack_log" }, true, true),
            ("pirate_term_graph", "Pirata: terminal gráfico invadido", new[] { "hack_graph" }, true, true),
            ("pirate_term_sys", "Pirata: terminal sistema invadido", new[] { "hack_sys" }, true, true),
        };

        public static string SmallPanelPath(string group, bool vertical) => $"{PanelFolder}/AdPanelSmall_{group}_{(vertical ? "V" : "H")}.prefab";

        static string[] SmallNames((string id, string label, string[] ads, bool terminal, bool pirate) g, bool vertical)
        {
            string o = vertical ? "v" : "h";
            return g.terminal
                ? Enumerable.Range(0, 6).Select(k => $"small/small_{g.ads[0]}_{o}_{k}").ToArray()
                : g.ads.Select(a => $"small/small_{a}_{o}").ToArray();
        }

        [MenuItem("PulseFactor/Generate Small Ad Panels")]
        public static void SaveSmallPanels()
        {
            Directory.CreateDirectory(PanelFolder);
            int n = 0;
            foreach (var g in SmallGroups)
                foreach (bool vertical in new[] { false, true })
                {
                    var root = new GameObject($"AdPanelSmall_{g.id}_{(vertical ? "V" : "H")}");
                    if (Panel(root.transform, vertical ? SmallTallWidth : SmallWidth, vertical, SmallNames(g, vertical), g.pirate, n,
                            g.terminal ? 0.5f : 14f, g.terminal))
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, SmallPanelPath(g.id, vertical));
                        n++;
                    }
                    Object.DestroyImmediate(root);
                }
            AssetDatabase.SaveAssets();
            Debug.Log($"[AdBoards] {n} paineis pequenos em {PanelFolder}");
        }

        // ---------- Molduras do Sci-Fi Worlds com os nossos anuncios (2026-11-28) ----------

        // As placas e outdoors do pacote (SM_Prop_Billboard_*) com a nossa tela CRT no lugar dos anuncios deles: mesma
        // malha e tamanho. Horizontal ou vertical sai da malha (anuncio deitado no UV = horizontal). As de quatro
        // faces giram devagar (anel, coluna e os cubos dos postes).
        // Um prefab por moldura (pedido do autor, 2026-11-28): o ciclo de anuncios e escolhido no inspetor
        // (AdBoard.cycle, assets AdCycle_*). Padrao: comercio.
        public const string WorldsAdFolder = PanelFolder + "/Worlds";
        public const string CycleFolder = PanelFolder + "/Cycles";
        public const string DefaultCycle = "commerce";
        const string WorldsSigns = "Assets/PolygonSciFiWorlds/Prefabs/Props/Signs";

        // (prefab do pacote, nome, o que gira: "" nada, "root" a peca toda, "Glass" so as caixas do poste)
        public static readonly (string frame, string label, string spin)[] WorldsFrames =
        {
            ("SM_Prop_Billboard_01", "Placa alta", ""),
            ("SM_Prop_Billboard_02", "Placa larga", ""),
            ("SM_Prop_Billboard_03", "Painel alto", ""),
            ("SM_Prop_Billboard_04", "Painel largo", ""),
            ("SM_Prop_Billboard_05", "Anel giratório", "root"),
            ("SM_Prop_Billboard_06", "Coluna giratória", "root"),
            ("SM_Prop_Billboard_07", "Placa pequena alta", ""),
            ("SM_Prop_Billboard_08", "Placa pequena larga", ""),
            ("SM_Prop_Billboard_09", "Poste com cubos giratórios", "Glass"),
            ("SM_Prop_Billboard_10", "Poste com caixas giratórias", "Glass"),
            ("SM_Prop_Billboard_11", "Placa de parede", ""),
            ("SM_Prop_Billboard_Large_01", "Outdoor largo", ""),
            ("SM_Prop_Billboard_Large_02", "Outdoor alto", ""),
        };

        static string[] SmallSet(string o, params string[] ids) => ids.Select(a => $"small/small_{a}_{o}").ToArray();

        // Ciclos (Docs/Art: ad_styles.py, small_ads.py, worlds_ads.py). Anuncios de estacao ficam de fora por enquanto
        // (pedido do autor, 2026-11-28). Naves novas ganham anuncio no ciclo da fabricante e no de naves.
        public static readonly (string id, string label, string[] wide, string[] tall, bool pirate)[] Cycles =
        {
            ("federation", "Federação",
                new[] { "style_fed_safety", "style_fed_jumpnet", "style_fed_contraband", "outdoor_fed_jumpnet", "outdoor_fed_safety",
                    "style_fed_recruit", "style_fed_airlock", "style_fed_docking" }.Concat(SmallSet("h", "corp_fed")).ToArray(),
                new[] { "style_v_fed", "style_v_fed_gate", "style_v_fed_recruit", "style_v_fed_airlock", "style_v_fed_docking" }
                    .Concat(SmallSet("v", "corp_fed")).ToArray(), false),
            // Naves (refeitas em 2026-11-30): cada uma no ciclo da fabricante e no de naves. Pioneer e da Atlas.
            ("nova", "Nova", new[] { "outdoor_nova", "style_nova_med" }.Concat(SmallSet("h", "corp_nova")).ToArray(),
                new[] { "style_v_nova", "style_v_nova_med" }.Concat(SmallSet("v", "corp_nova")).ToArray(), false),
            ("magna", "Magna", new[] { "style_magna_cargox_t1", "style_magna_cargox_mule", "style_magna_cargox_t2", "style_magna_hdd", "outdoor_magna" }
                    .Concat(SmallSet("h", "corp_magna", "hauler_sleep")).ToArray(),
                new[] { "style_v_magna_cargox_t1", "style_v_magna_cargox_mule", "style_v_magna_cargox_t2", "style_v_magna_hdd" }
                    .Concat(SmallSet("v", "corp_magna", "hauler_sleep")).ToArray(), false),
            ("atlas", "Atlas", new[] { "style_atlas_pioneer", "style_atlas_venon", "style_atlas_duval", "style_atlas_duval_heavy", "style_atlas_killmonger", "outdoor_atlas" }
                    .Concat(SmallSet("h", "corp_atlas", "hauler_safe")).ToArray(),
                new[] { "style_v_atlas_pioneer", "style_v_atlas_venon", "style_v_atlas_duval", "style_v_atlas_duval_heavy", "style_v_atlas_killmonger" }
                    .Concat(SmallSet("v", "corp_atlas", "hauler_safe")).ToArray(), false),
            ("commerce", "Comércio (comida, bebida, minério)",
                new[] { "life_burger", "life_volt", "life_ale" }.Concat(SmallSet("h", "food_cola", "food_noodles", "food_coffee", "hauler_tons", "ore_buy", "ore_sell")).ToArray(),
                new[] { "life_v_burger", "life_v_volt", "life_v_ale" }.Concat(SmallSet("v", "food_cola", "food_noodles", "food_coffee", "hauler_tons", "ore_buy", "ore_sell")).ToArray(), false),
            ("safety", "Avisos de segurança", new[] { "style_fed_airlock", "style_fed_docking", "style_fed_safety" }.Concat(SmallSet("h", "hauler_safe")).ToArray(),
                new[] { "style_v_fed_airlock", "style_v_fed_docking", "style_v_fed" }.Concat(SmallSet("v", "hauler_safe")).ToArray(), false),
            ("ships", "Naves", new[] { "style_magna_cargox_t1", "style_magna_cargox_mule", "style_magna_cargox_t2", "style_magna_hdd", "style_atlas_pioneer",
                    "style_atlas_venon", "style_atlas_duval", "style_atlas_duval_heavy", "style_atlas_killmonger" },
                new[] { "style_v_magna_cargox_t1", "style_v_magna_cargox_mule", "style_v_magna_cargox_t2", "style_v_magna_hdd", "style_v_atlas_pioneer",
                    "style_v_atlas_venon", "style_v_atlas_duval", "style_v_atlas_duval_heavy", "style_v_atlas_killmonger" }, false),
            // Portais de salto (2026-11-30): os anuncios saem do prefab do portal (GateAds.prefab) e seguem este ciclo.
            ("gate", "Portais", GateWide, GateTall, false),
            ("pirates", "Piratas", PirateWide.Concat(SmallSet("h", "faction_rogues", "faction_marauders", "faction_technokraken", "vandal_corp_fed",
                    "vandal_corp_nova", "vandal_food_cola", "vandal_hauler_tons", "vandal_ore_sell")).ToArray(),
                PirateTall.Concat(SmallSet("v", "faction_rogues", "faction_marauders", "faction_technokraken", "vandal_corp_fed", "vandal_corp_nova",
                    "vandal_food_cola", "vandal_hauler_tons", "vandal_ore_sell")).ToArray(), true),
        };

        public static string CyclePath(string id) => $"{CycleFolder}/AdCycle_{id}.asset";
        public static AdCycle Cycle(string id) => AssetDatabase.LoadAssetAtPath<AdCycle>(CyclePath(id));
        public static string WorldsAdPath(string frame) => $"{WorldsAdFolder}/AdW_{frame.Replace("SM_Prop_Billboard_", "")}.prefab";

        [MenuItem("PulseFactor/Generate Ad Cycles")]
        public static void SaveCycles()
        {
            Directory.CreateDirectory(CycleFolder);
            foreach (var c in Cycles)
            {
                var wide = c.wide.Select(x => (x, Tex(x))).Where(x => x.Item2).ToArray();
                var tall = c.tall.Select(x => (x, Tex(x))).Where(x => x.Item2).ToArray();
                string path = CyclePath(c.id);
                var a = AssetDatabase.LoadAssetAtPath<AdCycle>(path);
                if (!a) { a = ScriptableObject.CreateInstance<AdCycle>(); AssetDatabase.CreateAsset(a, path); }
                a.label = c.label;
                a.wide = wide.Select(x => x.Item2).ToArray();
                a.wideTints = wide.Select(x => Average(x.x)).ToArray();
                a.tall = tall.Select(x => x.Item2).ToArray();
                a.tallTints = tall.Select(x => Average(x.x)).ToArray();
                a.pirate = c.pirate;
                a.interval = c.pirate ? 14f : 16f;
                EditorUtility.SetDirty(a);
                var missing = c.wide.Concat(c.tall).Where(x => !Tex(x)).ToArray();
                if (missing.Length > 0) Debug.LogWarning($"[AdBoards] ciclo {c.id} sem: {string.Join(", ", missing)}");
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("PulseFactor/Generate Worlds Ad Frames")]
        public static void SaveWorldsFrames()
        {
            if (!AssetDatabase.IsValidFolder(WorldsSigns)) { Debug.LogWarning("[AdBoards] Sci-Fi Worlds nao instalado."); return; }
            SaveCycles();
            Directory.CreateDirectory(WorldsAdFolder);
            // Os prefabs antigos (um por moldura e grupo) saem: agora o grupo e o ciclo no inspetor.
            foreach (var old in Directory.GetFiles(WorldsAdFolder, "AdW_*_*.prefab"))
            {
                string name = Path.GetFileNameWithoutExtension(old);
                if (Cycles.Any(c => name.EndsWith("_" + c.id)) || name.EndsWith("_pirates")) AssetDatabase.DeleteAsset(old.Replace('\\', '/'));
            }
            var cycle = Cycle(DefaultCycle);
            int n = 0;
            foreach (var f in WorldsFrames)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{WorldsSigns}/{f.frame}.prefab");
                if (!src) { Debug.LogWarning("[AdBoards] falta " + f.frame); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = Path.GetFileNameWithoutExtension(WorldsAdPath(f.frame));
                if (WorldsScreens(go, n) > 0)
                {
                    var board = go.AddComponent<AdBoard>();
                    board.cycle = cycle;
                    board.Apply();
                    foreach (var s in go.GetComponentsInChildren<AdScreen>(true))
                        if (s.glow) s.glow.color = s.tints.Length > 0 ? s.tints[0] : Color.white;
                    if (f.spin == "root") Spinner(go.transform, n);
                    else if (f.spin != "")
                    {
                        int k = 0;
                        foreach (var t in go.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains(f.spin)).ToArray()) Spinner(t, k++);
                    }
                    PrefabUtility.SaveAsPrefabAsset(go, WorldsAdPath(f.frame));
                    n++;
                }
                Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[AdBoards] {n} molduras do Sci-Fi Worlds em {WorldsAdFolder}");
        }

        // Moldura do Worlds ja posta numa estacao: troca o ciclo (gerador de estacoes).
        public static void SetCycle(GameObject frame, string cycleId)
        {
            if (!frame || !frame.TryGetComponent<AdBoard>(out var board)) return;
            board.cycle = Cycle(cycleId);
            board.Apply();
            foreach (var s in frame.GetComponentsInChildren<AdScreen>(true))
                if (s.glow) s.glow.color = s.tints.Length > 0 ? s.tints[0] : Color.white;
        }

        // Giro lento em Y; vizinhos para lados opostos.
        static void Spinner(Transform t, int i)
        {
            var s = t.gameObject.AddComponent<Spin>();
            s.axis = Vector3.up;
            s.degreesPerSecond = (i % 2 == 0 ? 1f : -1f) * 9f;
        }

        // Troca cada material de anuncio do pacote (Sign_*) pela tela CRT. Uma tela por face (a lista de anuncios vem
        // do ciclo, AdBoard); uma luz de fundo por peca (na primeira face).
        static int WorldsScreens(GameObject go, int seed)
        {
            var screenMat = ScreenMat(false);
            int faces = 0;
            Light glow = null;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                var mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh) continue;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (!mats[m] || !mats[m].name.StartsWith("Sign") || m >= mesh.subMeshCount) continue;
                    var (turn, center, normal, width) = FaceOf(mesh, m, r.transform);
                    mats[m] = screenMat;
                    changed = true;
                    var ad = r.gameObject.AddComponent<AdScreen>();
                    ad.materialIndex = mats.Length > 1 ? m : -1;
                    ad.turn = turn;
                    ad.vertical = !turn;
                    ad.orientationKnown = true;
                    ad.interval = 16f;
                    ad.offset = (seed + faces) * 1.37f;
                    if (!glow)
                    {
                        var lg = new GameObject("AdLight");
                        lg.transform.SetParent(go.transform, false);
                        bool ring = go.GetComponentsInChildren<MeshRenderer>(true).Count(x => x.sharedMaterials.Any(q => q && q.name.StartsWith("Sign"))) > 2
                                    || mesh.subMeshCount > 2;
                        // Peca de quatro faces: luz no meio; plana: na frente da tela.
                        lg.transform.position = ring ? r.bounds.center : center + normal * Mathf.Max(0.6f, width * 0.3f);
                        glow = lg.AddComponent<Light>();
                        glow.type = LightType.Point;
                        glow.range = Mathf.Max(4f, width * 1.6f);
                        glow.shadows = LightShadows.None;
                        ad.glow = glow;
                        ad.glowIntensity = Mathf.Clamp(28f * width / 40f, 1.5f, 28f);
                        glow.intensity = ad.glowIntensity;
                    }
                    faces++;
                }
                if (changed) r.sharedMaterials = mats;
            }
            return faces;
        }

        // Face de um submesh: se o anuncio esta deitado (U ao longo do "para cima"), o centro e a normal no mundo e a
        // largura (maior lado).
        static (bool turn, Vector3 center, Vector3 normal, float width) FaceOf(Mesh mesh, int sub, Transform t)
        {
            var tris = mesh.GetTriangles(sub);
            var v = mesh.vertices;
            var uv = mesh.uv;
            Vector3 p0 = t.TransformPoint(v[tris[0]]), p1 = t.TransformPoint(v[tris[1]]), p2 = t.TransformPoint(v[tris[2]]);
            Vector2 u0 = uv[tris[0]], u1 = uv[tris[1]], u2 = uv[tris[2]];
            Vector3 e1 = p1 - p0, e2 = p2 - p0;
            Vector2 d1 = u1 - u0, d2 = u2 - u0;
            float det = d1.x * d2.y - d2.x * d1.y;
            var tangent = Mathf.Abs(det) > 1e-8f ? (e1 * d2.y - e2 * d1.y) / det : Vector3.right;
            var up = t.root.up;
            bool turn = Mathf.Abs(Vector3.Dot(tangent.normalized, up)) > 0.7f;
            var b = new Bounds(t.TransformPoint(v[tris[0]]), Vector3.zero);
            foreach (var i in tris) b.Encapsulate(t.TransformPoint(v[i]));
            var normal = Vector3.Cross(e1, e2).normalized;
            return (turn, b.center, normal, Mathf.Max(b.size.x, b.size.y, b.size.z));
        }

        // ---------- Texturas ----------

        static Texture2D Tex(string name)
        {
            string dst = $"{TexFolder}/{name}.png";
            string src = $"{Src}/{name}.png";
            if (File.Exists(src) && (!File.Exists(dst) || File.GetLastWriteTimeUtc(src) > File.GetLastWriteTimeUtc(dst)))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.Copy(src, dst, true);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
            }
            if (AssetImporter.GetAtPath(dst) is TextureImporter ti &&
                (ti.maxTextureSize != 2048 || !ti.mipmapEnabled || ti.anisoLevel != 8 || ti.wrapMode != TextureWrapMode.Clamp))
            {
                ti.textureType = TextureImporterType.Default;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 2048;
                ti.anisoLevel = 8;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }

        // Cor media do anuncio (para a luz de fundo), lida do PNG.
        static Color Average(string name)
        {
            string path = $"{TexFolder}/{name}.png";
            if (!File.Exists(path)) return Color.white;
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(path));
            var px = t.GetPixels32();
            Object.DestroyImmediate(t);
            long r = 0, g = 0, b = 0; int n = 0;
            for (int i = 0; i < px.Length; i += 61) { r += px[i].r; g += px[i].g; b += px[i].b; n++; }
            var c = new Color(r / (255f * n), g / (255f * n), b / (255f * n));
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b), 0.01f);
            return Color.Lerp(c / max, Color.white, 0.25f); // so o tom; a forca vem da intensidade
        }

        // ---------- Materiais ----------

        static Material Mat(string name, string shader, Color color, float smooth = 0.25f)
        {
            Directory.CreateDirectory(MatFolder);
            string path = $"{MatFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find(shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material ScreenMat(bool pirate)
        {
            var m = Mat(pirate ? "AdScreen_Pirate" : "AdScreen", "PulseFactor/AdScreen", Color.white);
            m.SetFloat("_Intensity", pirate ? 1.35f : 1.6f);
            m.SetFloat("_Glitch", pirate ? 0.6f : 0f);
            return m;
        }

        // ---------- Montagem ----------

        // Poe as telas na estacao (antes do SaveTo: as molduras entram na casca de colisao e na malha combinada; a
        // tela e a luz ficam soltas).
        public static int Place(GameObject root, Set set)
        {
            if (!PolyStationFactory.PackInstalled) return 0;
            var wide = set.wide.Select(n => (n, Tex(n))).Where(x => x.Item2).ToArray();
            var tall = set.tall.Select(n => (n, Tex(n))).Where(x => x.Item2).ToArray();
            if (wide.Length == 0) { Debug.LogWarning("[AdBoards] Sem anuncios em " + Src + " (rode os scripts de Docs/Art)."); return 0; }
            AssetDatabase.SaveAssets();

            var body = root.GetComponentsInChildren<MeshRenderer>(true).Where(r => !IsRock(r.transform, root.transform)).ToList();
            if (body.Count == 0) return 0;
            var all = body[0].bounds;
            foreach (var r in body) all.Encapsulate(r.bounds);
            var c = all.center;
            var pads = root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Landing_Area") || t.name.StartsWith("Landing_Bay")).ToList();
            float deck = pads.Count > 0 ? pads.Average(p => p.position.y) : all.center.y;
            var padAngles = pads.Select(p => Mathf.Atan2(p.position.x - c.x, p.position.z - c.z) * Mathf.Rad2Deg).ToList();

            // Angulos longe das plataformas (o pouso fica livre) e espalhados.
            var rng = new System.Random(set.seed);
            var cand = Enumerable.Range(0, 24).Select(i => i * 15f + (float)rng.NextDouble() * 6f)
                .Select(a => (a, score: padAngles.Count == 0 ? 180f : padAngles.Min(p => Mathf.Abs(Mathf.DeltaAngle(a, p)))))
                .OrderByDescending(x => x.score).ToList();
            var chosen = new List<float>();
            int total = set.wideCount + set.tallCount + (set.plate != null ? 1 : 0);
            foreach (float spacing in new[] { 70f, 45f, 25f })
                foreach (var (a, _) in cand)
                    if (chosen.Count < total && chosen.All(o => Mathf.Abs(Mathf.DeltaAngle(a, o)) >= spacing)) chosen.Add(a);

            var holder = new GameObject("AdBoards").transform;
            holder.SetParent(root.transform, false);
            var dark = set.pirate ? Mat("AdFrame_Rust", "Universal Render Pipeline/Lit", new Color(0.24f, 0.15f, 0.1f), 0.1f)
                                  : Mat("AdFrame_Dark", "Universal Render Pipeline/Lit", new Color(0.13f, 0.14f, 0.16f), 0.35f);
            var trim = set.pirate ? Mat("AdFrame_TrimRed", "Universal Render Pipeline/Unlit", new Color(0.55f, 0.1f, 0.05f))
                                  : Mat("AdFrame_Trim", "Universal Render Pipeline/Unlit", new Color(0.95f, 0.62f, 0.2f));
            var screenMat = ScreenMat(set.pirate);

            for (int i = 0; i < chosen.Count; i++)
            {
                if (set.plate != null && i == set.wideCount + set.tallCount)
                {
                    // Placa da corporacao num poste, na borda (lida de quem chega).
                    var pdir = new Vector3(Mathf.Sin(chosen[i] * Mathf.Deg2Rad), 0f, Mathf.Cos(chosen[i] * Mathf.Deg2Rad));
                    float preach = Reach(body, c, pdir, 40f);
                    var pfoot = new Vector3(c.x, deck, c.z) + pdir * (preach + 6f);
                    Plate(holder, holder.InverseTransformPoint(pfoot + Vector3.up * 16f), Quaternion.Inverse(holder.rotation) * Quaternion.LookRotation(-pdir), 40f, set.plate);
                    continue;
                }
                bool vertical = i >= set.wideCount;
                var list = vertical ? tall : wide;
                if (list.Length == 0) continue;
                // Cada tela comeca num anuncio diferente; todas passam por todos.
                var order = Enumerable.Range(0, list.Length).Select(k => list[(k + i) % list.Length]).ToArray();
                float w = vertical ? set.width * 0.36f : set.width;
                float h = vertical ? w * 16f / 9f : w * 9f / 16f;
                var dir = new Vector3(Mathf.Sin(chosen[i] * Mathf.Deg2Rad), 0f, Mathf.Cos(chosen[i] * Mathf.Deg2Rad));
                float reach = Reach(body, c, dir, w);
                var foot = new Vector3(c.x, deck, c.z) + dir * (reach + 10f);
                Board(holder, foot, dir, w, h, order, set, i, dark, trim, screenMat, reach);
            }
            Debug.Log($"[AdBoards] {root.name}: {chosen.Count} telas ({(set.pirate ? "piratas" : "limpas")})");
            return chosen.Count;
        }

        static bool IsRock(Transform t, Transform root)
        {
            for (var p = t; p && p != root; p = p.parent)
                if (p.name.StartsWith("SM_Env_") || p.name == "Asteroids") return true; // rochas e destrocos soltos
            return false;
        }

        // Ate onde a estacao vai nessa direcao (pecas numa faixa da largura da tela).
        static float Reach(List<MeshRenderer> body, Vector3 c, Vector3 dir, float w)
        {
            var side = Vector3.Cross(Vector3.up, dir);
            float best = 0f;
            foreach (var r in body)
            {
                var b = r.bounds;
                var d = b.center - c;
                d.y = 0f;
                float lateral = Mathf.Abs(Vector3.Dot(d, side));
                float ext = Mathf.Abs(b.extents.x * dir.x) + Mathf.Abs(b.extents.z * dir.z);
                if (lateral > w * 0.6f + ext) continue;
                best = Mathf.Max(best, Vector3.Dot(d, dir) + ext);
            }
            return Mathf.Max(best, 20f);
        }

        static void Board(Transform holder, Vector3 foot, Vector3 dir, float w, float h, (string name, Texture2D tex)[] ads, Set set, int i,
            Material dark, Material trim, Material screenMat, float reach)
        {
            var rng = new System.Random(set.seed * 31 + i);
            var board = new GameObject($"AdBoard_{i}").transform;
            board.SetParent(holder, false);
            float lift = h * 0.5f + 8f;
            board.position = foot + Vector3.up * lift;
            // A face da tela (quad) olha para -Z: -Z local = para fora.
            float roll = set.pirate ? (float)(rng.NextDouble() * 2 - 1) * 5f : 0f;
            float yawJitter = set.pirate ? (float)(rng.NextDouble() * 2 - 1) * 10f : 0f;
            board.rotation = Quaternion.LookRotation(-dir) * Quaternion.Euler(-6f, yawJitter, roll); // inclinada um pouco para cima

            Box(board, new Vector3(0f, 0f, 0.9f), new Vector3(w + 3f, h + 3f, 1.8f), dark);
            var hitBox = board.gameObject.AddComponent<BoxCollider>(); // a tela inteira numa caixa (fora da casca)
            hitBox.center = new Vector3(0f, 0f, 0.6f);
            hitBox.size = new Vector3(w + 3f, h + 4f, 2.4f);
            Box(board, new Vector3(0f, -h / 2f - 1.9f, -0.1f), new Vector3(w + 3f, 0.6f, 0.8f), trim);
            Box(board, new Vector3(0f, h / 2f + 1.9f, -0.1f), new Vector3(w + 3f, 0.6f, 0.8f), trim);
            // Pernas ate o deck e uma viga ate a estacao.
            foreach (float sx in new[] { -0.32f, 0.32f })
            {
                if (set.pirate && sx > 0f && rng.NextDouble() < 0.5) continue; // um pe so, remendado
                var leg = Box(board, Vector3.zero, new Vector3(1.8f, lift + 2f, 1.8f), dark);
                leg.position = foot + board.right * (w * sx) + Vector3.up * ((lift - h / 2f) / 2f) + dir * 1f;
                leg.localScale = new Vector3(1.8f, lift - h / 2f + 2f, 1.8f);
                leg.rotation = Quaternion.LookRotation(-dir);
            }
            var beam = Box(board, Vector3.zero, Vector3.one, dark);
            float back = 14f;
            beam.position = foot + Vector3.up * 2f - dir * (back / 2f);
            beam.rotation = Quaternion.LookRotation(dir);
            beam.localScale = new Vector3(w * 0.7f, 2.5f, back + 2f);
            if (set.pirate)
            {
                // Chapa de remendo e um cabo pendurado.
                var patch = Box(board, new Vector3((float)(rng.NextDouble() - 0.5) * w * 0.7f, h / 2f + 0.2f, -0.2f), new Vector3(w * 0.22f, 2.6f, 0.6f), dark);
                patch.localRotation = Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() * 2 - 1) * 12f);
            }

            Face(board, w, h, ads, screenMat, set.pirate, set.pirate ? 14f : 18f, i * 1.37f + set.seed % 7);
        }

        // Tela acesa (quad CRT com o componente que troca os anuncios) e a luz de fundo plana.
        static void Face(Transform board, float w, float h, (string name, Texture2D tex)[] ads, Material screenMat, bool pirate, float interval, float offset)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "AdScreen";
            q.transform.SetParent(board, false);
            q.transform.localPosition = new Vector3(0f, 0f, -0.08f);
            q.transform.localScale = new Vector3(w, h, 1f);
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = screenMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ad = q.AddComponent<AdScreen>();
            ad.ads = ads.Select(a => a.tex).ToArray();
            ad.tints = ads.Select(a => Average(a.name)).ToArray();
            ad.interval = interval;
            ad.offset = offset;
            ad.glitchy = pirate;

            var lightGo = new GameObject("AdLight");
            lightGo.transform.SetParent(board, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, -w * 0.3f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = w * 1.4f;
            l.shadows = LightShadows.None;
            ad.glow = l;
            ad.glowIntensity = 28f * w / 40f;
            l.intensity = ad.glowIntensity;
            l.color = ad.tints.Length > 0 ? ad.tints[0] : Color.white;
        }

        // Tela solta (portal de salto): moldura, friso e a tela, sem pernas; um mastro curto atras.
        public static void Single(Transform parent, Vector3 localPos, Quaternion localRot, float w, bool vertical, string[] names, int index)
        {
            var list = names.Select(n => (n, Tex(n))).Where(x => x.Item2).ToArray();
            if (list.Length == 0) { Debug.LogWarning("[AdBoards] Sem anuncios para o portal."); return; }
            var order = Enumerable.Range(0, list.Length).Select(k => list[(k + index) % list.Length]).ToArray();
            float h = vertical ? w * 16f / 9f : w * 9f / 16f;
            var dark = Mat("AdFrame_Dark", "Universal Render Pipeline/Lit", new Color(0.13f, 0.14f, 0.16f), 0.35f);
            var trim = Mat("AdFrame_Trim", "Universal Render Pipeline/Unlit", new Color(0.95f, 0.62f, 0.2f));
            var board = new GameObject($"AdBoard_{index}").transform;
            board.SetParent(parent, false);
            board.localPosition = localPos;
            board.localRotation = localRot;
            float t = Mathf.Max(2f, w * 0.03f);
            Box(board, new Vector3(0f, 0f, t * 0.5f), new Vector3(w + t * 1.6f, h + t * 1.6f, t), dark);
            Box(board, new Vector3(0f, -h / 2f - t, -0.1f), new Vector3(w + t * 1.6f, t * 0.35f, t * 0.5f), trim);
            Box(board, new Vector3(0f, h / 2f + t, -0.1f), new Vector3(w + t * 1.6f, t * 0.35f, t * 0.5f), trim);
            Box(board, new Vector3(0f, 0f, t + w * 0.1f), new Vector3(t * 1.2f, t * 1.2f, w * 0.2f), dark); // mastro
            var hit = board.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(0f, 0f, t * 0.5f);
            hit.size = new Vector3(w + t * 1.6f, h + t * 1.6f, t * 1.5f);
            Face(board, w, h, order, ScreenMat(false), false, 16f, index * 2.3f);
        }

        // Placa da corporacao (nao e tela: chapa iluminada com o logo e o lema), num poste.
        public static void Plate(Transform parent, Vector3 localPos, Quaternion localRot, float w, string name)
        {
            var tex = Tex(name);
            if (!tex) return;
            var board = new GameObject("CorpPlate").transform;
            board.SetParent(parent, false);
            board.localPosition = localPos;
            board.localRotation = localRot;
            float h = w * tex.height / Mathf.Max(1f, tex.width);
            var dark = Mat("AdFrame_Dark", "Universal Render Pipeline/Lit", new Color(0.13f, 0.14f, 0.16f), 0.35f);
            Box(board, new Vector3(0f, 0f, 0.6f), new Vector3(w + 2f, h + 2f, 1.2f), dark);
            Box(board, new Vector3(0f, -h / 2f - 6f, 0.6f), new Vector3(1.6f, 12f, 1.6f), dark);
            var mat = Mat("Plate_" + name, "Universal Render Pipeline/Unlit", Color.white * 1.25f);
            mat.SetTexture("_BaseMap", tex);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "PlateFace";
            q.transform.SetParent(board, false);
            q.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            q.transform.localScale = new Vector3(w, h, 1f);
            q.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var hit = board.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(0f, 0f, 0.6f);
            hit.size = new Vector3(w + 2f, h + 2f, 1.6f);
        }

        static Transform Box(Transform parent, Vector3 pos, Vector3 size, Material m)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(c.GetComponent<Collider>());
            c.name = "AdFrame";
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            c.transform.localScale = size;
            c.GetComponent<MeshRenderer>().sharedMaterial = m;
            return c.transform;
        }
    }
}
