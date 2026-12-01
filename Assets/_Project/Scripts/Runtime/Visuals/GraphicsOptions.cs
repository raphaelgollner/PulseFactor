using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Opcoes graficas (2026-11-25): efeito de filme CRT (granulacao, halo nas luzes e sujeira de lente; desligado
    // por padrao, poluia a imagem) e curvatura da tela (leve distorcao nas laterais, como uma tela redonda).
    public static class GraphicsOptions
    {
        const string FilmKey = "pulse.gfx.crt_film", CurveKey = "pulse.gfx.curve", AoKey = "pulse.gfx.ssao", TaaKey = "pulse.gfx.taa", RaysKey = "pulse.gfx.rays", DustKey = "pulse.gfx.dust";
        public const float CurveAmount = 0.06f;

        public static event Action Changed;

        public static bool CrtFilm
        {
            get => PlayerPrefs.GetInt(FilmKey, 0) == 1;
            set { PlayerPrefs.SetInt(FilmKey, value ? 1 : 0); Changed?.Invoke(); }
        }

        public static bool Curvature
        {
            get => PlayerPrefs.GetInt(CurveKey, 1) == 1;
            set { PlayerPrefs.SetInt(CurveKey, value ? 1 : 0); Changed?.Invoke(); }
        }

        // Oclusao de ambiente (SSAO do URP, 2026-11-27): ligada por padrao; desligar ajuda em PC fraco.
        public static bool AmbientOcclusion
        {
            get => PlayerPrefs.GetInt(AoKey, 1) == 1;
            set { PlayerPrefs.SetInt(AoKey, value ? 1 : 0); ApplyAmbientOcclusion(); Changed?.Invoke(); }
        }

        // Antisserrilhado temporal (pacote visual 1, 2026-12-01): tira o tremido das bordas finas das pecas POLYGON
        // (antenas, trelicas). Ligado por padrao; o SMAA antigo fica como opcao se o rastro incomodar.
        public static bool TemporalAA
        {
            get => PlayerPrefs.GetInt(TaaKey, 1) == 1;
            set { PlayerPrefs.SetInt(TaaKey, value ? 1 : 0); Changed?.Invoke(); }
        }

        // Raios de luz do sol (pacote visual 3, GodRays). Ligados por padrao.
        public static bool SunRays
        {
            get => PlayerPrefs.GetInt(RaysKey, 1) == 1;
            set { PlayerPrefs.SetInt(RaysKey, value ? 1 : 0); Changed?.Invoke(); }
        }

        // Poeira volumetrica nos campos de asteroides (pacote visual 4): vale no proximo setor carregado.
        public static bool FieldDust
        {
            get => PlayerPrefs.GetInt(DustKey, 1) == 1;
            set { PlayerPrefs.SetInt(DustKey, value ? 1 : 0); Changed?.Invoke(); }
        }

        public static void ApplyAmbientOcclusion()
        {
            foreach (var f in Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.Universal.ScriptableRendererFeature>())
                if (f && f.GetType().Name == "ScreenSpaceAmbientOcclusion") f.SetActive(AmbientOcclusion);
        }

        // Linhas da aba GRAFICOS das configuracoes: dois botoes liga/desliga, um por linha (lado a lado vazavam texto).
        public static Action AddRows(VisualElement parent)
        {
            var label = new Label();
            label.AddToClassList("pause-confirm");
            parent.Add(label);
            var film = new Button(() => { CrtFilm = !CrtFilm; Sfx.Ui("InterfaceClick"); });
            var curve = new Button(() => { Curvature = !Curvature; Sfx.Ui("InterfaceClick"); });
            var ao = new Button(() => { AmbientOcclusion = !AmbientOcclusion; Sfx.Ui("InterfaceClick"); });
            var taa = new Button(() => { TemporalAA = !TemporalAA; Sfx.Ui("InterfaceClick"); });
            var rays = new Button(() => { SunRays = !SunRays; Sfx.Ui("InterfaceClick"); });
            var dust = new Button(() => { FieldDust = !FieldDust; Sfx.Ui("InterfaceClick"); });
            foreach (var b in new List<Button> { film, curve, ao, taa, rays, dust })
            {
                b.AddToClassList("btn");
                b.AddToClassList("pause-button");
                var row = new VisualElement();
                row.AddToClassList("pause-row");
                parent.Add(row);
                row.Add(b);
            }
            void Refresh()
            {
                label.text = Loc.T("settings.effects");
                film.text = Loc.T(CrtFilm ? "settings.crt_film_on" : "settings.crt_film_off");
                curve.text = Loc.T(Curvature ? "settings.curve_on" : "settings.curve_off");
                film.EnableInClassList("btn-selected", CrtFilm);
                curve.EnableInClassList("btn-selected", Curvature);
                ao.text = Loc.T(AmbientOcclusion ? "settings.ssao_on" : "settings.ssao_off");
                ao.EnableInClassList("btn-selected", AmbientOcclusion);
                taa.text = Loc.T(TemporalAA ? "settings.taa_on" : "settings.taa_off");
                taa.EnableInClassList("btn-selected", TemporalAA);
                rays.text = Loc.T(SunRays ? "settings.rays_on" : "settings.rays_off");
                rays.EnableInClassList("btn-selected", SunRays);
                dust.text = Loc.T(FieldDust ? "settings.dust_on" : "settings.dust_off");
                dust.EnableInClassList("btn-selected", FieldDust);
            }
            Changed += Refresh;
            Refresh();
            return Refresh;
        }
    }
}
