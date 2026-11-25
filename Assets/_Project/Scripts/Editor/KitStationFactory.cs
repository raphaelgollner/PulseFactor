using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Monta estacoes com pecas do kit "3D Scifi Kit Vol 3" (Assets/_Creepy_Cat, fora do Git) e grava prefabs em
    // Prefabs/Stations/Kit. As plataformas de pouso sao conveses de pisos do kit dentro de um objeto chamado
    // Landing_Area_P ou Landing_Area_M_G, que o PrefabStationBuilder ja le (as M_G alternam M e G).
    public static class KitStationFactory
    {
        const string Kit = "Assets/_Creepy_Cat/_3D Scifi Kit Vol 3/Prefabs";
        public const string OutFolder = "Assets/_Project/Prefabs/Stations/Kit";

        public const string RingId = "ptolemy_ring", DepotId = "meridian_depot", InstituteId = "helix_institute";

        public static bool KitInstalled => AssetDatabase.IsValidFolder(Kit);

        public static string PrefabPath(string id) => $"{OutFolder}/Station_{id}.prefab";

        [MenuItem("PulseFactor/Generate Kit Stations")]
        public static void Generate()
        {
            if (!KitInstalled)
            {
                Debug.LogWarning("[PulseFactor] Kit 3D Scifi Kit Vol 3 nao esta no projeto; estacoes do kit nao geradas.");
                return;
            }
            Directory.CreateDirectory(OutFolder);
            AssetDatabase.Refresh();
            Save(RingId, BuildRing());
            Save(DepotId, BuildDepot());
            Save(InstituteId, BuildInstitute());
            AssetDatabase.SaveAssets();
            Debug.Log($"[PulseFactor] 3 estacoes do kit geradas em {OutFolder}.");
        }

        static void Save(string id, GameObject root)
        {
            CollisionShell.Build(root, 6f, 60, immediate: true, clear: PrefabStationBuilder.PadColumns(root)); // colisao so por fora
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(id));
            Object.DestroyImmediate(root);
        }

        // ---------- Pecas ----------

        static readonly Dictionary<string, GameObject> pieces = new();

        // Peca do kit pelo nome do prefab (em qualquer subpasta).
        internal static GameObject Piece(string name)
        {
            if (pieces.TryGetValue(name, out var p) && p) return p;
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { Kit }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != name) continue;
                p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                break;
            }
            if (!p) Debug.LogWarning("[PulseFactor] Peca do kit nao encontrada: " + name);
            pieces[name] = p;
            return p;
        }

        internal static Transform Add(Transform parent, string piece, Vector3 pos, Vector3 euler = default, float scale = 1f)
        {
            var prefab = Piece(piece);
            if (!prefab) return null;
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(euler);
            t.localScale = Vector3.one * scale;
            return t;
        }

        internal const string Tile = "P_Floor_05_B";   // piso de 6 m com o canto no pivo e o topo em y = 0
        internal const float TileSize = 6f;
        internal const string Cage = "P_Container_01"; // gaiola de 4 x 3,5 x 6 m (comprimento em Z), pivo no centro da base
        internal const float CageLength = 6f, CageHeight = 3.5f;

        // Conves quadrado de pisos, com o centro do topo em "center". name = Landing_Area_* vira plataforma de pouso.
        internal static Transform Deck(Transform parent, string name, Vector3 center, int tiles, float tileScale, float yaw = 0f)
        {
            var deck = new GameObject(name).transform;
            deck.SetParent(parent, false);
            deck.localPosition = center;
            deck.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float step = TileSize * tileScale, half = tiles * step * 0.5f;
            for (int i = 0; i < tiles; i++)
            for (int j = 0; j < tiles; j++)
            {
                var top = Add(deck, Tile, new Vector3(i * step - half, 0f, j * step - half), default, tileScale);
                // O piso so tem a face de cima: por baixo ficava transparente (playtest 2026-11-25). Uma copia
                // virada para baixo, colada embaixo, fecha a vista.
                var under = Add(deck, Tile, new Vector3(i * step - half, 0f, j * step - half), new Vector3(180f, 0f, 0f), tileScale);
                if (top && under) StackBelow(under, top);
            }
            return deck;
        }

        // Encosta "under" logo abaixo de "top" (mesmo centro em XZ), pelos limites dos renderers.
        static void StackBelow(Transform under, Transform top)
        {
            if (!TryBounds(top, out var a) || !TryBounds(under, out var b)) return;
            var shift = new Vector3(a.center.x - b.center.x, a.min.y - b.max.y, a.center.z - b.center.z);
            under.position += shift;
        }

        static bool TryBounds(Transform t, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return any;
        }

        internal const int PadTilesP = 4, PadTilesMG = 7;
        internal const float PadTileScale = 2f; // P = 48 m, M/G = 84 m

        internal static Transform PadP(Transform parent, Vector3 center, float yaw = 0f) => Deck(parent, "Landing_Area_P", center, PadTilesP, PadTileScale, yaw);
        internal static Transform PadMG(Transform parent, Vector3 center, float yaw = 0f) => Deck(parent, "Landing_Area_M_G", center, PadTilesMG, PadTileScale, yaw);

        // Trelica de gaiolas entre dois pontos (eixo pelo meio da gaiola).
        internal static void Truss(Transform parent, Vector3 from, Vector3 to, float scale)
        {
            var delta = to - from;
            float length = delta.magnitude;
            if (length < 0.01f) return;
            var holder = new GameObject("Truss").transform;
            holder.SetParent(parent, false);
            holder.localPosition = from;
            holder.localRotation = Quaternion.LookRotation(delta / length, Vector3.up);
            float step = CageLength * scale;
            int count = Mathf.Max(1, Mathf.CeilToInt(length / step));
            float spacing = length / count;
            for (int i = 0; i < count; i++)
            {
                var cage = Add(holder, Cage, new Vector3(0f, -CageHeight * scale * 0.5f, (i + 0.5f) * spacing), default, scale);
                if (cage) cage.localScale = new Vector3(scale, scale, scale * spacing / step); // sem vao entre as gaiolas
            }
        }

        // Fundo arredondado sob uma plataforma (meia esfera virada para baixo).
        internal static void Keel(Transform parent, Vector3 top, float radius) => Add(parent, "P_Hemisphere_01", top, default, radius);

        internal static Vector3 Polar(float radius, float angleDeg, float y = 0f)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
        }

        // ---------- Estacoes ----------

        // Anel Ptolemy: o anel do kit (1,3 km), um nucleo no centro e quatro raios de trelica nas diagonais.
        // Em cada raio, uma plataforma M/G e duas P: 4 M/G + 8 P.
        static GameObject BuildRing()
        {
            var root = new GameObject("Station_" + RingId).transform;
            Add(root, "P_Station UNC Ptolemy", Vector3.zero);
            Add(root, "P_Space_Base_01", Vector3.zero);
            for (int k = 0; k < 4; k++)
            {
                float angle = 45f + 90f * k;
                var dir = Polar(1f, angle);
                var side = new Vector3(-dir.z, 0f, dir.x);
                Truss(root, dir * 60f, dir * 400f, 4f);

                float yaw = -angle; // conves alinhado com o raio
                var big = dir * 235f + side * 78f + Vector3.up * 12f;
                PadMG(root, big, yaw);
                Truss(root, dir * 235f, big - Vector3.up * 5f, 2f);
                foreach (float r in new[] { 135f, 330f })
                {
                    var small = dir * r - side * 52f + Vector3.up * 12f;
                    PadP(root, small, yaw);
                    Truss(root, dir * r, small - Vector3.up * 5f, 2f);
                }
            }
            return root.gameObject;
        }

        // Entreposto Meridiano: base murada sobre uma plataforma com fundo arredondado, torre, radar, tanques e
        // paineis solares. Plataformas em conveses dos quatro lados: 4 P (leste/oeste) + 2 M/G (norte/sul).
        static GameObject BuildDepot()
        {
            var root = new GameObject("Station_" + DepotId).transform;
            Deck(root, "Platform", Vector3.zero, 6, 4f);            // 144 m
            Keel(root, new Vector3(0f, -1.9f, 0f), 78f);
            Add(root, "P_Big_Base_Military_01", new Vector3(40f, 0.3f, 40f)); // o pivo fica num canto da base

            Add(root, "P_Electric_Tower_01", new Vector3(58f, 0f, 58f));
            Add(root, "P_Big_Radar_01", new Vector3(-58f, 0f, 58f));
            Add(root, "P_Antena_03", new Vector3(58f, 0f, -58f), default, 1.4f);
            foreach (var p in new[] { new Vector3(-62f, 0f, -62f), new Vector3(-62f, 0f, -48f), new Vector3(-48f, 0f, -62f) })
                Add(root, "P_Big_Oxygen_Tank_01", p);

            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sz in new[] { -1f, 1f })
                {
                    PadP(root, new Vector3(sx * 108f, 0f, sz * 36f));
                    // Paineis solares em bracos saindo dos cantos.
                    var corner = new Vector3(sx * 72f, -4f, sz * 72f);
                    var tip = new Vector3(sx * 118f, -4f, sz * 118f);
                    Truss(root, corner, tip, 1.5f);
                    for (int i = 0; i < 3; i++)
                        Add(root, "P_Solar_Panel_01", Vector3.Lerp(corner, tip, 0.35f + 0.3f * i) + Vector3.up * 2f, new Vector3(0f, sx * sz > 0 ? -45f : 45f, 0f), 5f);
                }
                Truss(root, new Vector3(sx * 72f, -5f, 0f), new Vector3(sx * 86f, -5f, 0f), 2f);
            }
            foreach (float sz in new[] { -1f, 1f })
            {
                PadMG(root, new Vector3(0f, 0f, sz * 128f));
                Truss(root, new Vector3(0f, -5f, sz * 72f), new Vector3(0f, -5f, sz * 88f), 2f);
            }
            return root.gameObject;
        }

        // Instituto Helix: bloco central com um biodomo grande no teto e um anel de luz, quatro biodomos menores
        // em discos nas diagonais, radar e antenas. Plataformas: 2 P (leste/oeste) + 2 M/G (norte/sul).
        static GameObject BuildInstitute()
        {
            var root = new GameObject("Station_" + InstituteId).transform;
            const float core = 3f;                                  // P_Room_Big_01 (33 m) x 3 = 100 m
            Add(root, "P_Room_Big_01", Vector3.zero, default, core);
            float roof = 10.5f * core;
            Add(root, "P_Biodome_01", new Vector3(0f, roof, 0f), default, 2.6f);
            Add(root, "P_Light_Ring_01", new Vector3(0f, roof + 6f, 0f), default, 17f);
            Keel(root, new Vector3(0f, -core, 0f), 52f);

            for (int k = 0; k < 4; k++)
            {
                var p = Polar(128f, 45f + 90f * k, 4f);
                Add(root, "P_Circular_Dome_01", p - Vector3.up * 10f, default, 12f); // disco de 48 m
                Add(root, "P_Biodome_02", p + Vector3.up * 2f, default, 1.5f);
                Keel(root, p - Vector3.up * 10f, 22f);
                Truss(root, Polar(62f, 45f + 90f * k, 2f), Polar(108f, 45f + 90f * k, 2f), 2f);
            }
            Add(root, "P_Big_Radar_01", new Vector3(34f, roof, 34f), default, 0.8f);
            Add(root, "P_Antena_03", new Vector3(-40f, roof, 40f));
            Add(root, "P_Antena_03", new Vector3(40f, roof, -40f), new Vector3(0f, 180f, 0f));

            foreach (float sx in new[] { -1f, 1f })
            {
                PadP(root, new Vector3(sx * 92f, 6f, 0f));
                Truss(root, new Vector3(sx * 50f, 1f, 0f), new Vector3(sx * 70f, 1f, 0f), 2f);
            }
            foreach (float sz in new[] { -1f, 1f })
            {
                PadMG(root, new Vector3(0f, 6f, sz * 110f));
                Truss(root, new Vector3(0f, 1f, sz * 50f), new Vector3(0f, 1f, sz * 70f), 2f);
            }
            return root.gameObject;
        }

        // ---------- Ferramentas de previa ----------

        internal static Bounds BoundsOf(Transform t)
        {
            var renderers = t.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        static string SnapshotFolder => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "Snapshots");

        internal static (Camera cam, RenderTexture rt, GameObject light) Studio(int w, int h)
        {
            var lightGo = new GameObject("PreviewLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.7f;
            lightGo.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
            var cam = new GameObject("PreviewCamera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.1f, 0.13f);
            cam.fieldOfView = 35f;
            cam.farClipPlane = 50000f;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            RenderSettings.ambientLight = new Color(0.4f, 0.42f, 0.45f);
            return (cam, rt, lightGo);
        }

        internal static Texture2D Render(Camera cam, RenderTexture rt, Bounds b, float yaw, float pitch, float zoom = 1f)
        {
            float dist = Mathf.Max(b.extents.magnitude, 0.5f) * 3.1f / zoom;
            var dir = Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;
            cam.transform.position = b.center + dir * dist;
            cam.transform.LookAt(b.center);
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        // Folha com varias fotos lado a lado (cols por linha).
        internal static void SaveSheet(List<Texture2D> shots, int cols, string file)
        {
            if (shots.Count == 0) return;
            int w = shots[0].width, h = shots[0].height;
            int rows = (shots.Count + cols - 1) / cols;
            var sheet = new Texture2D(w * cols, h * rows, TextureFormat.RGB24, false);
            sheet.SetPixels(Enumerable.Repeat(Color.black, sheet.width * sheet.height).ToArray());
            for (int i = 0; i < shots.Count; i++)
                sheet.SetPixels((i % cols) * w, (rows - 1 - i / cols) * h, w, h, shots[i].GetPixels());
            sheet.Apply();
            Directory.CreateDirectory(SnapshotFolder);
            File.WriteAllBytes(Path.Combine(SnapshotFolder, file), sheet.EncodeToPNG());
            foreach (var s in shots) Object.DestroyImmediate(s);
            Object.DestroyImmediate(sheet);
        }

        internal static void CloseStudio(Camera cam, RenderTexture rt, GameObject light)
        {
            cam.targetTexture = null;
            Object.DestroyImmediate(cam.gameObject);
            Object.DestroyImmediate(light);
            rt.Release();
        }

        // Mede e fotografa pecas do kit (nomes separados por virgula na variavel de ambiente PULSE_SURVEY).
        public static void Survey()
        {
            var names = (System.Environment.GetEnvironmentVariable("PULSE_SURVEY") ?? "").Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
            var (cam, rt, light) = Studio(400, 300);
            var shots = new List<Texture2D>();
            foreach (var name in names)
            {
                var prefab = Piece(name);
                if (!prefab) continue;
                var go = Object.Instantiate(prefab);
                go.transform.position = Vector3.zero;
                var b = BoundsOf(go.transform);
                Debug.Log($"[KitSurvey] {name}: size {b.size.ToString("F1")} min {b.min.ToString("F1")} max {b.max.ToString("F1")} renderers {go.GetComponentsInChildren<MeshRenderer>(true).Length}");
                shots.Add(Render(cam, rt, b, 30f, 25f));
                Object.DestroyImmediate(go);
            }
            SaveSheet(shots, 6, "kit_survey.png");
            CloseStudio(cam, rt, light);
        }

        // Tres fotos de cada estacao gerada (de cima em diagonal, de lado e de perto) e as medidas no log.
        public static void Preview()
        {
            var (cam, rt, light) = Studio(960, 640);
            var shots = new List<Texture2D>();
            foreach (var id in new[] { RingId, DepotId, InstituteId })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(id));
                if (!prefab) continue;
                var go = Object.Instantiate(prefab);
                var b = BoundsOf(go.transform);
                var pads = PrefabStationBuilder.PadSizes(go);
                Debug.Log($"[KitPreview] {id}: size {b.size.ToString("F0")}, renderers {go.GetComponentsInChildren<MeshRenderer>(true).Length}, " +
                          $"colliders {go.GetComponentsInChildren<Collider>(true).Length}, pads {string.Join("", pads)}");
                shots.Add(Render(cam, rt, b, 30f, 35f, 1.5f));
                shots.Add(Render(cam, rt, b, 100f, 8f, 1.5f));
                shots.Add(Render(cam, rt, new Bounds(b.center, b.size * 0.4f), -40f, 28f, 1.3f));
                Object.DestroyImmediate(go);
            }
            SaveSheet(shots, 3, "kit_stations.png");
            CloseStudio(cam, rt, light);
        }

        // Gera e fotografa (batch: -executeMethod PulseFactor.EditorTools.KitStationFactory.GenerateAndPreview).
        public static void GenerateAndPreview()
        {
            Generate();
            Preview();
        }
    }
}
