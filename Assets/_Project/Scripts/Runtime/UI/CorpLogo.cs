using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Logos das corporacoes (Docs/Art/make_identity.py): colorido no terminal da estacao; branco tingido com o
    // fosforo nas telas monocromaticas (HUD, mapa, cabine).
    public static class CorpLogo
    {
        static readonly Dictionary<string, Texture2D> cache = new();

        public static Texture2D Texture(string corpId, bool mono)
        {
            if (string.IsNullOrEmpty(corpId)) return null;
            string key = "Corps/corp_" + corpId + (mono ? "_mono" : "");
            if (!cache.TryGetValue(key, out var tex))
            {
                tex = Resources.Load<Texture2D>(key);
                cache[key] = tex;
            }
            return tex;
        }

        public static Image Create(float size, string cls = "corp-logo")
        {
            var img = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            img.AddToClassList(cls);
            img.style.width = size;
            img.style.height = size;
            img.style.flexShrink = 0;
            return img;
        }

        // Mostra o logo da corporacao (ou esconde, se nao houver). mono: tinge com a cor do tema.
        public static void Show(Image img, string corpId, bool mono)
        {
            var tex = Texture(corpId, mono);
            img.image = tex;
            img.style.display = tex ? DisplayStyle.Flex : DisplayStyle.None;
            img.tintColor = mono ? (UiTheme.Crt ? UiTheme.Ink : new Color(0.85f, 0.92f, 1f)) : Color.white;
        }
    }
}
