using UnityEngine;

namespace PulseFactor
{
    // Ciclo de anuncios (pedido do autor, 2026-11-28): a lista que uma moldura passa, horizontal e vertical. Em vez de
    // um prefab de painel por corporacao, um prefab por moldura com o ciclo escolhido no inspetor (AdBoard.cycle).
    // Os ciclos prontos saem do editor (PulseFactor > Generate Worlds Ad Frames) com a cor media de cada anuncio.
    [CreateAssetMenu(menuName = "PulseFactor/Ad Cycle", fileName = "AdCycle_")]
    public class AdCycle : ScriptableObject
    {
        public string label;
        public Texture2D[] wide = new Texture2D[0];
        public Color[] wideTints = new Color[0];
        public Texture2D[] tall = new Texture2D[0];
        public Color[] tallTints = new Color[0];
        public bool pirate;          // tela com defeito (covis piratas)
        public float interval = 16f;
    }
}
