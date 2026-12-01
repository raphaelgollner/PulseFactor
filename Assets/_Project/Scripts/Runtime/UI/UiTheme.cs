using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Temas da interface: a folha base (PulseUI) mais uma folha de tema por cima, trocada ao vivo em todos os
    // documentos (menus, HUD, mapa, terminal e as telas do cockpit). Escolha em Opcoes > Interface.
    public static class UiTheme
    {
        const string PrefKey = "pulse.ui_theme";
        const string PhosphorKey = "pulse.ui_phosphor";

        // id, chave do nome, folha em Resources (null = so a base). O primeiro e o padrao.
        public static readonly (string id, string nameKey, string sheet)[] Themes =
        {
            ("crt", "theme.crt", "Theme_Crt"), // o tema classico saiu em 2026-11-24 (so cassette futurism)
        };

        // Cor do fosforo do tema CRT.
        public static readonly string[] Phosphors = { "green", "amber" };

        static readonly List<WeakReference<VisualElement>> roots = new();
        static StyleSheet baseSheet, themeSheet;
        static string loaded;

        public static event Action Changed;

        public static string Current
        {
            get
            {
                var id = PlayerPrefs.GetString(PrefKey, Themes[0].id);
                return Array.Exists(Themes, t => t.id == id) ? id : Themes[0].id;
            }
        }

        public static string Phosphor
        {
            get
            {
                var id = PlayerPrefs.GetString(PhosphorKey, "amber"); // ambar e a assinatura da marca
                return Array.IndexOf(Phosphors, id) >= 0 ? id : "amber";
            }
        }

        public static bool Crt => Current == "crt";
        static bool Amber => Phosphor == "amber";

        // Paleta do fosforo (para o que e desenhado em codigo: radar, mapa, arcos do HUD).
        public static Color Ink => Amber ? new Color(1f, 0.70f, 0.28f) : new Color(0.47f, 1f, 0.56f);
        public static Color Dim => Amber ? new Color(0.54f, 0.33f, 0.09f) : new Color(0.16f, 0.48f, 0.22f);
        public static Color Hi => Amber ? new Color(1f, 0.93f, 0.78f) : new Color(0.86f, 1f, 0.89f);
        public static Color Bg => Amber ? new Color(0.03f, 0.02f, 0.01f) : new Color(0.01f, 0.03f, 0.02f);
        public static Color Warn => new Color(1f, 0.33f, 0.25f);

        // Converte uma cor do tema classico para o fosforo: mantem o brilho; vermelho continua vermelho
        // (perigo) e o roxo da rota vira o fosforo mais claro. Fora do CRT devolve a cor como veio.
        public static Color T(Color c)
        {
            if (!Crt) return c;
            if (c.r > 0.7f && c.g < 0.45f && c.b < 0.45f) return new Color(Warn.r, Warn.g, Warn.b, c.a);
            if (c.b > 0.8f && c.r > 0.55f && c.g < c.r * 0.75f) return new Color(Hi.r, Hi.g, Hi.b, c.a);
            float luma = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            float k = Mathf.Clamp(Mathf.Max(c.r, Mathf.Max(c.g, c.b)) * 0.6f + luma * 0.5f, 0.04f, 1f); // escuro continua escuro (fundos)
            var o = Color.Lerp(Bg, Ink, k);
            o.a = c.a;
            return o;
        }

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(T(c));

        public static void Apply(VisualElement root)
        {
            if (root == null) return;
            baseSheet ??= Resources.Load<StyleSheet>("PulseUI");
            if (baseSheet && !root.styleSheets.Contains(baseSheet)) root.styleSheets.Add(baseSheet);
            roots.RemoveAll(r => !r.TryGetTarget(out var e) || e == root);
            roots.Add(new WeakReference<VisualElement>(root));
            ApplyTheme(root, null);
        }

        public static void SetPhosphor(string id)
        {
            if (Array.IndexOf(Phosphors, id) < 0 || id == Phosphor) return;
            PlayerPrefs.SetString(PhosphorKey, id);
            PlayerPrefs.Save();
            roots.RemoveAll(r => !r.TryGetTarget(out _));
            foreach (var r in roots) if (r.TryGetTarget(out var e)) ApplyTheme(e, null);
            Changed?.Invoke();
        }

        public static void Set(string id)
        {
            if (!Array.Exists(Themes, t => t.id == id) || id == Current) return;
            var old = Sheet();
            PlayerPrefs.SetString(PrefKey, id);
            PlayerPrefs.Save();
            roots.RemoveAll(r => !r.TryGetTarget(out _));
            foreach (var r in roots) if (r.TryGetTarget(out var e)) ApplyTheme(e, old);
            Changed?.Invoke();
        }

        static StyleSheet Sheet()
        {
            var id = Current;
            if (loaded == id) return themeSheet;
            loaded = id;
            var path = Array.Find(Themes, t => t.id == id).sheet;
            themeSheet = path != null ? Resources.Load<StyleSheet>(path) : null;
            return themeSheet;
        }

        static void ApplyTheme(VisualElement root, StyleSheet old)
        {
            if (old) root.styleSheets.Remove(old);
            foreach (var t in Themes) root.RemoveFromClassList("theme-" + t.id);
            foreach (var ph in Phosphors) root.RemoveFromClassList("phosphor-" + ph);
            root.AddToClassList("theme-" + Current);
            root.AddToClassList("phosphor-" + Phosphor);
            var sheet = Sheet();
            if (sheet && !root.styleSheets.Contains(sheet)) root.styleSheets.Add(sheet);
        }

        // Faixas da marca (creme, amarelo, laranja, vermelho); so aparecem no tema CRT.
        public static VisualElement Stripes(VisualElement parent, bool vertical = false)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList(vertical ? "cf-stripes-v" : "cf-stripes");
            for (int i = 1; i <= 4; i++)
            {
                var s = new VisualElement { pickingMode = PickingMode.Ignore };
                s.AddToClassList("cf-stripe");
                s.AddToClassList("cf-s" + i);
                e.Add(s);
            }
            parent?.Add(e);
            return e;
        }

        // Botao X de fechar no canto superior direito de uma janela (ALPHA 2: todas as janelas, menos o terminal
        // da estacao, que minimiza). O "voltar" das janelas continua.
        public static Button CloseX(VisualElement box, Action onClose)
        {
            var b = new Button(onClose) { text = "X", tooltip = "Esc" };
            b.AddToClassList("btn");
            b.AddToClassList("window-close");
            box.Add(b);
            return b;
        }

        // "01  CONTINUAR" no tema CRT; o texto puro no classico.
        public static string Num(int n, string text) => Crt ? $"{n:00}  {text}" : text;

        // Linha "INTERFACE" com um botao por tema (menus de opcoes).
        public static Action AddThemeRow(VisualElement parent)
        {
            var label = new Label();
            label.AddToClassList("pause-confirm");
            parent.Add(label);
            var row = new VisualElement();
            row.AddToClassList("pause-row");
            parent.Add(row);
            var buttons = new List<(Button b, string id, string key)>();
            foreach (var t in Themes)
            {
                var id = t.id;
                var b = new Button(() => { Set(id); Sfx.Ui("ui_click"); });
                b.AddToClassList("btn");
                b.AddToClassList("pause-button");
                row.Add(b);
                buttons.Add((b, id, t.nameKey));
            }
            // Cor do fosforo (so no tema CRT).
            var phLabel = new Label();
            phLabel.AddToClassList("pause-confirm");
            parent.Add(phLabel);
            var phRow = new VisualElement();
            phRow.AddToClassList("pause-row");
            parent.Add(phRow);
            var phButtons = new List<(Button b, string id)>();
            foreach (var ph in Phosphors)
            {
                var id = ph;
                var b = new Button(() => { SetPhosphor(id); Sfx.Ui("ui_click"); });
                b.AddToClassList("btn");
                b.AddToClassList("pause-button");
                phRow.Add(b);
                phButtons.Add((b, id));
            }
            void Refresh()
            {
                label.text = Loc.T("settings.theme");
                label.style.display = row.style.display = Themes.Length > 1 ? DisplayStyle.Flex : DisplayStyle.None;
                foreach (var (b, id, key) in buttons)
                {
                    b.text = Loc.T(key);
                    b.EnableInClassList("btn-selected", id == Current);
                }
                phLabel.text = Loc.T("settings.phosphor");
                var show = Crt ? DisplayStyle.Flex : DisplayStyle.None;
                phLabel.style.display = show;
                phRow.style.display = show;
                foreach (var (b, id) in phButtons)
                {
                    b.text = Loc.T("phosphor." + id);
                    b.EnableInClassList("btn-selected", id == Phosphor);
                }
            }
            Changed += Refresh;
            Refresh();
            return Refresh;
        }
    }
}
