using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Cabine padrao (pedido do autor, 2026-11-29): a cabine que o autor ajustou no guia da Heavy Duty Daddy (formato do
    // painel para as 3 telas, telas de cenario e luzes) vira a cabine de todas as naves, por enquanto.
    //   1. As malhas do ProBuilder do guia viram assets (o jogo monta as telas pela malha; o ProBuilder so remonta no editor).
    //   2. Sem as marcas do guia (AREA_*, EYE_MARKER): Prefabs/Cockpit/Standard/Cockpit_Standard.prefab.
    //   3. Em cada nave (Prefabs/Ships/Built e a Pioneer), as pecas da cabine antigas saem e as do padrao entram,
    //      encaixadas pela peca SM_Veh_POV_Cockpit_01 de cada nave (mesma posicao relativa que no guia).
    //   -executeMethod PulseFactor.EditorTools.CockpitStandard.ApplyAll
    public static class CockpitStandard
    {
        const string Guide = "Assets/_Project/Prefabs/Cockpit/Guides/CockpitGuide_Magna_Heavy_Duty_Daddy.prefab";
        const string Folder = "Assets/_Project/Prefabs/Cockpit/Standard";
        public const string PrefabPath = Folder + "/Cockpit_Standard.prefab";
        const string Anchor = "SM_Veh_POV_Cockpit_01";
        static readonly string[] Pieces = { "SM_Veh_POV", "Painel_", "Terminal_", "CabinLight", "Cockpit_Tech", "EyePoint" };

        [MenuItem("PulseFactor/Cockpit: aplicar o guia em todas as naves")]
        public static void ApplyAll()
        {
            if (!BuildStandard()) return;
            var standard = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            // Magna_Type_C: o autor ainda esta montando (2026-11-30).
            var ships = Directory.GetFiles("Assets/_Project/Prefabs/Ships/Built", "*.prefab").Select(p => p.Replace('\\', '/'))
                .Where(p => !p.EndsWith("Magna_Type_C.prefab")).ToList();
            ships.Add("Assets/_Project/Prefabs/Ships/Pioneer.prefab");
            foreach (var path in ships) ApplyTo(path, standard);
            AssetDatabase.SaveAssets();
        }

        // Guia -> prefab padrao (malhas assadas, sem as marcas).
        static bool BuildStandard()
        {
            var root = PrefabUtility.LoadPrefabContents(Guide);
            if (!root) { Debug.LogError("[CockpitStandard] guia nao encontrado: " + Guide); return false; }
            Directory.CreateDirectory(Folder + "/Meshes");
            foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t && (t.name.StartsWith("AREA_") || t.name == "EYE_MARKER")).ToList())
                if (t) Object.DestroyImmediate(t.gameObject);

            var pbType = System.Type.GetType("UnityEngine.ProBuilder.ProBuilderMesh, Unity.ProBuilder");
            int baked = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var pb = pbType != null ? mf.GetComponent(pbType) : null;
                if (pb)
                {
                    Call(pb, "ToMesh");
                    Call(pb, "Refresh");
                }
                var mesh = mf.sharedMesh;
                if (!mesh) { Debug.LogWarning("[CockpitStandard] sem malha: " + PathOf(mf.transform, root.transform)); continue; }
                if (pb || !AssetDatabase.Contains(mesh))
                {
                    var copy = Object.Instantiate(mesh);
                    string name = PathOf(mf.transform, root.transform).Replace('/', '_');
                    string meshPath = $"{Folder}/Meshes/{name}.asset";
                    AssetDatabase.DeleteAsset(meshPath);
                    AssetDatabase.CreateAsset(copy, meshPath);
                    mf.sharedMesh = copy;
                    if (mf.TryGetComponent<MeshCollider>(out var mc)) mc.sharedMesh = copy;
                    baked++;
                }
                if (pb) Object.DestroyImmediate(pb, true);
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[CockpitStandard] padrao salvo ({baked} malhas assadas) -> {PrefabPath}");
            return true;
        }

        static void Call(Component c, string method)
        {
            var m = c.GetType().GetMethods().FirstOrDefault(x => x.Name == method && x.GetParameters().All(p => p.HasDefaultValue));
            m?.Invoke(c, m.GetParameters().Select(p => p.DefaultValue).ToArray());
        }

        static string PathOf(Transform t, Transform root)
        {
            var names = new List<string>();
            for (var p = t; p && p != root; p = p.parent) names.Insert(0, p.name);
            return string.Join("/", names);
        }

        // Onde fica a cabine POV em relacao ao modulo de cabine externo, aprendido nas naves que tem os dois.
        static Dictionary<string, (Matrix4x4 rel, Vector3 u)> relations;

        static string PartKey(string name) => name.Split(' ')[0];

        static Bounds PartBounds(Transform part)
        {
            var rs = part.GetComponentsInChildren<MeshRenderer>(true);
            var b = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            foreach (var r in rs)
            {
                var lb = r.localBounds;
                var m = part.worldToLocalMatrix * r.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (first) { b = new Bounds(c, Vector3.zero); first = false; } else b.Encapsulate(c);
                }
            }
            return b;
        }

        static void Learn()
        {
            relations = new Dictionary<string, (Matrix4x4, Vector3)>();
            foreach (var path in Directory.GetFiles("Assets/_Project/Prefabs/Ships/Built", "*.prefab"))
            {
                var root = PrefabUtility.LoadPrefabContents(path.Replace("\\", "/"));
                var all = root.GetComponentsInChildren<Transform>(true);
                var anchor = all.FirstOrDefault(t => t.name == Anchor);
                var part = all.FirstOrDefault(t => t.name.StartsWith("SM_Veh_Part_Cockpit"));
                if (anchor && part && !relations.ContainsKey(PartKey(part.name)))
                {
                    var lb = PartBounds(part);
                    var local = part.InverseTransformPoint(anchor.position);
                    var u = new Vector3((local.x - lb.min.x) / Mathf.Max(1e-4f, lb.size.x), (local.y - lb.min.y) / Mathf.Max(1e-4f, lb.size.y),
                        (local.z - lb.min.z) / Mathf.Max(1e-4f, lb.size.z));
                    relations[PartKey(part.name)] = (part.worldToLocalMatrix * anchor.localToWorldMatrix, u);
                    Debug.Log($"[CockpitStandard] relacao {PartKey(part.name)} aprendida em {Path.GetFileNameWithoutExtension(path)} (u {u:F2})");
                }
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static Matrix4x4? AnchorFor(Transform part)
        {
            if (relations == null) Learn();
            if (relations.TryGetValue(PartKey(part.name), out var known)) return part.localToWorldMatrix * known.rel;
            if (relations.Count == 0) return null;
            // Modulo novo: a mesma posicao proporcional dentro do modulo (media das conhecidas), a rotacao e a escala
            // relativas de uma conhecida.
            var any = relations.Values.First();
            var u = relations.Values.Aggregate(Vector3.zero, (s, v) => s + v.u) / relations.Count;
            var lb = PartBounds(part);
            var pos = part.TransformPoint(lb.min + Vector3.Scale(u, lb.size));
            var m = part.localToWorldMatrix * any.rel;
            Debug.Log($"[CockpitStandard] {PartKey(part.name)} sem referencia: posicao proporcional (u {u:F2})");
            return Matrix4x4.TRS(pos, m.rotation, Vector3.one * m.lossyScale.x);
        }

        // Uma nave so (nave nova: aplica a cabine padrao que ja existe).
        public static void ApplyOne(string path) => ApplyTo(path, AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));

        static void ApplyTo(string path, GameObject standard)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            var all = root.GetComponentsInChildren<Transform>(true);
            var anchor = all.FirstOrDefault(t => t.name == Anchor);
            var guideAnchor = standard.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == Anchor);
            Matrix4x4 anchorPose;
            Transform parent;
            if (anchor) { anchorPose = anchor.localToWorldMatrix; parent = anchor.parent; }
            else
            {
                // Nave sem cabine POV (2026-11-30: Heavy Duty Daddy refeita, Killmonger, Venon): a cabine entra no modulo
                // de cabine externo, na posicao que ela tem nas naves com o mesmo modulo (ou proporcional, se for novo).
                var part = all.FirstOrDefault(t => t.name.StartsWith("SM_Veh_Part_Cockpit"));
                var pose = part ? AnchorFor(part) : null;
                if (!pose.HasValue || !guideAnchor) { Debug.LogWarning($"[CockpitStandard] {path}: sem {Anchor} nem modulo de cabine, ficou como estava"); PrefabUtility.UnloadPrefabContents(root); return; }
                anchorPose = pose.Value;
                parent = part.parent;
            }
            // Guia (espaco da raiz do padrao) -> nave: a peca de referencia do guia cai em cima da da nave.
            var toShip = anchorPose * guideAnchor.localToWorldMatrix.inverse;
            float scale = anchorPose.lossyScale.x / Mathf.Max(1e-5f, guideAnchor.lossyScale.x);

            // Tira as pecas antigas (as mais altas na hierarquia; os filhos vao junto).
            var old = all.Where(t => t && t != root.transform && Pieces.Any(p => t.name.StartsWith(p)))
                .Where(t => !t.GetComponentsInParent<Transform>(true).Skip(1).Any(p => p != root.transform && Pieces.Any(k => p.name.StartsWith(k))))
                .ToList();
            foreach (var t in old) if (t) Object.DestroyImmediate(t.gameObject);

            int n = 0;
            foreach (Transform piece in standard.transform)
            {
                var copy = Object.Instantiate(piece.gameObject, parent).transform;
                copy.name = piece.name;
                var m = toShip * piece.localToWorldMatrix;
                copy.SetPositionAndRotation(m.GetColumn(3), m.rotation);
                copy.localScale = piece.localScale * scale * (parent ? 1f / parent.lossyScale.x : 1f);
                n++;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[CockpitStandard] {Path.GetFileNameWithoutExtension(path)}: {old.Count} pecas antigas trocadas por {n} do padrao");
        }
    }
}
