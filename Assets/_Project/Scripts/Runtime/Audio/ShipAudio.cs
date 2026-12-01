using UnityEngine;

namespace PulseFactor
{
    // Sons da nave do jogador: motor (acompanha acelerador e velocidade), boost, dobra, laser de mineracao,
    // docagem, dano e os avisos sonoros das mensagens do jogo.
    public class ShipAudio : MonoBehaviour
    {
        public PlayerContext Player;

        AudioSource engine, boost, warp, mining, station;
        float engineLevel, boostLevel, warpLevel, miningLevel, stationLevel;
        bool wasBoosting, alerting;
        float alertTimer;

        void Start()
        {
            engine = Sfx.Loop(gameObject, "engine_loop", false);
            boost = Sfx.Loop(gameObject, "boost_loop", false);
            warp = Sfx.Loop(gameObject, "warp_loop", false);
            mining = Sfx.Loop(gameObject, "mining_loop", false);
            station = Sfx.Loop(gameObject, "station_loop", false);

            if (Player == null) return;
            if (Player.Warp) Player.Warp.StateChanged += OnWarp;
            if (Player.Docking)
            {
                Player.Docking.Docked += OnDocked;
                Player.Docking.UndockStarted += OnUndock;
            }
            if (Player.Health)
            {
                Player.Health.Damaged += OnDamaged;
                Player.Health.Destroyed += OnDestroyed;
            }
            GameMessages.Posted += OnMessage;
        }

        void OnDestroy()
        {
            GameMessages.Posted -= OnMessage;
            if (Player == null) return;
            if (Player.Warp) Player.Warp.StateChanged -= OnWarp;
            if (Player.Docking)
            {
                Player.Docking.Docked -= OnDocked;
                Player.Docking.UndockStarted -= OnUndock;
            }
            if (Player.Health)
            {
                Player.Health.Damaged -= OnDamaged;
                Player.Health.Destroyed -= OnDestroyed;
            }
        }

        void OnWarp(WarpState state)
        {
            switch (state)
            {
                // Som de carga do autor (2026-11-28): na guiada ele ja comecou com 90% do alinhamento (Update); na
                // manual, que nao alinha, toca aqui.
                case WarpState.Charging: if (!chargeSoundPlayed) Sfx.Play("Dobra_Charging", 0.6f); chargeSoundPlayed = true; break;
                case WarpState.Idle: chargeSoundPlayed = false; break;
                case WarpState.Active: Sfx.Play("warp_enter", 0.5f); break;
                case WarpState.Exiting: Sfx.Play("warp_exit", 0.45f); break;
            }
        }

        // Pouso e decolagem com os sons novos do autor (2026-11-28).
        void OnDocked() => Sfx.Play("Ship_Land", 0.7f);
        void OnUndock() => Sfx.Play("Ship_Takeoff", 0.7f);

        void OnDamaged(float amount, ShipHealth by)
        {
            bool shielded = Player.Health.State.Shield > 0f;
            Sfx.Play(shielded ? "hit_shield" : "hit_hull", Mathf.Clamp(amount / 25f, 0.35f, 1f), Random.Range(0.92f, 1.08f));
        }

        void OnDestroyed(ShipHealth by) => Sfx.Play("explosion");

        // Avisos sonoros a partir das mensagens do jogo (compra, erro, alvo, saque, alertas).
        static void OnMessage(string key, object[] args)
        {
            if (key == null) return;
            if (key is "msg.bought" or "msg.sold" or "msg.repaired" or "msg.rearmed" or "msg.contract_completed") Sfx.Ui("ui_buy");
            else if (key.StartsWith("trade.") || key is "msg.contract_failed" or "msg.dock_denied" or "msg.dock_no_size" or "msg.warp_masslocked" or "msg.warp_no_target" or "msg.weapons_locked_fire") Sfx.Ui("ui_error");
            else if (key == "msg.target_selected") Sfx.Ui("target_lock");
            else if (key == "msg.loot_collected") Sfx.Ui("pickup");
            else if (key == "msg.gate_jump") Sfx.Play("Cross_Portal", 0.7f);
            else if (key is "msg.shields_down" or "msg.hull_level") Sfx.Ui("ui_alert");
        }

        bool chargeSoundPlayed;

        void Update()
        {
            if (Player == null || !Player.Ship || Player.Ship.Flight == null) return;
            // O som da dobra e mais longo que a carga: comeca quando faltam 10% do alinhamento (pedido do autor).
            if (Player.Warp && Player.Warp.Drive.State == WarpState.Aligning && Player.Warp.Drive.AlignProgress >= 0.9f && !chargeSoundPlayed)
            {
                Sfx.Play("Dobra_Charging", 0.6f);
                chargeSoundPlayed = true;
            }
            float dt = Time.deltaTime;
            var docking = Player.Docking;
            bool docked = docking && docking.Current == DockingAutopilot.Phase.Docked;
            bool warping = Player.Warp && Player.Warp.Drive.State == WarpState.Active;
            bool dead = Player.Combat && Player.Combat.Dead;

            // Motor: um fundo baixo sempre que a nave esta solta; cresce com acelerador e velocidade.
            var ship = Player.Ship;
            float max = Mathf.Max(1f, ship.Flight.EffectiveMaxSpeed(0f));
            float speed = Mathf.Clamp01(ship.Velocity.magnitude / max);
            float throttle = Mathf.Abs(ship.Input.throttle);
            float strafe = Mathf.Clamp01(ship.Input.strafe.magnitude) * 0.5f;
            float drive = Mathf.Clamp01(Mathf.Max(throttle, strafe) * 0.6f + speed * 0.5f);
            // Volumes baixos de proposito: sao sons continuos, ficam de fundo.
            float engineTarget = docked || dead || ship.ControlsLocked ? 0f : 0.05f + 0.2f * drive;
            if (warping) engineTarget = 0.08f;
            engineLevel = Mathf.Lerp(engineLevel, engineTarget, 1f - Mathf.Exp(-4f * dt));
            Sfx.SetLoop(engine, engineLevel, 0.9f + 0.2f * drive);

            bool boosting = Player.Boost && Player.Boost.Active && !dead;
            if (boosting && !wasBoosting) Sfx.Play("boost_start", 0.35f);
            wasBoosting = boosting;
            boostLevel = Mathf.Lerp(boostLevel, boosting ? 0.28f : 0f, 1f - Mathf.Exp(-(boosting ? 5f : 3f) * dt));
            Sfx.SetLoop(boost, boostLevel);

            warpLevel = Mathf.Lerp(warpLevel, warping ? 0.22f : 0f, 1f - Mathf.Exp(-2f * dt));
            float level = warping ? Player.Warp.Drive.Level : 1;
            Sfx.SetLoop(warp, warpLevel, 0.95f + 0.03f * level);

            bool firing = Player.Laser && Player.Laser.Firing && !dead;
            miningLevel = Mathf.Lerp(miningLevel, firing ? 0.5f : 0f, 1f - Mathf.Exp(-14f * dt));
            Sfx.SetLoop(mining, miningLevel);

            stationLevel = Mathf.Lerp(stationLevel, docked ? 0.35f : 0f, 1f - Mathf.Exp(-1.5f * dt));
            Sfx.SetLoop(station, stationLevel);

            // Alerta de proximidade: bipe a cada segundo enquanto durar.
            alerting = Player.Proximity && Player.Proximity.AlertActive;
            alertTimer -= dt;
            if (alerting && alertTimer <= 0f)
            {
                Sfx.Ui("ui_alert", 0.8f);
                alertTimer = 1f;
            }
        }
    }
}
