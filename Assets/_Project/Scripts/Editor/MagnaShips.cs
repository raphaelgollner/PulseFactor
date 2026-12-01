using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Pintura de fabrica das cargueiras da Magna Hauling (Cargox T1 = P, Cargox T2 = M; feitas pelo autor no Ship
    // Builder, 2026-11-27): casco laranja, asas, paineis e pecas pequenas amarelas. Troca o material gelo do casco
    // (PF_Hull_Ice) por duas copias com a cor no _BaseColor; a pintura do estaleiro substitui essa cor por cima.
    // Roda dentro de PrimitiveBlockFactory.Generate (pode rodar de novo depois de salvar a nave no builder).
    public static class MagnaShips
    {
        // A T2 nova tem a pintura do autor (branca e cinza): fica fora da pintura automatica (2026-11-30).
        public static readonly string[] Prefabs = { "Magna_Cargox_T1", "Magna_Cargox_Mule" };
        public static readonly Color Orange = new(0.93f, 0.45f, 0.1f), Yellow = new(0.98f, 0.78f, 0.16f);
        static readonly string[] YellowParts = { "Wing", "Greeble", "Misc_01", "Misc_021", "Antenna", "Detail", "LandingGear" };

        [MenuItem("PulseFactor/Paint Magna Cargo Ships")]
        public static void Livery()
        {
            var ice = AssetDatabase.LoadAssetAtPath<Material>($"{HullDetailFactory.MatFolder}/PF_Hull_Ice.mat");
            if (!ice) { Debug.LogWarning("[MagnaShips] PF_Hull_Ice nao encontrado: pintura nao aplicada."); return; }
            var orange = Copy(ice, "PF_Hull_Magna_Orange", Orange);
            var yellow = Copy(ice, "PF_Hull_Magna_Yellow", Yellow);
            // Motores (cascos brancos grandes na T2) em amarelo; o bocal quente continua.
            var engine = AssetDatabase.LoadAssetAtPath<Material>($"{HullDetailFactory.MatFolder}/PF_Hull_Engine.mat");
            var engineYellow = engine ? Copy(engine, "PF_Hull_Magna_Engine", Color.Lerp(Yellow, Color.white, 0.15f)) : null;
            foreach (var name in Prefabs)
            {
                string path = $"{ShipBuild.OutFolder}/{name}.prefab";
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                int n = 0;
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var part = PartName(r.transform);
                    var paint = YellowParts.Any(w => part.Contains(w)) ? yellow : orange;
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] == ice || mats[i] == orange || mats[i] == yellow) { mats[i] = paint; changed = true; }
                        else if (engineYellow && mats[i] == engine) { mats[i] = engineYellow; changed = true; }
                    if (changed) { r.sharedMaterials = mats; n++; }
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                Debug.Log($"[MagnaShips] {name}: {n} pecas pintadas");
            }
        }

        // Nome da peca do pacote (o renderer pode estar num filho).
        static string PartName(Transform t)
        {
            for (var p = t; p; p = p.parent)
                if (p.name.StartsWith("SM_")) return p.name;
            return t.name;
        }

        static Material Copy(Material src, string name, Color color)
        {
            string path = $"{HullDetailFactory.MatFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(src) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.CopyPropertiesFromMaterial(src); // traz o shader junto
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssetIfDirty(m);
            return m;
        }
    }
}
