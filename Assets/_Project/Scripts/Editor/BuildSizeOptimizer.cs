using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Tamanho da build (ALPHA 1, 2026-11-25): a build saiu com 4,7 GB (zip de 1,3 GB, acima do limite de 1 GB do
    // itch.io). Culpa das texturas dos pacotes sem compressao (normais 4K em RGBA32, 85 MB cada) e das malhas
    // combinadas das estacoes sem compressao. Aqui:
    //  - texturas dos pacotes POLYGON: no maximo 2048 e comprimidas;
    //  - texturas do projeto sem compressao passam a comprimidas (tamanho mantido: planetas e luas seguem em 4K);
    //  - modelos dos pacotes e malhas geradas (estacoes): compressao de malha media;
    //  - Player: tira canais de vertice que os shaders nao usam.
    //   -executeMethod PulseFactor.EditorTools.BuildSizeOptimizer.Run
    public static class BuildSizeOptimizer
    {
        static readonly string[] Packs = { "Assets/PolygonSciFiSpace", "Assets/PolygonSciFiWorlds" }; // os pacotes antigos sairam em 2026-12-01
        public const int PackTextureMax = 2048;

        [MenuItem("PulseFactor/Build/Otimizar tamanho da build")]
        public static void Run()
        {
            int tex = 0, models = 0, meshes = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
                {
                    if (AssetImporter.GetAtPath(path) is not TextureImporter ti) continue;
                    bool pack = Packs.Any(p => path.StartsWith(p));
                    bool changed = false;
                    if (pack && ti.maxTextureSize > PackTextureMax) { ti.maxTextureSize = PackTextureMax; changed = true; }
                    if ((pack || path.StartsWith("Assets/_Project")) && ti.textureCompression == TextureImporterCompression.Uncompressed
                        && ti.textureType != TextureImporterType.Sprite && ti.textureType != TextureImporterType.GUI)
                    {
                        ti.textureCompression = TextureImporterCompression.Compressed;
                        changed = true;
                    }
                    // O kit traz um ajuste so para Windows (4K, sem compressao) que passa por cima do geral.
                    if (pack)
                    {
                        var standalone = ti.GetPlatformTextureSettings("Standalone");
                        if (standalone.overridden)
                        {
                            standalone.overridden = false;
                            ti.SetPlatformTextureSettings(standalone);
                            changed = true;
                        }
                    }
                    if (changed) { ti.SaveAndReimport(); tex++; }
                }
                foreach (var path in AssetDatabase.FindAssets("t:Model", Packs).Select(AssetDatabase.GUIDToAssetPath).Distinct())
                {
                    if (AssetImporter.GetAtPath(path) is not ModelImporter mi || mi.meshCompression != ModelImporterMeshCompression.Off) continue;
                    mi.meshCompression = ModelImporterMeshCompression.Medium;
                    mi.SaveAndReimport();
                    models++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }

            foreach (var path in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/_Project/Prefabs" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                if (!path.EndsWith(".asset")) continue;
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!mesh || MeshUtility.GetMeshCompression(mesh) != ModelImporterMeshCompression.Off) continue;
                Compress(mesh);
                meshes++;
            }
            PlayerSettings.stripUnusedMeshComponents = true;
            AssetDatabase.SaveAssets();
            Debug.Log($"[PulseFactor] Build otimizada: {tex} texturas, {models} modelos e {meshes} malhas geradas comprimidas.");
        }

        // Usado tambem pelos geradores de estacao (malhas combinadas novas ja saem comprimidas).
        public static void Compress(Mesh mesh)
        {
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
            EditorUtility.SetDirty(mesh);
        }
    }
}
