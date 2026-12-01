using System;
using UnityEngine;

namespace PulseFactor
{
    // Combate do jogador: travamento de armas (U), invulnerabilidade docado/em dobra, morte (nave some,
    // controles travam) e volta pelo seguro.
    public class PlayerCombat : MonoBehaviour
    {
        public PlayerContext Player;
        public ShipHealth Health;
        public WeaponSystem Weapons;

        public bool Dead { get; private set; }
        public event Action Died;

        void Start()
        {
            Health.Destroyed += OnDestroyed;
            Health.Damaged += OnDamaged;
            Player.Input.OnToggleWeapons += ToggleWeapons;
            Player.Input.OnFirePrimary += pressed => { if (pressed) WarnIfLocked(FireGroup.Primary); };
            Player.Input.OnFireSecondary += pressed => { if (pressed) WarnIfLocked(FireGroup.Secondary); };
            Player.Input.OnFireTertiary += pressed => { if (pressed) WarnIfLocked(FireGroup.Tertiary); };
        }

        float lockedWarnUntil;

        // Tentou atirar com os encaixes travados: aviso laranja no feed (no maximo a cada 2 s).
        void WarnIfLocked(FireGroup group)
        {
            if (Dead || Weapons.Armed || Busy || UnityEngine.Cursor.lockState != CursorLockMode.Locked) return;
            if (Weapons.Loadout == null || !Weapons.Loadout.HasAnyInGroup(group)) return;
            if (Time.unscaledTime < lockedWarnUntil) return;
            lockedWarnUntil = Time.unscaledTime + 2f;
            GameMessages.Post("msg.weapons_locked_fire");
        }

        // Levar tiro atrasa o aquecimento da dobra (regra da dobra).
        void OnDamaged(float amount, ShipHealth by)
        {
            if (Player.Warp) Player.Warp.OnDamage();
        }

        void OnDestroy()
        {
            if (Health) { Health.Destroyed -= OnDestroyed; Health.Damaged -= OnDamaged; }
            if (Player?.Input) Player.Input.OnToggleWeapons -= ToggleWeapons;
        }

        bool Busy => Player.Docking.Current != DockingAutopilot.Phase.Free && Player.Docking.Current != DockingAutopilot.Phase.Authorized;
        bool Warping => Player.Warp && Player.Warp.Drive.State == WarpState.Active; // aquecendo ainda leva dano (e atrasa)

        void ToggleWeapons()
        {
            if (Dead || Busy) return;
            if (!Weapons.HasAnyWeapon()) { HudNotice.Show("notice.no_weapons", 3f); return; }
            Weapons.Armed = !Weapons.Armed;
            HudNotice.Show(Weapons.Armed ? "notice.weapons_armed" : "notice.weapons_locked", 2.5f);
        }

        void Update()
        {
            if (Dead) return;
            StatusFeed();
            // Seguro na dobra e docado (decisao do autor: "seguro em dobra").
            Health.Invulnerable = Busy || Warping;
            if (Busy || Warping) Weapons.Armed = false;
        }

        void OnDestroyed(ShipHealth killer)
        {
            if (Dead) return;
            Dead = true;
            Weapons.Armed = false;
            Player.Ship.ControlsLocked = true;
            Player.Ship.Stop();
            // Explosao em camadas (pacote visual 6) antes de esconder a nave: os destrocos sao copias do casco.
            ShipExplosion.Spawn(Player.Ship.gameObject, Health.Velocity, new Color(1f, 0.55f, 0.2f));
            SetVisible(false);
            Died?.Invoke();
        }

        // ---------- Estado da nave no feed (cores em FeedTones) ----------

        static readonly float[] HullBands = { 0.75f, 0.5f, 0.25f, 0.05f };
        float lastShield = -1f, lastHull = -1f, lastCargo = -1f;
        bool shieldWasDown, shieldRegenAnnounced;

        void StatusFeed()
        {
            var s = Health.State;
            if (lastShield < 0f) { lastShield = s.Shield; lastHull = s.HullFraction; lastCargo = CargoFraction(); return; }

            // Escudos: esgotados (laranja), regenerando (azul), prontos (verde).
            if (s.Shield <= 0f && lastShield > 0f && s.MaxShield > 0f) { GameMessages.Post("msg.shields_down"); shieldWasDown = true; }
            if (s.Shield > lastShield && s.Shield < s.MaxShield && !shieldRegenAnnounced)
            {
                GameMessages.Post("msg.shields_regen");
                shieldRegenAnnounced = true;
            }
            if (s.Shield >= s.MaxShield && lastShield < s.MaxShield && (shieldRegenAnnounced || shieldWasDown))
            {
                GameMessages.Post("msg.shields_ready");
                shieldRegenAnnounced = shieldWasDown = false;
            }
            if (s.Shield < lastShield) shieldRegenAnnounced = false; // levou dano de novo
            lastShield = s.Shield;

            // Casco: 75/50/25/5% (vermelho); de volta a 100% (verde).
            float hull = s.HullFraction;
            foreach (var band in HullBands)
                if (hull <= band && lastHull > band) GameMessages.Post("msg.hull_level", Mathf.RoundToInt(band * 100));
            if (hull >= 0.999f && lastHull < 0.999f) GameMessages.Post("msg.hull_full");
            lastHull = hull;

            // Armazenamento: 75% e cheio (azul).
            float cargo = CargoFraction();
            if (cargo >= 0.75f && lastCargo < 0.75f && cargo < 1f) GameMessages.Post("msg.cargo_75");
            if (cargo >= 1f && lastCargo < 1f) GameMessages.Post("msg.cargo_full");
            lastCargo = cargo;
        }

        float CargoFraction() => Player.Ship.Cargo != null ? Player.Ship.Cargo.LoadFraction : 0f;

        // Volta da morte (chamado depois de reposicionar a nave na estacao).
        public void Revive()
        {
            Dead = false;
            Health.State.RestoreAll();
            lastShield = -1f; // nao anunciar a restauracao
            Weapons.Energy.Fill();
            Weapons.Loadout?.RefillAmmo();
            SetVisible(true);
        }

        void SetVisible(bool on)
        {
            var v = Player.Visual;
            foreach (var part in new[] { v.Cockpit, v.Body, v.Tail, v.WingL, v.WingR })
                if (part) part.gameObject.SetActive(on);
            var col = GetComponent<Collider>();
            if (col) col.enabled = on;
        }
    }
}
