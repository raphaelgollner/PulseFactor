using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Sons de interface para qualquer tela de UI Toolkit: passar o mouse e clicar em botoes.
    // Um Attach por raiz de documento (os eventos sobem ate ela).
    public static class UiSounds
    {
        public static void Attach(VisualElement root)
        {
            if (root == null) return;
            Button hovered = null;
            root.RegisterCallback<PointerOverEvent>(evt =>
            {
                var button = ButtonOf(evt.target);
                if (button == hovered) return;
                hovered = button;
                if (button != null && button.enabledInHierarchy) Sfx.Ui("ui_hover", 0.7f);
            });
            root.RegisterCallback<PointerLeaveEvent>(_ => hovered = null);
            root.RegisterCallback<ClickEvent>(evt =>
            {
                var button = ButtonOf(evt.target);
                if (button == null || !button.enabledInHierarchy) return;
                Sfx.Ui(button.ClassListContains("tab") || button.ClassListContains("panel-tab") ? "ui_tab" : "InterfaceClick");
            });
        }

        static Button ButtonOf(IEventHandler target)
        {
            var e = target as VisualElement;
            return e == null ? null : e as Button ?? e.GetFirstAncestorOfType<Button>();
        }

        // Linha "ROTULO  [slider]  80%" para um volume; devolve a acao que atualiza o texto (troca de idioma).
        public static System.Action AddVolumeRow(VisualElement parent, string labelKey, System.Func<float> get, System.Action<float> set)
        {
            var row = new VisualElement();
            row.AddToClassList("setting-row");
            parent.Add(row);
            var label = new Label();
            label.AddToClassList("setting-label");
            row.Add(label);
            var slider = new Slider(0f, 1f) { value = get() };
            slider.AddToClassList("setting-slider");
            row.Add(slider);
            var value = new Label();
            value.AddToClassList("setting-value");
            row.Add(value);
            void Refresh()
            {
                label.text = Loc.T(labelKey);
                value.text = Mathf.RoundToInt(slider.value * 100f) + "%";
            }
            slider.RegisterValueChangedCallback(evt =>
            {
                set(evt.newValue);
                Refresh();
            });
            Refresh();
            return Refresh;
        }

        // Os volumes do jogo (menu principal e menu do Esc).
        public static System.Action AddVolumeRows(VisualElement parent)
        {
            var a = AddVolumeRow(parent, "settings.volume", () => Sfx.Master, v => Sfx.Master = v);
            var b = AddVolumeRow(parent, "settings.volume_sfx", () => Sfx.Effects, v => Sfx.Effects = v);
            var c = AddVolumeRow(parent, "settings.volume_ui", () => Sfx.Interface, v => { Sfx.Interface = v; Sfx.Ui("InterfaceClick"); });
            var d = AddVolumeRow(parent, "settings.volume_music", () => MusicPlayer.Volume, v => MusicPlayer.Volume = v);
            return () => { a(); b(); c(); d(); };
        }
    }
}
