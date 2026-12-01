using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PulseFactor
{
    // Pos-processamento do jogo, montado em codigo: bloom com sujeira de lente, reflexos de lente, ACES,
    // cores vivas (sombras frias, luzes quentes), vinheta, granulacao e o acabamento proprio (FinishPass).
    // Rush (boost / dobra) puxa a imagem para as bordas.
    public static class PostFx
    {
        static ChromaticAberration chroma;
        static LensDistortion lens;
        static Vignette vignette;
        static FilmGrain grain;
        static Bloom bloomFx;
        static Texture2D dirtTexture;
        static ScreenSpaceLensFlare flareFx;
        static ColorAdjustments colorFx;
        static WhiteBalance balance;
        static Camera mainCam;
        static bool cockpit;

        const float BaseSaturation = 22f, BaseContrast = 14f;

        const float BaseVignette = 0.24f;

        public static Volume Create(Camera cam)
        {
            mainCam = cam;
            if (cam)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.dithering = true; // sem isso os degrades da nebulosa aparecem em faixas
                // Profundidade da cena para a fumaca volumetrica das estacoes piratas (FogVolume, 2026-11-28).
                data.requiresDepthOption = CameraOverrideOption.On;
            }

            var volume = new GameObject("PostProcess").AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = bloomFx = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.95f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(0.85f, 0.93f, 1f));
            bloom.highQualityFiltering.Override(true);
            // Sujeira de lente: aparece so onde ha luz forte (sol, explosoes, motores).
            var dirt = Resources.Load<Texture2D>("LensDirt");
            dirtTexture = dirt;
            if (dirt)
            {
                bloom.dirtTexture.Override(dirt);
                bloom.dirtIntensity.Override(2.2f);
            }

            // Reflexos de lente a partir do bloom (riscos anamorficos e fantasmas), discretos.
            var flare = flareFx = profile.Add<ScreenSpaceLensFlare>(true);
            flare.intensity.Override(0.55f);
            flare.tintColor.Override(new Color(0.85f, 0.92f, 1f));
            flare.firstFlareIntensity.Override(0.6f);
            flare.secondaryFlareIntensity.Override(0.9f);
            flare.warpedFlareIntensity.Override(0.6f);
            flare.streaksIntensity.Override(0.7f);
            flare.streaksLength.Override(0.55f);
            flare.streaksThreshold.Override(0.4f);
            flare.chromaticAbberationIntensity.Override(0.6f);

            grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.12f);
            grain.response.Override(0.85f);

            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);

            var color = colorFx = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.15f);
            color.contrast.Override(BaseContrast);
            color.saturation.Override(BaseSaturation);

            // Temperatura e tom de cada setor (SetSectorLook).
            balance = profile.Add<WhiteBalance>(true);
            balance.temperature.Override(0f);
            balance.tint.Override(0f);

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
            if (cam) FinishPass.Install(cam);
            if (cam) GodRays.Install(cam);
            GraphicsOptions.Changed -= ApplyOptions;
            GraphicsOptions.Changed += ApplyOptions;
            ApplyOptions();
            return volume;
        }

        // Opcoes graficas: efeito de filme CRT (granulacao, halo, sujeira de lente) e curvatura da tela.
        public static void ApplyOptions()
        {
            ApplyAntialiasing();
            bool film = GraphicsOptions.CrtFilm;
            if (grain) grain.intensity.value = film ? 0.12f : 0f;
            // Na cabine (playtest 2026-11-28): as luzes e telas do painel ficam coladas na camera e acendiam a sujeira
            // de lente e os fantasmas do reflexo de lente, deixando manchas e discos azulados por cima dos planetas
            // conforme o angulo. Na cabine nao ha lente: sem sujeira nem fantasmas (os riscos do sol ficam).
            if (bloomFx && dirtTexture) bloomFx.dirtIntensity.value = film && !cockpit ? 2.2f : 0f;
            if (flareFx)
            {
                flareFx.firstFlareIntensity.value = cockpit ? 0f : 0.6f;
                flareFx.secondaryFlareIntensity.value = cockpit ? 0f : 0.9f;
                flareFx.warpedFlareIntensity.value = cockpit ? 0f : 0.6f;
            }
            var m = FinishPass.Material;
            if (!m) return;
            m.SetFloat("_Grain", film ? 0.018f : 0f);
            m.SetFloat("_Halation", film ? 0.25f : 0.08f);
            m.SetFloat("_Curve", GraphicsOptions.Curvature ? GraphicsOptions.CurveAmount : 0f);
        }

        // TAA (padrao) ou SMAA. Com TAA, o historico e zerado quando a origem do mundo pula (tudo teleporta num
        // quadro e deixaria rastro).
        static void ApplyAntialiasing()
        {
            if (!mainCam) return;
            var data = mainCam.GetUniversalAdditionalCameraData();
            bool taa = GraphicsOptions.TemporalAA;
            data.antialiasing = taa ? AntialiasingMode.TemporalAntiAliasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (taa)
            {
                data.taaSettings.quality = TemporalAAQuality.High;
                data.taaSettings.baseBlendFactor = 0.88f; // um pouco menos de historico que o padrao: menos rastro nos tiros
            }
        }

        public static void ResetHistory()
        {
            if (mainCam) mainCam.GetUniversalAdditionalCameraData().resetHistory = true;
        }

        // Cor do setor (SkyDirector.Look): temperatura, tom e ajuste de saturacao/contraste sobre a base.
        public static void SetSectorLook(SkyDirector.Look look)
        {
            if (balance)
            {
                balance.temperature.value = look.temperature;
                balance.tint.value = look.tint;
            }
            if (colorFx)
            {
                colorFx.saturation.value = BaseSaturation + look.saturation;
                colorFx.contrast.value = BaseContrast + look.contrast;
            }
            ResetHistory();
        }

        public static void SetCockpit(bool on)
        {
            if (cockpit == on) return;
            cockpit = on;
            ApplyOptions();
            ResetHistory();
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
