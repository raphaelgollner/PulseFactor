using System;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Configuracoes em abas (playtest 2026-11-25: os botoes de grafico vazavam texto): GRAFICOS (cor do fosforo,
    // filme CRT e curvatura, um botao por linha) e AUDIO (volumes). O idioma fica acima das abas.
    // Usado pelo menu principal e pelo menu do Esc.
    public static class SettingsTabs
    {
        static int current; // lembra a aba entre aberturas do menu

        public static void Add(VisualElement parent, out Action refreshVolumes)
        {
            var tabs = new VisualElement();
            tabs.AddToClassList("pause-row");
            tabs.AddToClassList("settings-tabs");
            parent.Add(tabs);
            var graphics = new VisualElement();
            var audio = new VisualElement();
            parent.Add(graphics);
            parent.Add(audio);
            UiTheme.AddThemeRow(graphics);
            GraphicsOptions.AddRows(graphics);
            refreshVolumes = UiSounds.AddVolumeRows(audio);

            var pages = new[] { graphics, audio };
            var keys = new[] { "settings.graphics", "settings.audio" };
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
                Select(current);
            }
            Loc.LanguageChanged += Refresh;
            Refresh();
        }
    }
}
