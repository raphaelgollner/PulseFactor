using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static PulseFactor.EditorTools.KitStationFactory;
using UnityEngine.Rendering;

namespace PulseFactor.EditorTools
{
    // Temas de corporacao (pintura e cenario) e a gravacao das estacoes (casca de colisao, malhas juntadas), usados
    // pelo Station Builder e pelas estacoes do Sci-Fi Worlds. As estacoes geradas com o kit no pre-alpha sairam em
    // 2026-12-01.
    public static class CorpStationFactory
    {
        public const string OutFolder = "Assets/_Project/Prefabs/Stations/Corp";
        const string MeshFolder = OutFolder + "/Meshes";
        const string PaintFolder = "Assets/_Project/Materials/CorpPaint";

        public static string PrefabPath(string id) => $"{OutFolder}/Station_{id}.prefab";

        // ---------- Temas ----------

        public class Theme
        {
            public string id;
            public Color main, accent, light;
            public float smoothness;
            public Color beacon;
            public bool beaconBlink;
        }

        static readonly Theme Magna = new() { id = "magna", main = new Color(0.78f, 0.43f, 0.17f), accent = new Color(0.8f, 0.6f, 0.18f), light = new Color(1f, 0.78f, 0.3f), smoothness = 0.12f, beacon = new Color(1f, 0.15f, 0.08f) };
        static readonly Theme Nova = new() { id = "nova", main = new Color(0.94f, 0.97f, 1f), accent = new Color(0.55f, 0.85f, 0.92f), light = new Color(0.45f, 0.9f, 1f), smoothness = 0.55f, beacon = new Color(0.3f, 0.9f, 1f), beaconBlink = true };
        static readonly Theme Atlas = new() { id = "atlas", main = new Color(0.6f, 0.43f, 0.31f), accent = new Color(0.52f, 0.48f, 0.43f), light = new Color(1f, 0.96f, 0.88f), smoothness = 0.15f, beacon = new Color(1f, 0.55f, 0.1f) };
        static readonly Theme Federation = new() { id = "federation", main = new Color(0.38f, 0.46f, 0.64f), accent = new Color(0.72f, 0.76f, 0.84f), light = new Color(0.9f, 0.94f, 1f), smoothness = 0.35f, beacon = new Color(1f, 0.12f, 0.1f), beaconBlink = true };

        // Os quatro temas de corporacao.
        // Carcaca pirata (Refugio de Kessel, 2026-11-28): ferrugem e chapa encardida, luz fraca e giroflex vermelho.
        static readonly Theme Pirates = new() { id = "pirates", main = new Color(0.42f, 0.27f, 0.19f), accent = new Color(0.3f, 0.28f, 0.26f), light = new Color(1f, 0.55f, 0.25f), smoothness = 0.05f, beacon = new Color(1f, 0.1f, 0.05f), beaconBlink = true };
        internal static readonly Theme[] Themes = { Magna, Nova, Atlas, Federation, Pirates };


        // Pinta, tira as luzes do kit, faz a casca de colisao, junta as malhas e grava.
        internal static void SaveTo(GameObject root, string id, Theme theme, bool paint, string path, float shellCell = 6f, int shellCells = 60)
        {
            Directory.CreateDirectory(MeshFolder);
            root.name = "Station_" + id;
            if (paint && theme != null) Paint(root.transform, theme);
            // As pecas do kit trazem centenas de luzes; ficam so os holofotes e giroflex (desempenho).
            foreach (var l in root.GetComponentsInChildren<Light>(true))
                if (!l.GetComponentInParent<BeaconSpin>() && l.name != "FloodLight" && l.name != "PadLight" && l.name != "AdLight" && l.name != "LampLight") Object.DestroyImmediate(l);
            // Telas de anuncio e o cerco de asteroides ficam fora da casca e da malha combinada (2026-11-27): pernas
            // finas e rochas soltas viravam milhares de caixas. Cada tela leva uma caixa; cada rocha, o colisor dela.
            // A rocha grande das estacoes POLYGON (Apollo, Kessel) tambem: o colisor de malha dela e mais preciso e
            // a superficie irregular em cubos de 4 m passava de mil caixas.
            var rocks = root.transform.Cast<Transform>().Where(t => t.name.StartsWith("SM_Env_Asteroid")).ToList();
            if (rocks.Count > 0)
            {
                var holder = new GameObject("AsteroidShell").transform;
                holder.SetParent(root.transform, false);
                foreach (var r in rocks) r.SetParent(holder, true);
                foreach (var r in rocks)
                    foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true))
                        if (!mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            var loose = root.transform.Cast<Transform>().Where(t => t.name == "AdBoards" || t.name == "AsteroidShell" || t.name == "RedFog").ToList();
            foreach (var t in loose) t.SetParent(null, true);
            CollisionShell.Build(root, shellCell, shellCells, immediate: true, clear: PrefabStationBuilder.PadColumns(root));
            Combine(root, id);
            foreach (var t in loose) t.SetParent(root.transform, true);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // ---------- Pintura ----------

        static readonly Dictionary<(Material, string, bool), Material> painted = new();

        // Multiplica a cor das pecas pela do tema (accent = cor secundaria: conteineres, guindastes).
        public static void Paint(Transform t, Theme theme, bool accent = false)
        {
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponentInParent<BeaconSpin>()) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Tinted(mats[i], theme, accent);
                r.sharedMaterials = mats;
            }
        }

        static Material Tinted(Material m, Theme theme, bool accent)
        {
            if (!m || IsSpecial(m) || m.name.StartsWith("CP_")) return m;
            if (painted.TryGetValue((m, theme.id, accent), out var done) && done) return done;
            string folder = $"{PaintFolder}/{theme.id}";
            Directory.CreateDirectory(folder);
            string path = $"{folder}/CP_{Safe(m.name)}{(accent ? "_b" : "")}.mat";
            var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!copy)
            {
                copy = new Material(m) { name = "CP_" + m.name };
                AssetDatabase.CreateAsset(copy, path);
            }
            copy.CopyPropertiesFromMaterial(m);
            var tint = accent ? theme.accent : theme.main;
            // Pecas do Sci-Fi Worlds ja tem listras coloridas: tinta mais leve, para combinar sem escurecer tudo.
            if (m.name.Contains("Worlds")) tint = Color.Lerp(Color.white, tint, 0.55f);
            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
            if (copy.HasProperty("_Color")) copy.SetColor("_Color", m.GetColor("_Color") * tint);
            if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", Mathf.Min(copy.GetFloat("_Smoothness"), theme.smoothness));
            EditorUtility.SetDirty(copy);
            painted[(m, theme.id, accent)] = copy;
            return copy;
        }

        // Vidro, telas, luzes e sprites mantem a cor original.
        static bool IsSpecial(Material m)
        {
            string n = m.name.ToLowerInvariant();
            return n.Contains("glass") || n.Contains("light") || n.Contains("screen") || n.Contains("glow") || n.Contains("emiss")
                   || n.Contains("holo") || n.Contains("sprite") || n.Contains("particle") || m.renderQueue >= 3000;
        }

        static string Safe(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray());

        static Material Emissive(string name, Color c, float intensity)
        {
            string path = $"{PaintFolder}/FX_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- Malhas juntadas ----------

        // Junta as malhas por material (menos pisos de pouso, giroflex e pecas que giram) em poucas malhas.
        static void Combine(GameObject root, string id)
        {
            // Cada plataforma de pouso vira uma malha so, dentro dela (o jogo mede o piso pelos renderers dela).
            int pads = 0;
            foreach (var pad in root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Landing_Area")).ToList())
                CombineInto(pad, pad.GetComponentsInChildren<MeshRenderer>(true).ToList(), $"{id}_pad{pads++}");
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var inv = root.transform.worldToLocalMatrix;
            var drop = new List<MeshRenderer>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (Keep(r.transform, root.transform) || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
                var mesh = f.sharedMesh;
                var mats = r.sharedMaterials;
                for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                {
                    if (!mats[s]) continue;
                    if (!groups.TryGetValue(mats[s], out var list)) groups[mats[s]] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = inv * r.transform.localToWorldMatrix });
                }
                drop.Add(r);
            }
            foreach (var r in drop)
            {
                var f = r.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                if (f) Object.DestroyImmediate(f);
            }
            int n = 0;
            var holder = new GameObject("Combined").transform;
            holder.SetParent(root.transform, false);
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = $"{id}_{n}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                string path = $"{MeshFolder}/{id}_{n}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                BuildSizeOptimizer.Compress(mesh); // malha combinada comprimida (tamanho da build)
                var go = new GameObject("Mesh_" + n);
                go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Key;
                n++;
            }
            Prune(root.transform);
        }

        static void CombineInto(Transform target, List<MeshRenderer> renderers, string name)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var inv = target.worldToLocalMatrix;
            foreach (var r in renderers)
            {
                if (!r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
                var mats = r.sharedMaterials;
                for (int s = 0; s < f.sharedMesh.subMeshCount && s < mats.Length; s++)
                {
                    if (!mats[s]) continue;
                    if (!groups.TryGetValue(mats[s], out var list)) groups[mats[s]] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = inv * r.transform.localToWorldMatrix });
                }
            }
            foreach (var r in renderers)
            {
                var f = r.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                if (f) Object.DestroyImmediate(f);
            }
            int n = 0;
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = $"{name}_{n}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                string path = $"{MeshFolder}/{name}_{n}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                BuildSizeOptimizer.Compress(mesh); // malha combinada comprimida (tamanho da build)
                var go = new GameObject("PadMesh_" + n);
                go.transform.SetParent(target, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
                n++;
            }
        }

        static bool Keep(Transform t, Transform root)
        {
            for (var p = t; p && p != root; p = p.parent)
            {
                if (p.name.StartsWith("Landing_Area") || p.name.StartsWith("Landing_Bay") || p.name == "Asteroids" || p.GetComponent<BeaconSpin>() || p.GetComponent<AdScreen>() || p.GetComponent<HangarDoor>()
                    || p.GetComponent<Spin>()) return true; // anuncio giratorio do Worlds (2026-11-28)
                foreach (var mb in p.GetComponents<MonoBehaviour>())
                    if (mb && mb.GetType().Name == "Turn_Move") return true;
            }
            return false;
        }

        // Tira os objetos que ficaram vazios (so Transform e sem filhos).
        static void Prune(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Prune(t.GetChild(i));
            if (t.parent && t.childCount == 0 && t.GetComponents<Component>().Length == 1 && !t.name.StartsWith("Landing_"))
                Object.DestroyImmediate(t.gameObject);
        }

        // ---------- Fotos ----------

        public static void Preview(string[] ids, string file)
        {
            var (cam, rt, light) = Studio(960, 640);
            var shots = new List<Texture2D>();
            foreach (var id in ids)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(id));
                if (!prefab) continue;
                var go = Object.Instantiate(prefab);
                var rocks = go.transform.Find("Asteroids");
                if (rocks) rocks.SetParent(null, true);
                var b = BoundsOf(go.transform);
                if (rocks) rocks.SetParent(go.transform, true);
                Debug.Log($"[CorpPreview] {id}: size {b.size.ToString("F0")}, renderers {go.GetComponentsInChildren<MeshRenderer>(true).Length}, " +
                          $"colliders {go.GetComponentsInChildren<Collider>(true).Length}, lights {go.GetComponentsInChildren<Light>(true).Length}, pads {string.Join("", PrefabStationBuilder.PadSizes(go))}");
                shots.Add(Render(cam, rt, b, 30f, 30f, 2.2f));
                Object.DestroyImmediate(go);
            }
            SaveSheet(shots, 3, file);
            CloseStudio(cam, rt, light);
        }
    }
}
