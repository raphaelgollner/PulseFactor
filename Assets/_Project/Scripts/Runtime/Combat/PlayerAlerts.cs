using UnityEngine;

namespace PulseFactor
{
    // Alertas da nave do jogador: escudo 75/50/25/0%, casco 75/50/25/5%, zona de armisticio e pedido de socorro.
    public class PlayerAlerts : MonoBehaviour
    {
        public PlayerContext Player;

        static readonly int[] ShieldMarks = { 75, 50, 25, 0 };
        static readonly int[] HullMarks = { 75, 50, 25, 5 };
        float lastShield = 100f, lastHull = 100f;
        bool inArmistice;

        void Start() => CriticalAlerts.Clear();

        void Update()
        {
            if (Player == null || !Player.Ship) return;
            var hp = Player.Health ? Player.Health.State : null;
            if (hp != null)
            {
                float shield = hp.ShieldFraction * 100f, hull = hp.HullFraction * 100f;
                foreach (var m in ShieldMarks)
                    if (lastShield > m && shield <= m) { CriticalAlerts.Flash(m == 0 ? "alert.shield_down" : "alert.shield", true, 4f, m); break; }
                foreach (var m in HullMarks)
                    if (lastHull > m && hull <= m) { CriticalAlerts.Flash("alert.hull", true, 4f, m); break; }
                lastShield = shield;
                lastHull = hull;
            }

            bool docked = Player.Docking && Player.Docking.Current == DockingAutopilot.Phase.Docked;
            bool zone = !docked && Armistice.Contains(Player.Ship.transform.position);
            if (zone != inArmistice)
            {
                inArmistice = zone;
                if (zone) HudNotice.Show("alert.armistice_in", 4f);
                else GameMessages.Post("alert.armistice_out");
            }
            // O bloqueio de massa ja aparece no painel direito (linha Dobra): no central so o armisticio (2026-11-28).
            CriticalAlerts.Set("armistice", zone, "alert.armistice", false);
            CriticalAlerts.Set("rescue", Player.NeedsRescue, "alert.rescue", true);
        }
    }
}
