using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PulseFactor.EditorTools
{
    // Configuracao unica do projeto. Pode rodar em batchmode:
    // Unity.exe -batchmode -quit -projectPath ... -executeMethod PulseFactor.EditorTools.ProjectSetup.ConfigureUrp
    public static class ProjectSetup
    {
        const string UrpFolder = "Assets/_Project/Settings/URP";
        const string PipelinePath = UrpFolder + "/PulseFactor_URP.asset";
        const string RendererPath = UrpFolder + "/PulseFactor_Renderer.asset";

        const string IconPath = "Assets/_Project/Art/Icon/PulseFactor_Icon.png";

        // Icone "PF" do jogo (executavel, barra de tarefas e janela).
        [MenuItem("PulseFactor/Setup/Apply Game Icon")]
        public static void ApplyGameIcon()
        {
            AssetDatabase.ImportAsset(IconPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            if (importer)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (!icon) { Debug.LogError("[PulseFactor] Icone nao encontrado: " + IconPath); return; }
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("[PulseFactor] Icone do jogo aplicado.");
        }

        [MenuItem("PulseFactor/Setup/Configure URP")]
        public static void ConfigureUrp()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);

                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            pipeline.supportsHDR = true;
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData)
            {
                rendererData.renderingMode = RenderingMode.ForwardPlus; // estacoes tem varias luzes pontuais
                EditorUtility.SetDirty(rendererData);
            }
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[PulseFactor] URP configurado: " + PipelinePath);
        }
    }
}
