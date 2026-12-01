using UnityEngine;

namespace PulseFactor
{
    // Luz de ambiente da cabine (pedido do autor, 2026-11-26): como as luzes de um servidor, pulsa devagar entre
    // um minimo e a intensidade cheia. So acende na visao do cockpit da nave do jogador (AssembledShip.HideGlass).
    [RequireComponent(typeof(Light))]
    public class CabinLight : MonoBehaviour
    {
        public float intensity = 0.6f;
        public float period = 3f;     // segundos por pulso
        public float minimum = 0.35f; // fracao da intensidade no fundo do pulso
        public float phase;           // 0..1, para as luzes nao pulsarem juntas

        Light lamp;

        void Awake() => lamp = GetComponent<Light>();

        void Update()
        {
            if (!lamp || !lamp.enabled) return;
            float wave = 0.5f + 0.5f * Mathf.Sin((Time.time / Mathf.Max(0.1f, period) + phase) * Mathf.PI * 2f);
            lamp.intensity = intensity * Mathf.Lerp(minimum, 1f, wave);
        }
    }
}
