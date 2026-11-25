using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Logica do Station Builder (sem janela): lista de pecas do kit, geradores (plataformas de pouso, giroflex,
    // holofote, guindaste, carga) e salvar como as estacoes por corporacao (pintura do tema, sem as luzes do kit,
    // casca de colisao externa e malhas combinadas).
    public static class StationBuild
    {
        public const string RootName = "StationBuild";
        public const string ScenePath = "Assets/_Project/Scenes/Builders/StationBuilder.unity";
        public const string OutFolder = "Assets/_Project/Prefabs/Stations/Built";
        public const string SourceFolder = OutFolder + "/Source";

        public static readonly string[] Categories = { "Plataformas", "Estrutura", "Bases", "Carga", "Equipamentos", "Luzes", "Naves", "Rochas", "Letreiros", "Outros" };
        public static readonly string[] ThemeNames = { "Sem pintura", "Magna", "Nova", "Atlas", "Federação" };

        // Tema escolhido na janela (pinta ao salvar e da a cor dos giroflex e holofotes novos).
        public static int ThemeIndex = 4;
        public static CorpStationFactory.Theme Theme => ThemeIndex <= 0 ? null : CorpStationFactory.Themes[ThemeIndex - 1];
        static CorpStationFactory.Theme LightTheme => Theme ?? CorpStationFactory.Themes[3];

        const string Kit = "Assets/_Creepy_Cat/_3D Scifi Kit Vol 3/Prefabs";

        static List<PaletteItem> palette;

        public static List<PaletteItem> Palette()
        {
            if (palette != null && palette.All(i => i.prefab || i.create != null)) return palette;
            var list = new List<PaletteItem>();
            var tile = KitStationFactory.Piece(KitStationFactory.Tile);

            GameObject Holder(Transform parent, string name)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                return go;
            }
            void Gen(string id, string label, string cat, string thumb, string note, System.Func<Transform, GameObject> create) =>
                list.Add(new PaletteItem { id = "station:gen:" + id, label = label, category = cat, thumbOf = thumb != null ? KitStationFactory.Piece(thumb) : tile, note = note, create = create });

            Gen("pad_p", "Pouso P (48 m)", "Plataformas", null,
                "Plataforma de pouso P (48 m). O jogo cria as docas pelo nome Landing_Area_P; a coluna de 160 m acima dela fica sem colisao.",
                p => KitStationFactory.PadP(p, Vector3.zero).gameObject);
            Gen("pad_mg", "Pouso M/G (84 m)", "Plataformas", null,
                "Plataforma de pouso M/G (84 m). As M_G alternam M e G na estacao.",
                p => KitStationFactory.PadMG(p, Vector3.zero).gameObject);
            Gen("deck", "Convés de cenário", "Plataformas", null,
                "Conves de 48 m que nao e pouso: para naves paradas, carga e holofotes.",
                p => KitStationFactory.Deck(p, "Scenery_Deck", Vector3.zero, 4, 2f).gameObject);
            Gen("beacon", "Giroflex", "Luzes", null, "Lampada que gira (ou pisca, nos temas Nova e Federação) na cor do tema.",
                p => { var h = Holder(p, "Beacon_Holder"); CorpStationFactory.Beacon(h.transform, Vector3.zero, LightTheme); return h; });
            Gen("flood", "Holofote", "Luzes", "P_Light_Exterior_02", "Poste do kit com luz na cor do tema.",
                p => { var h = Holder(p, "Flood_Holder"); CorpStationFactory.Flood(h.transform, Vector3.zero, LightTheme); return h; });
            Gen("crane", "Guindaste", "Equipamentos", "P_Electric_Tower_01", "Torre com braço e contêiner pendurado.",
                p => { var h = Holder(p, "Crane_Holder"); CorpStationFactory.Crane(h.transform, Vector3.zero, 0f, LightTheme); return h; });
            Gen("cargo", "Pilha de carga", "Carga", "P_Container_02", "Contêineres empilhados com caixas e barris (sorteados).",
                p => { var h = Holder(p, "Cargo_Holder"); CorpStationFactory.Cargo(h.transform, Vector3.zero, LightTheme, new System.Random(), 3); return h; });

            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { Kit }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                         .Where(p => !p.Contains("/Fx/")).OrderBy(p => Path.GetFileName(p)))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                string cat = Category(name);
                if (cat == null) continue;
                list.Add(new PaletteItem
                {
                    id = "station:kit:" + name, label = (name.StartsWith("P_") ? name.Substring(2) : name).Replace("_", " "), category = cat,
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                });
            }
            palette = list;
            BuilderCore.Register(list);
            return list;
        }

        static bool Has(string n, params string[] keys) => keys.Any(k => n.Contains(k));

        static string Category(string n)
        {
            if (Has(n, "_Physic", "Scripted", "Holo_", "Interior", "Chair", "Sofa", "Bed_", "Kitchen", "Wardrobe", "Stool", "Table", "Cryo",
                    "Joystick", "Steering", "Speed_Throttle", "Desktop", "Lava", "Planet", "Moon_", "Seamless", "Rope", "Char_", "Plant",
                    "Tank_Body", "Tank_Wheel", "Tank_Turret", "Tank_Light", "Rover", "Wheel", "Particle", "Panel_", "Computer", "TV_", "Button", "Legos")) return null;
            if (Has(n, "Letter_", "Word_", "Number", "Logo")) return "Letreiros";
            if (Has(n, "Spaceship_", "Drop_Ship", "Space_X_", "Oblivion")) return "Naves";
            if (Has(n, "Base", "Biodome", "Station", "Command_Center", "Stargate")) return "Bases";
            if (Has(n, "Container", "Crate", "Barrel", "Citern", "Oxygen_Tank", "Fuel_Tank", "Cruiser_Tank")) return "Carga";
            if (Has(n, "Light")) return "Luzes";
            if (Has(n, "Rock", "Asteroid")) return "Rochas";
            if (Has(n, "Antena", "Radar", "Solar_Panel", "Turret", "Canon", "Drilling", "Articulated_Arm", "Reactor", "Electric_Tower",
                    "Missil", "Satellite", "Gear", "Pneumatic", "Air_Grid", "Fan")) return "Equipamentos";
            if (Has(n, "Roof", "Floor", "Wall", "Platerform", "Corridor", "Tube", "Pipe", "Pillar", "Meta_Beam", "Pylon", "Stair", "Ladder",
                    "Corner", "Crossing", "Room", "Arch", "Hemisphere", "Cruiser_", "Wing", "Glass", "Fence", "Module", "Ext_", "Container_01")) return "Estrutura";
            return "Outros";
        }

        // ---------- Salvar ----------

        public class Report
        {
            public string path, error;
            public int padsP, padsM, padsG, colliders;
            public Vector3 size;
            public override string ToString() => error ?? $"Salva em {path}\nTamanho {size.x:0} x {size.y:0} x {size.z:0} m · " +
                $"pousos P {padsP}, M {padsM}, G {padsG} · caixas de colisão {colliders}" +
                (padsP + padsM + padsG == 0 ? "\nATENÇÃO: sem plataforma de pouso, nenhuma nave consegue docar." : "");
        }

        public static Report Save(GameObject root, string id)
        {
            id = BuilderCore.Safe(id, lower: true);
            if (string.IsNullOrEmpty(id)) return new Report { error = "Dê um id para a estação (ex.: minha_estacao)." };
            if (BuilderCore.Parts(root).childCount == 0) return new Report { error = "A montagem está vazia." };
            Directory.CreateDirectory(OutFolder);
            var (clone, _) = BuilderCore.CloneForSave(root);
            clone.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            string path = $"{OutFolder}/Station_{id}.prefab";
            // Malhas combinadas com prefixo proprio (nao sobrescreve as das estacoes por corporacao).
            CorpStationFactory.SaveTo(clone, "built_" + id, Theme, Theme != null, path);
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
            };
            BuilderCore.SaveSource(root, $"{SourceFolder}/Station_{id}.prefab");
            AssetDatabase.SaveAssets();
            Debug.Log("[StationBuilder] " + report);
            return report;
        }
    }
}
