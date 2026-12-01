using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Material das armas com a estetica do jogo (pedido do autor, 2026-11-28): o mesmo casco claro com o detalhe
    // Cassette Futurism das naves (PF_Hull_Ice), mas com placas bem menores, porque as armas tem ~1,6 m.
    // Troca o material do pacote nos prefabs da pasta Hardpoints (o marcador Hardpoint_Indicator fica como esta) e
    // fotografa todas: Logs/Snapshots/weapons_finish.png.
    //   -executeMethod PulseFactor.EditorTools.WeaponFinish.Apply
    public static class WeaponFinish
    {
        const string Folder = "Assets/_Project/Prefabs/Hardpoints";
        const string PackMaterial = "PolygonScifiSpace_Material_01_A";

        [MenuItem("PulseFactor/Weapon Finish (Hardpoints)")]
        public static void Apply()
        {
            // Placas de ~0,45 m (o normal repete a cada 1,8 m), detalhe um pouco mais forte para aparecer de perto.
            var mat = HullDetailFactory.Detailed(ModularShipFactory.IceMaterial(), "PF_Weapon_Ice", 1f / 1.8f, 1.2f);
            if (!mat) { Debug.LogWarning("[WeaponFinish] material do casco nao encontrado."); return; }
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !Path.GetFileName(p).StartsWith(WeaponRules.IndicatorName)).OrderBy(p => p).ToList();
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                int n = 0;
                try
                {
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        bool changed = false;
                        for (int i = 0; i < mats.Length; i++)
                            if (mats[i] && mats[i].name == PackMaterial) { mats[i] = mat; changed = true; }
                        if (changed) { r.sharedMaterials = mats; n++; }
                    }
                    if (n > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                Debug.Log($"[WeaponFinish] {Path.GetFileNameWithoutExtension(path)}: {n} pecas com {mat.name}");
            }
            AssetDatabase.SaveAssets();
            Photos(paths);
        }

        static void Photos(List<string> paths)
        {
            var (cam, rt, light) = KitStationFactory.Studio(480, 360);
            var shots = new List<Texture2D>();
            foreach (var path in paths.Where(p => !Path.GetFileName(p).StartsWith("SM_")))
            {
                var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                var b = KitStationFactory.BoundsOf(go.transform);
                shots.Add(KitStationFactory.Render(cam, rt, b, 140f, 25f, 1.6f));
                Object.DestroyImmediate(go);
            }
            KitStationFactory.SaveSheet(shots, 4, "weapons_finish.png");
            KitStationFactory.CloseStudio(cam, rt, light);
        }
    }
}
