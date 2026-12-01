using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PulseFactor.EditorTools
{
    // Uma peca da lista dos construtores: um prefab do pacote POLYGON ou um gerador (plataforma de pouso,
    // giroflex, cabine da Pioneer...).
    public class PaletteItem
    {
        public string id, label, category, kind = "";
        public GameObject prefab;          // null nos geradores
        public GameObject mirrorPrefab;    // par espelhado do pacote (null: espelho por escala -1 em X)
        public GameObject thumbOf;         // prefab usado na miniatura dos geradores
        public Func<Transform, GameObject> create;
        public Quaternion rotation = Quaternion.identity;
        public string note;                // texto da previa dos geradores

        Bounds? size;

        public GameObject Spawn(Transform parent)
        {
            GameObject go;
            if (prefab) go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            else go = create(parent);
            if (!go) return null;
            go.transform.localRotation = rotation;
            return go;
        }

        // Medidas da peca (instancia escondida, uma vez).
        public Bounds Size
        {
            get
            {
                if (size.HasValue) return size.Value;
                var holder = new GameObject("SizeProbe") { hideFlags = HideFlags.HideAndDontSave };
                var go = Spawn(holder.transform);
                var b = go ? BuilderCore.BoundsOf(go.transform) : default;
                Object.DestroyImmediate(holder);
                size = b;
                return b;
            }
        }
    }

    // O que os dois construtores fazem igual: cena de montagem, pecas, espelho e medidas.
    public static class BuilderCore
    {
        public const string DragKey = "PulseFactorBuilderItem";
        // Categoria que mostra todos os prefabs do pacote (pedido do autor, 2026-11-27), inclusive os que nao
        // entram em nenhuma outra (efeitos, personagens, HUD...).
        public const string AllCategory = "All";
        public const string PartsName = "Parts";

        public static readonly Dictionary<string, PaletteItem> Registry = new();

        public static void Register(IEnumerable<PaletteItem> items)
        {
            foreach (var i in items) Registry[i.id] = i;
        }

        public static Bounds BoundsOf(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => r is MeshRenderer or SkinnedMeshRenderer).ToArray();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // ---------- Cena ----------

        // Abre (ou cria) a cena de montagem com a raiz e a pasta de pecas.
        public static GameObject OpenScene(string scenePath, string rootName)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
            if (File.Exists(scenePath)) EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(scenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var light = new GameObject("Sun").AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.4f;
                light.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
                RenderSettings.ambientLight = new Color(0.35f, 0.37f, 0.4f);
                EnsureRoot(rootName);
                EditorSceneManager.SaveScene(scene, scenePath);
            }
            var root = EnsureRoot(rootName);
            Selection.activeGameObject = root;
            SceneView.lastActiveSceneView?.FrameSelected();
            return root;
        }

        public static GameObject FindRoot(string rootName) =>
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == rootName);

        public static GameObject EnsureRoot(string rootName)
        {
            var root = FindRoot(rootName);
            if (!root)
            {
                root = new GameObject(rootName);
                Undo.RegisterCreatedObjectUndo(root, "Criar area de montagem");
            }
            Parts(root);
            return root;
        }

        public static Transform Parts(GameObject root)
        {
            var parts = root.transform.Find(PartsName);
            if (parts) return parts;
            parts = new GameObject(PartsName).transform;
            parts.SetParent(root.transform, false);
            return parts;
        }

        // Poe a peca na montagem, no ponto dado (mundo), marcada com BuilderPart.
        public static GameObject Spawn(PaletteItem item, GameObject root, Vector3 position)
        {
            var go = item.Spawn(Parts(root));
            if (!go) return null;
            go.transform.position = position;
            var part = go.AddComponent<BuilderPart>();
            part.item = item.id;
            part.kind = item.kind;
            AddLamp(go);
            Undo.RegisterCreatedObjectUndo(go, "Adicionar " + item.label);
            return go;
        }

        // Lampadas do pacote ja entram com uma luz de verdade (2026-11-28), de cor e forca ajustaveis no painel do
        // construtor. Nome "LampLight": a estacao mantem ao salvar; a nave tambem.
        public static bool IsLamp(string name) => name.StartsWith("SM_Prop_Light_Panel") || name.StartsWith("SM_Prop_Detail_Lights")
            || name.StartsWith("SM_Prop_Light_Small") || name.StartsWith("SM_Prop_Light_Strip") || name.StartsWith("SM_Prop_Lamp") || name.StartsWith("SM_Prop_Light_") || name.StartsWith("SM_Bld_Light");

        public static Light AddLamp(GameObject go)
        {
            if (!IsLamp(go.name) || go.GetComponentInChildren<Light>(true)) return null;
            var b = BoundsOf(go.transform);
            var lg = new GameObject("LampLight");
            lg.transform.SetParent(go.transform, true);
            lg.transform.position = b.center;
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.86f, 0.66f);
            l.range = Mathf.Clamp(b.size.magnitude * 3f, 4f, 30f);
            l.intensity = 4f;
            l.shadows = LightShadows.None;
            return l;
        }

        // Onde a peca cai: na superficie sob o mouse; sem nada embaixo, no plano horizontal da montagem.
        public static Vector3 DropPoint(Vector2 mouse, Transform root)
        {
            if (HandleUtility.PlaceObject(mouse, out var hit, out _)) return hit;
            var ray = HandleUtility.GUIPointToWorldRay(mouse);
            var plane = new Plane(Vector3.up, root.position);
            if (plane.Raycast(ray, out float d) && d < 5000f) return ray.GetPoint(d);
            return ray.GetPoint(20f);
        }

        // ---------- Espelho (plano X = 0 da montagem) ----------

        public static GameObject Mirror(BuilderPart source, GameObject root)
        {
            if (!source || source.mirrorOf) return null;
            Registry.TryGetValue(source.item ?? "", out var item);
            GameObject prefab = item?.mirrorPrefab ?? (item?.prefab ? item.prefab : PrefabUtility.GetCorrespondingObjectFromSource(source.gameObject));
            bool flip = item?.mirrorPrefab == null;
            GameObject go;
            if (prefab) go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, source.transform.parent);
            else if (item?.create != null) go = item.create(source.transform.parent);
            else go = Object.Instantiate(source.gameObject, source.transform.parent);
            if (!go) return null;
            var old = go.GetComponent<BuilderPart>();
            var part = old ? old : go.AddComponent<BuilderPart>();
            part.item = source.item;
            part.kind = source.kind;
            part.mirrorOf = source;
            part.flipX = flip;
            go.name = source.name + " (espelho)";
            Sync(part);
            Undo.RegisterCreatedObjectUndo(go, "Espelhar " + source.name);
            return go;
        }

        // A copia segue a original: posicao com X invertido, giro refletido e escala (com -1 em X sem par).
        public static bool Sync(BuilderPart copy)
        {
            var src = copy.mirrorOf;
            if (!src) return false;
            var s = src.transform;
            var t = copy.transform;
            var parts = t.parent;
            if (s.parent != parts) return false;
            var p = s.localPosition;
            var q = s.localRotation;
            var pos = new Vector3(-p.x, p.y, p.z);
            var rot = new Quaternion(q.x, -q.y, -q.z, q.w);
            var scale = new Vector3(copy.flipX ? -s.localScale.x : s.localScale.x, s.localScale.y, s.localScale.z);
            if (t.localPosition == pos && t.localRotation == rot && t.localScale == scale) return false;
            t.localPosition = pos;
            t.localRotation = rot;
            t.localScale = scale;
            return true;
        }

        public static void SyncAll()
        {
            foreach (var p in Object.FindObjectsByType<BuilderPart>(FindObjectsSortMode.None))
                if (p.mirrorOf) Sync(p);
        }

        // ---------- Salvar ----------

        // Copia da montagem para gravar: as pecas viram filhas diretas de "Parts" (sem aninhamento) e os
        // componentes de montagem saem. Devolve a copia e o tipo de cada peca.
        public static (GameObject clone, Dictionary<Transform, string> kinds) CloneForSave(GameObject root)
        {
            var clone = Object.Instantiate(root);
            clone.name = root.name;
            var parts = Parts(clone);
            var kinds = new Dictionary<Transform, string>();
            foreach (var p in clone.GetComponentsInChildren<BuilderPart>(true))
            {
                kinds[p.transform] = p.kind ?? "";
                p.transform.SetParent(parts, true);
            }
            foreach (var p in clone.GetComponentsInChildren<BuilderPart>(true)) Object.DestroyImmediate(p);
            return (clone, kinds);
        }

        // Fonte editavel (com as marcas de peca e espelho), para abrir de novo no construtor.
        public static void SaveSource(GameObject root, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }

        public static GameObject OpenSource(string path, string rootName)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset) return null;
            var old = FindRoot(rootName);
            if (old) Undo.DestroyObjectImmediate(old);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            go.name = rootName;
            Undo.RegisterCreatedObjectUndo(go, "Abrir " + Path.GetFileNameWithoutExtension(path));
            Selection.activeGameObject = go;
            return go;
        }

        public static string[] Sources(string folder) => Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.prefab").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToArray()
            : new string[0];

        // Nome valido de arquivo/id.
        public static string Safe(string s, bool lower = false)
        {
            var clean = new string((s ?? "").Trim().Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_').ToArray());
            return lower ? clean.ToLowerInvariant() : clean;
        }
    }
}
