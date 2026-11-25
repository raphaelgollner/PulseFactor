using System.IO;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Grava a casca de colisao (so por fora) nos prefabs de estacoes e portais: as pecas perdem os colisores e
    // ganham poucas caixas. Feito no editor porque ai a malha e legivel (pelos triangulos, buracos ficam abertos).
    //   -executeMethod PulseFactor.EditorTools.CollisionShellBaker.BakeAll
    public static class CollisionShellBaker
    {
        static readonly string[] Folders = { "Assets/_Project/Prefabs/Stations", "Assets/_Project/Prefabs/JumpGate" };

        [MenuItem("PulseFactor/Bake Collision Shells")]
        public static void BakeAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", Folders))
                Bake(AssetDatabase.GUIDToAssetPath(guid));
            AssetDatabase.SaveAssets();
        }

        public static void Bake(string path)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            int before = root.GetComponentsInChildren<Collider>(true).Length;
            int boxes = CollisionShell.Build(root, 6f, 60, immediate: true, clear: PrefabStationBuilder.PadColumns(root));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[CollisionShell] {Path.GetFileNameWithoutExtension(path)}: {before} colisores -> {boxes} caixas");
        }
    }
}
