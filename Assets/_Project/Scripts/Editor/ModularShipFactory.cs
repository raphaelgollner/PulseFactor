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
        }

        const string Cockpit = "Cockpit3_WithInterior";
        static readonly string[] Weapons = { "Blaster", "Big_Launcher" };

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
            foreach (var d in Designs) Build(d);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PulseFactor] {Designs.Length} naves modulares geradas em {OutFolder}.");
        }

        static GameObject Module(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}/Modules/{name}.prefab");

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
            hull.localRotation = Quaternion.Euler(0f, 180f, 0f);

            AddMarkers(root.transform, hull);
            PrefabUtility.SaveAsPrefabAsset(root, $"{OutFolder}/{d.name}.prefab");
            Object.DestroyImmediate(root);
        }

        static void Place(Transform hull, Part p, bool mirrored)
        {
            string name = p.module;
            if (mirrored && Module(name + "_Mirrored")) name += "_Mirrored";
            var prefab = Module(name);
            if (!prefab) { Debug.LogError("[PulseFactor] Modulo nao encontrado: " + name); return; }
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, hull)).transform;
            var pos = p.pos;
            var euler = p.euler;
            if (mirrored) { pos.x = -pos.x; euler.y = -euler.y; euler.z = -euler.z; }
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(euler);
            t.localScale = Vector3.one * p.scale;
        }

        // ---------- Marcadores ----------

        static void AddMarkers(Transform root, Transform hull)
        {
            // Encaixes onde estavam as armas do pacote.
            int n = 0;
            foreach (var weapon in hull.Cast<Transform>().Where(t => Weapons.Any(w => t.name.StartsWith(w))).ToList())
            {
                Marker(root, $"Hardpoint_{++n:00}", BoundsOf(weapon).center);
                Object.DestroyImmediate(weapon.gameObject);
            }

            // Propulsores: a traseira de cada motor (depois do giro, a traseira e +Z).
            n = 0;
            foreach (var engine in hull.Cast<Transform>().Where(t => t.name.StartsWith("Engine")))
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

        static GameObject Probe(Transform cockpit)
        {
            var prefab = Module(Cockpit);
            if (!prefab) return null;
            var probe = (GameObject)PrefabUtility.InstantiatePrefab(prefab, cockpit.parent);
            probe.transform.SetLocalPositionAndRotation(cockpit.localPosition, cockpit.localRotation);
            probe.transform.localScale = cockpit.localScale;
            return probe;
        }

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

            foreach (var d in Designs)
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
    }
}
