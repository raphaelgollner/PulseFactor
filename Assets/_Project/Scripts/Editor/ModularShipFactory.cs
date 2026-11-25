using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Monta naves com os modulos do pacote "HiRez Spaceships Creator Free" (Assets/HiRezSpaceshipsCreatorFree,
    // fora do Git) e grava prefabs prontos para o jogo em Prefabs/Ships/Modular: nariz em -Z (como o kit),
    // marcadores Hardpoint_*, Thruster_* e EyePoint, e as cinco telas Painel_* no cockpit.
    // As armas do pacote saem: no lugar delas ficam os encaixes (as armas do jogo sao montadas neles).
    public static class ModularShipFactory
    {
        const string Pack = "Assets/HiRezSpaceshipsCreatorFree/Prefabs";
        public const string OutFolder = "Assets/_Project/Prefabs/Ships/Modular";

        // Uma peca: modulo do pacote, posicao, rotacao (Euler) e escala, no referencial do pacote (nariz em +Z).
        // mirror: repete do outro lado (x, e os giros em Y e Z, invertidos) usando o modulo espelhado quando existe.
        // "kit:P_Nome" = peca do kit Creepy Cat (naves hibridas, 2026-11-25): ja entra virada para o nariz (+Z);
        // sem par espelhado no kit, o lado de la e a mesma peca com escala -1 em X.
        // "Cockpit3_Trimmed" = o cockpit enxuto da Pioneer (sem telas, molduras, hologramas, mostradores e manche).
        public struct Part
        {
            public string module;
            public Vector3 pos, euler;
            public float scale;
            public bool mirror;

            public Part(string module, float x, float y, float z, float rx = 0f, float ry = 0f, float rz = 0f, float scale = 1f, bool mirror = false)
            {
                this.module = module;
                pos = new Vector3(x, y, z);
                euler = new Vector3(rx, ry, rz);
                this.scale = scale;
                this.mirror = mirror;
            }
        }

        public class Design
        {
            public string name;
            public string example; // prefab de exemplo do pacote usado como base (ou null: so as pecas)
            public Part[] parts = new Part[0];
            // Cabine do kit (sem o cockpit do pacote): olho do piloto e centro/tamanho do conjunto das 3 telas,
            // no referencial do pacote (nariz +Z). As telas ficam lado a lado, viradas para o olho.
            public Vector3? eye;
            public Vector3 panelCenter;
            public Vector2 panelSize;
            // Encaixes de arma extras (referencial do pacote), alem dos que saem das armas do pacote.
            public Vector3[] hardpoints;
        }

        // Naves hibridas (pedido do autor, 2026-11-25): pecas da HiRez e do kit Creepy Cat juntas.
        static readonly Design[] Hybrids =
        {
            // ---- Pelas plantas do autor (2026-11-25), sem as armas dos desenhos: so os encaixes. ----
            new()
            {
                name = "Vetor", // VETOR-09, combate: naceles retangulares nas pontas das asas, cauda em V, dois motores
                parts = new[]
                {
                    new Part(Trimmed, 0f, 0.479f, 1.958f),
                    new Part("MainBody2", 0f, 0.475f, -3.98f),
                    new Part("Wing6", -2.6f, 0.3f, -4.0f, mirror: true),
                    new Part("kit:P_Reactor_03", -4.55f, 0.3f, -3.6f, scale: 0.33f, mirror: true),
                    new Part("Engine1", -0.85f, 0.5f, -6.6f, scale: 0.85f, mirror: true),
                    new Part("kit:P_Wing_06", -0.7f, 1.2f, -5.0f, rz: 28f, scale: 0.6f, mirror: true),
                    new Part("kit:P_Reactor_Support_02", 0f, 1.05f, -2.6f, scale: 0.6f),
                },
                hardpoints = new[] { new Vector3(-0.62f, -0.3f, 3.4f), new Vector3(0.62f, -0.3f, 3.4f), new Vector3(-3.0f, 0f, -3.2f), new Vector3(3.0f, 0f, -3.2f) },
            },
            new()
            {
                name = "Mula", // C-07 MULA, carga: cabine quadrada, gaiola de carga, 4 motores redondos atras, 4 pods de manobra
                parts = new[]
                {
                    new Part("kit:P_Cabin_01", 0f, 0f, 0f, scale: 0.75f),
                    new Part("kit:P_Cockpit_Tech_03_Rev_A", 0f, -1.2f, 2.25f, ry: 180f, scale: 0.75f),
                    new Part("kit:P_Container_02", 0f, -1.92f, -5.15f, scale: 1.1f),
                    new Part("kit:P_Ship_Fuel_Tank_01", -2.45f, -1.5f, -5.2f, scale: 1.1f, mirror: true),
                    new Part("kit:P_Reactor_01", -1.05f, 0.95f, -10.2f, scale: 0.28f, mirror: true),
                    new Part("kit:P_Reactor_01", -1.05f, -0.95f, -10.2f, scale: 0.28f, mirror: true),
                    new Part("kit:P_Citern_01", -1.7f, -1.5f, 0.6f, scale: 0.32f, mirror: true),
                    new Part("kit:P_Citern_01", -2.6f, -1.5f, -9.2f, scale: 0.32f, mirror: true),
                    new Part("kit:P_Reactor_Support_02", -1.95f, -0.55f, -9.2f, ry: 90f, scale: 0.5f, mirror: true),
                    new Part("kit:P_Antena_01", 0.6f, 0.95f, -0.8f, scale: 0.4f),
                },
                eye = new Vector3(0f, 0.49f, 2.63f),
                panelCenter = new Vector3(0f, 0.19f, 3.34f),
                panelSize = new Vector2(0.9f, 0.225f),
                hardpoints = new[] { new Vector3(-0.8f, -1.2f, 4.2f), new Vector3(0.8f, -1.2f, 4.2f) },
            },
            new()
            {
                name = "Pioneiro", // EX-03 PIONEIRO, exploracao: cockpit panoramico, casulos, antena, radiadores, propulsores auxiliares
                parts = new[]
                {
                    new Part(Trimmed, 0f, 0.479f, 1.958f),
                    new Part("MainBody2", 0f, 0.475f, -3.98f),
                    new Part("MainBody13", -1.75f, 0.05f, -3.4f, scale: 0.7f, mirror: true),
                    new Part("Engine1", 0f, 0.55f, -7.4f, scale: 0.9f),
                    new Part("kit:P_Reactor_02", -2.75f, 0.7f, -4.6f, scale: 0.22f, mirror: true),
                    new Part("kit:P_Reactor_02", -2.95f, -0.65f, -5.3f, scale: 0.22f, mirror: true),
                    new Part("kit:P_Radar_Part_03", -0.55f, 1.12f, -1.9f, rx: -30f, scale: 0.5f),
                    new Part("kit:P_Antena_01", 0.45f, 1.1f, -2.7f, scale: 0.6f),
                    new Part("kit:P_Antena_01", 0f, 1.1f, -4.2f, scale: 0.8f),
                    new Part("kit:P_Antena_01", -0.5f, 1.1f, -5.6f, scale: 0.5f),
                    new Part("kit:P_Solar_Panel_01", -1.75f, 1.4f, -4.2f, rz: 90f, scale: 0.45f, mirror: true),
                    new Part("kit:P_Antena_01", 0.3f, -0.2f, 3.2f, rx: 90f, scale: 0.5f),
                },
                hardpoints = new[] { new Vector3(-0.7f, -0.35f, 3.0f), new Vector3(0.7f, -0.35f, 3.0f) },
            },

            new()
            {
                name = "Viper", // combate: asas em X, agil e agressiva
                parts = new[]
                {
                    new Part(Trimmed, 0f, 0.479f, 1.958f),
                    new Part("MainBody2", 0f, 0.475f, -3.98f),
                    new Part("Engine1", -1.25f, 0.55f, -6.3f, mirror: true),
                    new Part("kit:P_Wing_04", -0.85f, 0.95f, -4.6f, rz: 40f, scale: 0.5f, mirror: true),
                    new Part("kit:P_Wing_04", -0.85f, 0.05f, -4.6f, rx: 180f, rz: 40f, scale: 0.5f, mirror: true),
                    new Part("kit:P_Wing_09", 0f, 1.25f, -6.0f, scale: 0.8f),
                    new Part("kit:P_Canon_02", -0.75f, -0.35f, 1.2f, scale: 0.6f, mirror: true),
                },
            },
            new()
            {
                name = "Wayfarer", // exploracao: sobria e agil, asas planas enflechadas, tanques de longo alcance
                parts = new[]
                {
                    new Part(Trimmed, 0f, 0.479f, 1.958f),
                    new Part("MainBody2", 0f, 0.475f, -3.98f),
                    new Part("Engine1", 0f, 0.55f, -7.6f, scale: 1.2f),
                    new Part("kit:P_Wing_07", -0.9f, 0.2f, -2.2f, ry: 50f, scale: 0.8f, mirror: true),
                    new Part("kit:P_Ship_Fuel_Tank_01", -1.35f, 0.1f, -4.2f, mirror: true),
                    new Part("kit:P_Antena_01", 0f, 1.3f, -3.0f, scale: 0.45f),
                    new Part("kit:P_Canon_02", 0f, -0.45f, 0.9f, scale: 0.5f),
                },
            },
            new()
            {
                name = "Mule", // carga P: cabine quadrada industrial, contêineres e reatores de caixa
                parts = new[]
                {
                    new Part("kit:P_Cabin_01", 0f, 0f, 0f),
                    new Part("kit:P_Cockpit_Tech_03_Rev_A", 0f, -1.6f, 3.0f, ry: 180f),
                    new Part("kit:P_Container_02", 0f, -1.4f, -4.75f, scale: 0.8f),
                    new Part("kit:P_Container_03", 0f, -1.4f, -9.55f, scale: 0.8f),
                    new Part("kit:P_Reactor_03", -2.2f, 0f, -10.2f, scale: 0.4f, mirror: true),
                    new Part("kit:P_Crate_Simple_02", 0f, 1.5f, -1.0f),
                    new Part("kit:P_Antena_01", 0.9f, 1.5f, -2.0f, scale: 0.5f),
                    new Part("kit:P_Canon_02", 0f, -1.7f, 5.5f, scale: 0.5f),
                },
                eye = new Vector3(0f, 0.65f, 3.5f),
                panelCenter = new Vector3(0f, 0.25f, 4.45f),
                panelSize = new Vector2(1.2f, 0.3f),
            },
            new()
            {
                name = "Ox", // carga M: cabine grande, grade de contêineres, tanque e dois reatores redondos
                parts = new[]
                {
                    new Part("kit:P_Cabin_01", 0f, -1.75f, -0.1f, scale: 1.3f),
                    new Part("kit:P_Cockpit_Tech_03_Rev_A", 0f, -3.83f, 3.8f, ry: 180f, scale: 1.3f),
                    new Part("kit:P_Container_02", -2.05f, -3.5f, -6.0f),
                    new Part("kit:P_Container_03", 2.05f, -3.5f, -6.0f),
                    new Part("kit:P_Container_04", -2.05f, -3.5f, -12.1f),
                    new Part("kit:P_Container_02", 2.05f, -3.5f, -12.1f),
                    new Part("kit:P_Cruiser_Tank_01", 0f, 0f, -9.0f, scale: 0.6f),
                    new Part("kit:P_Reactor_01", -2.2f, -1.8f, -18.3f, scale: 0.5f, mirror: true),
                    new Part("kit:P_Crate_Simple_01", -1.0f, 0.2f, -1.5f, mirror: true),
                    new Part("kit:P_Antena_01", 1.2f, 0.2f, -2.6f, scale: 0.6f),
                    new Part("kit:P_Canon_02", -1.0f, -3.9f, 5.0f, scale: 0.5f, mirror: true),
                },
                eye = new Vector3(0f, -0.9f, 4.45f),
                panelCenter = new Vector3(0f, -1.42f, 5.68f),
                panelSize = new Vector2(1.5f, 0.36f),
            },
        };

        internal const string Cockpit = "Cockpit3_WithInterior";
        public const string Trimmed = "Cockpit3_Trimmed";
        static readonly string[] Weapons = { "Blaster", "Big_Launcher", "P_Canon_02" };

        // Pecas tiradas do cockpit pelo autor no prefab testcockpit; o assento foi 0,568 m para a frente.
        static readonly HashSet<string> TrimmedOut = new()
        {
            "CockpitEquipments_HUD-1", "CockpitEquipments_HUD-2", "CockpitEquipments_Gauge1-Screen", "CockpitEquipments_Gauge1-Base",
            "CockpitEquipments_Gauge2-Screen", "CockpitEquipments_Gauge2-Base", "CockpitEquipments_Joystick2-Handle",
            "CockpitEquipments_Joystick2-Base", "CockpitEquipments_Stand", "CockpitEquipments_Screen-1", "CockpitEquipments_Screen-2",
            "CockpitEquipments_ScreenFrame-1", "CockpitEquipments_ScreenFrame-2", "CockpitEquipments_SeatEjectorHandle",
        };
        const float TrimmedSeatForward = 0.568f;

        // Pares espelhados do kit.
        internal static readonly Dictionary<string, string> KitMirror = new()
        {
            ["P_Wing_04"] = "P_Wing_05", ["P_Wing_05"] = "P_Wing_04", ["P_Wing_07"] = "P_Wing_08", ["P_Wing_08"] = "P_Wing_07",
            ["P_Reactor_04_Left"] = "P_Reactor_04_Right", ["P_Reactor_04_Right"] = "P_Reactor_04_Left",
        };

        public static readonly Design[] Designs =
        {
            new() { name = "Kestrel", example = "Examples/Example1_Grey" },
            new() { name = "Harrier", example = "Examples/Example2_Grey" },
            new() { name = "Shrike", example = "Examples/Example3_Red" },
            new() { name = "Osprey", example = "Examples/Example4_Grey" },
            new() { name = "Condor", example = "Examples/Example5_Grey" },
            // Nave inicial (pedido do autor, 2026-11-25): o exemplo "testcockpit" que ele editou, com o cockpit
            // enxuto (sem telas, molduras, hologramas, mostradores e manche) para os paineis do jogo ficarem a vista.
            new() { name = "Pioneer", example = "Examples/testcockpit" },

            // Desenhos proprios. Pecas do lado esquerdo do pacote (x negativo) com mirror = true.
            new()
            {
                name = "Lancer", // interceptador: fuselagem, asas grandes, dois motores
                parts = new[]
                {
                    new Part(Cockpit, 0f, 0.479f, 1.958f),
                    new Part("MainBody2", 0f, 0.475f, -3.98f),
                    new Part("Wing6", -3.0f, -0.3f, -3.2f, rz: 8f, mirror: true),
                    new Part("Engine1", -1.45f, 0.6f, -5.0f, mirror: true),
                    new Part("Blaster", -1.3f, -0.45f, 2.3f, rz: -90f, mirror: true),
                },
            },
            new()
            {
                name = "Bulwark", // pesada: casulos laterais, tres motores, quatro encaixes
                parts = new[]
                {
                    new Part(Cockpit, 0f, 0.479f, 1.958f),
                    new Part("MainBody2", 0f, 0.475f, -3.98f),
                    new Part("MainBody13", -2.3f, -0.416f, -0.311f, mirror: true),
                    new Part("MainBody13", -2.3f, -0.416f, -5.4f, mirror: true),
                    new Part("Wing2", -1.6f, 0.713f, -2.85f, mirror: true),
                    new Part("Engine1", 0f, 1.5f, -6.2f),
                    new Part("Engine1", -2.3f, 0.55f, -8.2f, mirror: true),
                    new Part("Big_Launcher", -3.7f, -0.9f, -1.2f, mirror: true),
                    new Part("Blaster", -2.3f, -1.2f, 2.6f, rz: -90f, mirror: true),
                },
            },
            new()
            {
                name = "Dart", // corredora pequena: cabine, um motor e aletas
                parts = new[]
                {
                    new Part(Cockpit, 0f, 0.479f, 1.958f),
                    new Part("Engine1", 0f, 0.55f, -2.4f, scale: 1.25f),
                    new Part("Wing2", -1.0f, 0.3f, -1.4f, mirror: true),
                    new Part("Wing6", -2.2f, -0.4f, -2.0f, rz: 20f, scale: 0.6f, mirror: true),
                    new Part("Blaster", -0.95f, -0.5f, 1.2f, rz: -90f, mirror: true),
                },
            },
        };

        public static bool PackInstalled => AssetDatabase.IsValidFolder(Pack);

        // Ids (minusculos) das naves modulares que ja tem prefab gerado.
        public static IEnumerable<Design> All => Designs.Concat(Hybrids);

        // So as naves que ja estao no jogo; as hibridas (Viper, Wayfarer, Mule, Ox) esperam a decisao do autor.
        public static IEnumerable<string> GeneratedIds() =>
            Designs.Where(d => File.Exists($"{OutFolder}/{d.name}.prefab")).Select(d => d.name.ToLowerInvariant());

        [MenuItem("PulseFactor/Generate Modular Ships")]
        public static void Generate()
        {
            if (!PackInstalled)
            {
                Debug.LogWarning("[PulseFactor] Pacote HiRezSpaceshipsCreatorFree nao esta no projeto; naves modulares nao geradas.");
                return;
            }
            Directory.CreateDirectory(OutFolder);
            AssetDatabase.Refresh();
            foreach (var d in All) Build(d);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PulseFactor] {All.Count()} naves modulares geradas em {OutFolder}.");
        }

        internal static GameObject Module(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}/Modules/{name}.prefab");

        // Pecas soltas: uma peca so "encosta" se a caixa de algum renderer dela toca (com 3 cm de folga) a de algum
        // renderer de outra peca. Loga cada peca solta com a distancia ate a vizinha mais proxima.
        // Pela superficie de verdade: amostra os triangulos de cada peca numa grade de 8 cm; a peca encosta se alguma
        // celula dela e vizinha (ou igual) a uma celula de outra peca.
        const float LooseCell = 0.08f;

        internal static List<(string part, float gap)> LoosePartsOf(Transform hull)
        {
            var parts = hull.Cast<Transform>().ToList();
            var cells = parts.Select(p => SurfaceCells(p)).ToList();
            var owner = new Dictionary<Vector3Int, int>();
            var shared = new HashSet<Vector3Int>();
            for (int i = 0; i < parts.Count; i++)
                foreach (var c in cells[i])
                    if (owner.TryGetValue(c, out int o) && o != i) shared.Add(c);
                    else owner[c] = i;
            var loose = new List<(string, float)>();
            for (int i = 0; i < parts.Count; i++)
            {
                if (cells[i].Count == 0) continue;
                int contact = 0;
                foreach (var c in cells[i])
                {
                    bool near = false;
                    for (int x = -1; x <= 1 && !near; x++)
                    for (int y = -1; y <= 1 && !near; y++)
                    for (int z = -1; z <= 1 && !near; z++)
                        if (owner.TryGetValue(c + new Vector3Int(x, y, z), out int o) && o != i) near = true;
                    if (near) contact++;
                }
                // Area de contato (m2, aproximada): pouca = peca so encostando numa beirada.
                Debug.Log($"[Contact] {hull.parent?.name}: {parts[i].name} @ {parts[i].localPosition.ToString("F2")} contato {contact * LooseCell * LooseCell:0.000} m2");
                if (contact > 0) continue;
                float best = float.MaxValue;
                var mine = cells[i].Take(400).ToList();
                for (int j = 0; j < parts.Count; j++)
                    if (j != i)
                        foreach (var a in mine)
                        foreach (var b in cells[j].Where((_, k) => k % 7 == 0))
                            best = Mathf.Min(best, Vector3Int.Distance(a, b) * LooseCell);
                loose.Add(($"{parts[i].name} @ {parts[i].localPosition.ToString("F2")}", best));
            }
            return loose;
        }

        static HashSet<Vector3Int> SurfaceCells(Transform part)
        {
            var set = new HashSet<Vector3Int>();
            foreach (var f in part.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<MeshRenderer>();
                if (!r || !r.enabled || !f.sharedMesh) continue;
                var mesh = f.sharedMesh;
                Vector3[] v;
                int[] tris;
                try { v = mesh.vertices; tris = mesh.triangles; }
                catch { continue; }
                if (v.Length == 0) continue;
                var m = f.transform.localToWorldMatrix;
                var w = v.Select(p => m.MultiplyPoint3x4(p)).ToArray();
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    var a = w[tris[t]]; var b = w[tris[t + 1]]; var c = w[tris[t + 2]];
                    float len = Mathf.Max((b - a).magnitude, (c - a).magnitude);
                    int n = Mathf.Clamp(Mathf.CeilToInt(len / LooseCell), 1, 40);
                    for (int i = 0; i <= n; i++)
                    for (int j = 0; i + j <= n; j++)
                    {
                        var p = a + (b - a) * (i / (float)n) + (c - a) * (j / (float)n);
                        set.Add(Vector3Int.FloorToInt(p / LooseCell));
                    }
                }
            }
            return set;
        }

        internal static List<(string part, float gap)> LoosePartsByBox(Transform hull)
        {
            var parts = hull.Cast<Transform>().ToList();
            var boxes = parts.Select(p => p.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled).Select(r => r.bounds).ToList()).ToList();
            var loose = new List<(string, float)>();
            for (int i = 0; i < parts.Count; i++)
            {
                float best = float.MaxValue;
                for (int j = 0; j < parts.Count && best > 0f; j++)
                {
                    if (i == j) continue;
                    foreach (var a in boxes[i])
                    foreach (var b in boxes[j])
                    {
                        var gap = Vector3.Max(Vector3.zero, Vector3.Max(a.min - b.max, b.min - a.max));
                        best = Mathf.Min(best, gap.magnitude);
                    }
                }
                if (best > 0.03f) loose.Add(($"{parts[i].name} @ {parts[i].localPosition.ToString("F2")}", best));
            }
            return loose;
        }

        static void Build(Design d)
        {
            var root = new GameObject(d.name);
            // "Hull" guarda as pecas no referencial do pacote e gira 180 graus: o nariz passa a apontar para -Z.
            var hull = new GameObject("Hull").transform;
            hull.SetParent(root.transform, false);

            if (!string.IsNullOrEmpty(d.example))
            {
                var example = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}/{d.example}.prefab");
                if (!example) { Debug.LogError("[PulseFactor] Exemplo nao encontrado: " + d.example); Object.DestroyImmediate(root); return; }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(example);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                while (inst.transform.childCount > 0) inst.transform.GetChild(0).SetParent(hull, false);
                Object.DestroyImmediate(inst);
            }
            foreach (var p in d.parts)
            {
                Place(hull, p, false);
                if (p.mirror) Place(hull, p, true);
            }
            // Trem de pouso das pecas do kit (a cabine vem com a roda baixada).
            foreach (var t in hull.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Gear_") || t.name.StartsWith("Wheel_")).ToList())
                if (t) Object.DestroyImmediate(t.gameObject);
            foreach (var (part, gap) in LoosePartsOf(hull)) Debug.LogWarning($"[Loose] {d.name}: {part} solta ({gap:0.00} m da vizinha)");
            hull.localRotation = Quaternion.Euler(0f, 180f, 0f);

            AddMarkers(root.transform, hull);
            if (d.eye.HasValue && !root.transform.Find("EyePoint")) KitCabin(root.transform, hull, d);
            if (d.hardpoints != null)
            {
                int hp = root.transform.Cast<Transform>().Count(t => t.name.StartsWith("Hardpoint"));
                foreach (var p in d.hardpoints) Marker(root.transform, $"Hardpoint_{++hp:00}", hull.TransformPoint(p));
            }
            PrefabUtility.SaveAsPrefabAsset(root, $"{OutFolder}/{d.name}.prefab");
            Object.DestroyImmediate(root);
        }

        internal static Transform Place(Transform hull, Part p, bool mirrored)
        {
            string name = p.module;
            bool kit = name.StartsWith("kit:");
            bool trim = name == Trimmed;
            bool flipX = false;
            GameObject prefab;
            if (kit)
            {
                name = name.Substring(4);
                if (mirrored) { if (KitMirror.TryGetValue(name, out var pair)) name = pair; else flipX = true; }
                prefab = KitStationFactory.Piece(name);
            }
            else
            {
                if (trim) name = Cockpit;
                if (mirrored && Module(name + "_Mirrored")) name += "_Mirrored";
                prefab = Module(name);
            }
            if (!prefab) { Debug.LogError("[PulseFactor] Modulo nao encontrado: " + name); return null; }
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, hull)).transform;
            var pos = p.pos;
            var euler = p.euler;
            if (mirrored) { pos.x = -pos.x; euler.y = -euler.y; euler.z = -euler.z; }
            t.localPosition = pos;
            // O kit modela o nariz em -Z; aqui (referencial do pacote) o nariz e +Z.
            t.localRotation = Quaternion.Euler(euler) * (kit ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);
            t.localScale = new Vector3(flipX ? -p.scale : p.scale, p.scale, p.scale);
            if (trim) Trim(t);
            return t;
        }

        internal static void Trim(Transform cockpit)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(cockpit)) PrefabUtility.UnpackPrefabInstance(cockpit.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var t in cockpit.GetComponentsInChildren<Transform>(true).Where(t => t && TrimmedOut.Contains(t.name)).ToList())
                if (t) Object.DestroyImmediate(t.gameObject);
            var seat = cockpit.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "CockpitEquipments_Seat");
            if (seat) seat.localPosition += new Vector3(0f, 0f, TrimmedSeatForward);
        }

        // ---------- Marcadores ----------

        internal static void AddMarkers(Transform root, Transform hull, System.Func<Transform, bool> isWeapon = null, System.Func<Transform, bool> isEngine = null)
        {
            isWeapon ??= t => Weapons.Any(w => t.name.StartsWith(w));
            isEngine ??= IsEngine;
            // Encaixes onde estavam as armas do pacote.
            int n = 0;
            foreach (var weapon in hull.Cast<Transform>().Where(isWeapon).ToList())
            {
                Marker(root, $"Hardpoint_{++n:00}", BoundsOf(weapon).center);
                Object.DestroyImmediate(weapon.gameObject);
            }

            // Propulsores: a traseira de cada motor (depois do giro, a traseira e +Z).
            n = 0;
            foreach (var engine in hull.Cast<Transform>().Where(isEngine))
            {
                var b = BoundsOf(engine);
                Marker(root, $"Thruster_{++n:00}", new Vector3(b.center.x, b.center.y, b.max.z));
            }

            var cockpit = hull.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Cockpit"));
            if (!cockpit) return;
            // O olho segue o assento deste cockpit (o da Pioneer foi adiantado pelo autor). As telas sao medidas no
            // modulo original, posto no mesmo lugar (o cockpit editado nao tem mais as telas do pacote).
            var probe = Probe(cockpit);
            var source = probe ? probe.transform : cockpit;
            var seat = cockpit.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "CockpitEquipments_Seat" && t.GetComponent<MeshRenderer>())
                       ?? cockpit.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "CockpitEquipments_Seat");
            if (seat)
            {
                var s = BoundsOf(seat);
                // Olhos do piloto: perto do topo do encosto, um pouco a frente (frente = -Z).
                var eye = new Vector3(s.center.x, s.max.y - EyeBelowSeatTop, s.center.z - EyeAheadOfSeat);
                // Assento muito a frente (o da Pioneer): as telas ficavam embaixo do queixo, fora da vista de 60 graus.
                // Recua o assento so o bastante para a borda de baixo das telas ficar a MaxPanelAngle da linha de visao.
                var screens = source.GetComponentsInChildren<MeshRenderer>(true).Where(IsScreen).ToList();
                if (screens.Count > 0)
                {
                    var b = screens[0].bounds;
                    foreach (var r in screens) b.Encapsulate(r.bounds);
                    float drop = eye.y - b.min.y;                           // borda de baixo (a mais perto do piloto)
                    float need = drop / Mathf.Tan(MaxPanelAngle * Mathf.Deg2Rad);
                    float back = need - (eye.z - b.max.z);                  // frente = -Z
                    if (back > 0f)
                    {
                        seat.position += new Vector3(0f, 0f, back);
                        eye.z += back;
                        Debug.Log($"[PulseFactor] {root.name}: assento recuado {back:0.00} m para as telas caberem na vista.");
                    }
                }
                Marker(root, "EyePoint", eye);
                AddPanels(root, cockpit, source, eye);
            }
            if (probe) Object.DestroyImmediate(probe);
        }

        // Cabine do kit: olho e as 3 telas (esquerda, centro, direita) viradas para o piloto.
        static void KitCabin(Transform root, Transform hull, Design d) =>
            KitCabin(root, hull.TransformPoint(d.eye.Value), hull.TransformPoint(d.panelCenter), d.panelSize);

        // Olho e telas em coordenadas do mundo.
        internal static void KitCabin(Transform root, Vector3 eye, Vector3 center, Vector2 size)
        {
            Marker(root, "EyePoint", eye);
            var facing = Quaternion.LookRotation((center - eye).normalized, Vector3.up);
            float w = (size.x - 2f * PanelGap) / 3f;
            var right = facing * Vector3.right; // direita da tela vista pelo piloto
            void Add(string name, float offset)
            {
                var panel = new GameObject(name).transform;
                panel.SetParent(root, false);
                panel.position = center + right * offset;
                var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(screen.GetComponent<Collider>());
                screen.name = "Screen";
                screen.transform.SetParent(panel, false);
                screen.transform.localScale = new Vector3(w, size.y, 1f);
                screen.transform.rotation = facing;
            }
            Add("Painel_Inferior_Central", 0f);
            Add("Painel_Inferior_Esquerdo", -(w + PanelGap));
            Add("Painel_Inferior_Direito", w + PanelGap);
        }

        static GameObject Probe(Transform cockpit)
        {
            var prefab = Module(Cockpit);
            if (!prefab) return null;
            var probe = (GameObject)PrefabUtility.InstantiatePrefab(prefab, cockpit.parent);
            probe.transform.SetLocalPositionAndRotation(cockpit.localPosition, cockpit.localRotation);
            probe.transform.localScale = cockpit.localScale;
            return probe;
        }

        // Motores: o do pacote e os reatores do kit (os suportes nao).
        internal static bool IsEngine(Transform t) => t.name.StartsWith("Engine") || t.name == "P_Space_X_Engine"
            || (t.name.StartsWith("P_Reactor") && !t.name.Contains("Support"));

        const float EyeBelowSeatTop = 0.12f, EyeAheadOfSeat = 0.18f;
        const float MaxPanelAngle = 28f; // camera do cockpit: 60 graus na vertical (30 para baixo), com folga

        const float PanelGap = 0.012f; // so os 3 paineis de baixo (as faixas de cima sairam: o jogo nao as usa)

        // As tres telas do jogo no painel do cockpit do pacote. As duas telas largas do painel dao lugar a tres
        // (esquerda, radar no centro, direita), no mesmo plano inclinado.
        // O holograma de mira do pacote sai (ficava no meio da visao; a mira e do HUD).
        // O ShipModelSetup troca cada "Screen" pelo painel de verdade.
        static bool IsScreen(MeshRenderer r) => r.name == "CockpitEquipments_Screen-1" || r.name == "CockpitEquipments_Screen-2";

        static void AddPanels(Transform root, Transform cockpit, Transform measure, Vector3 eye)
        {
            var screens = measure.GetComponentsInChildren<MeshRenderer>(true).Where(IsScreen).ToList();
            if (screens.Count == 0) return;
            var b = screens[0].bounds;
            foreach (var r in screens) b.Encapsulate(r.bounds);
            foreach (var r in cockpit.GetComponentsInChildren<MeshRenderer>(true)) if (IsScreen(r)) r.enabled = false;
            foreach (var r in cockpit.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "CockpitEquipments_HUD-2") r.enabled = false;

            // Plano do painel: sobe para a frente (frente = -Z no prefab). A direita do piloto e -X.
            var slope = new Vector3(0f, b.size.y, -b.size.z);
            float height = slope.magnitude;
            var normal = new Vector3(0f, -b.size.z, -b.size.y).normalized; // para longe do piloto
            var rotation = Quaternion.LookRotation(normal, slope.normalized);
            float third = (b.size.x - 2f * PanelGap) / 3f;

            void Add(string name, float right, Vector3 center, float w, float h, Quaternion rot)
            {
                var panel = new GameObject(name).transform;
                panel.SetParent(root, false);
                panel.position = new Vector3(b.center.x - right, center.y, center.z);
                var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(screen.GetComponent<Collider>());
                screen.name = "Screen";
                screen.transform.SetParent(panel, false);
                screen.transform.localScale = new Vector3(w, h, 1f);
                screen.transform.rotation = rot;
            }

            var mid = b.center - normal * 0.022f; // acima da moldura e dos botoes do painel do pacote
            Add("Painel_Inferior_Central", 0f, mid, third, height, rotation);
            Add("Painel_Inferior_Esquerdo", -(third + PanelGap), mid, third, height, rotation);
            Add("Painel_Inferior_Direito", third + PanelGap, mid, third, height, rotation);

        }

        static Transform Marker(Transform root, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.position = position;
            return t;
        }

        static Bounds BoundsOf(Transform t)
        {
            var renderers = t.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        // ---------- Previa (ferramenta) ----------

        // Fotos de cada nave gerada (de fora e do assento do piloto) em Logs/Snapshots, e as medidas no log.
        public static void Preview()
        {
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "Snapshots");
            Directory.CreateDirectory(folder);
            var lightGo = new GameObject("PreviewLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            lightGo.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.1f, 0.13f);
            cam.nearClipPlane = 0.03f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            RenderSettings.ambientLight = new Color(0.35f, 0.37f, 0.4f);

            foreach (var d in All.Where(d => EnvList("PULSE_DESIGNS").Count == 0 || EnvList("PULSE_DESIGNS").Contains(d.name)))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{OutFolder}/{d.name}.prefab");
                if (!prefab) continue;
                var go = Object.Instantiate(prefab);
                var b = BoundsOf(go.transform);
                var eye = go.transform.Find("EyePoint");
                Debug.Log($"[ModularPreview] {d.name}: size {b.size}, center {b.center}, hardpoints {ShipModelSetup.CountHardpoints(go)}, " +
                          $"thrusters {go.transform.Cast<Transform>().Count(t => t.name.StartsWith("Thruster"))}, eye {(eye ? eye.position.ToString("F2") : "none")}");
                // Paineis: angulo abaixo da linha de visao (a camera do cockpit tem 60 graus na vertical: ate ~27 aparece).
                var centerPanel = go.transform.Find("Painel_Inferior_Central");
                if (eye && centerPanel)
                {
                    var rel = centerPanel.position - eye.position;
                    var q = centerPanel.GetComponentInChildren<MeshRenderer>().bounds;
                    float Angle(float y, float z) => Mathf.Atan2(-y, -z) * Mathf.Rad2Deg;
                    Debug.Log($"[ModularPreview]   {d.name} panel rel {rel.ToString("F3")} size {q.size.ToString("F3")}, " +
                              $"top {Angle(q.max.y - eye.position.y, q.min.z - eye.position.z):0.0} deg, bottom {Angle(q.min.y - eye.position.y, q.max.z - eye.position.z):0.0} deg below");
                }
                if (false && eye)
                    foreach (var t in go.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("CockpitEquipments") || r.name.StartsWith("Cockpit3")))
                        Debug.Log($"[ModularPreview]   {t.name}: rel {(t.bounds.center - eye.position).ToString("F2")} size {t.bounds.size.ToString("F2")}");

                // De fora: tres quartos de frente (o nariz aponta para -Z).
                float dist = b.extents.magnitude * 2.1f;
                var dir = Quaternion.Euler(28f, 35f, 0f) * Vector3.back;
                cam.fieldOfView = 40f;
                cam.transform.position = b.center + dir * dist;
                cam.transform.LookAt(b.center);
                Save(cam, rt, Path.Combine(folder, $"ship_{d.name}_outside.png"));

                if (eye)
                {
                    cam.fieldOfView = 60f;
                    cam.transform.SetPositionAndRotation(eye.position, Quaternion.LookRotation(Vector3.back));
                    Save(cam, rt, Path.Combine(folder, $"ship_{d.name}_cockpit.png"));
                    cam.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(-30f, 0f, 0f) * Vector3.back);
                    Save(cam, rt, Path.Combine(folder, $"ship_{d.name}_cockpit_down.png"));
                }
                Object.DestroyImmediate(go);
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(lightGo);
            rt.Release();
        }

        static void Save(Camera cam, RenderTexture rt, string path)
        {
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        // Naves modulares + dados do jogo de uma vez (para rodar em batch).
        public static void GenerateEverything()
        {
            Generate();
            KitStationFactory.Generate();
            PrimitiveBlockFactory.Generate();
            SliceContentFactory.Generate();
        }

        // Gera e fotografa (para rodar em batch: -executeMethod PulseFactor.EditorTools.ModularShipFactory.GenerateAndPreview).
        public static void GenerateAndPreview()
        {
            Generate();
            Preview();
        }

        // ---------- Ferramentas de desenho (batch) ----------

        static List<string> EnvList(string key) => (System.Environment.GetEnvironmentVariable(key) ?? "")
            .Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

        // Pecas no referencial do pacote (nariz +Z): frente, lado e cima, com as medidas no log. PULSE_PARTS = lista.
        public static void SurveyParts()
        {
            bool big = System.Environment.GetEnvironmentVariable("PULSE_BIG") == "1";
            var (cam, rt, light) = KitStationFactory.Studio(big ? 900 : 400, big ? 600 : 300);
            var shots = new List<Texture2D>();
            foreach (var n in EnvList("PULSE_PARTS"))
            {
                var hull = new GameObject("Hull").transform;
                if (Place(hull, new Part(n, 0f, 0f, 0f), false))
                {
                    var b = BoundsOf(hull);
                    Debug.Log($"[PartSurvey] {n}: size {b.size.ToString("F2")} min {b.min.ToString("F2")} max {b.max.ToString("F2")}");
                    shots.Add(KitStationFactory.Render(cam, rt, b, 180f, 10f));
                    shots.Add(KitStationFactory.Render(cam, rt, b, 90f, 5f));
                    shots.Add(KitStationFactory.Render(cam, rt, b, 0f, 89f));
                    if (big)
                    {
                        shots.Add(KitStationFactory.Render(cam, rt, b, 140f, 35f, 1.3f));
                        foreach (var r in hull.GetComponentsInChildren<MeshRenderer>(true))
                            Debug.Log($"[PartSurvey]   {r.name}: center {r.bounds.center.ToString("F2")} size {r.bounds.size.ToString("F2")}");
                    }
                }
                Object.DestroyImmediate(hull.gameObject);
            }
            KitStationFactory.SaveSheet(shots, big ? 2 : 6, "part_survey.png");
            KitStationFactory.CloseStudio(cam, rt, light);
        }

        // Gera so as naves de PULSE_DESIGNS e fotografa cada uma (3/4 de frente, lado, cima, 3/4 de tras) em
        // Logs/Snapshots/design_<nome>.png, alem da foto do cockpit (Preview).
        public static void GenerateDesigns()
        {
            var only = EnvList("PULSE_DESIGNS");
            Directory.CreateDirectory(OutFolder);
            foreach (var d in All.Where(d => only.Count == 0 || only.Contains(d.name))) Build(d);
            AssetDatabase.SaveAssets();
            var (cam, rt, light) = KitStationFactory.Studio(800, 500);
            foreach (var d in All.Where(d => only.Contains(d.name)))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{OutFolder}/{d.name}.prefab");
                if (!prefab) continue;
                var go = Object.Instantiate(prefab);
                var b = BoundsOf(go.transform);
                Debug.Log($"[Design] {d.name}: size {b.size.ToString("F1")}, hardpoints {ShipModelSetup.CountHardpoints(go)}, " +
                          $"thrusters {go.transform.Cast<Transform>().Count(t => t.name.StartsWith("Thruster"))}");
                var shots = new List<Texture2D>
                {
                    KitStationFactory.Render(cam, rt, b, 35f, 22f, 1.3f),
                    KitStationFactory.Render(cam, rt, b, 90f, 4f, 1.3f),
                    KitStationFactory.Render(cam, rt, b, 0f, 89f, 1.3f),
                    KitStationFactory.Render(cam, rt, b, 150f, 18f, 1.3f),
                };
                KitStationFactory.SaveSheet(shots, 2, $"design_{d.name}.png");
                Object.DestroyImmediate(go);
            }
            KitStationFactory.CloseStudio(cam, rt, light);
            Preview();
        }
    }
}
