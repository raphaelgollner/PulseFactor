using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // HUD de tela (terceira pessoa) e "vidro" do cockpit (so mira, marcadores e arcos).
    [RequireComponent(typeof(UIDocument))]
    public class ScreenHud : MonoBehaviour
    {
        const int MaxMarkers = 24;
        const float MessageSeconds = 3.5f;

        public PlayerContext Player;

        VisualElement root, flight, bottomLeft, bottomRight, bottomCenter;
        HudGauges gauges;
        Label gaugeLeft, gaugeRight, weaponList;
        VisualElement targetPanel, targetShield, targetHull, targetBars, cargoFill, cineTop, cineBottom;
        Label targetName, targetInfo, landing;
        Image targetLogo;
        float weaponListTimer;
        WeaponChargeRing weaponRing;
        VisualElement leadMarker;
        Label weaponState;
        VisualElement reticle, centerDot, bracket, messages, targetIcon, targetTriangle;
        Label alert, notice;
        VisualElement contractList, routeMarker, routeArrow;
        Label routeLabel;
        readonly List<Label> contractLabels = new();
        Label credits, testMode, sector, speed, cruise, warp, cargo, slotLabel, skillLabel, targetLabel;
        readonly List<(VisualElement marker, Label label)> markers = new();
        readonly List<(Label label, float until)> messageItems = new();
        VisualElement arrow, topStack;
        bool cinematicNow;
        VisualElement guided, guidedAlign, guidedCharge, guidedAlignRow, guidedChargeRow, guidedCancel;
        Label guidedTitle, guidedAlignLabel, guidedChargeLabel, guidedInfo;
        public VisualElement HudLayer => flight;
        public VisualElement TopLayer => root;

        void OnEnable()
        {
            ShipHealth.PlayerHit -= OnPlayerHit;
            ShipHealth.PlayerHit += OnPlayerHit;
            var doc = GetComponent<UIDocument>();
            root = doc.rootVisualElement;
            root.Clear();
            UiTheme.Apply(root);
            root.pickingMode = PickingMode.Ignore;

            // "top" fica sempre visivel (mensagens, avisos, faixas de cinema); "hud" e a camada de voo.
            var top = Add(root, "hud-root");
            var hud = flight = Add(top, "hud-layer");

            gauges = new HudGauges();
            hud.Add(gauges);
            gaugeLeft = Text(hud, "gauge-label gauge-label-left");
            gaugeRight = Text(hud, "gauge-label gauge-label-right");

            credits = Text(hud, "label credits");
            testMode = Text(hud, "test-mode");
            sector = Text(hud, "sector");
            messages = Add(top, "messages");
            alert = Text(top, "alert");
            notice = Text(top, "notice");
            cineTop = Add(top, "cine-bar cine-bar-top");
            cineBottom = Add(top, "cine-bar cine-bar-bottom");
            landing = Text(top, "cine-label");

            targetPanel = Add(hud, "target-panel");
            targetLogo = CorpLogo.Create(30, "target-panel-logo");
            targetPanel.Add(targetLogo);
            targetName = Text(targetPanel, "target-panel-name");
            targetInfo = Text(targetPanel, "target-panel-info");
            targetBars = Add(targetPanel, "target-panel-bars");
            targetShield = Bar(targetBars, "bar-shield", "bar bar-thin");
            targetHull = Bar(targetBars, "bar-hull", "bar bar-thin");

            contractList = Add(hud, "contracts");
            for (int i = 0; i < 3; i++) contractLabels.Add(Text(contractList, "contract-line"));

            bottomCenter = Add(hud, "bottom-center");
            speed = Text(bottomCenter, "label label-big");
            cruise = Text(bottomCenter, "label label-small");
            warp = Text(bottomCenter, "label");

            bottomLeft = Add(hud, "bottom-left");
            weaponList = Text(bottomLeft, "weapon-list");
            var slot = Add(bottomLeft, "slot");
            slotLabel = Text(slot, "label");

            bottomRight = Add(hud, "bottom-right");
            cargo = Text(bottomRight, "label");
            cargoFill = Bar(bottomRight, "bar-cargo", "bar bar-cargo-track");
            var skill = Add(bottomRight, "slot slot-secondary");
            skillLabel = Text(skill, "label");

            for (int i = 0; i < MaxMarkers; i++)
            {
                var m = HudIcons.Create();
                hud.Add(m);
                var l = Text(hud, "marker-label");
                markers.Add((m, l));
            }
            bracket = Add(hud, "target-bracket");
            targetIcon = HudIcons.Create();
            hud.Add(targetIcon);
            targetTriangle = Add(hud, "target-tri");
            targetLabel = Text(hud, "label marker-label");
            arrow = Add(hud, "arrow");
            routeMarker = Add(hud, "route-marker");
            routeLabel = Text(hud, "label marker-label route-label");
            routeArrow = Add(hud, "arrow route-arrow");

            // Dobra guiada: duas barras (alinhamento e carga), visiveis no cockpit e em terceira pessoa.
            guided = Add(top, "guided");
            guidedTitle = Text(guided, "guided-title");
            guidedAlignRow = Add(guided, "guided-row");
            guidedAlignLabel = Text(guidedAlignRow, "guided-label");
            guidedAlign = Bar(guidedAlignRow, "guided-fill-align", "guided-bar");
            guidedChargeRow = Add(guided, "guided-row");
            guidedChargeLabel = Text(guidedChargeRow, "guided-label");
            guidedCharge = Bar(guidedChargeRow, "guided-fill-charge", "guided-bar");
            guidedInfo = Text(guided, "guided-info");
            guidedCancel = Bar(guided, "guided-fill-cancel", "guided-cancel");

            centerDot = Add(hud, "center-dot");
            reticle = Add(hud, "reticle");
            weaponRing = new WeaponChargeRing(); // carga das armas em volta da mira (cockpit e 3a pessoa)
            hud.Add(weaponRing);
            weaponState = Text(hud, "weapon-state");
            leadMarker = Add(hud, "lead-marker"); // onde atirar para acertar o alvo em movimento
            Add(leadMarker, "lead-marker-core");
            // Marcador de acerto (2026-11-28): quatro tracinhos em X em volta da mira quando o tiro pega.
            hitMarker = Add(hud, "hit-marker");
            foreach (var corner in new[] { "hm-tl", "hm-tr", "hm-bl", "hm-br" }) Add(hitMarker, "hm-tick " + corner);
            hitMarker.style.display = DisplayStyle.None;

            // Topo da tela (2026-11-24): alvo, dobra guiada, alerta, aviso e mensagens numa pilha so, sem encavalar.
            topStack = Add(top, "top-stack");
            topStack.Add(targetPanel);
            topStack.Add(guided);
            topStack.Add(alert);
            topStack.Add(notice);
            topStack.Add(messages);

            // Troca de camera no pouso/decolagem em primeira pessoa: por cima de tudo.
            viewSwitch = new ViewSwitchFx();
            root.Add(viewSwitch);

            GameMessages.Posted += OnMessage;
        }

        ViewSwitchFx viewSwitch;

        // Cobre a tela com o efeito de monitor e chama atCovered (a troca de camera) com ela coberta.
        public void PlayViewSwitch(string textKey, System.Action atCovered)
        {
            if (viewSwitch == null) { atCovered?.Invoke(); return; }
            viewSwitch.Play(Loc.T(textKey), atCovered);
        }

        void OnDisable()
        {
            GameMessages.Posted -= OnMessage;
            ShipHealth.PlayerHit -= OnPlayerHit;
        }

        // ---------- Acerto ----------

        VisualElement hitMarker;
        float hitUntil;

        // Tiro do jogador acertou: tique na mira e um "tic" curto; destruir pinta de vermelho e aumenta.
        void OnPlayerHit(ShipHealth target, float amount, bool shield, bool killed)
        {
            if (hitMarker == null) return;
            hitUntil = Time.unscaledTime + (killed ? 0.45f : 0.16f);
            hitMarker.EnableInClassList("hit-marker-shield", shield && !killed);
            hitMarker.EnableInClassList("hit-marker-kill", killed);
            hitMarker.style.display = DisplayStyle.Flex;
            Sfx.Ui("hit_marker", killed ? 0.9f : 0.5f);
        }

        void UpdateHitMarker()
        {
            if (hitMarker == null) return;
            bool on = Time.unscaledTime < hitUntil;
            hitMarker.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) return;
            var r = Player.Input ? Player.Input.ReticleScreenPosition : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Place(hitMarker, ToPanel(r));
        }

        static VisualElement Add(VisualElement parent, string classes)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (var c in classes.Split(' ')) e.AddToClassList(c);
            parent.Add(e);
            return e;
        }

        static Label Text(VisualElement parent, string classes)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            foreach (var c in classes.Split(' ')) l.AddToClassList(c);
            parent.Add(l);
            return l;
        }

        static VisualElement Bar(VisualElement parent, string fillClass, string barClass = "bar")
        {
            var bar = Add(parent, barClass);
            var fill = Add(bar, "bar-fill " + fillClass);
            return fill;
        }

        void OnMessage(string key, object[] args)
        {
            var tone = FeedTones.Class(FeedTones.For(key));
            var l = Text(messages, tone == null ? "message" : "message " + tone);
            l.text = Loc.T(key, args);
            messageItems.Add((l, Time.unscaledTime + MessageSeconds));
            while (messageItems.Count > 3) { messageItems[0].label.RemoveFromHierarchy(); messageItems.RemoveAt(0); }
        }

        void LateUpdate()
        {
            viewSwitch?.Update(Time.unscaledDeltaTime);
            if (Player == null || !Player.Ship || root == null) return;
            var docking = Player.Docking;
            bool docked = docking && docking.Current != DockingAutopilot.Phase.Free && docking.Current != DockingAutopilot.Phase.Authorized;
            root.style.display = docked && docking.Current == DockingAutopilot.Phase.Docked ? DisplayStyle.None : DisplayStyle.Flex;

            // Camera de fora (pouso): some o HUD de voo e entram as faixas de cinema.
            bool cinematic = Player.CameraRig && Player.CameraRig.CurrentMode == CameraRig.Mode.Dock;
            cinematicNow = cinematic;
            flight.style.display = cinematic ? DisplayStyle.None : DisplayStyle.Flex;
            cineTop.EnableInClassList("cine-on", cinematic);
            cineBottom.EnableInClassList("cine-on", cinematic);
            landing.style.display = cinematic ? DisplayStyle.Flex : DisplayStyle.None;
            if (cinematic) landing.text = Loc.T("hud.landing");

            bool cockpit = Player.CameraRig && Player.CameraRig.CurrentMode == CameraRig.Mode.Cockpit;
            // No cockpit as informacoes vao para os paineis fisicos; no vidro so o essencial.
            var full = cockpit ? DisplayStyle.None : DisplayStyle.Flex;
            gauges.style.display = full; gaugeLeft.style.display = full; gaugeRight.style.display = full;
            bottomLeft.style.display = full; bottomRight.style.display = full; bottomCenter.style.display = full;
            credits.style.display = full;
            sector.style.display = full; // no cockpit o setor fica so no painel superior direito

            // Alerta de proximidade: no topo em terceira pessoa; no cockpit vai para o painel central.
            var prox = Player.Proximity;
            bool alertOn = prox && prox.AlertActive && !cockpit && !cinematic;
            alert.style.display = alertOn ? DisplayStyle.Flex : DisplayStyle.None;
            if (alertOn) alert.text = Loc.T("hud.proximity_alert", Loc.T("target." + prox.AlertBodyId));
            bool noticeOn = HudNotice.Active && !cockpit && !alertOn && !cinematic;
            notice.style.display = noticeOn ? DisplayStyle.Flex : DisplayStyle.None;
            if (noticeOn) notice.text = HudNotice.Text;

            contractList.style.display = full;
            messages.style.display = cinematic ? DisplayStyle.None : full; // no cockpit as mensagens ficam so no feed do painel
            UpdateContracts();
            UpdateBars();
            UpdateTexts();
            UpdateReticle();
            UpdateHitMarker();
            UpdateMarkers();
            UpdateRoute();
            UpdateGuided(cinematic);
            ExpireMessages();
        }

        void UpdateGuided(bool cinematic)
        {
            var warp = Player.Warp;
            bool cancelled = warp && Time.unscaledTime - warp.GuidedCancelledAt < 2.5f;
            bool busy = warp && warp.GuidedBusy;
            // No cockpit a dobra vai para o painel central; em terceira pessoa, faixa compacta no topo.
            bool cockpit = Player.CameraRig && Player.CameraRig.CurrentMode == CameraRig.Mode.Cockpit;
            guided.style.display = !cinematic && !cockpit && (busy || cancelled) ? DisplayStyle.Flex : DisplayStyle.None;
            if (!busy && !cancelled) return;
            guided.EnableInClassList("guided-cancelled", cancelled && !busy);
            if (!busy)
            {
                guidedTitle.text = Loc.T("hud.guided_cancelled");
                guidedAlignRow.style.display = guidedChargeRow.style.display = DisplayStyle.None;
                guidedInfo.text = "";
                SetFill(guidedCancel, 0f);
                return;
            }
            var drive = warp.Drive;
            var target = warp.LockedTarget;
            string name = target != null ? TargetNames.Of(target) : "";
            bool travelling = drive.State is WarpState.Active or WarpState.Exiting;
            guidedAlignRow.style.display = guidedChargeRow.style.display = travelling ? DisplayStyle.None : DisplayStyle.Flex;
            guidedTitle.text = Loc.T("hud.guided_title", name);
            guidedAlignLabel.text = Loc.T(drive.State == WarpState.Aligning && !warp.Aligned ? "hud.guided_align_off" : "hud.guided_align");
            guidedAlignLabel.EnableInClassList("guided-warn", drive.State == WarpState.Aligning && !warp.Aligned);
            SetFill(guidedAlign, drive.State == WarpState.Aligning ? drive.AlignProgress : 1f);
            guidedChargeLabel.text = Loc.T("hud.guided_charge");
            SetFill(guidedCharge, drive.State == WarpState.Charging ? drive.ChargeProgress : drive.State == WarpState.Aligning ? 0f : 1f);
            guidedInfo.text = travelling
                ? Loc.T("hud.guided_info_travel", HudModel.FormatDistance(warp.RemainingDistance), HudModel.FormatSpeed(drive.Speed))
                : Loc.T("hud.guided_info_hold");
            SetFill(guidedCancel, warp.CancelHoldProgress);
        }

        void UpdateContracts()
        {
            var service = Player.Contracts;
            var active = service ? service.Log.Active : null;
            for (int i = 0; i < contractLabels.Count; i++)
            {
                var l = contractLabels[i];
                bool show = active != null && i < active.Count;
                l.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                if (show) l.text = ContractLine(active[i], service.Clock.Seconds);
            }
        }

        // "ENTREGA  Ferro ×20 → Posto Avançado Apollo   28:41"
        public static string ContractLine(Contract c, double now) => c.type is ContractType.Hunt or ContractType.Escort
            ? $"{Loc.T(c.type == ContractType.Hunt ? "contract.type_hunt" : "contract.type_escort")}  {ContractService.Progress(c)}   {ContractService.FormatTime(c.TimeLeft(now))}"
            : $"{Loc.T(c.type == ContractType.Delivery ? "contract.type_delivery" : "contract.type_requisition")}  " +
            (c.type == ContractType.Requisition
                ? $"{Loc.T("target." + c.resourceId)} {c.delivered}/{c.quantity} → {Loc.T("target." + c.destinationStationId)}"
                : $"{Loc.T("target." + c.resourceId)} ×{c.quantity} → {Loc.T("target." + c.destinationStationId)}") +
            $"   {ContractService.FormatTime(c.TimeLeft(now))}";

        void UpdateBars()
        {
            var hp = Player.Health ? Player.Health.State : null;
            var weapons = Player.Weapons;
            float shield = hp != null ? hp.ShieldFraction : 1f, hull = hp != null ? hp.HullFraction : 1f;
            float boost = Player.Boost && Player.Boost.Tank != null ? Player.Boost.Tank.Fraction : 1f;
            float energy = weapons ? weapons.Energy.Fraction : 1f;
            gauges.Set(shield, hull, boost, energy);
            // Textos so quando um numero muda (revisao 10-31: alocacao de strings a cada quadro).
            var tank = Player.Fuel ? Player.Fuel.Tank : null;
            int fuel = tank != null ? Pc(tank.Fraction) : -1;
            long gaugeKey = ((((long)Pc(shield) * 101 + Pc(hull)) * 101 + Pc(boost)) * 101 + Pc(energy)) * 102 + fuel + 1;
            if (gaugeKey != lastGaugeKey || Loc.CurrentLanguage != lastGaugeLang)
            {
                lastGaugeKey = gaugeKey;
                lastGaugeLang = Loc.CurrentLanguage;
                gaugeLeft.text = $"<color={UiTheme.Hex(new Color(0.27f, 0.67f, 1f))}>{Loc.T("hud.g_shield")} {Pct(shield)}</color>\n<color={UiTheme.Hex(new Color(1f, 0.63f, 0.25f))}>{Loc.T("hud.g_hull")} {Pct(hull)}</color>";
                gaugeRight.text = $"<color={UiTheme.Hex(new Color(0.47f, 1f, 0.82f))}>{Loc.T("hud.g_boost")} {Pct(boost)}</color>\n<color={UiTheme.Hex(new Color(1f, 0.67f, 0.24f))}>{Loc.T("hud.g_energy")} {Pct(energy)}</color>";
                if (tank != null)
                    gaugeRight.text += "\n<color=" + UiTheme.Hex(tank.Fraction <= 0.25f ? UiTheme.Warn : new Color(0.94f, 0.89f, 0.78f)) + ">"
                                       + Loc.T("hud.g_fuel") + " " + Pct(tank.Fraction) + "</color>";
            }
            SetFill(cargoFill, Player.Ship.Cargo != null ? Player.Ship.Cargo.LoadFraction : 0f);
            UpdateWeaponList();
            weaponRing.Fraction = weapons ? weapons.Energy.Fraction : 1f;
            bool hasWeapons = weapons && weapons.HasCombatWeapon();
            weaponRing.style.opacity = hasWeapons && weapons.Armed ? 1f : 0.35f;
            bool cockpitView = Player.CameraRig && Player.CameraRig.CurrentMode == CameraRig.Mode.Cockpit;
            // So com uma nave marcada (2026-11-28: marcar o destino mostrava "encaixes travados" junto do alvo).
            var marked = Player.Targets ? Player.Targets.Current : null;
            bool shipMarked = marked != null && marked.Kind is TargetKind.Pirate or TargetKind.Ship;
            weaponState.style.display = hasWeapons && !cockpitView && shipMarked ? DisplayStyle.Flex : DisplayStyle.None;
            weaponState.text = Loc.T(weapons && weapons.Armed ? "hud.weapons_armed" : "hud.weapons_locked");
            weaponState.EnableInClassList("weapon-state-armed", weapons && weapons.Armed);
        }

        static string Pct(float f) => Mathf.RoundToInt(Mathf.Clamp01(f) * 100f).ToString();
        static int Pc(float f) => Mathf.RoundToInt(Mathf.Clamp01(f) * 100f);
        long lastGaugeKey = long.MinValue;
        string lastGaugeLang;
        long lastCredits = long.MinValue;

        // Armas por grupo de disparo: "LMB  2x Laser de Pulso" (municao quando a arma usa).
        void UpdateWeaponList()
        {
            weaponListTimer -= Time.unscaledDeltaTime;
            if (weaponListTimer > 0f) return;
            weaponListTimer = 0.2f;
            var loadout = Player.Weapons ? Player.Weapons.Loadout : null;
            var text = new System.Text.StringBuilder();
            if (loadout != null)
                foreach (var group in new[] { FireGroup.Primary, FireGroup.Secondary, FireGroup.Tertiary })
                {
                    string hint = Loc.T(CockpitPanels.GroupKey(group));
                    // Agrupa armas iguais (familia, tamanho e tier) do mesmo grupo.
                    var seen = new System.Collections.Generic.HashSet<(WeaponKind, DockSize, int)>();
                    foreach (var slot in loadout.slots)
                    {
                        if (slot.kind == WeaponKind.None || slot.group != group || !seen.Add((slot.kind, slot.size, slot.tier))) continue;
                        int count = 0, ammo = 0;
                        foreach (var s in loadout.slots)
                            if (s.kind == slot.kind && s.size == slot.size && s.tier == slot.tier && s.group == group) { count++; ammo += s.ammo; }
                        var def = WeaponCatalog.Get(slot);
                        string name = WeaponCatalog.Name(slot);
                        if (text.Length > 0) text.Append('\n');
                        text.Append($"<color={UiTheme.Hex(new Color(0.5f, 0.7f, 0.78f))}>{hint}</color>  {(count > 1 ? count + "× " : "")}{name}");
                        if (def && def.UsesAmmo) text.Append($"  <color={UiTheme.Hex(new Color(1f, 0.82f, 0.47f))}>{ammo}</color>");
                    }
                }
            weaponList.text = text.ToString();
            weaponList.style.display = text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        static void SetFill(VisualElement fill, float f) => fill.style.width = Length.Percent(Mathf.Clamp01(f) * 100f);

        void UpdateTexts()
        {
            var ship = Player.Ship;
            if (Player.Wallet.Credits != lastCredits || Loc.CurrentLanguage != lastGaugeLang)
            {
                lastCredits = Player.Wallet.Credits;
                credits.text = Loc.T("hud.credits_short", lastCredits.ToString("N0"));
            }
            testMode.text = Player.Config && Player.Config.testMode ? Loc.T("hud.test_mode") : "";
            sector.text = Player.SectorName;

            float max = ship.Flight.EffectiveMaxSpeed(ship.Cargo.LoadFraction);
            bool inWarp = Player.Warp && Player.Warp.Drive.State == WarpState.Active;
            speed.text = inWarp ? HudModel.FormatSpeed(Player.Warp.Drive.Speed) : HudModel.FormatSpeed(ship.Velocity.magnitude);
            cruise.text = ship.Flight.CruiseActive
                ? Loc.T("hud.cruise", Mathf.RoundToInt(ship.Flight.CruiseTarget))
                : Loc.T("hud.max_speed", Mathf.RoundToInt(max));
            warp.text = WarpText();
            // Durante a dobra o painel de cima ja mostra o andamento; o rodape fica so com a velocidade.
            warp.style.display = Player.Warp && Player.Warp.Drive.State != WarpState.Idle ? DisplayStyle.None : DisplayStyle.Flex;

            cargo.text = Loc.T("hud.cargo", ship.Cargo.Used, ship.Cargo.Capacity);
            slotLabel.text = Loc.T("hud.slot_mining", Player.Laser && Player.Laser.Firing ? "●" : "○");
            // Skills (ALPHA 2): uma linha por skill ligada, com o estado (pronta, ativa, recarga).
            var sk = Player.Skills;
            if (sk == null || sk.Equipped.Count == 0) skillLabel.text = Loc.T("hud.skill_empty");
            else
            {
                string text = sk.HudLine(0);
                for (int i = 1; i < sk.Equipped.Count; i++) text += "\n" + sk.HudLine(i);
                skillLabel.text = text;
            }
        }

        string WarpText() => WarpHud.Text(Player.Warp);

        float PanelScale => root.panel != null && Screen.width > 0 ? root.layout.width / Screen.width : 1f;

        Vector2 ToPanel(Vector2 screen) => new Vector2(screen.x, Screen.height - screen.y) * PanelScale;

        static void Place(VisualElement e, Vector2 p)
        {
            e.style.left = p.x;
            e.style.top = p.y;
        }

        void UpdateReticle()
        {
            // Ponto central = para onde o nariz aponta (a camera do cockpit pode estar inclinada).
            var view = Camera.main;
            var nose = view && Player.Ship ? view.WorldToScreenPoint(view.transform.position + Player.Ship.transform.forward * 1000f) : Vector3.zero;
            Place(centerDot, ToPanel(nose.z > 0f ? (Vector2)nose : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)));
            var r = Player.Input ? Player.Input.ReticleScreenPosition : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Place(reticle, ToPanel(r));
            Place(weaponRing, ToPanel(r));
            // Fixo no alto da tela, abaixo dos avisos (nao acompanha a mira nem o alvo).
            Place(weaponState, ToPanel(new Vector2(Screen.width * 0.5f, Screen.height)) + new Vector2(0, 86)); // logo abaixo da caixa do alvo
        }

        // Retangulos (no painel do HUD) das telas fisicas do cockpit: o que cair ali fica escondido.
        readonly List<Rect> blocked = new();

        void UpdateBlockedAreas(Camera cam)
        {
            blocked.Clear();
            bool cockpit = Player.CameraRig && Player.CameraRig.CurrentMode == CameraRig.Mode.Cockpit;
            if (!cockpit || !Player.Visual) return;
            foreach (var mount in Player.Visual.ScreenMounts)
            {
                if (!mount) continue;
                float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
                bool visible = false;
                foreach (var c in new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) })
                {
                    var sp = cam.WorldToScreenPoint(mount.TransformPoint(c));
                    if (sp.z <= 0) continue;
                    visible = true;
                    var p = ToPanel(sp);
                    xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                    yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
                }
                if (visible) blocked.Add(Rect.MinMaxRect(xMin, yMin, xMax, yMax));
            }
        }

        const float LabelReach = 170f; // largura tipica de "Nome  1.9 Mm" no painel do HUD
        const float HoverReach = 70f;  // o nome aparece com a mira a esta distancia do icone (pixels do HUD)

        bool Hidden(Vector2 panelPoint)
        {
            foreach (var r in blocked) if (r.Contains(panelPoint)) return true;
            return false;
        }

        double ScannerRange => Player.Ship && Player.Ship.ClassDef ? Player.Ship.ClassDef.scannerRange : Scanner.DefaultRange;

        static Color KindColor(TargetKind k) => k switch
        {
            TargetKind.Station => UiTheme.T(new Color(0.3f, 0.9f, 1f)),
            TargetKind.Gate => UiTheme.T(new Color(0.6f, 0.7f, 1f)),
            TargetKind.Pirate => UiTheme.T(new Color(1f, 0.3f, 0.25f)),
            TargetKind.Asteroid => UiTheme.T(new Color(1f, 0.75f, 0.3f)),
            _ => UiTheme.T(new Color(0.9f, 0.9f, 0.9f)),
        };

        // Tecla =: esconde as marcacoes de planetas, estacoes, naves etc. (o alvo marcado e a rota continuam).
        public static bool MarkersVisible = true;

        void UpdateMarkers()
        {
            var cam = Camera.main;
            var origin = FloatingOrigin.Instance;
            if (!cam || !origin) return;
            var camWorld = origin.ToWorld(cam.transform.position);
            var current = Player.Targets ? Player.Targets.Current : null;
            UpdateBlockedAreas(cam);
            var aimPanel = ToPanel(Player.Input ? Player.Input.ReticleScreenPosition : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));

            int used = 0;
            foreach (var t in TargetRegistry.All)
            {
                if (used >= MaxMarkers || !MarkersVisible) break;
                // Vento solar (evento de setor): os marcadores somem e voltam.
                if (SectorEventService.Interference > 0f && Mathf.PerlinNoise(Time.time * 1.7f, 0.37f) < SectorEventService.Interference * 0.7f) break;
                // Scanner: naves e asteroides so aparecem dentro do alcance; estacoes, corpos e portais sempre.
                if (ReferenceEquals(t, current)) continue;
                if (t.Kind == TargetKind.Asteroid) continue; // asteroides so aparecem quando marcados
                if (!Project(cam, camWorld, t, out var screen, out double dist)) continue;
                if (!Scanner.Detects(t.Kind, dist, ScannerRange)) continue;
                var (marker, label) = markers[used++];
                marker.style.display = DisplayStyle.Flex;
                label.style.display = DisplayStyle.Flex;
                var p = ToPanel(screen);
                // So icones; o nome aparece com a mira perto (alvo marcado e rota mostram sempre).
                bool named = Vector2.Distance(p, aimPanel) < HoverReach;
                // O nome vai a direita do icone: se icone ou nome cair numa tela do cockpit, esconde.
                if (Hidden(p) || named && (Hidden(p + new Vector2(LabelReach, 0f)) || Hidden(p + new Vector2(LabelReach * 0.5f, 0f))))
                {
                    marker.style.display = DisplayStyle.None;
                    label.style.display = DisplayStyle.None;
                    used--;
                    continue;
                }
                HudIcons.Apply(marker, HudIcons.For(t));
                label.style.color = KindColor(t.Kind);
                Place(marker, p);
                Place(label, p);
                label.style.display = named ? DisplayStyle.Flex : DisplayStyle.None;
                label.text = $"{TargetNames.Of(t)}  {HudModel.FormatDistance(dist)}";
            }
            for (int i = used; i < markers.Count; i++)
            {
                markers[i].marker.style.display = DisplayStyle.None;
                markers[i].label.style.display = DisplayStyle.None;
            }

            bracket.style.display = DisplayStyle.None;
            targetLabel.style.display = DisplayStyle.None;
            targetIcon.style.display = DisplayStyle.None;
            targetTriangle.style.display = DisplayStyle.None;
            arrow.style.display = DisplayStyle.None;
            leadMarker.style.display = DisplayStyle.None;
            UpdateTargetPanel(current, camWorld);
            if (current == null) return;
            UpdateLead(cam, current);

            var delta = current.Position - camWorld;
            double d = Unity.Mathematics.math.length(delta);
            var dir = (Vector3)(Unity.Mathematics.float3)(delta / System.Math.Max(d, 1e-3));
            var sp = cam.WorldToScreenPoint(cam.transform.position + dir * 1000f);
            bool onScreen = sp.z > 0 && sp.x >= 0 && sp.x <= Screen.width && sp.y >= 0 && sp.y <= Screen.height;
            if (onScreen && Hidden(ToPanel(sp))) onScreen = false; // atras de uma tela do cockpit: so a seta na borda
            if (onScreen)
            {
                var p = ToPanel(sp);
                bracket.style.display = DisplayStyle.Flex;
                targetLabel.style.display = DisplayStyle.Flex;
                targetIcon.style.display = DisplayStyle.Flex;
                targetTriangle.style.display = DisplayStyle.Flex;
                HudIcons.Apply(targetIcon, HudIcons.For(current));
                Place(targetIcon, p);
                // Triangulo do alvo marcado: neutro branco, aliado verde, inimigo vermelho.
                var stance = HudIcons.StanceOf(current, Player.Contracts ? Player.Contracts.Reputation : null);
                foreach (var c in new[] { "tri-neutral", "tri-ally", "tri-enemy" }) targetTriangle.RemoveFromClassList(c);
                targetTriangle.AddToClassList(HudIcons.TriangleClass(stance));
                Place(targetTriangle, p + new Vector2(0, -38));
                Place(bracket, p);
                Place(targetLabel, p + new Vector2(18, 10));
                targetLabel.text = $"{TargetNames.WithKind(current)}\n{HudModel.FormatDistance(d)}";
            }
            else
            {
                // Seta na borda apontando para o alvo fora da tela.
                var local = cam.transform.InverseTransformDirection(dir);
                var v = new Vector2(local.x, local.y);
                if (v.sqrMagnitude < 1e-6f) v = Vector2.down;
                v.Normalize();
                var center = new Vector2(Screen.width, Screen.height) * 0.5f;
                var edge = center + v * (Mathf.Min(Screen.width, Screen.height) * 0.42f);
                arrow.style.display = DisplayStyle.Flex;
                arrow.style.borderBottomColor = KindColor(current.Kind);
                Place(arrow, ToPanel(edge));
                arrow.style.rotate = new Rotate(new Angle(Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg));
            }
        }

        // Painel do alvo no alto da tela (terceira pessoa): nome, distancia e, se for nave, escudo e casco.
        void UpdateTargetPanel(ITargetable current, WorldPosition camWorld)
        {
            bool cockpit = Player.CameraRig && Player.CameraRig.CurrentMode == CameraRig.Mode.Cockpit;
            bool show = current != null && !cockpit && !cinematicNow;
            targetPanel.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;
            targetName.text = TargetNames.WithKind(current);
            CorpLogo.Show(targetLogo, current.Kind == TargetKind.Station && current is IAffiliated aff ? aff.CorpId : null, true);
            targetName.style.color = KindColor(current.Kind);
            targetInfo.text = HudModel.FormatDistance(Unity.Mathematics.math.length(current.Position - camWorld));
            var health = current is Component c && c ? c.GetComponent<ShipHealth>() : null;
            targetBars.style.display = health ? DisplayStyle.Flex : DisplayStyle.None;
            if (!health) return;
            SetFill(targetShield, health.State.ShieldFraction);
            SetFill(targetHull, health.State.HullFraction);
        }

        // Ponto de antecipacao: alvo nave + arma de projetil equipada.
        void UpdateLead(Camera cam, ITargetable current)
        {
            var weapons = Player.Weapons;
            if (!weapons || current is not Component c) return;
            var target = c.GetComponent<ShipHealth>();
            var def = weapons.PrimaryProjectileWeapon();
            if (!target || !def) return;
            var shooter = Player.Ship.transform.position;
            if (!Ballistics.Lead(shooter, Player.Ship.Velocity, target.transform.position, target.Velocity, def.projectileSpeed, out var point, out _))
                return;
            if (Vector3.Distance(shooter, point) > def.range * 1.5f) return;
            var sp = cam.WorldToScreenPoint(point);
            if (sp.z <= 0) return;
            var p = ToPanel(sp);
            if (Hidden(p)) return;
            leadMarker.style.display = DisplayStyle.Flex;
            Place(leadMarker, p);
        }

        // Rota marcada no mapa: losango roxo no proximo ponto (destino ou portal do caminho).
        void UpdateRoute()
        {
            routeMarker.style.display = DisplayStyle.None;
            routeLabel.style.display = DisplayStyle.None;
            routeArrow.style.display = DisplayStyle.None;
            var route = Player.Route;
            var cam = Camera.main;
            var origin = FloatingOrigin.Instance;
            var wp = route ? route.Waypoint : null;
            if (wp == null || !cam || !origin) return;

            var camWorld = origin.ToWorld(cam.transform.position);
            var delta = wp.Position - camWorld;
            double d = Unity.Mathematics.math.length(delta);
            var dir = (Vector3)(Unity.Mathematics.float3)(delta / System.Math.Max(d, 1e-3));
            var sp = cam.WorldToScreenPoint(cam.transform.position + dir * 1000f);
            bool onScreen = sp.z > 0 && sp.x >= 0 && sp.x <= Screen.width && sp.y >= 0 && sp.y <= Screen.height;
            if (onScreen)
            {
                var p = ToPanel(sp);
                routeMarker.style.display = DisplayStyle.Flex;
                // O ponto da rota e o proprio alvo marcado: o nome ja aparece no alvo.
                bool sameAsTarget = Player.Targets && ReferenceEquals(wp, Player.Targets.Current);
                routeLabel.style.display = sameAsTarget ? DisplayStyle.None : DisplayStyle.Flex;
                Place(routeMarker, p);
                Place(routeLabel, p + new Vector2(16, 12));
                routeLabel.text = route.WaypointIsGate
                    ? Loc.T("hud.route_via", Loc.T("target." + route.DestinationId), Loc.T("target." + wp.DisplayId), HudModel.FormatDistance(d))
                    : Loc.T("hud.route", Loc.T("target." + route.DestinationId), HudModel.FormatDistance(d));
            }
            else
            {
                var local = cam.transform.InverseTransformDirection(dir);
                var v = new Vector2(local.x, local.y);
                if (v.sqrMagnitude < 1e-6f) v = Vector2.down;
                v.Normalize();
                var center = new Vector2(Screen.width, Screen.height) * 0.5f;
                var edge = center + v * (Mathf.Min(Screen.width, Screen.height) * 0.38f);
                routeArrow.style.display = DisplayStyle.Flex;
                Place(routeArrow, ToPanel(edge));
                routeArrow.style.rotate = new Rotate(new Angle(Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg));
            }
        }

        static bool Project(Camera cam, WorldPosition camWorld, ITargetable t, out Vector2 screen, out double dist)
        {
            var delta = t.Position - camWorld;
            dist = Unity.Mathematics.math.length(delta);
            screen = default;
            if (dist < 1) return false;
            var dir = (Vector3)(Unity.Mathematics.float3)(delta / dist);
            var sp = cam.WorldToScreenPoint(cam.transform.position + dir * 1000f);
            if (sp.z <= 0 || sp.x < 0 || sp.x > Screen.width || sp.y < 0 || sp.y > Screen.height) return false;
            screen = sp;
            return true;
        }

        void ExpireMessages()
        {
            for (int i = messageItems.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime < messageItems[i].until) continue;
                messageItems[i].label.RemoveFromHierarchy();
                messageItems.RemoveAt(i);
            }
        }
    }
}
