using UnityEngine;

namespace PulseFactor
{
    // Giroflex das estacoes: gira o farol (luz de spot + lampada) em volta do eixo Y; Blink = pisca em vez de girar
    // (luzes de navegacao). Sobrevive a limpeza de scripts do kit (ShipModelSetup.KeptScripts).
    public class BeaconSpin : MonoBehaviour
    {
        public float DegreesPerSecond = 220f;
        public bool Blink;
        public float BlinkPeriod = 1.2f;

        Light lamp;
        Renderer bulb;
        float phase;

        void Awake()
        {
            lamp = GetComponentInChildren<Light>(true);
            bulb = GetComponentInChildren<Renderer>(true);
            phase = Random.value * 10f; // nao piscam todos juntos
        }

        void Update()
        {
            if (!Blink)
            {
                transform.Rotate(0f, DegreesPerSecond * Time.deltaTime, 0f, Space.Self);
                return;
            }
            bool on = Mathf.Repeat(Time.time + phase, BlinkPeriod) < BlinkPeriod * 0.35f;
            if (lamp) lamp.enabled = on;
            if (bulb) bulb.enabled = on;
        }
    }
}
