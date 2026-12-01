using UnityEngine;

namespace PulseFactor
{
    // Portal de salto pronto (POLYGON, 2026-11-27, PolyGateFactory): a estrutura ja vem montada, girando e na
    // escala do jogo. O JumpGate usa o raio de abertura daqui em vez de medir o modelo do kit.
    public class GateModel : MonoBehaviour
    {
        public float openingRadius = 800f;
    }
}
