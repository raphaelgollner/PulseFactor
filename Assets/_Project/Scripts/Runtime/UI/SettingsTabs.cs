using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Configuracoes em tres abas (pedido do autor, ALPHA 1, 2026-11-25):
    //  IDIOMA  - portugues ou ingles;
    //  GRAFICO - cor do fosforo, efeitos (filme CRT, curvatura), trava de FPS (60, 120, sem limite) e VSync;
    //  AUDIO   - volume da musica, dos efeitos e da interface.
    // Usado pelo menu principal e pelo menu do Esc.
    public static class SettingsTabs
    {
        static int current; // lembra a aba entre aberturas do menu
        static event Action<int> SelectAll;

        // Abre a aba (0 = idioma, 1 = grafico, 2 = audio) em todos os menus abertos (usado nas fotos de teste).
        public static void Show(int tab) => SelectAll?.Invoke(tab);

        public static void Add(VisualElement parent, out Action refreshVolumes)
        {
            var tabs = new VisualElement();
            tabs.AddToClassList("pause-row");
            tabs.AddToClassList("settings-tabs");
            parent.Add(tabs);
            var language = new VisualElement();
            var graphics = new VisualElement();
            var audio = new VisualElement();
            parent.Add(language);
            parent.Add(graphics);
            parent.Add(audio);

            var refreshLanguage = LanguageRows(language);
            UiTheme.AddThemeRow(graphics);
            GraphicsOptions.AddRows(graphics);
            var refreshFrame = FrameRows(graphics);
            refreshVolumes = UiSounds.AddVolumeRows(audio);

            var pages = new[] { language, graphics, audio };
            var keys = new[] { "settings.tab_language", "settings.tab_graphics", "settings.tab_audio" };
            var buttons = new Button[pages.Length];
            void Select(int i)
            {
                current = i;
                for (int k = 0; k < pages.Length; k++)
                {
                    pages[k].style.display = k == i ? DisplayStyle.Flex : DisplayStyle.None;
                    buttons[k].EnableInClassList("btn-selected", k == i);
                }
            }
            for (int i = 0; i < pages.Length; i++)
            {
                int index = i;
                var b = new Button(() => { Select(index); Sfx.Ui("InterfaceClick"); });
                b.AddToClassList("btn");
                b.AddToClassList("pause-button");
                tabs.Add(b);
                buttons[i] = b;
            }
            void Refresh()
            {
                for (int k = 0; k < buttons.Length; k++) buttons[k].text = Loc.T(keys[k]);
                refreshLanguage();
                refreshFrame();
                Select(current);
            }
            Loc.LanguageChanged += Refresh;
            SelectAll += Select;
            Refresh();
        }

        static Button Choice(VisualElement row, Action onClick)
        {
            var b = new Button(() => { onClick(); Sfx.Ui("InterfaceClick"); });
            b.AddToClassList("btn");
            b.AddToClassList("pause-button");
            row.Add(b);
            return b;
        }

        static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("pause-row");
            parent.Add(row);
            return row;
        }

        static Label Title(VisualElement parent)
        {
            var label = new Label();
            label.AddToClassList("pause-confirm");
            parent.Add(label);
            return label;
        }

        // IDIOMA: dois botoes, o atual aceso.
        static Action LanguageRows(VisualElement parent)
        {
            var title = Title(parent);
            var row = Row(parent);
            var pt = Choice(row, () => Loc.SetLanguage("pt-BR"));
            var en = Choice(row, () => Loc.SetLanguage("en"));
            pt.text = "Português";
            en.text = "English";
            return () =>
            {
                title.text = Loc.T("pause.language");
                bool isPt = Loc.CurrentLanguage.StartsWith("pt");
                pt.EnableInClassList("btn-selected", isPt);
                en.EnableInClassList("btn-selected", !isPt);
            };
        }

        // GRAFICO: trava de FPS (60, 120, sem limite) e VSync.
        static Action FrameRows(VisualElement parent)
        {
            var fpsTitle = Title(parent);
            var fpsRow = Row(parent);
            var caps = new List<(Button b, int cap)>();
            Action refresh = null;
            foreach (var cap in FrameSettings.FpsCaps)
            {
                int c = cap;
                caps.Add((Choice(fpsRow, () => { FrameSettings.FpsCap = c; refresh(); }), c));
            }
            var vsyncRow = Row(parent);
            var vsync = Choice(vsyncRow, () => { FrameSettings.VSync = !FrameSettings.VSync; refresh(); });
            refresh = () =>
            {
                fpsTitle.text = Loc.T("settings.fps");
                foreach (var (b, cap) in caps)
                {
                    b.text = cap > 0 ? cap.ToString() : Loc.T("settings.fps_unlimited");
                    b.EnableInClassList("btn-selected", FrameSettings.FpsCap == cap);
                }
                vsync.text = Loc.T(FrameSettings.VSync ? "settings.vsync_on" : "settings.vsync_off");
                vsync.EnableInClassList("btn-selected", FrameSettings.VSync);
            };
            refresh();
            return refresh;
        }
    }
}
