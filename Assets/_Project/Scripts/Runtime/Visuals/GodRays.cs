using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace PulseFactor
{
    // Raios de luz do sol (pacote visual 3, 2026-12-01; shader GodRays): feixes saindo do sol, recortados por
    // planetas, estacoes, naves e asteroides. Enfileirado na camera principal como o FinishPass, sem mexer no
    // asset do renderer. Some com o sol fora da tela, atras da camera ou em eclipse.
    public class GodRays : ScriptableRenderPass
    {
        static GodRays instance;
        static Camera target;
        readonly Material material;
        float strength;

        const float Intensity = 0.4f;

        static readonly int SunPos = Shader.PropertyToID("_SunPos"), SunColor = Shader.PropertyToID("_SunColor"),
            Radius = Shader.PropertyToID("_Radius"), Density = Shader.PropertyToID("_Density"), Decay = Shader.PropertyToID("_Decay"),
            Weight = Shader.PropertyToID("_Weight"), DepthTex = Shader.PropertyToID("_DepthTex"), RaysTex = Shader.PropertyToID("_RaysTex");

        GodRays(Material m)
        {
            material = m;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public static void Install(Camera cam)
        {
            target = cam;
            if (instance != null) return;
            var shader = Resources.Load<Shader>("GodRays");
            if (!shader || !shader.isSupported) { Debug.LogWarning("[PulseFactor] Shader GodRays indisponivel."); return; }
            instance = new GodRays(new Material(shader));
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        static void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (instance == null || !cam || cam != target || !GraphicsOptions.SunRays) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (!data || !data.renderPostProcessing) return;
            if (instance.Prepare(cam)) data.scriptableRenderer.EnqueuePass(instance);
        }

        // Posicao do sol na tela e forca do efeito; false = nada para desenhar.
        bool Prepare(Camera cam)
        {
            var sun = RenderSettings.sun;
            if (!sun || !sun.isActiveAndEnabled || sun.intensity <= 0.01f) return false;
            var toSun = -sun.transform.forward;
            var vp = cam.WorldToViewportPoint(cam.transform.position + toSun * 1000f);
            if (vp.z <= 0f) return false;
            // Some aos poucos quando o sol sai da tela (os feixes ainda entram pela borda um pouco).
            float outside = Mathf.Max(Mathf.Max(-vp.x, vp.x - 1f), Mathf.Max(-vp.y, vp.y - 1f));
            float onScreen = 1f - Mathf.Clamp01(outside / 0.35f);
            float facing = Mathf.Clamp01(Vector3.Dot(cam.transform.forward, toSun) * 1.5f);
            strength = onScreen * facing * (sun.intensity / 2.1f);
            if (strength <= 0.01f) return false;
            material.SetVector(SunPos, new Vector4(vp.x, vp.y, cam.aspect, 0f));
            var c = sun.color.linear * (Intensity * strength);
            material.SetVector(SunColor, new Vector4(c.r, c.g, c.b, 1f));
            material.SetFloat(Radius, 0.38f);
            material.SetFloat(Density, 0.9f);
            material.SetFloat(Decay, 0.95f);
            material.SetFloat(Weight, 0.055f);
            return true;
        }

        class PassData
        {
            public TextureHandle source, depth, rays;
            public Material material;
            public int pass;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var resources = frame.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;
            var color = resources.activeColorTexture;
            var depth = resources.cameraDepthTexture;
            if (!color.IsValid() || !depth.IsValid()) return;

            var desc = graph.GetTextureDesc(color);
            var small = desc;
            small.width = Mathf.Max(1, desc.width / 4);
            small.height = Mathf.Max(1, desc.height / 4);
            small.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16_SFloat;
            small.depthBufferBits = DepthBits.None;
            small.msaaSamples = MSAASamples.None;
            small.clearBuffer = false;
            small.filterMode = FilterMode.Bilinear;
            small.name = "GodRaysMask";
            var mask = graph.CreateTexture(small);
            small.name = "GodRays";
            var rays = graph.CreateTexture(small);
            desc.name = "GodRaysComposite";
            desc.clearBuffer = false;
            var output = graph.CreateTexture(desc);

            Pass(graph, "GodRays Mask", color, depth, TextureHandle.nullHandle, mask, 0);
            Pass(graph, "GodRays Radial", mask, TextureHandle.nullHandle, TextureHandle.nullHandle, rays, 1);
            Pass(graph, "GodRays Composite", color, TextureHandle.nullHandle, rays, output, 2);
            resources.cameraColor = output;
        }

        void Pass(RenderGraph graph, string name, TextureHandle source, TextureHandle depth, TextureHandle rays, TextureHandle dest, int pass)
        {
            using var builder = graph.AddRasterRenderPass<PassData>(name, out var data);
            data.source = source;
            data.depth = depth;
            data.rays = rays;
            data.material = material;
            data.pass = pass;
            builder.UseTexture(source);
            if (depth.IsValid()) builder.UseTexture(depth);
            if (rays.IsValid()) builder.UseTexture(rays);
            builder.SetRenderAttachment(dest, 0);
            builder.SetRenderFunc((PassData d, RasterGraphContext ctx) =>
            {
                if (d.depth.IsValid()) d.material.SetTexture(DepthTex, d.depth);
                if (d.rays.IsValid()) d.material.SetTexture(RaysTex, d.rays);
                Blitter.BlitTexture(ctx.cmd, d.source, new Vector4(1f, 1f, 0f, 0f), d.material, d.pass);
            });
        }
    }
}
