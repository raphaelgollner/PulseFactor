using UnityEngine;

namespace PulseFactor
{
    // Tela de anuncio das estacoes POLYGON (Apollo e covis piratas, 2026-11-27): troca de anuncio a cada
    // intervalo com um chiado de troca de canal (shader PulseFactor/AdScreen) e uma luz de fundo plana na cor
    // media do anuncio. Tela pirata (glitchy): defeitos constantes e rajadas.
    // Molduras do Sci-Fi Worlds (2026-11-28): a tela pode ser so um material da malha (materialIndex) e uma malha
    // pode ter varias telas (as quatro faces dos cubos giratorios). "turn": a malha do pacote deita o anuncio
    // horizontal (U para baixo, V para a direita); o shader desvira e o anuncio entra na textura normal.
    public class AdScreen : MonoBehaviour
    {
        public Texture2D[] ads = new Texture2D[0];
        public Color[] tints = new Color[0];    // cor media de cada anuncio (calculada no editor)
        public float interval = 18f;
        public float offset;                     // telas da mesma estacao fora de sincronia
        public bool glitchy;
        public bool frames;                      // terminal animado (2026-11-28): quadros em sequencia, sem chiado de troca
        public int materialIndex = -1;           // -1 = a malha toda
        public bool turn;
        public bool vertical, orientationKnown;  // tela em pe (anuncios 9:16); marcado pelo gerador ou pelo AdBoard
        public Light glow;
        public float glowIntensity = 30f;

        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int SwitchId = Shader.PropertyToID("_Switch");
        static readonly int GlitchId = Shader.PropertyToID("_Glitch");
        static readonly int SeedId = Shader.PropertyToID("_Seed");
        static readonly int TurnId = Shader.PropertyToID("_Turn");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        const float SwitchTime = 0.7f;

        MeshRenderer screen;
        MaterialPropertyBlock mpb;
        int index;
        float clock;
        bool swapped;

        public int Index => index;

        void Awake()
        {
            screen = GetComponent<MeshRenderer>();
            mpb = new MaterialPropertyBlock();
        }

        void Start()
        {
            if (ads.Length == 0) { enabled = false; return; }
            index = Mathf.Abs(Mathf.FloorToInt(offset)) % ads.Length;
            clock = Mathf.Repeat(offset * 7.3f, interval);
            Apply(0f);
        }

        void Update()
        {
            clock += Time.deltaTime;
            if (frames)
            {
                if (clock >= interval) { clock -= interval; index = (index + 1) % ads.Length; }
                Apply(0f);
                return;
            }
            float sw = 0f;
            if (clock >= interval)
            {
                float k = (clock - interval) / SwitchTime;
                if (k >= 0.5f && !swapped)
                {
                    index = (index + 1) % ads.Length;
                    swapped = true; // troca sem som (2026-11-28: no espaco nao tem som; o estalo tocava de longe)
                }
                sw = Mathf.Clamp01(1f - Mathf.Abs(k * 2f - 1f));
                if (k >= 1f) { clock = 0f; sw = 0f; swapped = false; }
            }
            Apply(sw);
        }

        void Apply(float sw)
        {
            if (!screen || ads.Length == 0) return;
            if (materialIndex >= 0) screen.GetPropertyBlock(mpb, materialIndex);
            else screen.GetPropertyBlock(mpb);
            mpb.SetTexture(BaseMap, ads[index]);
            mpb.SetFloat(SwitchId, sw);
            mpb.SetFloat(GlitchId, glitchy ? 0.6f : 0f);
            mpb.SetFloat(IntensityId, glitchy ? 1.35f : 1.6f); // o ciclo pode trocar a tela limpa por pirata
            mpb.SetFloat(SeedId, offset);
            mpb.SetFloat(TurnId, turn ? 1f : 0f);
            if (materialIndex >= 0) screen.SetPropertyBlock(mpb, materialIndex);
            else screen.SetPropertyBlock(mpb);
            if (glow)
            {
                var c = index < tints.Length ? tints[index] : Color.white;
                float flicker = glitchy && Mathf.PerlinNoise(Time.time * 3f, offset) > 0.75f ? 0.35f : 1f;
                glow.color = Color.Lerp(c, Color.white, sw * 0.5f);
                glow.intensity = glowIntensity * flicker * (1f + sw * 0.4f);
            }
        }
    }
}
