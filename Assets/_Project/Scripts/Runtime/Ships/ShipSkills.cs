using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Skills da nave do jogador (GDD 18.3, ALPHA 2): teclas 1/2/3 ligam as skills compradas no estaleiro, na ordem
    // escolhida la. Cada uma tem recarga; as de efeito duram alguns segundos (ver ShipModules). Nao funcionam docado
    // nem em dobra.
    public class ShipSkills : MonoBehaviour
    {
        public PlayerContext Player;

        public readonly List<SkillId> Equipped = new();
        readonly Dictionary<SkillId, float> cooldown = new();
        readonly Dictionary<SkillId, float> active = new();
        float baseRecharge = -1f;

        public void Refresh(ShipRecord record, ShipClassDef effective)
        {
            EndAll();
            Equipped.Clear();
            Equipped.AddRange(ShipModules.Equipped(record, effective ? effective.Base : null));
        }

        public float CooldownLeft(SkillId s) => cooldown.TryGetValue(s, out var t) ? Mathf.Max(0f, t) : 0f;
        public bool IsActive(SkillId s) => active.TryGetValue(s, out var t) && t > 0f;

        public void Use(int index)
        {
            if (index < 0 || index >= Equipped.Count) { GameMessages.Post("msg.skill_empty", index + 1); return; }
            var s = Equipped[index];
            if (Blocked()) { GameMessages.Post("msg.skill_blocked"); return; }
            if (CooldownLeft(s) > 0f) { GameMessages.Post("msg.skill_cooldown", Loc.T("skill." + s), Mathf.CeilToInt(CooldownLeft(s))); return; }
            cooldown[s] = ShipModules.Cooldown(s);
            switch (s)
            {
                case SkillId.ShieldRecharge:
                    var hp = Player.Health ? Player.Health.State : null;
                    if (hp != null) hp.SetShield(hp.Shield + hp.MaxShield * 0.6f);
                    break;
                case SkillId.WeaponOvercharge:
                    if (Player.Weapons)
                    {
                        var e = Player.Weapons.Energy;
                        if (baseRecharge < 0f) baseRecharge = e.Recharge;
                        e.Configure(e.Capacity, baseRecharge * 2f, e.Delay);
                        Player.Weapons.DamageScale = 1.5f;
                    }
                    active[s] = ShipModules.Duration(s);
                    break;
                case SkillId.EngineOvercharge:
                    if (Player.Ship && Player.Ship.Flight != null) Player.Ship.Flight.SpeedMultiplier = 2f;
                    active[s] = ShipModules.Duration(s);
                    break;
            }
            Sfx.Play("boost_start", 0.6f);
            GameMessages.Post("msg.skill_used", Loc.T("skill." + s));
        }

        bool Blocked()
        {
            var d = Player.Docking;
            bool docked = d && d.Current != DockingAutopilot.Phase.Free && d.Current != DockingAutopilot.Phase.Authorized;
            bool warping = Player.Warp && Player.Warp.Drive.State != WarpState.Idle;
            return docked || warping;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var s in ShipModules.Skills)
            {
                if (cooldown.ContainsKey(s)) cooldown[s] -= dt;
                if (!active.TryGetValue(s, out var t) || t <= 0f) continue;
                t -= dt;
                active[s] = t;
                if (t <= 0f || Blocked()) End(s);
            }
        }

        void End(SkillId s)
        {
            active[s] = 0f;
            switch (s)
            {
                case SkillId.WeaponOvercharge:
                    if (Player.Weapons)
                    {
                        var e = Player.Weapons.Energy;
                        if (baseRecharge >= 0f) e.Configure(e.Capacity, baseRecharge, e.Delay);
                        Player.Weapons.DamageScale = 1f;
                    }
                    baseRecharge = -1f;
                    break;
                case SkillId.EngineOvercharge:
                    if (Player.Ship && Player.Ship.Flight != null) Player.Ship.Flight.SpeedMultiplier = 1f;
                    break;
            }
        }

        void EndAll()
        {
            foreach (var s in ShipModules.Skills) if (IsActive(s)) End(s);
        }

        // HUD: "[1] RECARGA DE ESCUDO  PRONTA" / "... 23 s" / "... ATIVA 5 s".
        public string HudLine(int index)
        {
            if (index >= Equipped.Count) return null;
            var s = Equipped[index];
            string state = IsActive(s) ? Loc.T("hud.skill_active", Mathf.CeilToInt(active[s]))
                : CooldownLeft(s) > 0f ? Loc.T("hud.skill_wait", Mathf.CeilToInt(CooldownLeft(s))) : Loc.T("hud.skill_ready");
            return $"[{index + 1}] {Loc.T("skill." + s)}  {state}";
        }
    }
}
