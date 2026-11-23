using System.Collections.Generic;
using UnityEngine;
using static PulseFactor.EditorTools.GeneratedBlockConventions;

namespace PulseFactor.EditorTools
{
    // Aplica as convenções do jogo numa instância do bloco importado do GLB (sem tocar em assets).
    public static class GeneratedBlockProcessor
    {
        // `materials`: nome do material CH_* → material do jogo (ausente = mantém o do glTF).
        public static void Process(GameObject root, IReadOnlyDictionary<string, Material> materials)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            foreach (var t in all)
            {
                if (t.name.StartsWith(ColBoxPrefix)) MakeBox(t);
                else if (t.name.StartsWith(ColConvexPrefix)) MakeConvex(t);
            }

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                string name = mats.Length > 0 && mats[0] ? StripInstance(mats[0].name) : "";
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] && materials != null && materials.TryGetValue(StripInstance(mats[i].name), out var m) && m) mats[i] = m;
                }
                r.sharedMaterials = mats;
                int ch = PaintChannel(name);
                if (ch >= 0)
                {
                    var region = r.GetComponent<PaintableRegion>() ?? r.gameObject.AddComponent<PaintableRegion>();
                    region.channel = ch;
                }
                r.shadowCastingMode = name == ChGlass || name == Decal || name == ChScreen
                    ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }

            var exterior = Find(root.transform, Exterior);
            int layer = LayerMask.NameToLayer(PrimitiveBlockFactory.ExteriorCockpitLayer);
            if (exterior && layer >= 0) SetLayer(exterior.gameObject, layer);
        }

        static void MakeBox(Transform t)
        {
            StripRender(t.gameObject);
            if (!t.GetComponent<BoxCollider>()) t.gameObject.AddComponent<BoxCollider>().size = Vector3.one;
        }

        static void MakeConvex(Transform t)
        {
            var mf = t.GetComponent<MeshFilter>();
            var mesh = mf ? mf.sharedMesh : null;
            StripRender(t.gameObject);
            if (!mesh) return;
            var mc = t.GetComponent<MeshCollider>() ?? t.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = true; // corpo dinâmico: colisor côncavo não é permitido
        }

        static void StripRender(GameObject go)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr) Object.DestroyImmediate(mr);
            var mf = go.GetComponent<MeshFilter>();
            if (mf) Object.DestroyImmediate(mf);
        }

        static string StripInstance(string n) => n.Replace(" (Instance)", "");

        public static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var f = Find(c, name);
                if (f) return f;
            }
            return null;
        }

        static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayer(c.gameObject, layer);
        }
    }
}
