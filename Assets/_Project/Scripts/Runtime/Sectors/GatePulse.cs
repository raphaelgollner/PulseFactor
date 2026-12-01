using UnityEngine;

namespace PulseFactor
{
    // Arquivo proprio (2026-11-30): dentro do GateModel.cs o Unity nao ligava o componente ao script e o brilho do
    // portal ficava como "script faltando" no prefab.
    // Brilho do portal pulsando devagar (escala e luz).
    public class GatePulse : MonoBehaviour
    {
        public float period = 3.2f, amount = 0.025f;
        public Light glowLight;
        public float lightIntensity = 4f;
        Vector3 baseScale;

        void Awake() => baseScale = transform.localScale;

        void Update()
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / period);
            transform.localScale = baseScale * (1f + amount * k);
            if (glowLight) glowLight.intensity = lightIntensity * (0.7f + 0.6f * k);
        }
    }
}
