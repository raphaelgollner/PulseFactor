using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // F9: menu de desenvolvimento para testes: creditos, combustivel, nave (escudo, casco, municao), dobra,
    // teleporte para qualquer setor (perto do portal de chegada), reputacao, multas e dividas.
    [RequireComponent(typeof(UIDocument))]
    public class DebugMenu : MonoBehaviour
    {
        public PlayerContext Player;
        public GalaxyDef Galaxy; // setores do teleporte (posto antes de ativar o menu)
        public Func<bool> ShouldLockCursorOnClose = () => true;

        static readonly string[] Corps = { "nova", "magna", "atlas", "federation" };
        static readonly long[] Amounts = { 1000, 10000, 100000, 1000000 };

        VisualElement root;
        Label title, credits, perf, fuel, ship, warp, debts, frameInfo, huntInfo, teleport;
        readonly Label[] corpLabels = new Label[Corps.Length];
        float fps, perfTimer;
        int frames;
        Button zero, close;

        public bool IsOpen { get; private set; }

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            UiTheme.Apply(root);
            UiSounds.Attach(root);

            var box = new VisualElement();
            box.AddToClassList("debug-box");
            box.style.maxHeight = Length.Percent(85);
            box.style.width = 720;
            box.style.backgroundColor = UiTheme.Bg;
            root.Add(box);
            UiTheme.CloseX(box, Close);
            title = Lbl(box, "pause-title");
            perf = Lbl(box, "label");
            var scroll = new ScrollView();
            scroll.style.flexShrink = 1;
            box.Add(scroll);

            // Creditos.
            credits = Lbl(scroll, "label");
            var add = Row(scroll);
            foreach (var a in Amounts) Btn(add, "+" + a.ToString("N0"), () => Player.Wallet.Add(a));
            var remove = Row(scroll);
            foreach (var a in Amounts) Btn(remove, "−" + a.ToString("N0"), () => Player.Wallet.TrySpend(Math.Min(a, Player.Wallet.Credits)));
            zero = Btn(Row(scroll), "", () => Player.Wallet.TrySpend(Player.Wallet.Credits));
            zero.AddToClassList("btn-danger");

            // Combustivel.
            fuel = Lbl(scroll, "label");
            var fuelRow = Row(scroll);
            Btn(fuelRow, "0%", () => Tank()?.SetAmount(0f));
            Btn(fuelRow, "−25%", () => { var t = Tank(); t?.SetFraction(t.Fraction - 0.25f); });
            Btn(fuelRow, "+25%", () => { var t = Tank(); t?.SetFraction(t.Fraction + 0.25f); });
            Btn(fuelRow, "100%", () => Tank()?.Fill());

            // Nave: escudo, casco, municao.
            ship = Lbl(scroll, "label");
            var hp = Row(scroll);
            Btn(hp, Loc.T("debug.shield_zero"), () => Player.Health?.State.SetShield(0f));
            Btn(hp, Loc.T("debug.hull_down"), () => { var s = Player.Health?.State; s?.SetHull(s.Hull - s.MaxHull * 0.25f); });
            Btn(hp, Loc.T("debug.repair_all"), () => Player.Health?.State.RestoreAll());
            var ammo = Row(scroll);
            Btn(ammo, Loc.T("debug.ammo_zero"), () => { if (Player.Weapons?.Loadout != null) foreach (var s in Player.Weapons.Loadout.slots) s.ammo = 0; });
            Btn(ammo, Loc.T("debug.ammo_full"), () => Player.Weapons?.Loadout?.RefillAmmo());

            // Dobra.
            warp = Lbl(scroll, "label");
            Btn(Row(scroll), Loc.T("debug.warp_ready"), () => Player.Warp?.Drive.ClearCooldown());

            // Teleporte (pedido do autor, 2026-11-26): um botao por setor; a nave aparece perto do portal.
            teleport = Lbl(scroll, "label");
            var tp = Row(scroll);
            tp.style.flexWrap = Wrap.Wrap;
            if (Galaxy != null)
                foreach (var s in Galaxy.sectors)
                {
                    var sector = s;
                    if (sector && sector.bodies.Count > 0 && sector.gates.Count > 0)
                        Btn(tp, Loc.T("body." + sector.bodies[0].id), () => Teleport(sector));
                }

            // Reputacao e multas por corporacao.
            for (int i = 0; i < Corps.Length; i++)
            {
                string corp = Corps[i];
                corpLabels[i] = Lbl(scroll, "label");
                var r = Row(scroll);
                Btn(r, "−10", () => Player.Contracts?.Reputation?.Change(corp, -10));
                Btn(r, "−1", () => Player.Contracts?.Reputation?.Change(corp, -1));
                Btn(r, "+1", () => Player.Contracts?.Reputation?.Change(corp, 1));
                Btn(r, "+10", () => Player.Contracts?.Reputation?.Change(corp, 10));
                Btn(r, Loc.T("debug.fine_add"), () => Player.Fines.Add(corp, LawRules.AssaultFine, NearestStationId()));
                Btn(r, Loc.T("debug.fine_clear"), () => Player.Fines.Remove(corp));
            }

            // Dividas do socorro.
            debts = Lbl(scroll, "label");
            var d = Row(scroll);
            Btn(d, Loc.T("debug.debt_add"), () =>
            {
                var id = NearestStationId();
                if (id != null) Player.Debts.Add(id, Player.Sectors && Player.Sectors.Current ? Player.Sectors.Current.id : null, 500);
            });
            Btn(d, Loc.T("debug.debt_clear"), () => Player.Debts.Clear());

            // Caca a piratas e permissao de abate.
            huntInfo = Lbl(scroll, "label");
            var hunt = Row(scroll);
            Btn(hunt, Loc.T("debug.permit_on"), () => Player.Contracts?.Reputation?.Set(HuntRules.PermitCorp, HuntRules.PermitReputation));
            Btn(hunt, Loc.T("debug.permit_off"), () => Player.Contracts?.Reputation?.Set(HuntRules.PermitCorp, HuntRules.PermitReputation - 1));
            Btn(hunt, Loc.T("debug.hunt_new"), () =>
            {
                var id = NearestStationId();
                var c = id != null && Player.Contracts ? Player.Contracts.DebugHunt(id) : null;
                GameMessages.Post(c != null ? "msg.contract_accepted" : "debug.hunt_none", c != null ? ContractService.Describe(c) : "");
            });
            Btn(hunt, Loc.T("debug.hunt_finish"), () =>
            {
                var log = Player.Contracts ? Player.Contracts.Log : null;
                var c = log != null ? System.Linq.Enumerable.FirstOrDefault(log.Active, x => x.type == ContractType.Hunt) : null;
                if (c == null) return;
                while (!log.RecordHuntKill(c.id, Player.Wallet, Player.Contracts.Reputation)) { }
            });

            // Fisica e quadros (teste de desempenho).
            frameInfo = Lbl(scroll, "label");
            var rates = Row(scroll);
            foreach (var hz in FrameSettings.PhysicsRates) Btn(rates, Loc.T("debug.physics_hz", hz), () => FrameSettings.PhysicsHz = hz);
            foreach (var cap in FrameSettings.FpsCaps) Btn(rates, cap > 0 ? Loc.T("debug.fps_cap", cap) : Loc.T("debug.fps_free"), () => FrameSettings.FpsCap = cap);

            close = Btn(Row(box), "", Close);
            root.style.display = DisplayStyle.None;
        }

        FuelTank Tank() => Player?.Fuel ? Player.Fuel.Tank : null;

        // Leva a nave ao setor, saindo do primeiro portal dele (como quem acabou de saltar). Docado ou em dobra,
        // nao vai: pede para decolar / sair da dobra antes.
        void Teleport(SectorDef sector)
        {
            if (!Player.Sectors || !Player.Ship) return;
            bool docked = Player.Docking && Player.Docking.Current != DockingAutopilot.Phase.Free && Player.Docking.Current != DockingAutopilot.Phase.Authorized;
            bool warping = Player.Warp && Player.Warp.Drive.State != WarpState.Idle;
            if (docked || warping) { GameMessages.Post("debug.teleport_blocked"); return; }
            Player.Ship.Stop();
            Player.Sectors.Jump(sector, sector.gates[0].id);
            Player.Ship.Stop();
            Close();
        }

        string NearestStationId()
        {
            if (Player.Docking && Player.Docking.Station) return Player.Docking.Station.DisplayId;
            Station best = null;
            float bestDist = float.MaxValue;
            foreach (var s in Player.Sectors.Stations)
            {
                if (!s) continue;
                float dist = s.DistanceTo(Player.Ship.transform.position);
                if (dist < bestDist) { bestDist = dist; best = s; }
            }
            return best ? best.DisplayId : null;
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            {
                if (IsOpen) Close();
                else Open();
            }
            frames++;
            perfTimer += Time.unscaledDeltaTime;
            if (perfTimer >= 0.5f) { fps = frames / perfTimer; frames = 0; perfTimer = 0f; }
            if (IsOpen) Refresh();
        }

        public void Open()
        {
            if (Player == null) return;
            IsOpen = true;
            root.style.display = DisplayStyle.Flex;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        public void Close()
        {
            IsOpen = false;
            root.style.display = DisplayStyle.None;
            if (ShouldLockCursorOnClose())
            {
                UnityEngine.Cursor.lockState = CursorLockMode.Locked;
                UnityEngine.Cursor.visible = false;
            }
        }

        void Refresh()
        {
            title.text = Loc.T("debug.title");
            credits.text = Loc.T("hud.credits", Player.Wallet.Credits.ToString("N0"));
            zero.text = Loc.T("debug.zero");
            close.text = Loc.T("debug.close");
            perf.text = Loc.T("debug.perf", Mathf.RoundToInt(fps), ShipController.All.Count - 1, Mathf.RoundToInt(1f / Time.fixedDeltaTime));
            var t = Tank();
            fuel.text = Loc.T("debug.fuel", t != null ? Mathf.RoundToInt(t.Fraction * 100f) : 0, t != null ? Mathf.RoundToInt(t.Amount) : 0);
            var s = Player.Health ? Player.Health.State : null;
            ship.text = Loc.T("debug.ship", s != null ? Mathf.RoundToInt(s.ShieldFraction * 100f) : 0, s != null ? Mathf.RoundToInt(s.HullFraction * 100f) : 0);
            warp.text = Loc.T("debug.warp", Player.Warp ? Mathf.CeilToInt(Player.Warp.Drive.Cooldown) : 0);
            teleport.text = Loc.T("debug.teleport");
            for (int i = 0; i < Corps.Length; i++)
                corpLabels[i].text = Loc.T("debug.corp", Loc.T("corp." + Corps[i]), Player.ReputationWith(Corps[i]), Player.Fines.Owed(Corps[i]).ToString("N0"));
            long owed = 0;
            foreach (var e in Player.Debts.All) owed += e.amount;
            debts.text = Loc.T("debug.debts", owed.ToString("N0"));
            var fed = Player.ReputationWith(HuntRules.PermitCorp);
            huntInfo.text = Loc.T("debug.hunt", Loc.T(HuntRules.HasPermit(fed) ? "debug.yes" : "debug.no"), fed);
            frameInfo.text = Loc.T("debug.frames", FrameSettings.PhysicsHz, FrameSettings.FpsCap > 0 ? FrameSettings.FpsCap.ToString() : Loc.T("debug.fps_free"));
        }

        static VisualElement Row(VisualElement parent)
        {
            var e = new VisualElement();
            e.AddToClassList("pause-row");
            parent.Add(e);
            return e;
        }

        static Label Lbl(VisualElement parent, string cls)
        {
            var l = new Label();
            l.AddToClassList(cls);
            parent.Add(l);
            return l;
        }

        static Button Btn(VisualElement parent, string text, Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("btn");
            b.AddToClassList("pause-button");
            parent.Add(b);
            return b;
        }
    }
}
