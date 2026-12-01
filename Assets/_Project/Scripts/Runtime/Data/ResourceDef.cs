using UnityEngine;
using UnityEngine.Localization;

namespace PulseFactor
{
    [CreateAssetMenu(menuName = "PulseFactor/Resource")]
    public class ResourceDef : ScriptableObject
    {
        public string id;
        public LocalizedString displayName;
        public int basePrice = 10;
        // Ilegal (ALPHA 2: a Smoosh): patrulhas que escaneiam a carga multam e confiscam.
        public bool illegal;
        // Minerio: quanto um asteroide rende (t), com +-30% (tabela do autor, 2026-12-01). 0 = usa a faixa do campo.
        public int asteroidYield;
    }
}
