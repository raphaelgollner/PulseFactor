using UnityEngine;

namespace PulseFactor
{
    // Cores da customizacao (2026-11-27): propulsores so em ambar (padrao) ou ciano. A cor do propulsor fica no
    // canal "accent" da pintura (BlockPaint), sem mudar o save.
    public static class ShipPaint
    {
        public static readonly Color Amber = EngineTrails.Flame;
        public static readonly Color Cyan = new(0.3f, 0.85f, 1f);

        public static bool IsCyan(Color c) => c.b > c.r + 0.2f;

        public static Color Thruster(ShipBlueprint bp) =>
            bp?.paint != null && IsCyan(bp.paint.body.accent) ? Cyan : Amber;
    }
}
