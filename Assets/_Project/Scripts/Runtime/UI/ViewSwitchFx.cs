using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Troca de camera "de monitor" (pedido do autor, 2026-11-27): no pouso em primeira pessoa a camera nao
    // atravessa mais a cabine. A imagem fecha numa linha de fosforo como um CRT desligando, a tela fica ambar
    // com linhas de varredura e o nome da camera sendo digitado, e abre de novo ja na camera de fora.
    // O corte acontece com a tela coberta (atCovered). Mesma coisa na volta para a cabine ao decolar.
    public class ViewSwitchFx : VisualElement
    {
        const float LineIn = 0.10f, CoverIn = 0.22f, Hold = 0.64f, CoverOut = 0.86f, Total = 1.0f;

        readonly VisualElement panel, line, stripes;
        readonly Label title, signal;
        readonly List<VisualElement> scan = new();
        float time = -1f;
        string text;
        Action atCovered;
        readonly System.Random rng = new();

        public bool Running => time >= 0f;

        public ViewSwitchFx()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0;
            style.display = DisplayStyle.None;

            panel = new VisualElement { pickingMode = PickingMode.Ignore };
            panel.style.position = Position.Absolute;
            panel.style.left = panel.style.right = 0;
            panel.style.overflow = Overflow.Hidden;
            Add(panel);
            for (int i = 0; i < 40; i++)
            {
                var s = new VisualElement { pickingMode = PickingMode.Ignore };
                s.style.position = Position.Absolute;
                s.style.left = s.style.right = 0;
                s.style.height = 2f;
                s.style.top = Length.Percent(i * 2.5f);
                panel.Add(s);
                scan.Add(s);
            }
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.position = Position.Absolute;
            box.style.left = Length.Percent(8);
            box.style.right = Length.Percent(8);
            box.style.top = Length.Percent(40);
            panel.Add(box);
            title = new Label { pickingMode = PickingMode.Ignore };
            title.style.fontSize = 40;
            title.style.letterSpacing = 6;
            title.style.unityTextAlign = TextAnchor.MiddleLeft;
            box.Add(title);
            stripes = UiTheme.Stripes(box);
            stripes.style.height = 10;
            stripes.style.width = Length.Percent(32);
            stripes.style.marginTop = 10;
            stripes.style.marginBottom = 10;
            signal = new Label { pickingMode = PickingMode.Ignore };
            signal.style.fontSize = 22;
            signal.style.letterSpacing = 3;
            box.Add(signal);

            line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.position = Position.Absolute;
            line.style.top = Length.Percent(50);
            line.style.height = 3;
            line.style.marginTop = -1;
            Add(line);
        }

        public void Play(string text, Action atCovered)
        {
            // Se ja estava rodando e ainda nao cobriu, o corte anterior acontece agora (nunca se perde).
            if (Running && time < CoverIn) this.atCovered?.Invoke();
            this.text = text;
            this.atCovered = atCovered;
            time = 0f;
            style.display = DisplayStyle.Flex;
            Update(0f);
        }

        public void Update(float dt)
        {
            if (!Running) return;
            float before = time;
            time += dt;
            if (before < CoverIn && time >= CoverIn)
            {
                var cut = atCovered;
                atCovered = null;
                cut?.Invoke();
            }
            if (time >= Total)
            {
                time = -1f;
                style.display = DisplayStyle.None;
                return;
            }

            var ink = UiTheme.Hi;
            var amber = new Color(1f, 0.70f, 0.28f);
            var bg = new Color(0.035f, 0.022f, 0.01f, 1f);
            line.style.backgroundColor = ink;
            panel.style.backgroundColor = bg;
            title.style.color = amber;
            signal.style.color = amber;

            // Linha horizontal: abre do centro, fica enquanto a tela esta coberta, fecha no fim.
            float lineW = time < LineIn ? time / LineIn : time > CoverOut ? 1f - (time - CoverOut) / (Total - CoverOut) : 1f;
            lineW = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(lineW));
            line.style.left = Length.Percent(50f - lineW * 50f);
            line.style.right = Length.Percent(50f - lineW * 50f);

            // Tela: abre na vertical a partir da linha e fecha de volta nela.
            float open = time < LineIn ? 0f : time < CoverIn ? (time - LineIn) / (CoverIn - LineIn) : time < Hold ? 1f : time < CoverOut ? 1f - (time - Hold) / (CoverOut - Hold) : 0f;
            open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open));
            panel.style.top = Length.Percent(50f - open * 50f);
            panel.style.bottom = Length.Percent(50f - open * 50f);
            panel.style.display = open > 0.001f ? DisplayStyle.Flex : DisplayStyle.None;

            // Varredura tremendo e o texto sendo digitado.
            for (int i = 0; i < scan.Count; i++)
            {
                float a = 0.10f + (float)rng.NextDouble() * 0.10f;
                scan[i].style.backgroundColor = new Color(amber.r, amber.g, amber.b, a);
            }
            float typing = Mathf.Clamp01((time - CoverIn * 0.6f) / (Hold - CoverIn));
            int chars = Mathf.RoundToInt(typing * text.Length);
            bool caret = (int)(time * 8f) % 2 == 0;
            title.text = "> " + text.Substring(0, chars) + (caret ? "_" : " ");
            int bars = Mathf.Clamp(Mathf.RoundToInt(typing * 12f), 0, 12);
            signal.text = Loc.T("hud.cam_signal") + "  [" + new string('#', bars) + new string('.', 12 - bars) + "]";
        }
    }
}
