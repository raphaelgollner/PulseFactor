using System.Collections.Generic;

namespace PulseFactor
{
    // Textos novos que ainda nao foram para as String Tables (chave -> pt-BR, en). O Loc consulta aqui
    // primeiro, entao eles funcionam sem regerar as tabelas; ao regerar, podem migrar para o LocalizationSeed.
    public static class LocExtra
    {
        static readonly Dictionary<string, (string pt, string en)> strings = new()
        {
            // Vazio: os textos foram para o LocalizationSeed (2026-11-28). Coloque aqui so textos novos ate regerar.
        };

        public static bool TryGet(string key, bool english, out string text)
        {
            if (strings.TryGetValue(key, out var s))
            {
                text = english ? s.en : s.pt;
                return true;
            }
            // Plataformas de pouso (playtest 2026-11-28): so o numero, sem o tamanho ("Plataforma 01").
            if (key.StartsWith("target.dock_") && int.TryParse(key.Substring(12), out int pad))
            {
                text = (english ? "Pad " : "Plataforma ") + pad.ToString("00");
                return true;
            }
            text = null;
            return false;
        }
    }
}
