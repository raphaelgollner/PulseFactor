using System;
using System.Collections.Generic;
using System.Text;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Paineis da nave (2026-11-22, como os do Elite):
    //  Central (sempre visivel): "Tau Ceti — Setor", radar 3D em elipse com tracos de altura, alvo e alcance.
    //  Esquerdo, Externo (tecla 4): Feed, Contatos, Contratos, Reputacao.
    //  Direito, Interno (tecla 5): Status, Armamento, Inventario, Sistemas.
    // Os laterais ficam desligados ate abrir; aberto, a camera do cockpit vira para ele e o mouse vira cursor.
    // De novo a mesma tecla troca a aba; segurar a tecla ou Esc fecha. Em terceira pessoa os mesmos paineis
    // entram pela borda da tela e o radar fica embaixo do HUD.
    // Telas fisicas: ScreenMount_Center/Left/Right (e as antigas TopLeft/TopRight: feed curto e sistema).
    public class CockpitPanels : MonoBehaviour
    {
        public enum Side { None, Left, Right, Center }
        public enum LeftTab { Feed, Contacts, Contracts, Reputation }
        public enum RightTab { Status, Weapons, Inventory, Systems }

        static readonly string[] LeftKeys = { "cp.tab_feed", "cp.tab_contacts", "cp.tab_contracts", "cp.tab_reputation" };
        static readonly string[] RightKeys = { "cp.tab_status", "cp.tab_weapons", "cp.tab_inventory", "cp.tab_systems" };
        static readonly double[] Ranges = { 2000, 10000, 50000 };
        static readonly string[] LeftIcons = { "feed", "contacts", "contracts", "reputation" };
        static readonly string[] RightIcons = { "status", "weapons", "inventory", "systems" };
        const float HoldToClose = 0.5f;

        public PlayerContext Player;
        public PanelSettings BaseSettings;
        public GalaxyDef Galaxy;
        public ScreenHud Hud;                    // terceira pessoa (se nao houver ScreenHost): camada do HUD
        public VisualElement ScreenHost;         // terceira pessoa: documento proprio, acima do terminal
        public Func<bool> ShouldLockCursorOnClose;
        // Docado com o terminal minimizado (ALPHA 2): as telas abrem como na terceira pessoa.
        public Func<bool> DockedViewing = () => false;

        public Side Open { get; private set; }
        public LeftTab Left { get; private set; }
        public RightTab Right { get; private set; }
        public int RangeIndex { get; private set; } = 1;
        public bool MouseMode => Open is Side.Left or Side.Right;

        // Abertura do painel (0..1, suavizado): a camera usa para virar ate a tela.
        public float FocusAmount { get; private set; }

        // Conversa (abertura/historia): enquanto ativa, ocupa o painel central no lugar do radar.
        public readonly CommsFeed Comms = new();

        readonly List<Panel> panels = new();
        readonly List<Panel> screenPanels = new();
        readonly TerminalScreens terminals = new();

        class Panel
        {
            public string kind;
            public bool physical;
            public UIDocument doc;
            public RenderTexture texture;
            public Transform mount;
            public VisualElement root, tabs, body, radar, chat, standby, guided, alignFill, chargeFill, cancelFill, alert;
            public Label alertTitle, alertBody;
            public Label guidedTitle, alignLabel, chargeLabel, guidedInfo;
            public Label header, footerLeft, footerRight, standbyLabel, title;
            public readonly List<Button> tabButtons = new();
            public string signature;
            public readonly List<Blip> blips = new();
            public Label speedLabel, speedUnit, stopIcon, fuelLabel, fuelUnit;
            public VisualElement cruiseIcon;
            public readonly List<Label> edgeLabels = new();
        }

        struct Blip
        {
            public Vector2 plane, icon, dir;
            public bool edge, marked, route;
            public Color color;
            public ITargetable target;
        }

        // ---------- Montagem ----------

        public void Build(AssembledShip ship)
        {
            Clear();
            foreach (var mount in ship.ScreenMounts)
            {
                // So tres telas em toda nave (2026-11-24): as de cima dos cockpits antigos ficam apagadas.
                if (KindOf(mount) is "TopLeft" or "TopRight") { mount.gameObject.SetActive(false); continue; }
                panels.Add(CreatePhysical(mount));
            }
            BuildScreenPanels();
            terminals.Build(ship, BaseSettings);
            MessageLog.Changed -= MarkDirty;
            MessageLog.Changed += MarkDirty;
        }

        void OnDestroy()
        {
            MessageLog.Changed -= MarkDirty;
            Clear();
            terminals.Clear();
            foreach (var p in screenPanels) p.root?.RemoveFromHierarchy();
            screenPanels.Clear();
        }

        void Clear()
        {
            foreach (var p in panels)
            {
                if (p.doc) Destroy(p.doc.gameObject);
                if (p.texture) { p.texture.Release(); Destroy(p.texture); }
            }
            panels.Clear();
        }

        bool dirty = true;
        void MarkDirty() => dirty = true;

        static string KindOf(Transform mount) => mount.name.Replace("ScreenMount_", "");

        // Altura fixa por tela; a largura segue a proporcao da tela da nave (sem esticar o painel).
        static Vector2Int SizeFor(string kind, Transform mount)
        {
            int height = kind switch { "Center" => 576, "Left" or "Right" => 512, _ => 192 };
            float fallback = kind == "Center" ? 16f / 9f : 2f;
            float aspect = mount.localScale.y > 1e-4f ? mount.localScale.x / mount.localScale.y : fallback;
            return new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(height * aspect), 256, 1400), height);
        }

        Panel CreatePhysical(Transform mount)
        {
            var kind = KindOf(mount);
            var size = SizeFor(kind, mount);
            var rt = new RenderTexture(size.x, size.y, 0) { name = mount.name };
            var settings = Instantiate(BaseSettings);
            settings.targetTexture = rt;
            settings.clearColor = true;
            settings.colorClearValue = UiTheme.Crt ? UiTheme.Bg : new Color(0.02f, 0.035f, 0.05f, 1f);

            var p = new Panel { kind = kind, texture = rt, mount = mount, physical = true };
            // Painel em textura: nao recebe cliques da tela (senao "rouba" os do terminal). So aberto e mirando
            // a propria tela fisica (cockpit) ele aceita clique.
            settings.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN));

            var go = new GameObject("Panel_" + mount.name);
            go.transform.SetParent(transform, false);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = settings;
            p.doc = doc;

            var display = mount.GetComponentInChildren<Renderer>();
            if (display)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.SetTexture("_BaseMap", rt);
                display.sharedMaterial = mat;
            }

            p.root = new VisualElement();
            p.root.AddToClassList("cp");
            p.root.AddToClassList("cp-physical");
            p.root.AddToClassList("cp-kind-" + kind.ToLowerInvariant()); // "cp-right" e o texto da direita
            UiTheme.Apply(doc.rootVisualElement);
            doc.rootVisualElement.Add(p.root);
            Layout(p);
            return p;
        }

        // Versoes de tela (terceira pessoa): radar embaixo e os laterais entrando pela borda.
        void BuildScreenPanels()
        {
            var host = ScreenHost ?? (Hud ? Hud.HudLayer : null);
            if (screenPanels.Count > 0 || host == null) return;
            foreach (var kind in new[] { "Left", "Right" })
            {
                var p = new Panel { kind = kind };
                p.root = new VisualElement();
                p.root.AddToClassList("cp");
                p.root.AddToClassList("cp-screen");
                p.root.AddToClassList("cp-screen-" + kind.ToLowerInvariant());
                if (kind != "Center") UiTheme.CloseX(p.root, Close);
                if (kind != "Center") p.root.pickingMode = PickingMode.Position;
                host.Add(p.root);
                Layout(p);
                screenPanels.Add(p);
            }
        }

        void Layout(Panel p)
        {
            switch (p.kind)
            {
                case "Center":
                    p.header = Lbl(p.root, "cp-header");
                    p.radar = new VisualElement { pickingMode = PickingMode.Ignore };
                    p.radar.AddToClassList("cp-radar");
                    p.radar.generateVisualContent += ctx => DrawRadar(ctx, p);
                    p.root.Add(p.radar);
                    for (int i = 0; i < 6; i++) p.edgeLabels.Add(Lbl(p.radar, "cp-edge-label"));
                    p.speedLabel = Lbl(p.radar, "cp-speed");
                    p.speedUnit = Lbl(p.radar, "cp-speed-unit");
                    p.fuelLabel = Lbl(p.radar, "cp-fuel");
                    p.fuelUnit = Lbl(p.radar, "cp-fuel-unit");
                    p.cruiseIcon = new VisualElement { pickingMode = PickingMode.Ignore };
                    p.cruiseIcon.AddToClassList("cp-cruise");
                    p.cruiseIcon.style.backgroundImage = UiIcon.Texture("cruise");
                    p.radar.Add(p.cruiseIcon);
                    p.stopIcon = Lbl(p.radar, "cp-stop");
                    p.chat = new VisualElement();
                    p.chat.AddToClassList("panel-chat");
                    p.root.Add(p.chat);
                    // Caixa de alerta critico (fase 5): toma o lugar do radar.
                    p.alert = new VisualElement { pickingMode = PickingMode.Ignore };
                    p.alert.AddToClassList("cp-alert");
                    p.root.Add(p.alert);
                    p.alertTitle = Lbl(p.alert, "cp-alert-title");
                    p.alertBody = Lbl(p.alert, "cp-alert-body");
                    // Dobra guiada: ocupa a tela central enquanto alinha, carrega e viaja.
                    p.guided = new VisualElement { pickingMode = PickingMode.Ignore };
                    p.guided.AddToClassList("cp-guided");
                    p.root.Add(p.guided);
                    p.guidedTitle = Lbl(p.guided, "cp-guided-title");
                    p.alignLabel = Lbl(p.guided, "cp-guided-label");
                    p.alignFill = GuidedBar(p.guided, "cp-guided-fill-align");
                    p.chargeLabel = Lbl(p.guided, "cp-guided-label");
                    p.chargeFill = GuidedBar(p.guided, "cp-guided-fill-charge");
                    p.guidedInfo = Lbl(p.guided, "cp-guided-info");
                    p.cancelFill = GuidedBar(p.guided, "cp-guided-fill-cancel", "cp-guided-cancel");
                    var footer = new VisualElement();
                    footer.AddToClassList("cp-footer");
                    p.root.Add(footer);
                    p.footerLeft = Lbl(footer, "cp-footer-text");
                    p.footerRight = Lbl(footer, "cp-footer-text cp-footer-right");
                    break;
                case "Left":
                case "Right":
                    p.tabs = new VisualElement();
                    p.tabs.AddToClassList("cp-tabs");
                    p.root.Add(p.tabs);
                    int count = 4;
                    for (int i = 0; i < count; i++)
                    {
                        int index = i;
                        var side = p.kind == "Left" ? Side.Left : Side.Right;
                        Action act = () => SetTab(side, index);
                        var b = new Button(act) { userData = act };
                        b.AddToClassList("cp-tab");
                        p.tabs.Add(b);
                        p.tabButtons.Add(b);
                        UiIcon.Add(b, (side == Side.Left ? LeftIcons : RightIcons)[i], i % 4 + 1);
                    }
                    p.body = new VisualElement();
                    p.body.AddToClassList("cp-body");
                    p.root.Add(p.body);
                    p.standby = new VisualElement { pickingMode = PickingMode.Ignore };
                    p.standby.AddToClassList("cp-standby");
                    p.root.Add(p.standby);
                    p.standbyLabel = Lbl(p.standby, "cp-standby-text");
                    break;
                case "TopLeft":
                    p.body = new VisualElement();
                    p.body.AddToClassList("cp-body");
                    p.root.Add(p.body);
                    break;
                case "TopRight":
                    p.title = Lbl(p.root, "cp-top-system");
                    p.footerLeft = Lbl(p.root, "cp-top-line");
                    break;
            }
        }

        static VisualElement GuidedBar(VisualElement parent, string fillClass, string barClass = "cp-guided-bar")
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.AddToClassList(barClass);
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.AddToClassList(fillClass);
            bar.Add(fill);
            parent.Add(bar);
            return fill;
        }

        static Label Lbl(VisualElement parent, string classes)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            foreach (var c in classes.Split(' ')) l.AddToClassList(c);
            parent.Add(l);
            return l;
        }

        // ---------- Abrir, fechar e abas ----------

        // Tecla 4 (esquerdo) / 5 (direito): fechado abre; aberto, soltar logo troca a aba e segurar fecha.
        public void Press(Side side)
        {
            if (side == Side.None) return;
            // 2026-11-24 (autor): a tecla so abre e fecha; a aba muda so com clique ou roda do mouse.
            SetOpen(Open == side ? Side.None : side);
        }

        public void SetOpen(Side side)
        {
            if (Open == side) return;
            Open = side;
            dirty = true;
            Sfx.Ui("OpenCloseShipPanel");
            if (side is Side.Left or Side.Right)
            {
                UnityEngine.Cursor.lockState = CursorLockMode.None;
                UnityEngine.Cursor.visible = true;
            }
            else if (ShouldLockCursorOnClose == null || ShouldLockCursorOnClose())
            {
                UnityEngine.Cursor.lockState = CursorLockMode.Locked;
                UnityEngine.Cursor.visible = false;
            }
        }

        public void Close() => SetOpen(Side.None);

        // Compatibilidade (testes e menus antigos): "modo mouse" = algum painel aberto.
        public void SetMouseMode(bool on) => SetOpen(on ? (Open == Side.None ? Side.Right : Open) : Side.None);

        public void SetTab(Side side, int index)
        {
            if (side == Side.Left) Left = (LeftTab)Mathf.Clamp(index, 0, 3);
            else if (side == Side.Right) Right = (RightTab)Mathf.Clamp(index, 0, 3);
            if (Open != side) SetOpen(side);
            dirty = true;
            Sfx.Ui("ShipPanelClick", 0.8f);
        }

        // Roda do mouse: aba seguinte/anterior do painel aberto (dando a volta).
        public void NextTab()
        {
            if (Open == Side.Left) SetTab(Side.Left, ((int)Left + 1) % 4);
            else if (Open == Side.Right) SetTab(Side.Right, ((int)Right + 1) % 4);
        }

        public void PrevTab()
        {
            if (Open == Side.Left) SetTab(Side.Left, ((int)Left + 3) % 4);
            else if (Open == Side.Right) SetTab(Side.Right, ((int)Right + 3) % 4);
        }

        public void CycleRange()
        {
            RangeIndex = (RangeIndex + 1) % Ranges.Length;
            GameMessages.Post("msg.radar_range", HudModel.FormatDistance(Ranges[RangeIndex]));
        }

        // A tela fisica do painel aberto (para a camera do cockpit virar ate ela).
        public Transform FocusMount
        {
            get
            {
                if (Open == Side.None) return null;
                string kind = Open == Side.Left ? "Left" : Open == Side.Right ? "Right" : "Center";
                foreach (var p in panels) if (p.kind == kind && p.mount) return p.mount;
                return null;
            }
        }

        bool Cockpit => Player?.CameraRig && Player.CameraRig.CurrentMode == CameraRig.Mode.Cockpit;

        // Converte a posicao do mouse para o painel: raio da camera ate o plano da tela fisica.
        Vector2 ScreenToPanel(Panel p)
        {
            var invalid = new Vector2(float.NaN, float.NaN);
            var cam = Camera.main;
            string open = Open == Side.Left ? "Left" : Open == Side.Right ? "Right" : null;
            if (open == null || p.kind != open || !cam || Mouse.current == null || !p.mount) return invalid;
            // O raio sai do olho, nao do plano de corte: com a camera da cabine, a do mundo corta a 0,5 m e a tela
            // focada fica mais perto que isso (2026-11-28: todo clique virava "fora do painel" e a nave atirava).
            var ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            ray = new Ray(cam.transform.position, ray.direction);
            var plane = new Plane(p.mount.forward, p.mount.position);
            if (!plane.Raycast(ray, out float t)) return invalid;
            var local = p.mount.InverseTransformPoint(ray.GetPoint(t));
            if (Mathf.Abs(local.x) > 0.5f || Mathf.Abs(local.y) > 0.5f) return invalid;
            return new Vector2((local.x + 0.5f) * p.texture.width, (0.5f - local.y) * p.texture.height);
        }

        // ---------- Atualizacao ----------

        float refreshTimer;

        // Clique na tela fisica aberta (cockpit): raio do mouse ate a tela, elemento sob o ponto e a acao do botao.
        // Feito a mao porque o painel em textura nao pode disputar os cliques com os menus da tela.
        void ClickPhysical()
        {
            string open = Open == Side.Left ? "Left" : "Right";
            foreach (var p in panels)
            {
                if (p.kind != open || p.doc == null) continue;
                var pos = ScreenToPanel(p);
                if (float.IsNaN(pos.x)) { Close(); return; } // clique fora da tela: sai do painel
                var panel = p.doc.rootVisualElement.panel;
                for (var e = panel?.Pick(pos); e != null; e = e.parent)
                    if (e.userData is Action act) { act(); Sfx.Ui("ShipPanelClick"); return; }
                return;
            }
        }

        float wheelCooldown;

        // Painel aberto: cursor solto (nada pode travar de volta), scroll troca a aba, clique nas telas do cockpit.
        void HandleOpenPanelInput()
        {
            // Tela central (so leitura): qualquer clique sai.
            if (Open == Side.Center)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Close();
                return;
            }
            if (Open is not (Side.Left or Side.Right)) return;
            if (UnityEngine.Cursor.lockState != CursorLockMode.None) UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            var mouse = Mouse.current;
            if (mouse == null) return;
            wheelCooldown -= Time.unscaledDeltaTime;
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f && wheelCooldown <= 0f)
            {
                if (wheel < 0) NextTab(); else PrevTab();
                wheelCooldown = 0.12f;
            }
            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (Cockpit) { ClickPhysical(); return; }
            // Terceira pessoa: clique fora do painel aberto fecha.
            string kind = Open == Side.Left ? "Left" : "Right";
            var sp = screenPanels.Find(x => x.kind == kind);
            if (sp?.root?.panel == null) return;
            var m = mouse.position.ReadValue();
            var local = RuntimePanelUtils.ScreenToPanel(sp.root.panel, new Vector2(m.x, Screen.height - m.y));
            if (!sp.root.worldBound.Contains(local)) Close();
        }

        void LateUpdate()
        {
            if (Player == null || !Player.Ship) return;
            BuildScreenPanels();
            HandleOpenPanelInput();
            // Painel aberto: a nave nao se move nem atira (a dobra continua).
            if (Player.Input) Player.Input.PanelBlocked = Open != Side.None;

            var docking = Player.Docking;
            bool docked = docking && docking.Current == DockingAutopilot.Phase.Docked;
            bool dockedViewing = docked && DockedViewing();
            if (docked && !dockedViewing && Open != Side.None) Close();
            bool flying = dockedViewing || Player.CameraRig && (Player.CameraRig.CurrentMode == CameraRig.Mode.Cockpit || Player.CameraRig.CurrentMode == CameraRig.Mode.ThirdPerson);
            FocusAmount = Mathf.MoveTowards(FocusAmount, Open != Side.None && Cockpit ? 1f : 0f, Time.unscaledDeltaTime * 3f);

            refreshTimer += Time.unscaledDeltaTime;
            bool refresh = dirty || refreshTimer > 0.25f;
            if (refresh) { refreshTimer = 0f; dirty = false; }

            foreach (var p in panels) UpdatePanel(p, refresh);
            terminals.Tick(Cockpit, Time.unscaledDeltaTime);
            bool third = !Cockpit && flying;
            foreach (var p in screenPanels)
            {
                bool show = third && (p.kind == "Center" || p.kind == (Open == Side.Left ? "Left" : Open == Side.Right ? "Right" : ""));
                p.root.EnableInClassList("cp-screen-open", show);
                p.root.style.display = third ? DisplayStyle.Flex : DisplayStyle.None;
                if (show) UpdatePanel(p, refresh);
            }
        }

        void UpdatePanel(Panel p, bool refresh)
        {
            switch (p.kind)
            {
                case "Center": UpdateCenter(p); break;
                case "Left":
                case "Right":
                    var side = p.kind == "Left" ? Side.Left : Side.Right;
                    // Sem foco a tela continua util: mostra a aba principal (Feed / Status), sem interacao.
                    bool on = Open == side;
                    p.root.EnableInClassList("cp-idle", !on);
                    p.standby.style.display = DisplayStyle.None;
                    p.tabs.style.display = p.body.style.display = DisplayStyle.Flex;
                    if (refresh) UpdateSide(p, side, !on);
                    break;
                case "TopLeft": if (refresh) UpdateFeedShort(p); break;
                case "TopRight": UpdateSystemShort(p); break;
            }
        }

        // ---------- Central ----------

        int chatShown = -1;
        bool chatHeader;

        void UpdateCenter(Panel p)
        {
            p.header.text = Loc.T("cp.header", Loc.T("system.name"), SectorShortName());
            bool guided = UpdateGuided(p);
            bool chat = Comms.Active && !guided;
            var alerts = !chat && !guided ? CriticalAlerts.Stack() : null;
            bool anyAlert = alerts != null && alerts.Count > 0;
            var alert = anyAlert ? alerts[0] : (CriticalAlerts.Alert?)null;
            p.alert.style.display = anyAlert ? DisplayStyle.Flex : DisplayStyle.None;
            if (anyAlert)
            {
                // Varios avisos ao mesmo tempo: um embaixo do outro (bloqueio de massa + armisticio, por exemplo).
                bool danger = alerts.Exists(a => a.danger);
                p.alertTitle.text = Loc.T(danger ? "alert.title_danger" : "alert.title_info");
                p.alertBody.text = string.Join("\n\n", alerts.ConvertAll(a => Loc.T(a.key, a.args ?? System.Array.Empty<object>())));
                p.alert.EnableInClassList("cp-alert-danger", danger);
                p.alert.style.opacity = danger ? 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 8f) : 1f;
            }
            p.radar.style.display = chat || guided || alert.HasValue ? DisplayStyle.None : DisplayStyle.Flex;
            p.chat.style.display = chat ? DisplayStyle.Flex : DisplayStyle.None;
            if (guided) { p.chat.style.display = DisplayStyle.None; return; }
            UpdateSpeed(p, chat);
            if (!chat)
            {
                BuildBlips(p);
                p.radar.MarkDirtyRepaint();
                var target = Player.Targets ? Player.Targets.Current : null;
                if (target == null && Player.Route) target = Player.Route.Waypoint;
                var origin = FloatingOrigin.Instance;
                if (target != null && origin)
                {
                    double dist = WorldPosition.Distance(origin.ToWorld(Player.Ship.transform.position), target.Position);
                    p.footerLeft.text = Loc.T("cp.footer_target", TargetNames.Of(target), HudModel.FormatDistance(dist));
                }
                else p.footerLeft.text = Loc.T("cp.footer_no_target");
                p.footerRight.text = InWarp ? Loc.T("cp.range_sector") : Loc.T("cp.range", HudModel.FormatDistance(Ranges[RangeIndex]));
                if (p.physical) chatShown = -1;
                return;
            }
            p.footerLeft.text = Loc.T("panel.comms_title");
            p.footerRight.text = "";
            if (p.physical && chatShown == Comms.Lines.Count && chatHeader == Comms.ShowHeader && p.chat.childCount > 0) return;
            if (p.physical) { chatShown = Comms.Lines.Count; chatHeader = Comms.ShowHeader; }
            p.chat.Clear();
            if (Comms.ShowHeader)
            {
                var h = new Label(Loc.T("panel.message_received"));
                h.AddToClassList("panel-chat-header");
                p.chat.Add(h);
                return;
            }
            int first = Mathf.Max(0, Comms.Lines.Count - 4);
            for (int i = first; i < Comms.Lines.Count; i++)
            {
                var l = new Label(Comms.Lines[i]);
                l.AddToClassList("panel-chat-line");
                if (i == Comms.Lines.Count - 1) l.AddToClassList("panel-chat-new");
                p.chat.Add(l);
            }
        }

        // Tela da dobra guiada no painel central; devolve se ela esta na tela.
        bool UpdateGuided(Panel p)
        {
            var warp = Player.Warp;
            bool cancelled = warp && Time.unscaledTime - warp.GuidedCancelledAt < 2.5f;
            bool busy = warp && warp.GuidedBusy;
            bool show = busy || cancelled;
            p.guided.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return false;
            p.guided.EnableInClassList("cp-guided-cancelled", !busy);
            var drive = warp.Drive;
            bool travelling = drive.State is WarpState.Active or WarpState.Exiting;
            var rows = busy && !travelling ? DisplayStyle.Flex : DisplayStyle.None;
            p.alignLabel.style.display = p.alignFill.parent.style.display = rows;
            p.chargeLabel.style.display = p.chargeFill.parent.style.display = rows;
            if (!busy)
            {
                p.guidedTitle.text = Loc.T("hud.guided_cancelled");
                p.guidedInfo.text = "";
                p.cancelFill.style.width = 0;
                p.footerLeft.text = "";
                p.footerRight.text = "";
                return true;
            }
            var target = warp.LockedTarget;
            p.guidedTitle.text = Loc.T("hud.guided_title", target != null ? TargetNames.Of(target) : "");
            bool off = drive.State == WarpState.Aligning && !warp.Aligned;
            p.alignLabel.text = Loc.T(off ? "hud.guided_align_off" : "hud.guided_align");
            p.alignLabel.EnableInClassList("cp-guided-warn", off);
            p.alignFill.style.width = Length.Percent(100f * (drive.State == WarpState.Aligning ? drive.AlignProgress : 1f));
            p.chargeLabel.text = Loc.T("hud.guided_charge");
            p.chargeFill.style.width = Length.Percent(100f * (drive.State == WarpState.Charging ? drive.ChargeProgress : drive.State == WarpState.Aligning ? 0f : 1f));
            p.guidedInfo.text = travelling
                ? Loc.T("hud.guided_info_travel", HudModel.FormatDistance(warp.RemainingDistance), HudModel.FormatSpeed(drive.Speed))
                : Loc.T("hud.guided_info_hold");
            p.cancelFill.style.width = Length.Percent(100f * warp.CancelHoldProgress);
            p.footerLeft.text = Loc.T("cp.footer_target", target != null ? TargetNames.Of(target) : "—", HudModel.FormatDistance(warp.DistanceToTarget));
            p.footerRight.text = "";
            return true;
        }

        // Velocidade (numero + fita segmentada desenhada no radar) e icones de cruzeiro / parada total.
        void UpdateSpeed(Panel p, bool hidden)
        {
            var ship = Player.Ship;
            bool warp = InWarp;
            bool show = !hidden;
            p.speedLabel.style.display = p.speedUnit.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            double v = warp ? Player.Warp.Drive.Speed : ship.Velocity.magnitude;
            string text = HudModel.FormatSpeed(v);
            int cut = text.LastIndexOf(' ');
            p.speedLabel.text = cut > 0 ? text.Substring(0, cut) : text;
            p.speedUnit.text = cut > 0 ? text.Substring(cut + 1).ToUpperInvariant() : "";
            var tank = Player.Fuel ? Player.Fuel.Tank : null;
            p.fuelLabel.style.display = p.fuelUnit.style.display = show && tank != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (tank != null)
            {
                p.fuelLabel.text = Mathf.CeilToInt(tank.Fraction * 100f) + "%";
                p.fuelUnit.text = Loc.T("hud.g_fuel");
                p.fuelLabel.style.color = tank.Fraction <= 0.25f ? UiTheme.Warn : new Color(0.94f, 0.89f, 0.78f);
            }
            bool cruise = show && ship.Flight != null && ship.Flight.CruiseActive;
            p.cruiseIcon.style.display = cruise ? DisplayStyle.Flex : DisplayStyle.None;
            p.cruiseIcon.style.opacity = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f);
            bool stopping = show && ship.Flight != null && ship.Flight.Stopping;
            p.stopIcon.style.display = stopping ? DisplayStyle.Flex : DisplayStyle.None;
            p.stopIcon.text = Loc.T("cp.full_stop");
        }

        string SectorShortName()
        {
            var s = Player.Sectors ? Player.Sectors.Current : null;
            return s && s.bodies.Count > 0 ? Loc.T("body." + s.id) : "—";
        }

        bool InWarp => Player.Warp && Player.Warp.Drive.State == WarpState.Active;

        // ---------- Laterais ----------

        // Linha de conteudo: texto (e texto a direita), barra opcional e botoes.
        class Row
        {
            public string text, right, cls, barCls, icon;
            public float bar = -1f;
            public bool pills;
            public readonly List<(string label, Action act, bool active)> buttons = new();
        }

        readonly List<Row> rows = new();

        Row R(string text, string right = null, string cls = null)
        {
            var r = new Row { text = text, right = right, cls = cls };
            rows.Add(r);
            return r;
        }

        void UpdateSide(Panel p, Side side, bool idle = false)
        {
            var keys = side == Side.Left ? LeftKeys : RightKeys;
            int active = idle ? 0 : side == Side.Left ? (int)Left : (int)Right;
            for (int i = 0; i < p.tabButtons.Count; i++)
            {
                p.tabButtons[i].text = Loc.T(keys[i]);
                p.tabButtons[i].EnableInClassList("cp-tab-active", i == active);
            }

            rows.Clear();
            var leftTab = idle ? LeftTab.Feed : Left;
            var rightTab = idle ? RightTab.Status : Right;
            if (side == Side.Left)
            {
                switch (leftTab)
                {
                    case LeftTab.Feed: FillFeed(); break;
                    case LeftTab.Contacts: FillContacts(); break;
                    case LeftTab.Contracts: FillContracts(); break;
                    case LeftTab.Reputation: FillReputation(); break;
                }
            }
            else
            {
                switch (rightTab)
                {
                    case RightTab.Status: FillStatus(); break;
                    case RightTab.Weapons: FillWeapons(); break;
                    case RightTab.Inventory: FillInventory(); break;
                    case RightTab.Systems: FillSystems(); break;
                }
            }

            // So refaz a lista quando o conteudo muda (senao os botoes trocariam embaixo do cursor).
            var sig = new StringBuilder();
            sig.Append(active).Append(idle).Append('|');
            foreach (var r in rows)
            {
                sig.Append(r.text).Append(r.right).Append(r.cls).Append(r.pills ? Mathf.RoundToInt(r.bar * 10) : Mathf.RoundToInt(r.bar * 100));
                foreach (var b in r.buttons) sig.Append(b.label).Append(b.active);
                sig.Append(';');
            }
            string s = sig.ToString();
            if (s == p.signature) return;
            p.signature = s;
            p.body.Clear();
            foreach (var r in rows) p.body.Add(Render(r));
        }

        static int RowIconColor(string barCls) => barCls switch
        {
            "cp-fill-hull" => 4,
            "cp-fill-shield" => 1,
            "cp-fill-energy" => 2,
            _ => 3,
        };

        static VisualElement Render(Row r)
        {
            var row = new VisualElement();
            row.AddToClassList("cp-row");
            if (!string.IsNullOrEmpty(r.cls)) foreach (var c in r.cls.Split(' ')) row.AddToClassList(c);
            var line = new VisualElement();
            line.AddToClassList("cp-line");
            row.Add(line);
            if (!string.IsNullOrEmpty(r.icon))
            {
                var ic = new VisualElement { pickingMode = PickingMode.Ignore };
                ic.AddToClassList("cp-row-icon");
                ic.AddToClassList("ui-icon-c" + RowIconColor(r.barCls));
                ic.style.backgroundImage = UiIcon.Texture(r.icon);
                line.Add(ic);
            }
            var text = new Label(r.text);
            text.AddToClassList("cp-text");
            line.Add(text);
            if (!string.IsNullOrEmpty(r.right))
            {
                var right = new Label(r.right);
                right.AddToClassList("cp-right");
                line.Add(right);
            }
            foreach (var (label, act, active) in r.buttons)
            {
                var b = new Button(act) { text = label, userData = act };
                b.AddToClassList("cp-button");
                b.EnableInClassList("cp-button-active", active);
                line.Add(b);
            }
            if (r.bar >= 0f && r.pills)
            {
                // Pilulas: 10 capsulas acesas ate a fracao (estilo bateria).
                var pills = new VisualElement();
                pills.AddToClassList("cp-pills");
                int lit = Mathf.RoundToInt(Mathf.Clamp01(r.bar) * 10f);
                for (int i = 0; i < 10; i++)
                {
                    var pill = new VisualElement();
                    pill.AddToClassList("cp-pill");
                    if (i < lit) { pill.AddToClassList("cp-pill-on"); if (!string.IsNullOrEmpty(r.barCls)) pill.AddToClassList(r.barCls); }
                    pills.Add(pill);
                }
                row.Add(pills);
            }
            else if (r.bar >= 0f)
            {
                var bar = new VisualElement();
                bar.AddToClassList("cp-bar");
                var fill = new VisualElement();
                fill.AddToClassList("cp-bar-fill");
                if (!string.IsNullOrEmpty(r.barCls)) fill.AddToClassList(r.barCls);
                fill.style.width = Length.Percent(Mathf.Clamp01(r.bar) * 100f);
                bar.Add(fill);
                row.Add(bar);
            }
            return row;
        }

        // Externo: feed de mensagens (mais novas em cima).
        void FillFeed()
        {
            int n = 0;
            foreach (var (time, text, tone) in MessageLog.Entries)
            {
                var cls = FeedTones.Class(tone);
                R(text, time.ToString("HH:mm"), cls == null ? "cp-feed" : "cp-feed " + cls);
                if (++n >= 7) break;
            }
            if (n == 0) R(Loc.T("cp.feed_empty"), null, "cp-muted");
        }

        // Externo: estacoes, portais e naves por perto; marcar alvo e pedir pouso.
        void FillContacts()
        {
            var origin = FloatingOrigin.Instance;
            if (!origin) return;
            var ship = origin.ToWorld(Player.Ship.transform.position);
            double range = ScannerRange;
            var list = new List<(ITargetable t, double d)>();
            foreach (var t in TargetRegistry.All)
            {
                if (t.Kind is not (TargetKind.Station or TargetKind.Gate or TargetKind.Ship or TargetKind.Pirate)) continue;
                double d = WorldPosition.Distance(ship, t.Position);
                if (!Scanner.Detects(t.Kind, d, range)) continue;
                list.Add((t, d));
            }
            list.Sort((a, b) => a.d.CompareTo(b.d));
            var current = Player.Targets ? Player.Targets.Current : null;
            var rep = Player.Contracts ? Player.Contracts.Reputation : null;
            int shown = 0;
            foreach (var (t, d) in list)
            {
                if (shown++ >= 6) break;
                var stance = HudIcons.StanceOf(t, rep);
                string cls = t.Kind == TargetKind.Station ? "cp-station"
                    : t.Kind == TargetKind.Gate ? "cp-gate"
                    : stance == HudIcons.Stance.Enemy ? "cp-hostile"
                    : stance == HudIcons.Stance.Ally ? "cp-ally" : null;
                var row = R(TargetNames.Of(t), HudModel.FormatDistance(d), cls);
                var target = t;
                bool marked = ReferenceEquals(t, current);
                row.buttons.Add((Loc.T(marked ? "cp.marked" : "cp.mark"), () => { Player.Targets.Select(target); dirty = true; }, marked));
                if (t.Kind == TargetKind.Station && marked)
                    row.buttons.Add((Loc.T("cp.request_dock"), () => Player.Docking.RequestDock(), false));
            }
            if (list.Count == 0) R(Loc.T("cp.no_contacts"), null, "cp-muted");
        }

        // Externo: contratos ativos com "Rota".
        void FillContracts()
        {
            var service = Player.Contracts;
            // Socorro e dividas (fase 5) antes dos contratos.
            if (Player.NeedsRescue)
            {
                var help = R(Loc.T("cp.rescue"), null, "cp-contract");
                help.buttons.Add((Loc.T("cp.rescue_call"), () => { Player.RequestRescue?.Invoke(); dirty = true; }, false));
            }
            foreach (var d in Player.Debts.All)
                R(Loc.T("cp.debt", d.amount.ToString("N0")), Loc.T("target." + d.stationId), "cp-contract");
            if (!service || service.Log.Active.Count == 0)
            {
                if (Player.Debts.All.Count == 0 && !Player.NeedsRescue) R(Loc.T("panel.no_contracts"), null, "cp-muted");
                return;
            }
            var route = Player.Route;
            foreach (var c in service.Log.Active)
            {
                var row = R(ContractShort(c), ContractService.FormatTime(c.TimeLeft(service.Clock.Seconds)), "cp-contract");
                var found = Galaxy ? Galaxy.FindStation(c.destinationStationId) : null;
                if (found == null || route == null) continue;
                string sectorId = found.Value.sector.id, stationId = c.destinationStationId;
                bool routed = route.DestinationId == stationId && route.DestinationSectorId == sectorId;
                row.buttons.Add((Loc.T(routed ? "cp.routed" : "cp.route"), () => { route.SetDestination(sectorId, stationId); dirty = true; }, routed));
            }
        }

        static string ContractShort(Contract c) =>
            c.type is ContractType.Hunt or ContractType.Escort ? ContractService.Progress(c)
            : c.type == ContractType.Requisition
                ? $"{Loc.T("target." + c.resourceId)} {c.delivered}/{c.quantity} → {Loc.T("target." + c.destinationStationId)}"
                : $"{Loc.T("target." + c.resourceId)} ×{c.quantity} → {Loc.T("target." + c.destinationStationId)}";

        void FillReputation()
        {
            var rep = Player.Contracts ? Player.Contracts.Reputation : null;
            foreach (var corp in new[] { "nova", "magna", "atlas", "federation" })
            {
                int v = rep?.Get(corp) ?? 0;
                var row = R(Loc.T("corp." + corp), Loc.T("cp.rep_value", v, Mathf.RoundToInt((rep?.DiscountFor(corp) ?? 0f) * 100)));
                row.bar = (v - Reputation.Min) / (float)(Reputation.Max - Reputation.Min);
                row.barCls = v >= HudIcons.AllyReputation ? "cp-fill-ally" : v < 0 ? "cp-fill-hostile" : "cp-fill-neutral";
                if (corp == HuntRules.PermitCorp)
                    R(Loc.T(HuntRules.HasPermit(v) ? "cp.permit_on" : "cp.permit_off", HuntRules.PermitReputation), null, HuntRules.HasPermit(v) ? "cp-contract" : "cp-muted");
                var fine = Player.Fines.Get(corp);
                if (fine != null)
                    R(Loc.T("cp.fine", fine.amount.ToString("N0")),
                      Loc.T("cp.pay_at", fine.payAtStationId != null ? Loc.T("target." + fine.payAtStationId) : Loc.T("corp." + corp)), "cp-contract");
            }
        }

        // Interno: status da nave.
        void FillStatus()
        {
            var ship = Player.Ship;
            var bp = Player.Visual ? Player.Visual.Blueprint : null;
            string model = bp != null && bp.body ? Loc.T("model." + bp.body.id.Replace("_body", "")) : "";
            R(Player.ShipName, model, "cp-title-row");
            var hp = Player.Health ? Player.Health.State : null;
            Bar(Loc.T("panel.hull"), hp != null ? hp.HullFraction : 1f, "cp-fill-hull", "hull");
            Bar(Loc.T("panel.shields"), hp != null ? hp.ShieldFraction : 1f, "cp-fill-shield", "shield");
            Bar(Loc.T("hud.g_energy"), Player.Weapons ? Player.Weapons.Energy.Fraction : 1f, "cp-fill-energy", "energy");
            Bar(Loc.T("panel.boost"), Player.Boost && Player.Boost.Tank != null ? Player.Boost.Tank.Fraction : 1f, "cp-fill-boost", "boost");
            R(Loc.T("cp.cargo"), Loc.T("cp.cargo_value", ship.Cargo.Used, ship.Cargo.Capacity));
            R(Loc.T("cp.warp"), WarpHud.Text(Player.Warp));
        }

        void Bar(string label, float fraction, string cls, string icon = null)
        {
            var r = R(label, Mathf.RoundToInt(Mathf.Clamp01(fraction) * 100) + "%");
            r.bar = fraction;
            r.barCls = cls;
            r.icon = icon;
            r.pills = icon != null;
        }

        void FillWeapons()
        {
            var loadout = Player.Laser ? Player.Laser.Loadout : null;
            if (loadout == null) return;
            bool armed = Player.Weapons && Player.Weapons.Armed;
            R(Loc.T(armed ? "hud.weapons_armed" : "hud.weapons_locked"), Loc.T("cp.toggle_key", "U"), armed ? "cp-ally" : "cp-muted");
            for (int i = 0; i < loadout.slots.Length; i++)
            {
                var slot = loadout.slots[i];
                var wdef = WeaponCatalog.Get(slot);
                string wname = slot.kind == WeaponKind.None ? Loc.T("panel.weapon_empty") : WeaponCatalog.Name(slot);
                string ammo = wdef && wdef.UsesAmmo ? $"{slot.ammo}/{wdef.ammoCapacity}" : null;
                var row = R($"{i + 1} · {wname}", ammo, slot.kind == WeaponKind.None ? "cp-muted" : null);
                if (slot.kind == WeaponKind.None) continue;
                foreach (var group in new[] { FireGroup.Primary, FireGroup.Secondary, FireGroup.Tertiary })
                {
                    var g = group;
                    var s = slot;
                    row.buttons.Add((Loc.T(GroupKey(g)),
                        () => { s.group = g; dirty = true; }, slot.group == g));
                }
            }
        }

        public static string GroupKey(FireGroup g) => g switch
        {
            FireGroup.Primary => "hud.group_primary", FireGroup.Secondary => "hud.group_secondary", _ => "hud.group_tertiary",
        };

        void FillInventory()
        {
            var cargo = Player.Ship.Cargo;
            var head = R(Loc.T("cp.cargo"), Loc.T("cp.cargo_value", cargo.Used, cargo.Capacity), "cp-title-row");
            head.bar = cargo.LoadFraction;
            head.barCls = "cp-fill-cargo";
            if (cargo.Used == 0) { R(Loc.T("panel.cargo_empty"), null, "cp-muted"); return; }
            foreach (var kv in cargo.Contents)
            {
                int reserved = cargo.Reserved(kv.Key);
                R(Loc.T("target." + kv.Key.id), reserved > 0 ? Loc.T("cp.cargo_reserved", kv.Value, reserved) : kv.Value + " t");
            }
        }

        // Interno: sistemas que o jogador liga e desliga, e os modulos.
        void FillSystems()
        {
            bool guided = WarpController.GuidedEnabled;
            R(Loc.T("cp.sys_guided"), null).buttons.Add((Loc.T(guided ? "cp.on" : "cp.off"), () => { WarpController.GuidedEnabled = !WarpController.GuidedEnabled; dirty = true; }, guided));
            bool markers = ScreenHud.MarkersVisible;
            R(Loc.T("cp.sys_markers"), null).buttons.Add((Loc.T(markers ? "cp.on" : "cp.off"), () => { ScreenHud.MarkersVisible = !ScreenHud.MarkersVisible; dirty = true; }, markers));
            bool armed = Player.Weapons && Player.Weapons.Armed;
            R(Loc.T("cp.sys_weapons"), null).buttons.Add((Loc.T(armed ? "cp.armed" : "cp.locked"), () => { if (Player.Weapons) Player.Weapons.Armed = !Player.Weapons.Armed; dirty = true; }, armed));
            var def = Player.Ship.ClassDef;
            R(Loc.T("panel.module_hull"), def && def.startingHull ? $"{def.startingHull.baseHp} HP" : "—", "cp-muted");
            R(Loc.T("panel.module_booster"), def ? $"{def.boostCapacity:0}" : "150", "cp-muted");
            R(Loc.T("panel.module_scanner"), HudModel.FormatDistance(ScannerRange), "cp-muted");
        }

        double ScannerRange => Player.Ship && Player.Ship.ClassDef ? Player.Ship.ClassDef.scannerRange : Scanner.DefaultRange;

        // ---------- Telas de cima (cockpits antigos) ----------

        void UpdateFeedShort(Panel p)
        {
            p.body.Clear();
            foreach (var (time, text, tone) in MessageLog.Entries)
            {
                var l = new Label($"[{time:HH:mm}] {text}");
                l.AddToClassList("cp-top-feed");
                var cls = FeedTones.Class(tone);
                if (cls != null) l.AddToClassList(cls);
                p.body.Add(l);
                if (p.body.childCount >= 3) break;
            }
        }

        void UpdateSystemShort(Panel p)
        {
            p.title.text = Loc.T("cp.header", Loc.T("system.name"), SectorShortName());
            p.footerLeft.text = DateTime.Now.ToString("HH:mm") + "   " + Loc.T("hud.credits_short", Player.Wallet.Credits.ToString("N0"));
        }

        // ---------- Radar 3D ----------

        // Elipse vista de cima e de lado, nave no centro com o nariz para cima. Cada contato tem um traco ate o
        // plano da nave (acima ou abaixo). Fora do alcance: estacoes, corpos e portais viram seta na borda
        // (com nome para o planeta do setor, os portais, o alvo marcado e o ponto da rota).
        static (Vector2 c, float rx, float ry, float lift) RadarFrame(Rect rect)
        {
            var c = rect.center + new Vector2(0, rect.height * 0.04f);
            float rx = Mathf.Min(rect.width * 0.44f, rect.height * 1.15f);
            return (c, rx, rx * 0.34f, rx * 0.32f);
        }

        void BuildBlips(Panel p)
        {
            p.blips.Clear();
            var origin = FloatingOrigin.Instance;
            var rect = p.radar.contentRect;
            int used = 0;
            if (origin && rect.width > 10 && rect.height > 10)
            {
                var (c, rx, ry, lift) = RadarFrame(rect);
                var ship = Player.Ship.transform;
                var shipWorld = origin.ToWorld(ship.position);
                var fwd = ship.forward;
                var up = ship.up;
                var right = ship.right;
                bool warp = InWarp;
                double range = Ranges[RangeIndex];
                double scanner = ScannerRange;
                var current = Player.Targets ? Player.Targets.Current : null;
                var route = Player.Route ? Player.Route.Waypoint : null;
                var rep = Player.Contracts ? Player.Contracts.Reputation : null;
                var mainBody = Player.Sectors && Player.Sectors.Current && Player.Sectors.Current.bodies.Count > 0 ? Player.Sectors.Current.bodies[0].id : null;
                int rocks = 0;

                foreach (var t in TargetRegistry.All)
                {
                    var d = t.Position - shipWorld;
                    double dist = math.length(d);
                    if (dist < 1) continue;
                    if (!Scanner.Detects(t.Kind, dist, scanner)) continue;
                    bool marked = ReferenceEquals(t, current);
                    bool isRoute = ReferenceEquals(t, route);
                    if (t.Kind == TargetKind.Asteroid && !marked && (warp || rocks++ > 160)) continue;
                    bool important = t.Kind is TargetKind.Station or TargetKind.Body or TargetKind.Gate or TargetKind.Field;
                    var dir = (Vector3)(float3)(d / dist);
                    float x = Vector3.Dot(dir, right), y = Vector3.Dot(dir, up), z = Vector3.Dot(dir, fwd);

                    // Raio no radar: linear no alcance escolhido; em dobra, escala logaritmica do setor.
                    float k = warp ? RadarRadius(dist) : (float)(dist / range);
                    var flat = new Vector2(x, z);
                    if (flat.sqrMagnitude < 1e-8f) flat = new Vector2(0, 1e-4f);
                    var flatDir = flat.normalized;
                    var b = new Blip { target = t, color = BlipColor(t, rep), marked = marked, route = isRoute, dir = flatDir };
                    if (k > 1f)
                    {
                        if (!important && !marked && !isRoute) continue;
                        b.edge = true;
                        b.plane = b.icon = c + new Vector2(flatDir.x * rx, -flatDir.y * ry);
                        p.blips.Add(b);
                        bool named = marked || isRoute || t.Kind == TargetKind.Gate || t.DisplayId == mainBody;
                        // Dois nomes no mesmo ponto da borda: so o primeiro aparece (a seta continua).
                        if (named && used < p.edgeLabels.Count && !EdgeClash(p, used, b.icon))
                        {
                            var l = p.edgeLabels[used++];
                            l.style.display = DisplayStyle.Flex;
                            l.text = TargetNames.Of(t);
                            l.style.color = b.color;
                            bool leftSide = flatDir.x < 0;
                            l.EnableInClassList("cp-edge-left", leftSide);
                            l.style.left = leftSide ? b.icon.x + 14 : b.icon.x - 214;
                            l.style.top = b.icon.y - (flatDir.y > 0.6f ? 30 : flatDir.y < -0.6f ? -4 : 12);
                        }
                        continue;
                    }
                    float flatLen = flat.magnitude; // cos da elevacao
                    b.plane = c + new Vector2(flatDir.x * flatLen * k * rx, -flatDir.y * flatLen * k * ry);
                    b.icon = b.plane + new Vector2(0, -Mathf.Clamp(y * k * lift * 2.2f, -lift * 1.4f, lift * 1.4f));
                    p.blips.Add(b);
                }
            }
            for (int i = used; i < p.edgeLabels.Count; i++) p.edgeLabels[i].style.display = DisplayStyle.None;
        }

        // Ja existe nome de borda perto deste ponto?
        static bool EdgeClash(Panel p, int used, Vector2 at)
        {
            for (int i = 0; i < used; i++)
            {
                var l = p.edgeLabels[i];
                if (Mathf.Abs(l.style.top.value.value - (at.y - 12f)) < 22f && Mathf.Abs((l.style.left.value.value + 107f) - at.x) < 200f) return true;
            }
            return false;
        }

        void DrawRadar(MeshGenerationContext ctx, Panel p)
        {
            if (Player == null || !Player.Ship) return;
            var rect = p.radar.contentRect;
            if (rect.width < 10 || rect.height < 10) return;
            var (c, rx, ry, _) = RadarFrame(rect);
            var pz = ctx.painter2D;

            // Elipses e eixos.
            pz.lineWidth = 2f;
            pz.strokeColor = UiTheme.T(new Color(1f, 0.6f, 0.17f, 0.9f));
            Ellipse(pz, c, rx, ry);
            pz.lineWidth = 1.2f;
            pz.strokeColor = UiTheme.T(new Color(0.4f, 0.55f, 0.65f, 0.45f));
            Ellipse(pz, c, rx * 0.66f, ry * 0.66f);
            Ellipse(pz, c, rx * 0.33f, ry * 0.33f);
            pz.BeginPath(); pz.MoveTo(c + new Vector2(-rx, 0)); pz.LineTo(c + new Vector2(rx, 0)); pz.Stroke();
            pz.BeginPath(); pz.MoveTo(c + new Vector2(0, -ry)); pz.LineTo(c + new Vector2(0, ry)); pz.Stroke();

            DrawSpeedTape(pz, rect);
            DrawFuelTape(pz, rect);

            // Vento solar (evento de setor): posicoes embaralhadas no radar.
            float noise = SectorEventService.Interference;
            int scramble = noise > 0f ? (int)(Time.time * 4f) : 0;
            foreach (var original in p.blips)
            {
                var b = original;
                if (noise > 0f)
                {
                    var h = new System.Random(scramble * 31 + b.GetHashCode());
                    var jitter = new Vector2((float)(h.NextDouble() - 0.5), (float)(h.NextDouble() - 0.5)) * (rx * noise);
                    b.plane += jitter;
                    b.icon += jitter;
                }
                if (b.edge) { Chevron(pz, b.icon, b.dir, b.color); continue; }
                var col = b.color;
                pz.strokeColor = UiTheme.T(new Color(col.r, col.g, col.b, 0.75f));
                pz.lineWidth = 1.5f;
                pz.BeginPath(); pz.MoveTo(b.plane); pz.LineTo(b.icon); pz.Stroke();
                pz.fillColor = UiTheme.T(new Color(col.r, col.g, col.b, 0.8f));
                pz.BeginPath(); pz.Arc(b.plane, 1.8f, 0, 360); pz.Fill();
                DrawBlip(pz, b.icon, b.target, col);
                if (b.marked) Ring(pz, b.icon, 12f, UiTheme.T(new Color(1f, 0.7f, 0.25f)), 2.5f);
                if (b.route) Diamond(pz, b.icon, 13f, UiTheme.T(new Color(0.75f, 0.45f, 1f)));
            }

            // A propria nave no centro (nariz para cima).
            pz.fillColor = UiTheme.T(new Color(1f, 0.6f, 0.17f));
            pz.BeginPath();
            pz.MoveTo(c + new Vector2(0, -11)); pz.LineTo(c + new Vector2(8, 7)); pz.LineTo(c + new Vector2(-8, 7));
            pz.ClosePath();
            pz.Fill();
        }

        // Fita vertical a esquerda do radar: blocos acesos ate a fracao da velocidade maxima; marca do cruzeiro.
        void DrawSpeedTape(Painter2D pz, Rect rect)
        {
            var ship = Player.Ship;
            if (ship.Flight == null) return;
            const int Segments = 14;
            float x = rect.xMin + rect.width * 0.035f, w = Mathf.Max(8f, rect.width * 0.018f);
            float top = rect.yMin + rect.height * 0.14f, bottom = rect.yMax - rect.height * 0.3f;
            float gap = 2f, h = (bottom - top - gap * (Segments - 1)) / Segments;
            float max = Mathf.Max(1f, ship.Flight.EffectiveMaxSpeed(ship.Cargo != null ? ship.Cargo.LoadFraction : 0f));
            float frac = InWarp ? 1f : Mathf.Clamp01(ship.Velocity.magnitude / max);
            int lit = Mathf.RoundToInt(frac * Segments);
            var on = UiTheme.T(new Color(1f, 0.7f, 0.28f));
            var off = new Color(on.r, on.g, on.b, 0.16f);
            for (int i = 0; i < Segments; i++)
            {
                float y = bottom - (i + 1) * h - i * gap;
                pz.fillColor = i < lit ? (i >= Segments - 2 ? UiTheme.T(new Color(1f, 0.93f, 0.78f)) : on) : off;
                pz.BeginPath();
                pz.MoveTo(new Vector2(x, y)); pz.LineTo(new Vector2(x + w, y)); pz.LineTo(new Vector2(x + w, y + h)); pz.LineTo(new Vector2(x, y + h));
                pz.ClosePath();
                pz.Fill();
            }
            if (ship.Flight.CruiseActive)
            {
                float cy = bottom - Mathf.Clamp01(ship.Flight.CruiseTarget / max) * (bottom - top);
                pz.strokeColor = UiTheme.T(new Color(1f, 0.93f, 0.78f));
                pz.lineWidth = 2f;
                pz.BeginPath(); pz.MoveTo(new Vector2(x + w + 3f, cy)); pz.LineTo(new Vector2(x + w + 11f, cy - 5f)); pz.LineTo(new Vector2(x + w + 11f, cy + 5f)); pz.ClosePath(); pz.Stroke();
            }
        }

        // Fita de combustivel: espelho da de velocidade, do lado direito; vermelha abaixo de 25%.
        void DrawFuelTape(Painter2D pz, Rect rect)
        {
            var tank = Player.Fuel ? Player.Fuel.Tank : null;
            if (tank == null) return;
            const int Segments = 14;
            float w = Mathf.Max(8f, rect.width * 0.018f), x = rect.xMax - rect.width * 0.035f - w;
            float top = rect.yMin + rect.height * 0.14f, bottom = rect.yMax - rect.height * 0.3f;
            float gap = 2f, h = (bottom - top - gap * (Segments - 1)) / Segments;
            int lit = Mathf.CeilToInt(tank.Fraction * Segments);
            var on = tank.Fraction <= 0.25f ? UiTheme.Warn : UiTheme.T(new Color(0.94f, 0.89f, 0.78f));
            var off = new Color(on.r, on.g, on.b, 0.16f);
            for (int i = 0; i < Segments; i++)
            {
                float y = bottom - (i + 1) * h - i * gap;
                pz.fillColor = i < lit ? on : off;
                pz.BeginPath();
                pz.MoveTo(new Vector2(x, y)); pz.LineTo(new Vector2(x + w, y)); pz.LineTo(new Vector2(x + w, y + h)); pz.LineTo(new Vector2(x, y + h));
                pz.ClosePath();
                pz.Fill();
            }
        }

        // Seta na borda da elipse apontando para fora, na cor do tipo.
        static void Chevron(Painter2D pz, Vector2 p, Vector2 dir, Color col)
        {
            var d = new Vector2(dir.x, -dir.y).normalized;
            var n = new Vector2(-d.y, d.x);
            pz.strokeColor = col;
            pz.lineWidth = 2.5f;
            pz.BeginPath();
            pz.MoveTo(p - d * 7f + n * 7f); pz.LineTo(p + d * 3f); pz.LineTo(p - d * 7f - n * 7f);
            pz.Stroke();
        }

        static Color BlipColor(ITargetable t, Reputation rep)
        {
            switch (t.Kind)
            {
                case TargetKind.Station: return UiTheme.T(new Color(0.25f, 0.82f, 0.88f));
                case TargetKind.Gate: return UiTheme.T(new Color(0.62f, 0.7f, 1f));
                case TargetKind.Body: return UiTheme.T(new Color(0.9f, 0.86f, 0.75f));
                case TargetKind.Field: return UiTheme.T(new Color(1f, 0.72f, 0.3f));
                case TargetKind.Asteroid: return UiTheme.T(new Color(0.42f, 0.47f, 0.52f));
                case TargetKind.Loot: return UiTheme.T(new Color(0.7f, 0.5f, 1f));
                case TargetKind.Pirate: return UiTheme.T(new Color(1f, 0.3f, 0.3f));
            }
            var stance = HudIcons.StanceOf(t, rep);
            return stance == HudIcons.Stance.Enemy ? UiTheme.T(new Color(1f, 0.3f, 0.3f))
                : stance == HudIcons.Stance.Ally ? UiTheme.T(new Color(0.37f, 0.88f, 0.48f))
                : UiTheme.T(new Color(0.95f, 0.95f, 0.97f));
        }

        public static float RadarRadius(double distance)
        {
            const double inner = 1000, outer = 1e9; // 1 km .. 1 milhao de km
            if (distance <= inner) return (float)(distance / inner) * 0.1f;
            return Mathf.Clamp01(0.1f + 0.9f * (float)(math.log10(distance / inner) / math.log10(outer / inner)));
        }

        static void DrawBlip(Painter2D pz, Vector2 p, ITargetable t, Color col)
        {
            switch (HudIcons.For(t))
            {
                case IconKind.Planet: Ring(pz, p, 7f, col, 2f); break;
                case IconKind.Moon: Ring(pz, p, 5f, col, 2f); break;
                case IconKind.Station: DiamondFill(pz, p, 6f, col); break;
                case IconKind.Gate: Ring(pz, p, 7f, col, 2f); Ring(pz, p, 3.5f, col, 1.5f); break;
                case IconKind.Field:
                    foreach (var o in new[] { new Vector2(-4, 2), new Vector2(3, -3), new Vector2(3, 4) }) Ring(pz, p + o, 2.5f, col, 1.5f);
                    break;
                case IconKind.Asteroid: pz.fillColor = col; pz.BeginPath(); pz.Arc(p, 2f, 0, 360); pz.Fill(); break;
                case IconKind.Loot: Square(pz, p, 3.5f, col, true); break;
                default: Square(pz, p, 5.5f, col, true); break;
            }
        }

        static void Ellipse(Painter2D pz, Vector2 c, float rx, float ry)
        {
            pz.BeginPath();
            const int n = 72;
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var q = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                if (i == 0) pz.MoveTo(q); else pz.LineTo(q);
            }
            pz.Stroke();
        }

        static void Ring(Painter2D pz, Vector2 p, float r, Color c, float width)
        {
            pz.strokeColor = c; pz.lineWidth = width;
            pz.BeginPath(); pz.Arc(p, r, 0, 360); pz.Stroke();
        }

        static void Square(Painter2D pz, Vector2 p, float h, Color c, bool fill)
        {
            pz.BeginPath();
            pz.MoveTo(p + new Vector2(-h, -h)); pz.LineTo(p + new Vector2(h, -h)); pz.LineTo(p + new Vector2(h, h)); pz.LineTo(p + new Vector2(-h, h));
            pz.ClosePath();
            if (fill) { pz.fillColor = c; pz.Fill(); }
            else { pz.strokeColor = c; pz.lineWidth = 2f; pz.Stroke(); }
        }

        static void DiamondFill(Painter2D pz, Vector2 p, float h, Color c)
        {
            pz.fillColor = c;
            pz.BeginPath();
            pz.MoveTo(p + new Vector2(0, -h)); pz.LineTo(p + new Vector2(h, 0)); pz.LineTo(p + new Vector2(0, h)); pz.LineTo(p + new Vector2(-h, 0));
            pz.ClosePath();
            pz.Fill();
        }

        static void Diamond(Painter2D pz, Vector2 p, float h, Color c)
        {
            pz.strokeColor = c; pz.lineWidth = 2.5f;
            pz.BeginPath();
            pz.MoveTo(p + new Vector2(0, -h)); pz.LineTo(p + new Vector2(h, 0)); pz.LineTo(p + new Vector2(0, h)); pz.LineTo(p + new Vector2(-h, 0));
            pz.ClosePath();
            pz.Stroke();
        }
    }
}
