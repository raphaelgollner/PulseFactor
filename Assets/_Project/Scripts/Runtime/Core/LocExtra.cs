using System.Collections.Generic;

namespace PulseFactor
{
    // Textos novos que ainda nao foram para as String Tables (chave -> pt-BR, en). O Loc consulta aqui
    // primeiro, entao eles funcionam sem regerar as tabelas; ao regerar, podem migrar para o LocalizationSeed.
    public static class LocExtra
    {
        static readonly Dictionary<string, (string pt, string en)> strings = new()
        {
            ["hud.g_shield"] = ("ESCUDO", "SHIELD"),
            ["hud.g_hull"] = ("CASCO", "HULL"),
            ["hud.g_boost"] = ("BOOST", "BOOST"),
            ["hud.g_energy"] = ("ENERGIA", "ENERGY"),
            ["hud.group_primary"] = ("LMB", "LMB"),
            ["hud.group_secondary"] = ("RMB", "RMB"),
            ["hud.cargo_short"] = ("CARGA", "CARGO"),
            ["hud.credits_short"] = ("{0} cr", "{0} cr"),
            ["hud.landing"] = ("POUSO AUTOMÁTICO", "AUTOMATIC LANDING"),

            ["settings.volume"] = ("VOLUME GERAL", "MASTER VOLUME"),
            ["settings.volume_sfx"] = ("EFEITOS", "EFFECTS"),
            ["settings.volume_ui"] = ("INTERFACE", "INTERFACE"),

            ["terminal.ship"] = ("NAVE", "SHIP"),
            ["terminal.hangar"] = ("HANGAR", "HANGAR"),
        };

        public static bool TryGet(string key, bool english, out string text)
        {
            if (strings.TryGetValue(key, out var s))
            {
                text = english ? s.en : s.pt;
                return true;
            }
            text = null;
            return false;
        }
    }
}
