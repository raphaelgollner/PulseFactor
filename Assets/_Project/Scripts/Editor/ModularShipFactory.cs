using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Monta naves com os modulos do pacote "HiRez Spaceships Creator Free" (Assets/HiRezSpaceshipsCreatorFree,
    // fora do Git) e grava prefabs prontos para o jogo em Prefabs/Ships: nariz em -Z (como o kit),
    // marcadores Hardpoint_*, Thruster_* e EyePoint, e as cinco telas Painel_* no cockpit.
    // As armas do pacote saem: no lugar delas ficam os encaixes (as armas do jogo sao montadas neles).
    public static class ModularShipFactory
    {
        const string Pack = "Assets/HiRezSpaceshipsCreatorFree/Prefabs";
        public const string OutFolder = "Assets/_Project/Prefabs/Ships"; // todas as naves do jogo soltas aqui (2026-11-25)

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
            // Luzes de ambiente da cabine (referencial do pacote): pulsam devagar, so na visao do cockpit.
            public CabinLamp[] cabinLights;
            // Peca das asas: uma luz de navegacao (vermelho/amarelo piscando) no vertice mais afastado do eixo.
            public string navLightPart;
            // Telas de enfeite da cabine (terminal ambar, so visual): referencial da nave, normal para o piloto.
            public Terminal[] terminals;
            // Luz de navegacao so nas asas com o centro a mais que isto do eixo (a deriva no meio fica sem).
            public float navLightMinX;
        }

        public struct Terminal
        {
            public string id;          // "log", "graph", "sys": o conteudo (TerminalScreens)
            public Vector3 center, normal;
            public Vector2 size;       // largura (horizontal no plano) x altura (subindo no plano)
            public float roll;         // giro no proprio plano (moldura torta), graus
            public float lift;         // distancia a frente da superficie (frisos em relevo do pacote)
            public Terminal(string id, Vector3 center, Vector3 normal, float width, float height, float roll = 0f, float lift = 0.006f)
            {
                this.lift = lift;
                this.id = id;
                this.center = center;
                this.normal = normal.normalized;
                size = new Vector2(width, height);
                this.roll = roll;
            }
        }

        public struct CabinLamp
        {
            public Vector3 pos;
            public Color color;
            public float range, intensity, period;
            public CabinLamp(float x, float y, float z, Color color, float range = 0.45f, float intensity = 0.025f, float period = 3f)
            {
                pos = new Vector3(x, y, z);
                this.color = color;
                this.range = range;
                this.intensity = intensity;
                this.period = period;
            }
        }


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

        // Naves do jogo montadas por codigo: so a Pioneer (POLYGON). As do pacote HiRez sairam em 2026-12-01.
        public static readonly Design[] Designs = { PolyPioneer };

        // Teste do pacote POLYGON Sci-Fi Space (pedido do autor, 2026-11-26): uma P e uma M so com pecas do pacote,
        // para ver se ele serve de padrao para o jogo todo. Ficam em _PolyTest e nao entram no jogo.
        // A cabine de fora do pacote e opaca; a P leva por dentro a cabine em primeira pessoa (POV), que aparece
        // quando a camera vai para o cockpit e a cupula de fora some.
        const string PolyFolder = "Assets/_Project/Prefabs/Ships/_PolyTest";
        // Pioneer (2026-11-26): caca P so com pecas do pacote POLYGON Sci-Fi Space.
        // A cabine de fora do pacote e opaca; dentro vai a cabine em primeira pessoa (POV) com o painel limpo pelo autor.
        // A cupula de fora fica na camada ShipExteriorCockpit, que a camera do cockpit nao desenha.
        // Cabine da Pioneer como bloco do Ship Builder (2026-11-27): cupula, cabine POV editada e moldura, com o
        // olho, as telas, as luzes e os terminais. Tudo relativo a cupula (Anchor = posicao dela na Pioneer).
        internal static readonly Vector3 PioneerCabinAnchor = new(0f, 0.4f, 5f);
        internal static Design PioneerCabin
        {
            get
            {
                var d = PolyPioneer;
                d.name = "PioneerCabin";
                d.parts = d.parts.Where(p => p.module.Contains("Cockpit")).ToArray();
                d.hardpoints = null;
                d.navLightPart = null;
                return d;
            }
        }

        static Design PolyPioneer => new()
        {
            name = "Pioneer", // caca P: corpo octogonal, cabine curta, dois motores e asas caidas
            parts = new[]
            {
                new Part("poly:SM_Veh_Part_Body_03", 0f, 0f, 0f),
                new Part("poly:SM_Veh_Part_Cockpit_03", 0f, 0.4f, 5.0f),
                // Cabine POV com o painel limpo pelo autor no ProBuilder (2026-11-26): as 3 telas do jogo vao no lugar.
                new Part("pov:" + PovMesh, 0f, 0.05f, 5.0f),
                new Part("poly:SM_Veh_POV_Cockpit_Frame_03", 0f, 0.05f, 5.0f), // so os pilares (2026-11-28: a 02 tapava o centro)
                new Part("poly:SM_Veh_Part_Engine_02", -2.6f, 0f, -3.2f, mirror: true),
                new Part("poly:SM_Veh_Part_Wing_03", -2.1f, 0.3f, -0.8f, mirror: true),
                new Part("poly:SM_Veh_Part_Wing_06", 0f, 2.35f, -2.4f, scale: 0.45f),
            },
            // Olho bem perto do painel (pedido do autor, 2026-11-26: as telas ficavam ilegiveis a 1,3 m).
            eye = new Vector3(0f, 0.67f, 5.2f),
            // Faixa que o autor limpou e alargou no painel (cabine de 2026-11-27, medida pelos triangulos do plano):
            // 0,70 x 0,163 m, centro (0,009; 0,425; 0,839) na cabine (que esta em y 0,05 e z 5), inclinada 18 graus.
            // As telas ficam 1,5 cm a frente dela, com uma margem de 1 cm de cada lado.
            panelCenter = new Vector3(0.009f, 0.480f, 5.825f),
            panelSize = new Vector2(0.68f, 0.155f),
            // Tres paineis da cabine com tela de terminal ambar (pedido do autor, 2026-11-27): os dois consoles
            // laterais com graficos do pacote e a moldura vazia a esquerda (onde ficava o leitor de mao, um pouco
            // torta no proprio plano).
            terminals = new[]
            {
                new Terminal("graph", new Vector3(-0.554f, 0.472f, 4.943f), new Vector3(0.843f, 0.538f, 0.005f), 0.205f, 0.143f),
                new Terminal("log", new Vector3(0.559f, 0.484f, 4.942f), new Vector3(-0.848f, 0.530f, -0.002f), 0.212f, 0.196f, lift: 0.016f),
                new Terminal("sys", new Vector3(-0.5935f, 0.2442f, 5.3746f), new Vector3(0.697f, 0.398f, -0.597f), 0.158f, 0.212f),
            },
            // Luzes dos pontos marcados pelo autor no print (achados com PovProbe) e uma branca difusa acima do olho.
            cabinLights = new[]
            {
                new CabinLamp(-0.62f, 0.46f, 5.37f, new Color(1f, 0.6f, 0.15f), period: 3.4f),        // laranja, console esquerdo
                new CabinLamp(-0.415f, 0.433f, 5.643f, new Color(0.2f, 0.9f, 1f), period: 2.6f),      // ciano, ao lado das telas
                new CabinLamp(0.354f, 0.425f, 5.72f, new Color(0.2f, 0.9f, 1f), period: 2.9f),
                new CabinLamp(0.614f, 0.46f, 5.386f, new Color(1f, 0.15f, 0.1f), period: 4.2f),       // vermelho, console direito
                new CabinLamp(-0.553f, 0.562f, 5.005f, new Color(0.2f, 0.9f, 1f), period: 3.1f),      // ciano, teclados laterais
                new CabinLamp(0.547f, 0.558f, 5.017f, new Color(0.2f, 0.9f, 1f), period: 3.7f),
                new CabinLamp(0f, 1.05f, 5.15f, new Color(0.92f, 0.95f, 1f), range: 2.2f, intensity: 0.12f, period: 6f),
            },
            navLightPart = "SM_Veh_Part_Wing_03",
            // 4 encaixes, como a Pioneer antiga: dois sob as asas e dois nas laterais do nariz.
            hardpoints = new[]
            {
                new Vector3(-4.6f, -0.6f, 0.4f), new Vector3(4.6f, -0.6f, 0.4f),
                new Vector3(-1.5f, -0.7f, 3.2f), new Vector3(1.5f, -0.7f, 3.2f),
            },
        };

        public static readonly Design[] PolyDesigns =
        {
            new()
            {
                name = "PolyM", // cargueiro M: casco cilindrico, cabine larga, 12 conteineres (3 x 2 de cada lado) e dois motores grandes
                parts = new[]
                {
                    new Part("poly:SM_Veh_Part_Misc_014", 0f, 0f, 0f),
                    new Part("poly:SM_Veh_Part_Cockpit_04", 0f, 0.6f, 12.7f),
                    new Part("poly:SM_Veh_Part_Misc_020", -5.6f, 1.95f, 5.6f, mirror: true),
                    new Part("poly:SM_Veh_Part_Misc_020", -5.6f, -1.95f, 5.6f, mirror: true),
                    new Part("poly:SM_Veh_Part_Misc_020", -5.6f, 1.95f, 0.4f, mirror: true),
                    new Part("poly:SM_Veh_Part_Misc_020", -5.6f, -1.95f, 0.4f, mirror: true),
                    new Part("poly:SM_Veh_Part_Misc_020", -5.6f, 1.95f, -4.8f, mirror: true),
                    new Part("poly:SM_Veh_Part_Misc_020", -5.6f, -1.95f, -4.8f, mirror: true),
                    new Part("poly:SM_Veh_Part_Engine_04", -4.6f, 0f, -14.5f, mirror: true),
                    new Part("poly:SM_Veh_Part_Wing_06", 0f, 7.2f, -5.5f, scale: 0.8f),
                },
                hardpoints = new[] { new Vector3(-2.2f, 4.2f, 9.0f), new Vector3(2.2f, 4.2f, 9.0f) },
            },
        };

        const string PovMesh = "Assets/_Project/Prefabs/Cockpit/SM_Veh_POV_Cockpit_02.asset";
        // Cabine editada pelo autor no ProBuilder e exportada em OBJ (2026-11-27). O OBJ sai deslocado; vira o
        // PovMesh com o centro da caixa no mesmo lugar da cabine anterior (a casca de fora e a mesma).
        const string PovObj = "Assets/PolygonSciFiSpace/Prefabs/Vehicles/SM_Veh_POV_Cockpit_01_TESTE.obj";
        static readonly Vector3 PovCenter = new(0f, 0.30139542f, 0.042425573f);

        static void ImportPovObj()
        {
            var src = AssetDatabase.LoadAllAssetsAtPath(PovObj).OfType<Mesh>().FirstOrDefault();
            if (!src) return;
            var mesh = Object.Instantiate(src);
            var off = PovCenter - src.bounds.center;
            mesh.vertices = mesh.vertices.Select(v => v + off).ToArray();
            mesh.RecalculateBounds();
            mesh.name = Path.GetFileNameWithoutExtension(PovMesh);
            AssetDatabase.DeleteAsset(PovMesh);
            AssetDatabase.CreateAsset(mesh, PovMesh);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("PulseFactor/Generate Pioneer (POLYGON)")]
        public static void GeneratePoly()
        {
            Directory.CreateDirectory(PolyFolder);
            AssetDatabase.Refresh();
            ImportPovObj();
            var (cam, rt, light) = KitStationFactory.Studio(800, 500);
            var builds = new List<(Design d, string folder)> { (Designs.First(x => x.name == "Pioneer"), OutFolder) };
            builds.AddRange(PolyDesigns.Select(x => (x, PolyFolder)));
            foreach (var (d, folder) in builds)
            {
                Build(d, folder);
                var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{d.name}.prefab"));
                var b = BoundsOf(go.transform);
                Debug.Log($"[Design] {d.name}: size {b.size.ToString("F1")}, hardpoints {ShipModelSetup.CountHardpoints(go)}, " +
                          $"thrusters {go.transform.Cast<Transform>().Count(t => t.name.StartsWith("Thruster"))}");
                KitStationFactory.SaveSheet(new List<Texture2D>
                {
                    KitStationFactory.Render(cam, rt, b, 35f, 22f, 1.5f),
                    KitStationFactory.Render(cam, rt, b, 90f, 4f, 1.7f),
                    KitStationFactory.Render(cam, rt, b, 0f, 89f, 1.7f),
                    KitStationFactory.Render(cam, rt, b, 150f, 18f, 1.5f),
                }, 2, $"design_{d.name}.png");
                if (d.name == "Pioneer")
                {
                    // Pintura: a mesma nave em quatro cores (o casco gelo leva a cor; a cabine POV nao).
                    var paints = new List<Texture2D>();
                    foreach (var c in new[] { new Color(0.85f, 0.15f, 0.12f), new Color(0.95f, 0.75f, 0.1f), new Color(0.2f, 0.65f, 0.3f), new Color(0.55f, 0.3f, 0.75f) })
                    {
                        ShipModelSetup.Tint(go.transform, c);
                        paints.Add(KitStationFactory.Render(cam, rt, b, 35f, 22f, 1.5f));
                    }
                    KitStationFactory.SaveSheet(paints, 2, "design_Pioneer_paint.png");
                }
                var eye = go.transform.Find("EyePoint");
                if (eye)
                {
                    // Do assento: com a cupula de fora (opaca) e sem ela (so a cabine de dentro, com a nave em volta).
                    cam.fieldOfView = 70f;
                    cam.nearClipPlane = 0.03f;
                    var bg = cam.backgroundColor;
                    var phosphor = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    phosphor.SetColor("_BaseColor", new Color(0.2f, 0.9f, 0.45f)); // so na foto: o jogo poe o painel de verdade
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Screen")) r.sharedMaterial = phosphor;
                    cam.backgroundColor = new Color(0.32f, 0.42f, 0.55f); // ceu claro so para o vidro e o casco aparecerem
                    cam.transform.SetPositionAndRotation(eye.position, Quaternion.LookRotation(Quaternion.Euler(-8f, 0f, 0f) * Vector3.back));
                    var shots = new List<Texture2D> { Grab(cam, rt) };
                    int exterior = LayerMask.NameToLayer(PrimitiveBlockFactory.ExteriorCockpitLayer);
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.gameObject.layer == exterior)) r.enabled = false;
                    shots.Add(Grab(cam, rt));
                    cam.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(-5f, 55f, 0f) * Vector3.back);
                    shots.Add(Grab(cam, rt));
                    cam.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(-5f, -150f, 0f) * Vector3.back);
                    shots.Add(Grab(cam, rt));
                    // Telas de terminal dos consoles e da parede (olhando para os lados e para baixo).
                    foreach (var (pitch, yaw) in new[] { (-30f, -55f), (-30f, 55f), (-35f, -100f), (-35f, 100f) })
                    {
                        cam.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(pitch, yaw, 0f) * Vector3.back);
                        shots.Add(Grab(cam, rt));
                    }
                    cam.backgroundColor = bg;
                    cam.fieldOfView = 35f;
                    cam.nearClipPlane = 0.3f;
                    KitStationFactory.SaveSheet(shots, 2, $"design_{d.name}_cockpit.png");
                }
                Object.DestroyImmediate(go);
            }
            KitStationFactory.CloseStudio(cam, rt, light);
        }

        // Diagnostico: raios do olho (referencial da cabine POV, nariz +Z) contra a malha editada; loga onde batem.
        public static void PovProbe()
        {
            var go = new GameObject("probe");
            go.AddComponent<MeshCollider>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(PovMesh);
            Physics.SyncTransforms();
            var eye = new Vector3(0f, 0.75f, -0.5f);
            // Pontos marcados pelo autor no print do jogo (1920 x 880, campo de visao vertical 60), como direcoes.
            var marks = new (string name, float x, float y)[]
            {
                ("laranja", -0.734f, -0.396f), ("ciano_esq", -0.354f, -0.312f), ("ciano_dir", 0.324f, -0.304f),
                ("vermelho", 0.714f, -0.376f), ("ciano_baixo_esq", -1.177f, -0.525f), ("ciano_baixo_dir", 1.140f, -0.518f),
            };
            foreach (var m in marks)
            {
                if (Physics.Raycast(eye, new Vector3(m.x, m.y, 1f).normalized, out var h, 5f))
                    Debug.Log($"[PovMark] {m.name}: {h.point.ToString("F3")} n {h.normal.ToString("F2")}");
                else Debug.Log($"[PovMark] {m.name}: -");
            }
            for (float pitch = 8f; pitch <= 8f; pitch += 1f)
            for (float yaw = 0f; yaw <= 0f; yaw += 2.5f)
            {
                var dir = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
                if (Physics.Raycast(eye, dir, out var hit, 5f))
                    Debug.Log($"[Pov] pitch {pitch} yaw {yaw}: {hit.point.ToString("F3")} n {hit.normal.ToString("F2")}");
                else Debug.Log($"[Pov] pitch {pitch} yaw {yaw}: -");
            }
            Object.DestroyImmediate(go);
        }

        static Texture2D Grab(Camera cam, RenderTexture rt)
        {
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        public static bool PackInstalled => AssetDatabase.IsValidFolder(Pack);

        // Ids (minusculos) das naves modulares que ja tem prefab gerado.
        public static IEnumerable<Design> All => Designs;

        public static IEnumerable<string> GeneratedIds() =>
            Designs.Where(d => File.Exists($"{OutFolder}/{d.name}.prefab")).Select(d => d.name.ToLowerInvariant());

        internal static GameObject Module(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}/Modules/{name}.prefab");

        // Pecas soltas: uma peca so "encosta" se a caixa de algum renderer dela toca (com 3 cm de folga) a de algum
        // renderer de outra peca. Loga cada peca solta com a distancia ate a vizinha mais proxima.
        // Pela superficie de verdade: amostra os triangulos de cada peca numa grade de 8 cm; a peca encosta se alguma
        // celula dela e vizinha (ou igual) a uma celula de outra peca.
        const float LooseCell = 0.08f;

        internal static List<(string part, float gap)> LoosePartsOf(Transform hull)
        {
            var parts = hull.Cast<Transform>().Where(t => !Weapons.Any(w => t.name.StartsWith(w))).ToList(); // armas do pacote viram encaixes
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
            var parts = hull.Cast<Transform>().Where(t => !Weapons.Any(w => t.name.StartsWith(w))).ToList(); // armas do pacote viram encaixes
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

        static void Build(Design d, string folder = OutFolder)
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
                // Todas as naves com o cockpit da HiRez usam o da Pioneer (pedido do autor, 2026-11-25).
                foreach (var c in hull.Cast<Transform>().Where(t => t.name.StartsWith(Cockpit)).ToList())
                    if (c.GetComponentsInChildren<Transform>(true).Any(t => TrimmedOut.Contains(t.name))) Trim(c);
            }
            foreach (var p in d.parts)
            {
                Place(hull, p, false);
                if (p.mirror) Place(hull, p, true);
            }
            Finish(root, hull, d, $"{folder}/{d.name}.prefab");
        }

        // Do casco montado (pecas no referencial do pacote, nariz +Z) ao prefab do jogo: materiais (gelo, motor e
        // detalhe de casco), cupula na camada de fora, marcadores (encaixes, propulsores, olho, telas), luzes da
        // cabine e das asas, telas de terminal. Usado pelo gerador e pelo Ship Builder.
        internal static void Finish(GameObject root, Transform hull, Design d, string path,
            System.Func<Transform, bool> isWeapon = null, System.Func<Transform, bool> isEngine = null)
        {
            // Trem de pouso das pecas do kit (a cabine vem com a roda baixada).
            foreach (var t in hull.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Gear_") || t.name.StartsWith("Wheel_")).ToList())
                if (t) Object.DestroyImmediate(t.gameObject);
            // Pecas de fora do pacote POLYGON: o azul da textura vira branco gelo, para a cor da nave pegar bem.
            // Nos motores, o brilho ciano do bocal vira a cor quente da chama (EngineTrails.Flame).
            // Casco com detalhe Cassette Futurism projetado (placas de ~1,8 m: o normal repete a cada 7,2 m).
            var ice = HullDetailFactory.Detailed(IceMaterial(), "PF_Hull_Ice", 1f / 7.2f);
            var engineMat = HullDetailFactory.Detailed(EngineMaterial(IceMaterial()), "PF_Hull_Engine", 1f / 7.2f);
            if (ice)
                foreach (var t in hull.Cast<Transform>().Where(t => t.name.StartsWith("SM_Veh_Part_")))
                {
                    var mat = engineMat && t.name.StartsWith("SM_Veh_Part_Engine") ? engineMat : ice;
                    foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                        r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name == "PolygonScifiSpace_Material_01_A" ? mat : m).ToArray();
                }
            // Cabine POV dentro de uma cupula opaca do pacote POLYGON: a cupula some na visao do cockpit.
            if (hull.Cast<Transform>().Any(t => t.name.StartsWith("SM_Veh_POV_Cockpit")))
            {
                int exterior = LayerMask.NameToLayer(PrimitiveBlockFactory.ExteriorCockpitLayer);
                foreach (var t in hull.Cast<Transform>().Where(t => t.name.StartsWith("SM_Veh_Part_Cockpit")))
                    foreach (var c in t.GetComponentsInChildren<Transform>(true)) c.gameObject.layer = exterior;
            }
            foreach (var (part, gap) in LoosePartsOf(hull)) Debug.LogWarning($"[Loose] {d.name}: {part} solta ({gap:0.00} m da vizinha)");
            hull.localRotation = Quaternion.Euler(0f, 180f, 0f);

            AddMarkers(root.transform, hull, isWeapon, isEngine);
            if (d.eye.HasValue && !root.transform.Find("EyePoint")) KitCabin(root.transform, hull, d);
            if (d.cabinLights != null)
            {
                int n = 0;
                foreach (var lamp in d.cabinLights)
                {
                    var t = Marker(root.transform, $"CabinLight_{++n:00}", hull.TransformPoint(lamp.pos));
                    var light = t.gameObject.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = lamp.color;
                    light.range = lamp.range;
                    light.intensity = lamp.intensity;
                    light.shadows = LightShadows.None;
                    var pulse = t.gameObject.AddComponent<CabinLight>();
                    pulse.intensity = lamp.intensity;
                    pulse.period = lamp.period;
                    pulse.phase = n * 0.37f % 1f;
                }
            }
            if (d.terminals != null)
                foreach (var term in d.terminals)
                {
                    // Plano: "para cima" e o alto do painel; o quad olha para o piloto (a face dele e -Z).
                    var n = hull.TransformDirection(term.normal);
                    var up = Vector3.ProjectOnPlane(hull.up, n).normalized;
                    // Um pouco a frente: os consoles do pacote tem frisos em relevo sobre a tela.
                    var t = Marker(root.transform, "Terminal_" + term.id, hull.TransformPoint(term.center) + n * term.lift);
                    t.rotation = Quaternion.AngleAxis(term.roll, n) * Quaternion.LookRotation(-n, up);
                    var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(screen.GetComponent<Collider>());
                    screen.name = "Screen";
                    screen.transform.SetParent(t, false);
                    screen.transform.localScale = new Vector3(term.size.x, term.size.y, 1f);
                }
            if (!string.IsNullOrEmpty(d.navLightPart))
            {
                int n = 0;
                foreach (var wing in hull.Cast<Transform>().Where(t => t.name.StartsWith(d.navLightPart)
                             && Mathf.Abs(root.transform.InverseTransformPoint(BoundsOf(t).center).x) > d.navLightMinX))
                    Marker(root.transform, $"NavLight_{++n:00}", WingTip(wing, root.transform));
            }
            if (d.hardpoints != null)
            {
                int hp = root.transform.Cast<Transform>().Count(t => t.name.StartsWith("Hardpoint"));
                foreach (var p in d.hardpoints) Marker(root.transform, $"Hardpoint_{++hp:00}", hull.TransformPoint(p));
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // Material do pacote POLYGON com a textura "gelo" (o azul do casco trocado por branco gelo, gerada fora da
        // Unity a partir da textura do pacote). Fica dentro da pasta do pacote, fora do Git.
        const string IceFolder = "Assets/PolygonSciFiSpace/PulseFactor";
        internal static Material IceMaterial()
        {
            string path = $"{IceFolder}/PolygonScifiSpace_Material_01_Ice.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonSciFiSpace/Materials/PolygonScifiSpace_Material_01_A.mat");
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{IceFolder}/PolygonSciFiSpace_Texture_01_Ice.png");
            if (!src || !tex) return null;
            mat = new Material(src) { name = "PolygonScifiSpace_Material_01_Ice" };
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // Gelo com o brilho dos bocais laranja (textura de emissao do pacote com o ciano trocado, gerada fora da Unity).
        static Material EngineMaterial(Material ice)
        {
            string path = $"{IceFolder}/PolygonScifiSpace_Material_01_Engine.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            var emission = AssetDatabase.LoadAssetAtPath<Texture2D>($"{IceFolder}/PolygonSciFiSpace_Emissive_Engine.png");
            if (!ice || !emission) return null;
            mat = new Material(ice) { name = "PolygonScifiSpace_Material_01_Engine" };
            mat.SetTexture("_EmissionMap", emission);
            mat.SetColor("_EmissionColor", Color.white * 0.6f);
            mat.EnableKeyword("_EMISSION");
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        internal static Transform Place(Transform hull, Part p, bool mirrored)
        {
            string name = p.module;
            // "pov:caminho" = cabine POV do pacote com outra malha (a editada pelo autor). O manche e uma peca a parte no
            // prefab do pacote: sai tambem (o autor tirou no ProBuilder; so a malha foi exportada).
            if (name.StartsWith("pov:"))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(name.Substring(4));
                if (!mesh) { Debug.LogError("[PulseFactor] Malha da cabine nao encontrada: " + name); return null; }
                var cab = Place(hull, new Part("poly:SM_Veh_POV_Cockpit_01", p.pos.x, p.pos.y, p.pos.z, p.euler.x, p.euler.y, p.euler.z, p.scale), mirrored);
                if (cab)
                {
                    cab.GetComponent<MeshFilter>().sharedMesh = mesh;
                    PrefabUtility.UnpackPrefabInstance(cab.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    foreach (var j in cab.Cast<Transform>().Where(t => t.name.Contains("Joystick")).ToList()) Object.DestroyImmediate(j.gameObject);
                }
                return cab;
            }
            // "poly:Nome" = prefab do pacote POLYGON Sci-Fi Space (Synty; nariz em +Z, como aqui).
            if (name.StartsWith("poly:"))
            {
                var guid = AssetDatabase.FindAssets(name.Substring(5) + " t:Prefab", new[] { "Assets/PolygonSciFiSpace/Prefabs" })
                    .FirstOrDefault(g => System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name.Substring(5));
                var poly = guid != null ? AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)) : null;
                if (!poly) { Debug.LogError("[PulseFactor] Peca POLYGON nao encontrada: " + name); return null; }
                var pt = ((GameObject)PrefabUtility.InstantiatePrefab(poly, hull)).transform;
                var pp = p.pos; var pe = p.euler;
                if (mirrored) { pp.x = -pp.x; pe.y = -pe.y; pe.z = -pe.z; }
                pt.localPosition = pp;
                pt.localRotation = Quaternion.Euler(pe);
                pt.localScale = new Vector3(mirrored ? -p.scale : p.scale, p.scale, p.scale);
                return pt;
            }
            // Modulos do pacote HiRez e pecas do kit Creepy Cat sairam em 2026-12-01: so pecas do POLYGON.
            Debug.LogError("[PulseFactor] Modulo fora do POLYGON (pacote removido): " + name);
            return null;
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
                // Motores do POLYGON: a boca lida da malha (2026-11-27; a caixa inteira deixava o brilho grande demais).
                if (engine.name.StartsWith("SM_Veh_Part_Engine"))
                {
                    var found = Nozzles.Of(engine, root);
                    foreach (var nz in found)
                        Marker(root, $"Thruster_{++n:00}", root.TransformPoint(nz.center + Vector3.forward * 0.02f)).localScale = Vector3.one * Nozzles.MarkerScale(nz.diameter);
                    if (found.Count > 0) continue;
                }
                var b = BoundsOf(engine);
                // A escala do marcador guarda o tamanho do bocal (brilho e rastro do propulsor no jogo).
                Marker(root, $"Thruster_{++n:00}", new Vector3(b.center.x, b.center.y, b.max.z)).localScale = Vector3.one * Mathf.Min(b.size.x, b.size.y);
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
        internal static bool IsEngine(Transform t) => t.name.StartsWith("Engine") || t.name.StartsWith("SM_Veh_Part_Engine") || t.name == "P_Space_X_Engine"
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

        // Ponta da asa: o vertice mais longe do eixo da nave (x no referencial da raiz), um pouco para fora.
        static Vector3 WingTip(Transform wing, Transform root)
        {
            Vector3 best = wing.position;
            float far = -1f;
            foreach (var f in wing.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!f.sharedMesh) continue;
                foreach (var v in f.sharedMesh.vertices)
                {
                    var w = f.transform.TransformPoint(v);
                    float x = Mathf.Abs(root.InverseTransformPoint(w).x);
                    if (x > far) { far = x; best = w; }
                }
            }
            var local = root.InverseTransformPoint(best);
            local.x += Mathf.Sign(local.x) * 0.15f;
            return root.TransformPoint(local);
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
            GeneratePoly();
            PrimitiveBlockFactory.Generate();
            SliceContentFactory.Generate();
        }

        // Gera e fotografa (para rodar em batch: -executeMethod PulseFactor.EditorTools.ModularShipFactory.GenerateAndPreview).
        public static void GenerateAndPreview()
        {
            GeneratePoly();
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
