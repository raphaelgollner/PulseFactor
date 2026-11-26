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
        const string FilmKey = "pulse.gfx.crt_film", CurveKey = "pulse.gfx.curve";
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

        // Linhas da aba GRAFICOS das configuracoes: dois botoes liga/desliga, um por linha (lado a lado vazavam texto).
        public static Action AddRows(VisualElement parent)
        {
            var label = new Label();
            label.AddToClassList("pause-confirm");
            parent.Add(label);
            var film = new Button(() => { CrtFilm = !CrtFilm; Sfx.Ui("InterfaceClick"); });
            var curve = new Button(() => { Curvature = !Curvature; Sfx.Ui("InterfaceClick"); });
            foreach (var b in new List<Button> { film, curve })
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
            }
            Changed += Refresh;
            Refresh();
            return Refresh;
        }
    }
}
