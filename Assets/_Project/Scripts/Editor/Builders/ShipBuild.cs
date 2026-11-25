using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Logica do Ship Builder (sem janela, para rodar tambem em batch): lista de pecas dos dois pacotes, salvar a
    // nave pronta para o jogo e abrir/importar montagens. A montagem fica no referencial final (nariz em -Z).
    public static class ShipBuild
    {
        public const string RootName = "ShipBuild";
        public const string ScenePath = "Assets/_Project/Scenes/Builders/ShipBuilder.unity";
        public const string OutFolder = "Assets/_Project/Prefabs/Ships/Built";
        public const string SourceFolder = OutFolder + "/Source";
        public const string EyeMarker = "EyeMarker", PanelMarker = "PanelMarker";

        public static readonly string[] Categories = { "Cockpits", "Cascos", "Asas", "Motores", "Armas", "Carga", "Detalhes" };

        const string HiRez = "Assets/HiRezSpaceshipsCreatorFree/Prefabs/Modules";
        const string Kit = "Assets/_Creepy_Cat/_3D Scifi Kit Vol 3/Prefabs";

        static List<PaletteItem> palette;

        public static List<PaletteItem> Palette()
        {
            if (palette != null && palette.All(i => i.prefab || i.create != null)) return palette;
            var list = new List<PaletteItem>();
            var yaw = Quaternion.Euler(0f, 180f, 0f); // a HiRez modela o nariz em +Z

            // Cockpit da Pioneer (o do prefab testcockpit do autor).
            var cockpit = ModularShipFactory.Module(ModularShipFactory.Cockpit);
            if (cockpit)
                list.Add(new PaletteItem
                {
                    id = "ship:pioneer_cockpit", label = "Cockpit Pioneer", category = "Cockpits", thumbOf = cockpit, rotation = yaw,
                    note = "Cockpit da HiRez enxuto (o da sua testcockpit): sem telas, molduras, hologramas, mostradores e manche. " +
                           "O olho do piloto e os 3 paineis saem sozinhos ao salvar.",
                    create = parent =>
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(cockpit, parent);
                        ModularShipFactory.Trim(go.transform);
                        return go;
                    },
                });

            // Modulos da HiRez (os _Mirrored ficam como par do espelho).
            foreach (var path in Prefabs(HiRez))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (name.EndsWith("_Mirrored")) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                string cat = name.StartsWith("Cockpit") ? "Cockpits" : name.StartsWith("MainBody") ? "Cascos" : name.StartsWith("Wing") ? "Asas"
                    : name.StartsWith("Engine") ? "Motores" : "Armas";
                list.Add(new PaletteItem
                {
                    id = "ship:hirez:" + name, label = name.Replace("_", " "), category = cat, prefab = prefab, rotation = yaw,
                    mirrorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{HiRez}/{name}_Mirrored.prefab"),
                    kind = cat == "Motores" ? "engine" : cat == "Armas" ? "weapon" : "",
                });
            }

            // Pecas de nave do kit.
            foreach (var path in Prefabs(Kit))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                string cat = KitCategory(name);
                if (cat == null) continue;
                list.Add(new PaletteItem
                {
                    id = "ship:kit:" + name, label = Pretty(name), category = cat, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                    mirrorPrefab = ModularShipFactory.KitMirror.TryGetValue(name, out var pair) ? KitStationFactory.Piece(pair) : null,
                    kind = cat == "Motores" ? "engine" : cat == "Armas" ? "weapon" : "",
                });
            }
            palette = list;
            BuilderCore.Register(list);
            return list;
        }

        static IEnumerable<string> Prefabs(string folder) => AssetDatabase.IsValidFolder(folder)
            ? AssetDatabase.FindAssets("t:Prefab", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("/Fx/")).Distinct().OrderBy(p => Path.GetFileName(p))
            : Enumerable.Empty<string>();

        static string Pretty(string n) => (n.StartsWith("P_") ? n.Substring(2) : n).Replace("_", " ");

        static bool Has(string n, params string[] keys) => keys.Any(k => n.Contains(k));

        // Categoria de uma peca do kit na lista de naves (null = nao e peca de nave).
        static string KitCategory(string n)
        {
            if (Has(n, "_Physic", "Scripted", "Interior", "Holo_", "Rover", "Tank_Body", "Tank_Wheel", "Tank_Turret", "Tank_Light", "Fx", "Particle")) return null;
            if (Has(n, "Cabin_01", "Cockpit_Tech")) return "Cockpits";
            if (n.StartsWith("P_Spaceship_") && Has(n, "Body")) return "Cascos";
            if (Has(n, "P_Wing_", "Wings_Support")) return "Asas";
            if ((n.StartsWith("P_Reactor") && !Has(n, "Support")) || Has(n, "Space_X_Engine", "Submarine_Turbine", "Cruiser_Reactor")) return "Motores";
            if (Has(n, "Canon", "Turret", "Missile_Container", "Rocket_Turret", "Guided_Missil")) return "Armas";
            if (Has(n, "Container", "Crate", "Barrel", "Citern", "Oxygen_Tank", "Fuel_Tank", "Cruiser_Tank")) return "Carga";
            if (Has(n, "Antena", "Landing_Gear", "Air_Grid", "Pipe_", "Tube_", "Radar", "Solar_Panel", "Reactor_Support", "Meta_Beam",
                    "Flexible_Hoses", "Ext_Wall_Addon", "Light_Ring", "Light_Exterior")) return "Detalhes";
            return null;
        }

        // ---------- Cabine do kit ----------

        // Marcadores do olho e das telas (para cabines sem o cockpit da HiRez). Escala X/Y do marcador de telas =
        // largura total e altura das 3 telas.
        public static void AddCabinMarkers(GameObject root, Vector3? eye = null, Vector3? panels = null, Vector2? size = null)
        {
            var b = BuilderCore.BoundsOf(BuilderCore.Parts(root));
            var e = Marker(root, EyeMarker, eye ?? b.center + new Vector3(0f, b.extents.y * 0.4f, -b.extents.z * 0.5f));
            var p = Marker(root, PanelMarker, panels ?? e.position + new Vector3(0f, -0.4f, -0.9f));
            var s = size ?? new Vector2(1.2f, 0.3f);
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
            public int hardpoints, thrusters, panels;
            public bool eye;
            public Vector3 size;
            public override string ToString() => error ?? $"Salva em {path}\nTamanho {size.x:0.0} x {size.y:0.0} x {size.z:0.0} m · " +
                $"olho {(eye ? "ok" : "FALTANDO")} · telas {panels} · armas {hardpoints} · propulsores {thrusters}";
        }

        // Grava a nave pronta para o jogo (Built/<Nome>.prefab) e a fonte editavel (Built/Source/<Nome>.prefab).
        public static Report Save(GameObject root, string name)
        {
            name = BuilderCore.Safe(name);
            if (string.IsNullOrEmpty(name)) return new Report { error = "Dê um nome para a nave." };
            if (BuilderCore.Parts(root).childCount == 0) return new Report { error = "A montagem está vazia." };
            Directory.CreateDirectory(OutFolder);
            var (clone, kinds) = BuilderCore.CloneForSave(root);
            clone.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            clone.name = name;
            var hull = BuilderCore.Parts(clone);
            hull.name = "Hull";
            var eyeM = clone.transform.Find(EyeMarker);
            var panelM = clone.transform.Find(PanelMarker);
            Vector3? eye = eyeM ? eyeM.position : null;
            var center = panelM ? panelM.position : Vector3.zero;
            var size = panelM ? new Vector2(panelM.localScale.x, panelM.localScale.y) : new Vector2(1.2f, 0.3f);
            if (eyeM) Object.DestroyImmediate(eyeM.gameObject);
            if (panelM) Object.DestroyImmediate(panelM.gameObject);

            ModularShipFactory.AddMarkers(clone.transform, hull,
                t => kinds.TryGetValue(t, out var k) && k == "weapon",
                t => kinds.TryGetValue(t, out var k) && k == "engine");
            if (eye.HasValue && !clone.transform.Find("EyePoint")) ModularShipFactory.KitCabin(clone.transform, eye.Value, center, size);

            var report = new Report
            {
                path = $"{OutFolder}/{name}.prefab",
                size = BuilderCore.BoundsOf(clone.transform).size,
                eye = clone.transform.Find("EyePoint"),
                panels = clone.transform.Cast<Transform>().Count(t => t.name.StartsWith("Painel_")),
                hardpoints = clone.transform.Cast<Transform>().Count(t => t.name.StartsWith("Hardpoint")),
                thrusters = clone.transform.Cast<Transform>().Count(t => t.name.StartsWith("Thruster")),
            };
            PrefabUtility.SaveAsPrefabAsset(clone, report.path);
            Object.DestroyImmediate(clone);
            BuilderCore.SaveSource(root, $"{SourceFolder}/{name}.prefab");
            AssetDatabase.SaveAssets();
            Debug.Log("[ShipBuilder] " + report);
            return report;
        }

        // ---------- Importar desenho do gerador ----------

        public static void Import(ModularShipFactory.Design d, GameObject root)
        {
            Palette();
            var parts = BuilderCore.Parts(root);
            for (int i = parts.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(parts.GetChild(i).gameObject);
            foreach (var n in new[] { EyeMarker, PanelMarker })
            {
                var m = root.transform.Find(n);
                if (m) Undo.DestroyObjectImmediate(m.gameObject);
            }
            var placed = ModularShipFactory.PlaceForEditing(d, parts, out var eye, out var panelCenter, out var panelSize);
            var marks = new Dictionary<Transform, BuilderPart>();
            foreach (var (t, _, _, kind) in placed)
            {
                var p = t.gameObject.AddComponent<BuilderPart>();
                p.kind = kind;
                var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                p.item = t.name == ModularShipFactory.Cockpit && !src ? "ship:pioneer_cockpit"
                    : BuilderCore.Registry.Values.FirstOrDefault(i => i.prefab && (i.prefab == src || i.mirrorPrefab == src))?.id;
                marks[t] = p;
                Undo.RegisterCreatedObjectUndo(t.gameObject, "Importar " + d.name);
            }
            foreach (var (t, mirrorOf, flip, _) in placed)
                if (mirrorOf && marks.TryGetValue(mirrorOf, out var src))
                {
                    marks[t].mirrorOf = src;
                    marks[t].flipX = flip;
                }
            if (eye.HasValue) AddCabinMarkers(root, eye, panelCenter, panelSize);
        }
    }
}
