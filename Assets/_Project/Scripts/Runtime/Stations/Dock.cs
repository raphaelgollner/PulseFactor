using UnityEngine;

namespace PulseFactor
{
    // Plataforma de pouso. Numero holografico sempre visivel; seta azul so quando a doca e a sua.
    public class Dock : MonoBehaviour
    {
        public int index;
        public DockSize size;
        public float padSize = 44f;
        public Transform ApproachPoint;
        public Transform LandingPoint;
        // Hangar fechado (2026-11-27): ponto do lado de fora da porta, de frente para fora. Com ele o pouso entra
        // reto pela porta e a decolagem sai de re, sem subir.
        public Transform Mouth;
        public GameObject Marker; // seta azul translucida

        public int Number => index + 1;

        public void SetHighlighted(bool on)
        {
            if (Marker) Marker.SetActive(on);
        }
    }

    // Alvo de navegacao que aponta para uma doca (usado pelo HUD depois da autorizacao).
    public class DockTarget : ITargetable
    {
        readonly Dock dock;

        public DockTarget(Dock dock) { this.dock = dock; }

        public Station Station => dock ? dock.GetComponentInParent<Station>() : null;

        public bool IsAlive => dock && dock.LandingPoint;

        public WorldPosition Position
        {
            get
            {
                var o = FloatingOrigin.Instance;
                return o && IsAlive ? o.ToWorld(dock.LandingPoint.position) : default;
            }
        }

        public string DisplayId => "dock_" + dock.Number;
        public TargetKind Kind => TargetKind.Station;
    }

    // Faz o objeto sempre olhar para a camera (numeros holograficos).
    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, cam.transform.up);
        }
    }

    // Guia de pouso: os chevrons acendem um de cada vez, de cima para baixo; as cantoneiras pulsam.
    public class ChevronBlink : MonoBehaviour
    {
        public LineRenderer[] Lines;
        public readonly System.Collections.Generic.List<LineRenderer> Extra = new();
        public float period = 1.1f;

        void Update()
        {
            var ink = UiTheme.Ink;
            float t = Time.time / period;
            for (int i = 0; i < Lines.Length; i++)
            {
                if (!Lines[i]) continue;
                // A fase anda de cima (ultimo) para baixo (primeiro).
                float phase = Mathf.Repeat(t - (Lines.Length - 1 - i) / (float)Lines.Length, 1f);
                float a = Mathf.Lerp(0.18f, 1f, Mathf.Clamp01(1f - phase * 2.2f));
                var c = new Color(ink.r, ink.g, ink.b, a);
                Lines[i].startColor = Lines[i].endColor = c;
            }
            float pulse = 0.55f + 0.35f * Mathf.Sin(Time.time * 3f);
            foreach (var l in Extra)
                if (l) l.startColor = l.endColor = new Color(ink.r, ink.g, ink.b, pulse);
        }
    }

    // Seta flutuando sobre a doca, subindo e descendo.
    public class Bob : MonoBehaviour
    {
        public float amplitude = 6f;
        public float speed = 1.6f;
        Vector3 basePos;

        void Awake() => basePos = transform.localPosition;
        void Update() => transform.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * speed) * amplitude);
    }
}
