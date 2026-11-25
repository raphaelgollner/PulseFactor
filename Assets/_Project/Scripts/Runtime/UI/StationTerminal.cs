using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Terminal da estacao (painel a esquerda, nave pousada em cena a direita): mercado, contratos, servicos, estaleiro, armazenamento e decolagem.
    [RequireComponent(typeof(UIDocument))]
    public class StationTerminal : MonoBehaviour
    {
        enum Tab { Market, Contracts, Services, Shipyard, Storage }

        const long WelcomeMs = 8300; // tela de boas-vindas animada (logo, linhas digitadas, nome); +5 s parada (playtest 2026-11-25)

        public PlayerContext Player;
        public List<ResourceDef> Resources = new();

        VisualElement root, window, content, fixedContent, welcome;
        Label title, corp, credits, testMode, cargoLabel, welcomeLabel, welcomeLines, welcomeHello;
        VisualElement welcomeBox, welcomeStripes, welcomeCursor;
        IVisualElementScheduledItem welcomeAnim;
        Image corpLogo, welcomeLogo;
        VisualElement crt, crtRoll;

        // Tremida leve do tubo e a faixa clara que desce devagar pela tela (a cada ~7 s).
        void AnimateCrt()
        {
            if (crt == null || !IsOpen) return;
            if (crt.parent != window) window.Add(crt); // sempre por cima do conteudo
            float t = Time.unscaledTime;
            crt.style.opacity = 0.9f + 0.1f * Mathf.PerlinNoise(t * 6f, 0.3f);
            float h = window.resolvedStyle.height;
            if (float.IsNaN(h) || h <= 0f) return;
            crtRoll.style.top = Mathf.Repeat(t / 7f, 1f) * (h + 120f) - 120f;
        }
        VisualElement cargoFill;
        Button tabMarket, tabContracts, tabServices, tabShipyard, tabStorage;
        ShipyardView shipyard;
        Tab tab = Tab.Market;
        readonly Dictionary<ResourceDef, int> quantities = new();

        public bool IsOpen { get; private set; }

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            UiTheme.Apply(root);
            UiSounds.Attach(root);

            welcome = new VisualElement();
            welcome.AddToClassList("welcome");
            root.Add(welcome);
            // Tela de boas-vindas de computador antigo: logo, linhas de conexao digitadas e o nome com cursor.
            welcomeBox = new VisualElement();
            welcomeBox.AddToClassList("welcome-box");
            welcome.Add(welcomeBox);
            welcomeLogo = CorpLogo.Create(110, "welcome-logo");
            welcomeBox.Add(welcomeLogo);
            welcomeLines = Lbl(welcomeBox, "welcome-lines");
            welcomeHello = Lbl(welcomeBox, "welcome-hello");
            // Nome e cursor lado a lado: o cursor e um bloco fino desenhado (a fonte nao tem bloco fino) com um
            // espaco depois da ultima letra.
            var nameRow = new VisualElement();
            nameRow.style.flexDirection = FlexDirection.Row;
            nameRow.style.alignItems = Align.Center;
            nameRow.style.maxWidth = Length.Percent(100);
            welcomeBox.Add(nameRow);
            welcomeLabel = Lbl(nameRow, "welcome-text");
            welcomeLabel.style.flexShrink = 1;
            welcomeCursor = new VisualElement();
            welcomeCursor.AddToClassList("welcome-cursor");
            nameRow.Add(welcomeCursor);
            welcomeStripes = UiTheme.Stripes(welcomeBox);

            window = new VisualElement();
            window.AddToClassList("terminal");
            root.Add(window);

            var header = Row(window, "terminal-header");
            var leftRow = new VisualElement();
            leftRow.style.flexDirection = FlexDirection.Row;
            leftRow.style.alignItems = Align.Center;
            header.Add(leftRow);
            corpLogo = CorpLogo.Create(64, "terminal-logo");
            corpLogo.style.marginRight = 14;
            leftRow.Add(corpLogo);
            var left = new VisualElement();
            leftRow.Add(left);
            title = Lbl(left, "label-big");
            corp = Lbl(left, "label-small");
            var right = new VisualElement();
            header.Add(right);
            credits = Lbl(right, "label");
            testMode = Lbl(right, "test-mode");
            testMode.style.position = Position.Relative;
            // Idioma so nas configuracoes (o botao PT / EN saiu do terminal no playtest de 2026-11-25).

            UiTheme.Stripes(window);
            var tabs = Row(window, "terminal-tabs");
            crt = new VisualElement { pickingMode = PickingMode.Ignore };
            crt.AddToClassList("crt-overlay");
            crtRoll = new VisualElement { pickingMode = PickingMode.Ignore };
            crtRoll.AddToClassList("crt-roll");
            crt.Add(crtRoll);
            root.schedule.Execute(AnimateCrt).Every(40);
            tabMarket = Btn(tabs, "", () => SelectTab(Tab.Market), "tab");
            tabContracts = Btn(tabs, "", () => SelectTab(Tab.Contracts), "tab");
            tabServices = Btn(tabs, "", () => SelectTab(Tab.Services), "tab");
            tabShipyard = Btn(tabs, "", () => SelectTab(Tab.Shipyard), "tab");
            tabStorage = Btn(tabs, "", () => SelectTab(Tab.Storage), "tab");
            UiIcon.Add(tabMarket, "market", 2);
            UiIcon.Add(tabContracts, "contracts", 1);
            UiIcon.Add(tabServices, "services", 3);
            UiIcon.Add(tabShipyard, "shipyard", 4);
            UiIcon.Add(tabStorage, "storage", 2);

            content = new ScrollView();
            content.style.flexGrow = 1;
            window.Add(content);
            // Estaleiro: sem rolagem geral (a previa fica parada; so a coluna de pecas rola).
            fixedContent = new VisualElement();
            fixedContent.AddToClassList("terminal-fixed");
            window.Add(fixedContent);

            cargoLabel = Lbl(window, "label");
            var bar = new VisualElement();
            bar.AddToClassList("cargo-bar");
            window.Add(bar);
            cargoFill = new VisualElement();
            cargoFill.AddToClassList("cargo-fill");
            bar.Add(cargoFill);

            var footer = Row(window, "terminal-header");
            footer.style.marginTop = 14;
            footer.Add(new VisualElement());
            var launchButton = Btn(footer, "", Launch, "btn btn-launch");
            launchButton.name = "launch";
            UiIcon.Add(launchButton, "launch", 1);

            Close();
            Loc.LanguageChanged += Refresh;
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        void SelectTab(Tab t)
        {
            tab = t;
            Refresh();
        }

        // "Bem-vindo a <estacao>" por 2 s e depois o terminal.
        public void OpenWithWelcome()
        {
            if (!Station) { Open(); return; }
            IsOpen = false;
            root.style.display = DisplayStyle.Flex;
            window.style.display = DisplayStyle.None;
            welcome.style.display = DisplayStyle.Flex;
            PlayWelcome();
            root.schedule.Execute(Open).ExecuteLater(WelcomeMs);
        }

        // Linha do tempo (ms): caixa e logo piscando (0-500), linhas digitadas (400-1500), "BEM-VINDO A" e o
        // nome letra a letra com cursor (1500-2500), faixas abrindo (2400-2900), e o terminal abre em 3300.
        void PlayWelcome()
        {
            welcomeAnim?.Pause();
            string corpId = Station.Def ? Station.Def.CorpId : null;
            CorpLogo.Show(welcomeLogo, corpId, false);
            string name = Loc.T("target." + Station.DisplayId).ToUpperInvariant();
            string corpName = corpId != null ? Loc.T("corp." + corpId).ToUpperInvariant() : "";
            string lines = Loc.T("welcome.line1", name) + "\n" + Loc.T("welcome.line2", corpName) + "\n" + Loc.T("welcome.line3");
            string hello = Loc.T("welcome.hello");
            welcomeLabel.style.fontSize = name.Length > 22 ? 28 : name.Length > 16 ? 34 : 40;
            float start = Time.unscaledTime;
            int typed = -1;
            welcomeLabel.text = welcomeLines.text = welcomeHello.text = "";
            welcomeBox.style.opacity = 0f;
            welcomeStripes.style.scale = new Scale(new Vector3(0f, 1f, 1f));
            welcomeAnim = root.schedule.Execute(() =>
            {
                float ms = (Time.unscaledTime - start) * 1000f;
                // Caixa aparece com tremida de tubo ligando.
                welcomeBox.style.opacity = ms < 500f ? (Mathf.Repeat(ms, 90f) < 60f ? ms / 500f : 0.15f) : 1f;
                welcomeLogo.style.opacity = ms < 600f ? (Mathf.Repeat(ms, 120f) < 70f ? 1f : 0.2f) : 1f;
                int lineChars = Mathf.Clamp((int)((ms - 400f) / 1100f * lines.Length), 0, lines.Length);
                welcomeLines.text = lines.Substring(0, lineChars) + (lineChars < lines.Length && ms > 400f ? "█" : "");
                welcomeHello.text = ms > 1500f ? hello : "";
                int nameChars = Mathf.Clamp((int)((ms - 1650f) / 850f * name.Length), 0, name.Length);
                bool blink = Mathf.Repeat(ms, 500f) < 250f;
                welcomeLabel.text = ms > 1650f ? name.Substring(0, nameChars) : "";
                welcomeCursor.style.visibility = ms > 1650f && blink ? Visibility.Visible : Visibility.Hidden;
                float size = welcomeLabel.resolvedStyle.fontSize;
                if (!float.IsNaN(size) && size > 0f)
                {
                    welcomeCursor.style.width = Mathf.Max(3f, size * 0.22f);
                    welcomeCursor.style.height = size * 0.85f;
                    welcomeCursor.style.marginLeft = size * 0.3f;
                    welcomeCursor.style.marginBottom = 8f; // centra no texto (o nome tem 2 px de margem em cima e 10 embaixo)
                    welcomeCursor.style.backgroundColor = welcomeLabel.resolvedStyle.color;
                }
                if (nameChars != typed && nameChars > 0 && nameChars % 2 == 0) Sfx.Ui("ui_click", 0.18f);
                typed = nameChars;
                float open = Mathf.Clamp01((ms - 2400f) / 500f);
                welcomeStripes.style.scale = new Scale(new Vector3(Mathf.SmoothStep(0f, 1f, open), 1f, 1f));
            }).Every(30).Until(() => !welcome.visible || welcome.resolvedStyle.display == DisplayStyle.None || IsOpen);
            Sfx.Ui("ui_notice", 0.6f);
        }

        public void Open()
        {
            if (Player?.Docking && Player.Docking.Current != DockingAutopilot.Phase.Docked) return;
            IsOpen = true;
            root.style.display = DisplayStyle.Flex;
            welcome.style.display = DisplayStyle.None;
            window.style.display = DisplayStyle.Flex;
            Sfx.Ui("ui_open");
            tab = Tab.Market;
            Refresh();
        }

        public void Close()
        {
            IsOpen = false;
            root.style.display = DisplayStyle.None;
            shipyard?.Hide();
        }

        void Launch()
        {
            if (Player?.Fleet) Player.Fleet.CancelPreparing();
            Close();
            if (Player?.Docking) Player.Docking.Undock();
        }

        Station Station => Player?.Docking ? Player.Docking.Station : null;

        public void Refresh()
        {
            if (!IsOpen || Player == null || !Station) return;
            var ship = Player.Ship;
            title.text = Loc.T("target." + Station.DisplayId);
            var corpId = Station.Def.CorpId;
            CorpLogo.Show(corpLogo, corpId, false);
            var rep = Player.Contracts ? Player.Contracts.Reputation : null;
            corp.text = Loc.T("terminal.corp_rep", Loc.T("corp." + corpId), rep?.Get(corpId) ?? 0,
                Mathf.RoundToInt((rep?.DiscountFor(corpId) ?? 0f) * 100));
            credits.text = Loc.T("hud.credits", Player.Wallet.Credits.ToString("N0"));
            testMode.text = Player.Config && Player.Config.testMode ? Loc.T("hud.test_mode") : "";
            tabMarket.text = Loc.T("terminal.market");
            tabContracts.text = Loc.T("terminal.contracts");
            tabServices.text = Loc.T("terminal.services");
            tabMarket.EnableInClassList("tab-active", tab == Tab.Market);
            tabContracts.EnableInClassList("tab-active", tab == Tab.Contracts);
            tabServices.EnableInClassList("tab-active", tab == Tab.Services);
            // Divida nesta estacao ou multa da corporacao dona (fase 5): so pagar e contratos.
            long owed = Player.Debts.Owed(Station.DisplayId);
            long fine = Player.Fines.Owed(corpId);
            bool locked = owed > 0 || fine > 0;
            if (locked) tab = Tab.Contracts;
            tabMarket.SetEnabled(!locked);
            tabServices.SetEnabled(!locked);
            tabShipyard.SetEnabled(!locked);
            tabStorage.SetEnabled(!locked);
            bool hasShipyard = ShipyardView.HasShipyard(Station) && Player.Fleet;
            if (!hasShipyard && tab == Tab.Shipyard) tab = Tab.Market;
            // Guardar e trazer naves so em estacao com estaleiro (playtest 2026-11-25).
            if (!hasShipyard && tab == Tab.Storage) tab = Tab.Market;
            tabShipyard.text = Loc.T("terminal.shipyard");
            tabStorage.text = Loc.T("terminal.storage");
            tabShipyard.style.display = hasShipyard ? DisplayStyle.Flex : DisplayStyle.None;
            tabStorage.style.display = hasShipyard ? DisplayStyle.Flex : DisplayStyle.None;
            tabShipyard.EnableInClassList("tab-active", tab == Tab.Shipyard);
            tabStorage.EnableInClassList("tab-active", tab == Tab.Storage);
            tabMarket.EnableInClassList("tab-active", tab == Tab.Market);
            window.Q<Button>("launch").text = Loc.T("terminal.launch");

            cargoLabel.text = Loc.T("hud.cargo", ship.Cargo.Used, ship.Cargo.Capacity);
            cargoFill.style.width = Length.Percent(ship.Cargo.LoadFraction * 100f);
            // No estaleiro a carga atual confundia com a carga da nave a venda.
            var cargoShown = tab == Tab.Shipyard ? DisplayStyle.None : DisplayStyle.Flex;
            cargoLabel.style.display = cargoShown;
            cargoFill.parent.style.display = cargoShown;

            // Estaleiro e armazenamento usam a tela toda; as outras abas deixam a nave a vista.
            window.EnableInClassList("terminal-wide", tab == Tab.Shipyard || tab == Tab.Storage);
            content.Clear();
            fixedContent.Clear();
            bool fixedTab = tab == Tab.Shipyard;
            content.style.display = fixedTab ? DisplayStyle.None : DisplayStyle.Flex;
            fixedContent.style.display = fixedTab ? DisplayStyle.Flex : DisplayStyle.None;
            shipyard ??= new ShipyardView(Player, Refresh);
            if (tab != Tab.Shipyard) shipyard.Hide();
            if (fine > 0)
            {
                var fineRow = Row(content, "market-row");
                Lbl(fineRow, "cell cell-wide").text = Loc.T("terminal.fine", fine.ToString("N0"), Loc.T("corp." + corpId));
                Btn(fineRow, Loc.T("terminal.pay"), () =>
                {
                    if (!Player.Fines.Pay(corpId, Player.Wallet)) { GameMessages.Post("trade.NotEnoughCredits"); return; }
                    GameMessages.Post("msg.fine_paid", fine.ToString("N0"));
                    Refresh();
                }, "btn");
            }
            if (owed > 0)
            {
                var debtRow = Row(content, "market-row");
                Lbl(debtRow, "cell cell-wide").text = Loc.T("terminal.debt", owed.ToString("N0"));
                Btn(debtRow, Loc.T("terminal.pay"), () =>
                {
                    if (!Player.Debts.Pay(Station.DisplayId, Player.Wallet)) { GameMessages.Post("trade.NotEnoughCredits"); return; }
                    GameMessages.Post("msg.debt_paid", owed.ToString("N0"));
                    Refresh();
                }, "btn");
            }
            if (locked) Lbl(content, "label").text = Loc.T(fine > 0 ? "terminal.locked_fine" : "terminal.locked_debt");
            else if (!LawRules.AllowsBuying(Player.ReputationWith(corpId)))
                Lbl(content, "label").text = Loc.T("terminal.low_rep");
            switch (tab)
            {
                case Tab.Market: BuildMarket(); break;
                case Tab.Contracts: BuildContracts(); break;
                case Tab.Shipyard: shipyard.BuildShipyard(fixedContent, Station); break;
                case Tab.Storage: shipyard.BuildStorage(content, Station); break;
                default: BuildServices(); break;
            }
        }

        void BuildMarket()
        {
            var header = Row(content, "market-row");
            foreach (var key in new[] { "terminal.col_resource", "terminal.col_stock", "terminal.col_demand", "terminal.col_buy", "terminal.col_sell", "terminal.col_cargo", "terminal.col_qty" })
                Lbl(header, key == "terminal.col_resource" ? "cell cell-wide" : key is "terminal.col_stock" or "terminal.col_demand" ? "cell cell-narrow" : "cell").text = Loc.T(key);

            var market = Station.Market;
            var cargo = Player.Ship.Cargo;
            foreach (var r in Resources)
            {
                var entry = market.Entry(r);
                if (entry == null) continue;
                if (!quantities.ContainsKey(r)) quantities[r] = 10;

                var row = Row(content, "market-row");
                Lbl(row, "cell cell-wide").text = Loc.T("target." + r.id);
                bool stocked = market.HasStock(r);
                Lbl(row, "cell cell-narrow").text = stocked ? $"{market.Stock(r)}/{market.Capacity(r)}" : "—";
                var demand = Lbl(row, "cell cell-narrow");
                if (stocked && entry.buys)
                {
                    var level = market.Demand(r);
                    demand.text = Loc.T("demand." + level);
                    demand.AddToClassList("demand-" + level.ToString().ToLowerInvariant());
                }
                else demand.text = "—";
                Lbl(row, "cell").text = entry.sells ? market.BuyPriceOf(r).ToString("N0") : "—";
                Lbl(row, "cell").text = entry.buys ? market.PriceOf(r).ToString("N0") : "—";
                int reserved = cargo.Reserved(r);
                Lbl(row, "cell").text = reserved > 0 ? Loc.T("terminal.reserved", cargo.Count(r), reserved) : cargo.Count(r).ToString();

                var qtyBox = Row(row, "cell");
                qtyBox.AddToClassList("cell-qty");
                qtyBox.style.flexDirection = FlexDirection.Row;
                Btn(qtyBox, "−", () => { quantities[r] = Step(quantities[r], -1); Refresh(); }, "btn");
                Lbl(qtyBox, "qty").text = quantities[r].ToString();
                Btn(qtyBox, "+", () => { quantities[r] = Step(quantities[r], +1); Refresh(); }, "btn");

                var buy = Btn(row, Loc.T("terminal.buy"), () => Trade(r, true), "btn");
                buy.SetEnabled(entry.sells);
                var sell = Btn(row, Loc.T("terminal.sell"), () => Trade(r, false), "btn");
                sell.SetEnabled(entry.buys && cargo.Sellable(r) > 0);
            }
        }

        // Passos de 1 ate 10 e de 10 em 10 acima disso.
        static int Step(int q, int dir) =>
            dir > 0 ? (q < 10 ? q + 1 : q + 10) : Mathf.Max(1, q <= 10 ? q - 1 : q - 10);

        void BuildContracts()
        {
            var service = Player.Contracts;
            if (!service) return;
            var stationId = Station.DisplayId;
            double now = service.Clock.Seconds;

            // Ativos (com Entregar nesta estacao quando for o destino).
            Lbl(content, "section-title").text = Loc.T("terminal.contracts_active", service.Log.Active.Count, ContractLog.MaxActive);
            bool anyHere = false;
            foreach (var c in service.Log.Active)
            {
                var row = Row(content, "contract-row");
                ContractCells(row, c, now, true);
                bool here = c.destinationStationId == stationId;
                anyHere |= here;
                Btn(row, Loc.T("terminal.abandon"), () => { service.Abandon(c); Refresh(); }, "btn btn-danger");
            }
            if (anyHere)
                Btn(content, Loc.T("terminal.deliver_all"), () => { service.DeliverAt(stationId); Refresh(); }, "btn btn-deliver");

            // Mural da estacao.
            Lbl(content, "section-title").text = Loc.T("terminal.contracts_board");
            int rep = Player.ReputationWith(Station.Def.CorpId);
            foreach (var c in service.Offers(stationId))
            {
                if (!LawRules.AllowsContract(rep, c.reward)) continue; // reputacao negativa: so os pequenos
                var row = Row(content, "contract-row");
                ContractCells(row, c, now, false);
                var accept = Btn(row, Loc.T("terminal.accept"), () => { service.Accept(stationId, c); Refresh(); }, "btn");
                bool fits = c.type != ContractType.Delivery || Player.Ship.Cargo.Free >= c.quantity;
                accept.SetEnabled(fits && service.Log.Active.Count < ContractLog.MaxActive);
            }
        }

        void ContractCells(VisualElement row, Contract c, double now, bool active)
        {
            Lbl(row, "cell").text = Loc.T(c.type == ContractType.Delivery ? "contract.type_delivery"
                : c.type == ContractType.Hunt ? "contract.type_hunt" : "contract.type_requisition");
            if (c.type == ContractType.Hunt)
            {
                Lbl(row, "cell cell-wide").text = Loc.T("contract.hunt_count", active ? $"{c.delivered}/{c.quantity}" : c.quantity.ToString());
                Lbl(row, "cell cell-wide").text = Loc.T("target." + c.huntFieldId);
                Lbl(row, "cell").text = $"{c.reward:N0} cr";
                Lbl(row, "cell").text = active ? ContractService.FormatTime(c.TimeLeft(now)) : ContractService.FormatTime(c.duration);
                return;
            }
            var what = c.type == ContractType.Requisition && active
                ? $"{Loc.T("target." + c.resourceId)} {c.delivered}/{c.quantity}"
                : $"{Loc.T("target." + c.resourceId)} ×{c.quantity}";
            Lbl(row, "cell cell-wide").text = what;
            Lbl(row, "cell cell-wide").text = c.type == ContractType.Delivery
                ? $"{Loc.T("target." + c.issuerStationId)} → {Loc.T("target." + c.destinationStationId)}"
                : Loc.T("target." + c.destinationStationId);
            Lbl(row, "cell").text = $"{c.reward:N0} cr";
            Lbl(row, "cell").text = active ? ContractService.FormatTime(c.TimeLeft(now)) : ContractService.FormatTime(c.duration);
        }

        void BuildServices()
        {
            // Nome da nave (max. 18 caracteres): so em estacao com estaleiro (a nave nova vem com o nome do modelo).
            if (ShipyardView.HasShipyard(Station))
            {
                var nameRow = Row(content, "market-row");
                Lbl(nameRow, "cell cell-wide").text = Loc.T("terminal.ship_name");
                var field = new TextField { value = Player.ShipName, maxLength = PlayerContext.MaxShipNameLength };
                field.AddToClassList("name-field");
                nameRow.Add(field);
                Btn(nameRow, Loc.T("terminal.rename"), () =>
                {
                    var clean = PlayerContext.CleanShipName(field.value);
                    if (clean.Length == 0) return;
                    Player.ShipName = clean;
                    GameMessages.Post("msg.ship_renamed", clean);
                    Refresh();
                }, "btn");
            }

            // Combustivel (fase 5): cobra sempre, mesmo no modo de teste.
            var tank = Player.Fuel ? Player.Fuel.Tank : null;
            int refuel = tank != null ? tank.RefuelCost() : 0;
            var fuelRow = Row(content, "market-row");
            Lbl(fuelRow, "cell cell-wide").text = Loc.T("terminal.fuel");
            Lbl(fuelRow, "label").text = refuel > 0
                ? Loc.T("terminal.fuel_cost", Mathf.FloorToInt(tank.Fraction * 100f), refuel.ToString("N0"))
                : Loc.T("terminal.service_ok");
            if (refuel > 0)
                Btn(fuelRow, Loc.T("terminal.do_refuel"), () =>
                {
                    if (!Player.Wallet.TrySpend(refuel)) { GameMessages.Post("trade.NotEnoughCredits"); return; }
                    tank.Fill();
                    GameMessages.Post("msg.refueled", refuel);
                    Refresh();
                }, "btn");

            var hp = Player.Health ? Player.Health.State : null;
            int repair = hp != null ? Mathf.CeilToInt((hp.MaxHull - hp.Hull) * RepairPerHp) : 0;
            var repairRow = Row(content, "market-row");
            Lbl(repairRow, "cell cell-wide").text = Loc.T("terminal.repair");
            Lbl(repairRow, "label").text = repair > 0
                ? Loc.T("terminal.repair_cost", Mathf.RoundToInt(hp.HullFraction * 100), repair.ToString("N0"))
                : Loc.T("terminal.service_ok");
            if (repair > 0)
                Btn(repairRow, Loc.T("terminal.do_repair"), () =>
                {
                    if (!Player.Wallet.TrySpend(repair)) { GameMessages.Post("trade.NotEnoughCredits"); return; }
                    hp.RepairHull();
                    GameMessages.Post("msg.repaired", repair);
                    Refresh();
                }, "btn");

            int ammo = AmmoCost();
            var ammoRow = Row(content, "market-row");
            Lbl(ammoRow, "cell cell-wide").text = Loc.T("terminal.ammo");
            Lbl(ammoRow, "label").text = ammo > 0 ? Loc.T("terminal.ammo_cost", ammo.ToString("N0")) : Loc.T("terminal.service_ok");
            if (ammo > 0)
                Btn(ammoRow, Loc.T("terminal.do_ammo"), () =>
                {
                    if (!Player.Wallet.TrySpend(ammo)) { GameMessages.Post("trade.NotEnoughCredits"); return; }
                    Player.Weapons.Loadout.RefillAmmo();
                    GameMessages.Post("msg.rearmed", ammo);
                    Refresh();
                }, "btn");
        }

        const float RepairPerHp = 4f; // creditos por ponto de casco

        int AmmoCost()
        {
            var loadout = Player.Weapons ? Player.Weapons.Loadout : null;
            if (loadout == null) return 0;
            int cost = 0;
            foreach (var s in loadout.slots)
            {
                var def = WeaponCatalog.Get(s.kind);
                if (def && def.UsesAmmo) cost += (def.ammoCapacity - s.ammo) * def.ammoPrice;
            }
            return cost;
        }

        void Trade(ResourceDef r, bool buy)
        {
            if (buy && !LawRules.AllowsBuying(Player.ReputationWith(Station.Def.CorpId))) { GameMessages.Post("msg.low_rep_buy"); return; }
            var m = Station.Market;
            var result = buy
                ? m.Buy(r, quantities[r], Player.Ship.Cargo, Player.Wallet)
                : m.Sell(r, quantities[r], Player.Ship.Cargo, Player.Wallet);
            GameMessages.Post(result.ok
                ? (buy ? "msg.bought" : "msg.sold")
                : "trade." + result.reason, result.quantity, Loc.T("target." + r.id), result.credits);
            Refresh();
        }

        static VisualElement Row(VisualElement parent, string cls)
        {
            var e = new VisualElement();
            e.AddToClassList(cls);
            parent.Add(e);
            return e;
        }

        static Label Lbl(VisualElement parent, string classes)
        {
            var l = new Label();
            foreach (var c in classes.Split(' ')) l.AddToClassList(c);
            parent.Add(l);
            return l;
        }

        static Button Btn(VisualElement parent, string text, System.Action onClick, string classes)
        {
            var b = new Button(onClick) { text = text };
            foreach (var c in classes.Split(' ')) b.AddToClassList(c);
            parent.Add(b);
            return b;
        }
    }
}
