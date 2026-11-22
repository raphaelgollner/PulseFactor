using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Medidores em arco dos dois lados da mira (terceira pessoa): a esquerda escudo (fora) e casco (dentro);
    // a direita boost (fora) e energia das armas (dentro). Enchem de baixo para cima, em segmentos.
    public class HudGauges : VisualElement
    {
        const int Segments = 14;
        const float Span = 58f, Gap = 1.3f, Width = 7f;
        const float OuterRadius = 172f, InnerRadius = 158f;

        static Color Track => UiTheme.T(new Color(0.55f, 0.75f, 0.85f, 0.14f));
        static Color ShieldColor => UiTheme.T(new Color(0.27f, 0.67f, 1f, 0.95f));
        static Color HullColor => UiTheme.T(new Color(1f, 0.62f, 0.25f, 0.95f));
        static Color HullLow => UiTheme.T(new Color(1f, 0.24f, 0.2f, 1f));
        static Color BoostColor => UiTheme.T(new Color(0.47f, 1f, 0.82f, 0.95f));
        static Color EnergyColor => UiTheme.T(new Color(1f, 0.67f, 0.24f, 0.95f));

        float shield = 1f, hull = 1f, boost = 1f, energy = 1f;

        public HudGauges()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("hud-gauges");
            generateVisualContent += Draw;
        }

        public void Set(float shieldFraction, float hullFraction, float boostFraction, float energyFraction)
        {
            if (Same(shield, shieldFraction) && Same(hull, hullFraction) && Same(boost, boostFraction) && Same(energy, energyFraction)) return;
            shield = Mathf.Clamp01(shieldFraction);
            hull = Mathf.Clamp01(hullFraction);
            boost = Mathf.Clamp01(boostFraction);
            energy = Mathf.Clamp01(energyFraction);
            MarkDirtyRepaint();
        }

        static bool Same(float a, float b) => Mathf.Abs(a - Mathf.Clamp01(b)) < 0.003f;

        void Draw(MeshGenerationContext ctx)
        {
            var center = contentRect.center;
            var p = ctx.painter2D;
            p.lineWidth = Width;
            p.lineCap = LineCap.Butt;
            Arc(p, center, OuterRadius, true, shield, ShieldColor);
            Arc(p, center, InnerRadius, true, hull, hull < 0.25f ? HullLow : HullColor);
            Arc(p, center, OuterRadius, false, boost, BoostColor);
            Arc(p, center, InnerRadius, false, energy, EnergyColor);
        }

        // Angulos do Painter2D: 0 = direita, crescem no sentido horario (y para baixo).
        static void Arc(Painter2D p, Vector2 center, float radius, bool left, float fraction, Color color)
        {
            float step = Span / Segments;
            for (int i = 0; i < Segments; i++)
            {
                // Segmento i contado de baixo para cima; [lo, hi] em graus crescentes.
                float lo, hi;
                if (left) { lo = 180f - Span / 2f + i * step + Gap / 2f; hi = lo + step - Gap; }
                else { hi = Span / 2f - i * step - Gap / 2f; lo = hi - step + Gap; }

                p.strokeColor = Track;
                p.BeginPath();
                p.Arc(center, radius, lo, hi);
                p.Stroke();

                float part = Mathf.Clamp01(fraction * Segments - i);
                if (part <= 0f) continue;
                p.strokeColor = color;
                p.BeginPath();
                if (left) p.Arc(center, radius, lo, lo + (hi - lo) * part);
                else p.Arc(center, radius, hi - (hi - lo) * part, hi);
                p.Stroke();
            }
        }
    }
}
