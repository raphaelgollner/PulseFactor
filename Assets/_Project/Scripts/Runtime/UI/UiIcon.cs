using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Icones das funcoes (Docs/Art/make_icons.py), tingidos com as cores da marca pela folha de estilo
    // (classes ui-icon-c1..c4: creme, amarelo, laranja, vermelho). Em botao ativo ou com o mouse em cima,
    // o icone inverte para a cor do fundo, como o texto.
    public static class UiIcon
    {
        static readonly Dictionary<string, Texture2D> cache = new();

        public static Texture2D Texture(string name)
        {
            if (!cache.TryGetValue(name, out var tex))
            {
                tex = Resources.Load<Texture2D>("Icons/" + name);
                cache[name] = tex;
            }
            return tex;
        }

        // Icone a esquerda do texto de um botao/aba (abre espaco com a classe has-icon).
        public static VisualElement Add(VisualElement target, string name, int color)
        {
            var tex = Texture(name);
            if (target == null || !tex) return null;
            var icon = target.Q(className: "ui-icon");
            if (icon == null)
            {
                icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("ui-icon");
                target.Add(icon);
                target.AddToClassList("has-icon");
            }
            for (int i = 1; i <= 4; i++) icon.RemoveFromClassList("ui-icon-c" + i);
            icon.AddToClassList("ui-icon-c" + Mathf.Clamp(color, 1, 4));
            icon.style.backgroundImage = tex;
            return icon;
        }
    }
}
