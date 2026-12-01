using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace PulseFactor
{
    // Passo final proprio (shader PulseFinish) enfileirado na camera principal a cada quadro, sem mexer no
    // asset do renderer: nitidez, halo nas luzes e granulacao, depois de todo o pos-processamento do URP.
    public class FinishPass : ScriptableRenderPass
    {
        static FinishPass instance;
        static Camera target;
        static readonly System.Collections.Generic.HashSet<Camera> extra = new(); // camera da cabine (fim da pilha)
        readonly Material material;

        FinishPass(Material m)
        {
            material = m;
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        public static Material Material => instance?.material;

        public static void AddTarget(Camera cam) { if (cam) extra.Add(cam); }

        public static void Install(Camera cam)
        {
            target = cam;
            if (instance != null) return;
            var shader = Resources.Load<Shader>("PulseFinish");
            if (!shader || !shader.isSupported) { Debug.LogWarning("[PulseFactor] Shader PulseFinish indisponivel."); return; }
            instance = new FinishPass(new Material(shader));
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        static void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (instance == null || !cam || (cam != target && !extra.Contains(cam))) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data && data.renderPostProcessing) data.scriptableRenderer.EnqueuePass(instance);
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var resources = frame.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;
            var source = resources.activeColorTexture;
            var desc = graph.GetTextureDesc(source);
            desc.name = "PulseFinish";
            desc.clearBuffer = false;
            var destination = graph.CreateTexture(desc);
            graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0), "PulseFinish");
            resources.cameraColor = destination;
        }
    }
}
