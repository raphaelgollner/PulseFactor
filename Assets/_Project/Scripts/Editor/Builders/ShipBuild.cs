using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Logica do Ship Builder (sem janela, para rodar tambem em batch). Refeito em 2026-11-27 so com o pacote
    // POLYGON Sci-Fi Space (pedido do autor): as pecas de nave por categoria, "All" com todos os prefabs do pacote,
    // a cabine da Pioneer pronta (cupula + cabine POV editada + moldura, com olho, telas, luzes e terminais) e um
    // marcador de encaixe de arma. Salvar passa pelo mesmo acabamento do gerador (ModularShipFactory.Finish):
    // casco gelo com detalhe, bocais quentes, cupula escondida na visao do cockpit, luzes das asas.
    // A montagem fica no referencial final (nariz em -Z); o pacote modela o nariz em +Z (as pecas entram giradas).
    public static class ShipBuild
    {
        public const string RootName = "ShipBuild";
        public const string ScenePath = "Assets/_Project/Scenes/Builders/ShipBuilder.unity";
        public const string OutFolder = "Assets/_Project/Prefabs/Ships/Built";
        public const string SourceFolder = OutFolder + "/Source";
        public const string EyeMarker = "EyeMarker", PanelMarker = "PanelMarker";
        public const string CabinName = "Cabine_Pioneer", HardpointName = "Hardpoint_Marker";
        const string Pack = "Assets/PolygonSciFiSpace/Prefabs";

        public static readonly string[] Categories = { BuilderCore.AllCategory, "Cabines", "Cascos", "Asas", "Motores", "Armas", "Detalhes", "Carga", "Sucata", "Naves prontas" };

        static readonly Quaternion Yaw = Quaternion.Euler(0f, 180f, 0f);
        static List<PaletteItem> palette;

        public static List<PaletteItem> Palette()
        {
            if (palette != null && palette.All(i => i.prefab || i.create != null)) return palette;
            var list = new List<PaletteItem>();

            // Cabine da Pioneer (a do jogo) como um bloco so.
            var dome = PolyPrefab("SM_Veh_Part_Cockpit_03");
            list.Add(new PaletteItem
            {
                id = "ship:pioneer_cabin", label = "Cabine Pioneer", category = "Cabines", thumbOf = dome, rotation = Yaw,
                note = "Cúpula do pacote com a cabine POV que você editou e a moldura. Ao salvar saem o olho do piloto, " +
                       "as 3 telas do painel, as luzes da cabine e as 3 telas de terminal âmbar. A cúpula some na visão do cockpit.",
                create = Cabin,
            });
            list.Add(new PaletteItem
            {
                id = "ship:hardpoint", label = "Encaixe de arma", category = "Armas", kind = "weapon", thumbOf = PolyPrefab("SM_Veh_MissleRack_01"),
                note = "Marcador (cubo vermelho): vira um encaixe de arma do jogo ao salvar e some.",
                create = parent =>
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = HardpointName;
                    Object.DestroyImmediate(go.GetComponent<Collider>());
                    go.transform.SetParent(parent, false);
                    go.transform.localScale = Vector3.one * 0.35f;
                    var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    mat.SetColor("_BaseColor", new Color(1f, 0.2f, 0.15f));
                    go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                    return go;
                },
            });

            // Todos os prefabs do pacote: os de nave nas categorias; o resto so em "All".
            foreach (var path in Prefabs())
            {
                string name = Path.GetFileNameWithoutExtension(path);
                string cat = Category(name) ?? "";
                list.Add(new PaletteItem
                {
                    id = "ship:poly:" + name, label = name.StartsWith("SM_") ? name.Substring(3).Replace("_", " ") : name.Replace("_", " "),
                    category = cat, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path), rotation = Yaw,
                    kind = cat == "Motores" ? "engine" : cat == "Armas" ? "weapon" : "",
                });
            }
            // POLYGON Sci-Fi Worlds no Ship Builder (pedido do autor, 2026-11-28): tudo que serve para nave
            // (greebles, antenas, luzes, caixas, props, sucata para naves piratas, veiculos). Ficam de fora os pods,
            // predios, comercio, letreiros, terreno e plantas.
            foreach (var path in StationBuild.WorldsPrefabs())
            {
                string name = Path.GetFileNameWithoutExtension(path);
                var cat = WorldsShipCategory(name);
                if (cat == null) continue;
                list.Add(new PaletteItem
                {
                    id = "ship:worlds:" + name, label = (name.StartsWith("SM_") ? name.Substring(3) : name).Replace("_", " ") + " ·W",
                    category = cat, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path), rotation = Yaw,
                });
            }
            palette = list;
            BuilderCore.Register(list);
            return list;
        }

        // Pecas nao relacionadas a nave (pods, predios, lojas, placas e terreno) ficam de fora.
        static readonly string[] NotShip = { "SM_Bld_Pod", "SM_Bld_Platform", "SM_Bld_Bridge", "SM_Bld_Corp", "SM_Bld_Window", "SM_Bld_Door",
            "SM_Bld_Elevator", "SM_Bld_Pillar", "SM_Bld_Railing", "SM_Bld_Portal", "SM_Bld_LaunchPad", "SM_Bld_Column", "SM_Bld_WindMill",
            "SM_Bld_Watertank", "SM_Bld_Tower", "SM_Bld_Planetary", "SM_Bld_Overhang", "SM_Bld_Vendor", "SM_Bld_Crate_Building",
            "Vendor", "Vending", "Banner", "Billboard", "Poster", "Symbol", "Skeleton", "Bed", "Chair", "Table", "Sofa", "Toilet", "Plant" };

        static string WorldsShipCategory(string n)
        {
            if (n.StartsWith("SM_Env_") || NotShip.Any(k => n.Contains(k))) return null;
            if (n.StartsWith("SM_Veh_")) return "Naves prontas";
            if (Has(n, "Scav", "Junk")) return "Sucata";
            if (Has(n, "Turret", "Missile", "Launcher", "Gun")) return "Armas";
            if (Has(n, "Thruster", "Engine", "Exhaust", "Booster")) return "Motores";
            if (Has(n, "Crate", "Cardboard", "Container", "Cargo", "Barrel", "Box")) return "Carga";
            if (n.StartsWith("SM_Bld_") || n.StartsWith("SM_Prop_")) return "Detalhes";
            return null;
        }

        internal static IEnumerable<string> Prefabs() => AssetDatabase.IsValidFolder(Pack)
            ? AssetDatabase.FindAssets("t:Prefab", new[] { Pack }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Where(p => !Path.GetFileName(p).Contains("_TESTE")).OrderBy(p => Path.GetFileName(p))
            : Enumerable.Empty<string>();

        static GameObject PolyPrefab(string name) =>
            Prefabs().Where(p => Path.GetFileNameWithoutExtension(p) == name).Select(AssetDatabase.LoadAssetAtPath<GameObject>).FirstOrDefault();

        static bool Has(string n, params string[] keys) => keys.Any(k => n.Contains(k));

        // Categoria de nave de um prefab do pacote (null = so em "All").
        static string Category(string n)
        {
            if (n.StartsWith("SM_Veh_Part_Cockpit") || n.StartsWith("SM_Veh_POV_Cockpit")) return "Cabines";
            if (n.StartsWith("SM_Veh_Part_Body")) return "Cascos";
            if (n.StartsWith("SM_Veh_Part_Wing")) return "Asas";
            if (n.StartsWith("SM_Veh_Part_Engine")) return "Motores";
            if (Has(n, "MissleRack", "SM_Prop_Turret", "SM_Prop_Missile")) return "Armas";
            if (n.StartsWith("SM_Veh_Part_") || Has(n, "SM_Veh_Beacon", "SM_Prop_Greeble", "SM_Prop_Detail_", "SM_Prop_Antenna", "SM_Prop_Light_Small")) return "Detalhes";
            if (n.StartsWith("SM_Ship_")) return "Naves prontas";
            return null;
        }

        // Cabine da Pioneer: as pecas no referencial do pacote, com a cupula na origem do suporte.
        internal static GameObject Cabin(Transform parent)
        {
            var holder = new GameObject(CabinName).transform;
            holder.SetParent(parent, false);
            var a = ModularShipFactory.PioneerCabinAnchor;
            foreach (var p in ModularShipFactory.PioneerCabin.parts)
                ModularShipFactory.Place(holder, new ModularShipFactory.Part(p.module, p.pos.x - a.x, p.pos.y - a.y, p.pos.z - a.z,
                    p.euler.x, p.euler.y, p.euler.z, p.scale), false);
            return holder.gameObject;
        }

        // ---------- Cabine manual (cupula sem cabine POV) ----------

        // Marcadores do olho e das telas. Escala X/Y do marcador de telas = largura total e altura das 3 telas.
        public static void AddCabinMarkers(GameObject root, Vector3? eye = null, Vector3? panels = null, Vector2? size = null)
        {
            var b = BuilderCore.BoundsOf(BuilderCore.Parts(root));
            var e = Marker(root, EyeMarker, eye ?? b.center + new Vector3(0f, b.extents.y * 0.4f, -b.extents.z * 0.5f));
            var p = Marker(root, PanelMarker, panels ?? e.position + new Vector3(0f, -0.2f, -0.6f));
            var s = size ?? new Vector2(0.68f, 0.155f);
            p.localScale = new Vector3(s.x, s.y, 1f);
            Selection.activeGameObject = e.gameObject;
        }

        static Transform Marker(GameObject root, string name, Vector3 pos)
        {
            var t = root.transform.Find(name);
            if (!t)
            {
                t = new GameObject(name).transform;
                t.SetParent(root.transform, false);
                Undo.RegisterCreatedObjectUndo(t.gameObject, "Marcador " + name);
            }
            t.position = pos;
            return t;
        }

        // ---------- Salvar ----------

        public class Report
        {
            public string path, error;
            public int hardpoints, thrusters, panels, terminals, navLights;
            public bool eye;
            public Vector3 size;
            // Menor pouso em que a nave cabe com folga (80% do lado): sugere o tamanho P, M ou G.
            public string Fits => new[] { DockSize.P, DockSize.M, DockSize.G }.Where(s => Mathf.Max(size.x, size.z) <= PrefabStationBuilder.PadFor(s) * 0.8f)
                .Select(s => s.ToString()).DefaultIfEmpty("nenhum (maior que o pouso G)").First();
            public override string ToString() => error ?? $"Salva em {path}\nTamanho {size.x:0.0} x {size.y:0.0} x {size.z:0.0} m (cabe no pouso {Fits}) · " +
                $"olho {(eye ? "ok" : "FALTANDO")} · telas {panels} · terminais {terminals} · armas {hardpoints} · propulsores {thrusters} · luzes das asas {navLights}";
        }

        // Grava a nave pronta para o jogo (Built/<Nome>.prefab) e a fonte editavel (Built/Source/<Nome>.prefab).
        public static Report Save(GameObject root, string name, bool navLights = true)
        {
            name = BuilderCore.Safe(name);
            if (string.IsNullOrEmpty(name)) return new Report { error = "Dê um nome para a nave." };
            if (BuilderCore.Parts(root).childCount == 0) return new Report { error = "A montagem está vazia." };
            Directory.CreateDirectory(OutFolder);
            var (clone, kinds) = BuilderCore.CloneForSave(root);
            clone.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            clone.name = name;
            var parts = BuilderCore.Parts(clone);
            // O acabamento trabalha no referencial do pacote (nariz +Z): "Hull" girado 180 graus.
            var hull = new GameObject("Hull").transform;
            hull.SetParent(clone.transform, false);
            hull.localRotation = Yaw;

            var d = new ModularShipFactory.Design { name = name, navLightPart = navLights ? "SM_Veh_Part_Wing" : null, navLightMinX = 1.5f };
            var cabin = parts.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith(CabinName));
            var eyeM = clone.transform.Find(EyeMarker);
            var panelM = clone.transform.Find(PanelMarker);
            if (cabin)
            {
                // Olho, telas, luzes e terminais da Pioneer, levados de onde a cabine esta.
                var c = ModularShipFactory.PioneerCabin;
                var a = ModularShipFactory.PioneerCabinAnchor;
                Vector3 P(Vector3 v) => hull.InverseTransformPoint(cabin.TransformPoint(v - a));
                Vector3 N(Vector3 v) => hull.InverseTransformDirection(cabin.TransformDirection(v)).normalized;
                d.eye = P(c.eye.Value);
                d.panelCenter = P(c.panelCenter);
                d.panelSize = c.panelSize;
                d.cabinLights = c.cabinLights.Select(l => { l.pos = P(l.pos); return l; }).ToArray();
                d.terminals = c.terminals.Select(t => { t.center = P(t.center); t.normal = N(t.normal); return t; }).ToArray();
            }
            else if (eyeM)
            {
                d.eye = hull.InverseTransformPoint(eyeM.position);
                d.panelCenter = panelM ? hull.InverseTransformPoint(panelM.position) : d.eye.Value + new Vector3(0f, -0.2f, 0.6f);
                d.panelSize = panelM ? new Vector2(panelM.localScale.x, panelM.localScale.y) : new Vector2(0.68f, 0.155f);
            }
            if (eyeM) Object.DestroyImmediate(eyeM.gameObject);
            if (panelM) Object.DestroyImmediate(panelM.gameObject);

            // Pecas soltas no casco (a cabine se desmancha nas tres pecas dela).
            foreach (var t in parts.Cast<Transform>().ToList())
            {
                if (t == cabin)
                {
                    foreach (var c in t.Cast<Transform>().ToList()) c.SetParent(hull, true);
                    Object.DestroyImmediate(t.gameObject);
                }
                else t.SetParent(hull, true);
            }
            Object.DestroyImmediate(parts.gameObject);

            string path = $"{OutFolder}/{name}.prefab";
            ModularShipFactory.Finish(clone, hull, d, path,
                t => kinds.TryGetValue(t, out var k) && k == "weapon",
                t => (kinds.TryGetValue(t, out var k) && k == "engine") || ModularShipFactory.IsEngine(t));

            // Cabine padrao em todas as naves (decisao do autor, 2026-11-29): entra ja ao salvar.
            if (File.Exists(CockpitStandard.PrefabPath)) CockpitStandard.ApplyOne(path);
            // Pintura de fabrica da Magna (laranja e amarelo) nas cargueiras da lista: entra ja ao salvar.
            if (MagnaShips.Prefabs.Contains(name)) MagnaShips.Livery();
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var top = saved.transform.Cast<Transform>().ToList();
            var all = saved.GetComponentsInChildren<Transform>(true);
            var report = new Report
            {
                path = path,
                size = BuilderCore.BoundsOf(saved.transform).size,
                eye = all.Any(t => t.name == "EyePoint"), // a cabine padrao fica dentro do casco
                panels = all.Count(t => t.name.StartsWith("Painel_") && !t.parent.name.StartsWith("Painel_")),
                terminals = all.Count(t => t.name.StartsWith("Terminal_")),
                hardpoints = top.Count(t => t.name.StartsWith("Hardpoint")),
                thrusters = top.Count(t => t.name.StartsWith("Thruster")),
                navLights = top.Count(t => t.name.StartsWith("NavLight")),
            };
            BuilderCore.SaveSource(root, $"{SourceFolder}/{name}.prefab");
            AssetDatabase.SaveAssets();
            Debug.Log("[ShipBuilder] " + report);
            return report;
        }

        // ---------- Importar desenho do gerador ----------

        // Desenhos feitos so com o POLYGON (a Pioneer e a M de teste).
        public static ModularShipFactory.Design[] Importable() => ModularShipFactory.All.Concat(ModularShipFactory.PolyDesigns)
            .Where(d => string.IsNullOrEmpty(d.example) && d.parts.Length > 0 && d.parts.All(p => p.module.StartsWith("poly:") || p.module.StartsWith("pov:")))
            .ToArray();

        public static void Import(ModularShipFactory.Design d, GameObject root)
        {
            var pal = Palette();
            var parts = BuilderCore.Parts(root);
            for (int i = parts.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(parts.GetChild(i).gameObject);
            foreach (var n in new[] { EyeMarker, PanelMarker })
            {
                var m = root.transform.Find(n);
                if (m) Undo.DestroyObjectImmediate(m.gameObject);
            }
            // Pecas no referencial do pacote dentro de um suporte girado; depois soltas em "Parts".
            var temp = new GameObject("TempHull").transform;
            temp.SetParent(parts, false);
            temp.localRotation = Yaw;
            var placed = new List<(Transform t, string item, Transform mirrorOf, string kind)>();
            bool hasCabin = d.parts.Any(p => p.module.StartsWith("pov:"));
            foreach (var p in d.parts)
            {
                if (hasCabin && p.module.Contains("Cockpit")) continue; // a cabine entra inteira como bloco
                string id = "ship:poly:" + p.module.Substring(p.module.IndexOf(':') + 1);
                string kind = pal.FirstOrDefault(i => i.id == id)?.kind ?? "";
                var a = ModularShipFactory.Place(temp, p, false);
                if (a) placed.Add((a, id, null, kind));
                if (!p.mirror) continue;
                var b = ModularShipFactory.Place(temp, p, true);
                if (b && a) placed.Add((b, id, a, kind));
            }
            if (hasCabin)
            {
                var cab = Cabin(temp);
                cab.transform.localPosition = ModularShipFactory.PioneerCabinAnchor;
                placed.Add((cab.transform, "ship:pioneer_cabin", null, ""));
            }
            if (d.hardpoints != null)
                foreach (var h in d.hardpoints)
                {
                    var item = pal.First(i => i.id == "ship:hardpoint");
                    var hp = item.Spawn(temp);
                    hp.transform.localPosition = h;
                    hp.transform.localRotation = Quaternion.identity;
                    placed.Add((hp.transform, item.id, null, "weapon"));
                }
            var marks = new Dictionary<Transform, BuilderPart>();
            foreach (var (t, item, _, kind) in placed)
            {
                t.SetParent(parts, true);
                var bp = t.gameObject.AddComponent<BuilderPart>();
                bp.item = item;
                bp.kind = kind;
                marks[t] = bp;
                Undo.RegisterCreatedObjectUndo(t.gameObject, "Importar " + d.name);
            }
            foreach (var (t, _, mirrorOf, _) in placed)
                if (mirrorOf && marks.TryGetValue(mirrorOf, out var src))
                {
                    marks[t].mirrorOf = src;
                    marks[t].flipX = true; // o pacote nao tem pecas espelhadas: espelho por escala -1 em X
                }
            Object.DestroyImmediate(temp.gameObject);
            if (!hasCabin && d.eye.HasValue)
            {
                var hullFrame = Matrix4x4.TRS(root.transform.position, root.transform.rotation * Yaw, Vector3.one);
                AddCabinMarkers(root, hullFrame.MultiplyPoint3x4(d.eye.Value), hullFrame.MultiplyPoint3x4(d.panelCenter), d.panelSize);
            }
        }
    }
}
