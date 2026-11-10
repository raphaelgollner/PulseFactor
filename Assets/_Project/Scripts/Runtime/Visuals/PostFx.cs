using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PulseFactor
{
    // Pos-processamento do jogo, montado em codigo: bloom, ACES, cores mais vivas com sombras frias e
    // luzes quentes, vinheta. Rush (boost / dobra) puxa a imagem para as bordas.
    public static class PostFx
    {
        static ChromaticAberration chroma;
        static LensDistortion lens;
        static Vignette vignette;

        const float BaseVignette = 0.24f;

        public static Volume Create(Camera cam)
        {
            if (cam)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.dithering = true; // sem isso os degrades da nebulosa aparecem em faixas
            }

            var volume = new GameObject("PostProcess").AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.95f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(0.85f, 0.93f, 1f));
            bloom.highQualityFiltering.Override(true);

            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.15f);
            color.contrast.Override(14f);
            color.saturation.Override(22f);

            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.42f, 0.5f, 0.6f));
            split.highlights.Override(new Color(0.6f, 0.53f, 0.45f));
            split.balance.Override(-10f);

            vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(BaseVignette);
            vignette.smoothness.Override(0.45f);

            chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0f);
            lens = profile.Add<LensDistortion>(true);
            lens.intensity.Override(0f);

            volume.profile = profile;
            return volume;
        }

        // 0 = voo normal; 1 = boost cheio / dobra.
        public static void SetRush(float k)
        {
            if (!chroma) return;
            k = Mathf.Clamp01(k);
            chroma.intensity.value = k * 0.35f;
            lens.intensity.value = -0.22f * k;
            vignette.intensity.value = BaseVignette + 0.12f * k;
        }
    }
}
