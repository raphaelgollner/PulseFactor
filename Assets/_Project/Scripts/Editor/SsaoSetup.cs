using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PulseFactor.EditorTools
{
    // Oclusao de ambiente (backlog de apresentacao, 2026-11-27): poe o SSAO do URP no renderer do jogo, com raio
    // para a escala das estacoes e naves (o padrao do URP e para salas). O jogador desliga em GRAFICOS.
    public static class SsaoSetup
    {
        const string RendererPath = "Assets/_Project/Settings/URP/PulseFactor_Renderer.asset";

        [MenuItem("PulseFactor/Setup SSAO")]
        public static void Run()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (!data) { Debug.LogError("[SSAO] renderer nao encontrado: " + RendererPath); return; }
            var ssao = data.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
            if (!ssao)
            {
                ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = "SSAO";
                AssetDatabase.AddObjectToAsset(ssao, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out string _, out long localId);
                var so = new SerializedObject(data);
                var list = so.FindProperty("m_RendererFeatures");
                var map = so.FindProperty("m_RendererFeatureMap");
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = ssao;
                map.InsertArrayElementAtIndex(map.arraySize);
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var s = new SerializedObject(ssao);
            void Set(string name, System.Action<SerializedProperty> act)
            {
                var p = s.FindProperty("m_Settings." + name);
                if (p != null) act(p); else Debug.LogWarning("[SSAO] campo nao encontrado: " + name);
            }
            Set("Intensity", p => p.floatValue = 1.2f);
            Set("Radius", p => p.floatValue = 1.5f);
            Set("Falloff", p => p.floatValue = 400f);
            Set("DirectLightingStrength", p => p.floatValue = 0.25f);
            Set("Downsample", p => p.boolValue = true);
            s.ApplyModifiedPropertiesWithoutUndo();
            ssao.SetActive(true);
            EditorUtility.SetDirty(ssao);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log("[SSAO] ligado no renderer " + RendererPath);
        }
    }
}
