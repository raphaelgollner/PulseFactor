using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PulseFactor
{
    // Clima visual do setor: nebulosa do ceu, luz ambiente e luz de preenchimento, tudo da mesma paleta
    // (cada setor tem a sua; setor sem paleta propria recebe uma pelo id).
    public class SkyDirector : MonoBehaviour
    {
        public struct Palette
        {
            public Color deep, a, b, core;
            public float density;
            public Vector3 seed, band;
        }

        // Luz e cor de cada setor (pacote visual 1, 2026-12-01): cor e forca do sol, temperatura/tom da imagem e
        // ajuste de saturacao/contraste em cima do pos-processamento base.
        public struct Look
        {
            public Color sun;
            public float sunScale, temperature, tint, saturation, contrast, ambient;
        }

        static Look L(float r, float g, float b, float scale, float temp, float tint, float sat, float con, float amb) =>
            new() { sun = new Color(r, g, b), sunScale = scale, temperature = temp, tint = tint, saturation = sat, contrast = con, ambient = amb };

        // Mesma ordem das paletas: Aster acolhedor, Centaurus sobrio, Cinturao poeirento, Venera quente, Nulus sombrio
        // e frio, Glacio gelado, Nymora verde toxico.
        static readonly Look[] looks =
        {
            L(1f, 0.93f, 0.82f, 1f, 4f, 0f, 0f, 0f, 1f),
            L(0.96f, 0.96f, 0.98f, 1f, -2f, 0f, -12f, 4f, 1f),
            L(1f, 0.84f, 0.62f, 0.95f, 12f, 2f, -6f, -6f, 1.2f),
            L(1f, 0.78f, 0.55f, 1.05f, 16f, 4f, 6f, 2f, 1.1f),
            L(0.72f, 0.76f, 1f, 0.8f, -14f, 4f, -18f, 8f, 1.6f),
            L(0.84f, 0.93f, 1f, 1.05f, -20f, -2f, -8f, 2f, 1.2f),
            L(0.9f, 1f, 0.76f, 1f, 2f, -12f, 4f, 0f, 1.1f),
        };

        public static Look LookFor(string sectorId) => looks[Index(sectorId)];

        static Color C(float r, float g, float b) => new(r, g, b, 1f);

        // Clima de cada setor (pedido do autor, 2026-11-25): Aster vivo e acolhedor, Venera quente, Nulus sombrio,
        // Centaurus sobrio e discreto, Glacio frio, Nymora verde toxico; o Cinturao segue ambar empoeirado.
        static readonly Palette[] palettes =
        {
            // azul-petroleo com laranja
            new() { deep = C(0.008f, 0.016f, 0.04f), a = C(0.07f, 0.34f, 0.62f), b = C(0.56f, 0.3f, 0.12f), core = C(1f, 0.9f, 0.76f), density = 0.72f, seed = new(3.1f, 7.7f, 1.3f), band = new(0.25f, 1f, 0.1f) },
            // roxo com magenta
            new() { deep = C(0.006f, 0.006f, 0.008f), a = C(0.12f, 0.12f, 0.14f), b = C(0.09f, 0.1f, 0.12f), core = C(0.78f, 0.78f, 0.8f), density = 0.22f, seed = new(21.4f, 2.2f, 9.8f), band = new(-0.4f, 1f, 0.3f) },
            // ambar empoeirado (cinturao)
            new() { deep = C(0.014f, 0.009f, 0.005f), a = C(0.4f, 0.2f, 0.06f), b = C(0.3f, 0.09f, 0.04f), core = C(1f, 0.85f, 0.6f), density = 0.7f, seed = new(11.9f, 30.2f, 4.4f), band = new(0.1f, 1f, -0.5f) },
            // verde-agua com azul
            new() { deep = C(0.022f, 0.008f, 0.004f), a = C(0.62f, 0.26f, 0.06f), b = C(0.52f, 0.08f, 0.04f), core = C(1f, 0.86f, 0.52f), density = 0.72f, seed = new(5.5f, 14.1f, 26.6f), band = new(0.6f, 1f, 0.2f) },
            // vermelho escuro com azul frio
            new() { deep = C(0.002f, 0.002f, 0.005f), a = C(0.1f, 0.04f, 0.17f), b = C(0.03f, 0.05f, 0.11f), core = C(0.55f, 0.5f, 0.75f), density = 0.34f, seed = new(40.3f, 8.8f, 17.2f), band = new(-0.2f, 1f, -0.3f) },
            // gelo: azul palido com ciano (Glacio)
            new() { deep = C(0.004f, 0.01f, 0.022f), a = C(0.16f, 0.34f, 0.56f), b = C(0.32f, 0.52f, 0.62f), core = C(0.9f, 0.97f, 1f), density = 0.5f, seed = new(9.2f, 33.1f, 12.5f), band = new(0.3f, 1f, 0.5f) },
            // violeta com verde-agua (Nymora)
            new() { deep = C(0.004f, 0.012f, 0.004f), a = C(0.2f, 0.46f, 0.08f), b = C(0.32f, 0.38f, 0.04f), core = C(0.86f, 1f, 0.6f), density = 0.6f, seed = new(17.7f, 4.6f, 22.9f), band = new(-0.5f, 1f, -0.1f) },
        };

        static readonly Dictionary<string, int> known = new()
        {
            { "aster", 0 }, { "centaurus", 1 }, { "cinturao", 2 }, { "venera", 3 }, { "nulus", 4 }, { "glacio", 5 }, { "nymora", 6 },
        };

        static int Index(string sectorId)
        {
            if (!string.IsNullOrEmpty(sectorId) && known.TryGetValue(sectorId, out int i)) return i;
            int h = 17;
            foreach (char c in sectorId ?? "") h = h * 31 + c; // string.GetHashCode nao e estavel entre execucoes
            return (h & 0x7fffffff) % palettes.Length;
        }

        public static Palette For(string sectorId) => palettes[Index(sectorId)];

        Material sky;
        Light fill;
        Camera probe;
        RenderTexture reflection;

        public static SkyDirector Create(Camera cam)
        {
            var director = new GameObject("Sky").AddComponent<SkyDirector>();
            var shader = Resources.Load<Shader>("SpaceSky");
            if (shader)
            {
                director.sky = new Material(shader);
                RenderSettings.skybox = director.sky;
                if (cam) cam.clearFlags = CameraClearFlags.Skybox;
            }
            director.fill = new GameObject("FillLight").AddComponent<Light>();
            director.fill.transform.SetParent(director.transform, false);
            director.fill.type = LightType.Directional;
            director.fill.shadows = LightShadows.None;
            director.fill.intensity = 0.22f;
            return director;
        }

        public void Apply(string sectorId, Vector3 sunDirection)
        {
            var p = For(sectorId);
            var look = LookFor(sectorId);
            var sun = sunDirection.sqrMagnitude > 1e-6f ? sunDirection.normalized : Vector3.forward;
            if (sky)
            {
                sky.SetColor("_Deep", p.deep);
                sky.SetColor("_ColorA", p.a);
                sky.SetColor("_ColorB", p.b);
                sky.SetColor("_Core", p.core);
                sky.SetVector("_Seed", p.seed);
                sky.SetVector("_Band", p.band.normalized);
                sky.SetVector("_SunDir", sun);
                sky.SetFloat("_Density", p.density);
            }

            // O lado sem sol nunca fica preto: recebe a cor da nebulosa (ambiente + luz de preenchimento).
            // Bem suave e quase sem cor (2026-11-25): so para o lado sem sol nao ficar preto; a luz e do sol.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            var grey = new Color(0.5f, 0.52f, 0.56f);
            ambientSky = Color.Lerp(Color.Lerp(p.a, Color.white, 0.25f), grey, 0.7f) * 0.16f * look.ambient;
            ambientEquator = Color.Lerp(Color.Lerp(p.a, p.b, 0.5f), grey, 0.7f) * 0.12f * look.ambient;
            ambientGround = Color.Lerp(p.b, grey, 0.7f) * 0.1f * look.ambient;
            shade = -1f;
            UpdateShade(SunLight.Shade);
            SunLight.SectorColor = look.sun;
            SunLight.SectorScale = look.sunScale;
            PostFx.SetSectorLook(look);
            RenderReflection();

            var side = Vector3.Cross(sun, Vector3.up);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
            var from = (-sun + side.normalized * 0.6f - Vector3.up * 0.45f).normalized; // de tras e de baixo
            fill.transform.rotation = Quaternion.LookRotation(-from);
            fill.color = Color.Lerp(Color.Lerp(p.b, p.a, 0.35f), grey, 0.75f) * 1.3f;
        }

        // Reflexo do ceu (pacote visual 1): o ceu do setor vira o cubemap de reflexo do ambiente. Antes o metal das
        // naves e estacoes nao tinha o que refletir e ficava chapado; agora pega a cor da nebulosa. Uma camera so de
        // ceu (nenhuma camada) desenha o cubemap uma vez por setor; os mips borram o reflexo das partes foscas.
        void RenderReflection()
        {
            if (!sky) return;
            if (!reflection)
            {
                reflection = new RenderTexture(256, 256, 16, RenderTextureFormat.DefaultHDR)
                {
                    dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = true, name = "SkyReflection",
                };
                probe = new GameObject("SkyReflectionCamera").AddComponent<Camera>();
                probe.transform.SetParent(transform, false);
                probe.cullingMask = 0;
                probe.clearFlags = CameraClearFlags.Skybox;
                probe.enabled = false;
            }
            probe.RenderToCubemap(reflection);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = reflection;
            RenderSettings.reflectionIntensity = 1f;
        }

        // Na sombra de um planeta (eclipse) a cena ficava preta (Nulus, 2026-12-01): o preenchimento sobe com a
        // sombra, como a luz rebatida do planeta e da nebulosa. O sol continua sendo a luz principal.
        // A luz de preenchimento vem do lado oposto ao sol e o ambiente vem de todos os lados: na sombra os dois
        // sobem, senao o lado da nave virado para o planeta ficava preto.
        void Update() => UpdateShade(Mathf.MoveTowards(shade < 0f ? SunLight.Shade : shade, SunLight.Shade, Time.deltaTime * 1.5f));

        void UpdateShade(float k)
        {
            if (Mathf.Abs(k - shade) < 0.005f) return;
            shade = k;
            if (fill) fill.intensity = FillBase + FillShade * k;
            float boost = 1f + AmbientShade * k;
            RenderSettings.ambientSkyColor = ambientSky * boost;
            RenderSettings.ambientEquatorColor = ambientEquator * boost;
            RenderSettings.ambientGroundColor = ambientGround * boost;
        }

        Color ambientSky, ambientEquator, ambientGround;
        float shade = -1f;
        const float FillBase = 0.22f, FillShade = 0.6f, AmbientShade = 3f;

        void OnDestroy()
        {
            if (reflection) reflection.Release();
        }
    }
}
