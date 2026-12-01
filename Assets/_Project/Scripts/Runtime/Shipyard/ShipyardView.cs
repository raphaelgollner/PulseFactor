using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Abas ESTALEIRO e ARMAZENAMENTO do terminal. Overhaul de 2026-11-27 (mockup do autor), tres abas:
    //   DISPONIVEIS PARA COMPRA: previa 3D | lista das naves | descricao e numeros. Sempre na cor de fabrica.
    //   ARMAMENTOS: previa com as armas e os encaixes embaixo | armas compativeis com o encaixe | descricao e valor.
    //               Comprar pede confirmacao; a arma trocada e vendida por 50%.
    //   CUSTOMIZACAO: previa grande | cor primaria, secundaria e propulsores (ambar ou ciano).
    // Previa: segura o mouse e arrasta para girar; ao soltar, volta a girar sozinha. O estado sobrevive aos Refresh.
    public class ShipyardView
    {
        enum Mode { Buy, Weapons, Modify }

        public static readonly Color[] Palette =
        {
            new(0.92f, 0.93f, 0.95f), new(0.55f, 0.58f, 0.62f), new(0.18f, 0.19f, 0.22f), new(0.85f, 0.15f, 0.12f),
            new(0.95f, 0.5f, 0.1f), new(0.95f, 0.82f, 0.15f), new(0.25f, 0.65f, 0.25f), new(0.33f, 0.38f, 0.22f),
            new(0.15f, 0.65f, 0.85f), new(0.15f, 0.25f, 0.6f), new(0.55f, 0.25f, 0.75f), new(0.9f, 0.4f, 0.65f),
        };

        public const float ResaleRate = 0.5f; // arma trocada volta por metade do preco (decisao do autor)

        readonly PlayerContext player;
        readonly Action refresh;

        Station station;
        ShipyardCatalog catalog;
        Mode mode = Mode.Buy;
        ShipModelDef buyModel;
        ShipBlueprint draft;                 // customizacao: nave atual com a pintura escolhida
        string modifyingId;
        bool customPaint, startCustom;
        readonly int[] colors = { 0, 2 };    // primaria e secundaria (indices da paleta)
        readonly int[] startColors = { 0, 2 };
        bool cyan, startCyan;                // propulsores
        int slot = 0;                        // encaixe escolhido em ARMAMENTOS
        (WeaponKind kind, DockSize size, int tier)? pick; // arma escolhida na lista
        bool confirming;

        public ShipyardView(PlayerContext player, Action refresh)
        {
            this.player = player;
            this.refresh = refresh;
        }

        public static bool HasShipyard(Station s) => s && s.Def && new ShipyardCatalog(s.Def).IsOpen;

        public void Hide() => ShipPreview.Instance.Hide();

        // ---------- ESTALEIRO ----------

        public void BuildShipyard(VisualElement content, Station current)
        {
            if (station != current) { station = current; catalog = new ShipyardCatalog(current.Def); mode = Mode.Buy; buyModel = null; }
            if (mode == Mode.Modify && modifyingId != player.Fleet.Fleet.Active?.id) ResetModify(); // trocou de nave
            if (PreparingBanner(content)) return;

            var modes = Row(content, "shipyard-modes");
            Btn(modes, Loc.T("shipyard.mode_buy"), () => { mode = Mode.Buy; refresh(); }, "tab" + (mode == Mode.Buy ? " tab-active" : ""));
            Btn(modes, Loc.T("shipyard.mode_weapons"), () => { mode = Mode.Weapons; pick = null; confirming = false; refresh(); }, "tab" + (mode == Mode.Weapons ? " tab-active" : ""));
            Btn(modes, Loc.T("shipyard.mode_modify"), () => { ResetModify(); refresh(); }, "tab" + (mode == Mode.Modify ? " tab-active" : ""));

            switch (mode)
            {
                case Mode.Buy: BuildBuy(content); break;
                case Mode.Weapons: BuildWeapons(content); break;
                default: BuildModify(content); break;
            }
        }

        // Previa 3D que gira com o mouse.
        VisualElement Preview(VisualElement parent, string cls)
        {
            var img = new Image { image = ShipPreview.Instance.Texture, scaleMode = ScaleMode.ScaleAndCrop };
            img.AddToClassList("shipyard-preview");
            img.AddToClassList(cls);
            bool dragging = false;
            img.RegisterCallback<PointerDownEvent>(e => { dragging = true; img.CapturePointer(e.pointerId); });
            img.RegisterCallback<PointerMoveEvent>(e => { if (dragging) ShipPreview.Instance.Drag(new Vector2(-e.deltaPosition.x, -e.deltaPosition.y)); });
            img.RegisterCallback<PointerUpEvent>(e => { dragging = false; img.ReleasePointer(e.pointerId); });
            img.RegisterCallback<PointerCaptureOutEvent>(_ => dragging = false);
            parent.Add(img);
            Lbl(parent, "label-small shipyard-hint").text = Loc.T("shipyard.drag_hint");
            return img;
        }

        // ---------- DISPONIVEIS PARA COMPRA ----------

        void BuildBuy(VisualElement content)
        {
            var models = catalog.Models.ToList();
            if (!buyModel || !models.Contains(buyModel)) buyModel = models.FirstOrDefault();
            var layout = Row(content, "shipyard-layout");
            var left = Row(layout, "shipyard-left");
            Preview(left, "preview-buy");
            var bp = buyModel ? buyModel.ToBlueprint() : null;
            ShipPreview.Instance.Show(bp);

            var mid = Panel(layout, "shipyard-list", "shipyard.available");
            var list = new ScrollView();
            list.AddToClassList("shipyard-scroll");
            mid.Add(list);
            foreach (var m in models)
            {
                var model = m;
                Item(list, Loc.T("model." + m.id), $"{Loc.T("class." + m.body.classDef.shipClass)} · {m.body.size}", m == buyModel, () => { buyModel = model; refresh(); });
            }
            if (models.Count == 0) Lbl(list, "label-small").text = Loc.T("shipyard.none_for_sale");

            var right = Panel(layout, "shipyard-info", "shipyard.description");
            if (bp == null) return;
            var def = bp.body.classDef;
            Lbl(right, "shipyard-stat-title").text = $"{Loc.T("model." + buyModel.id)} · {Loc.T("class." + def.shipClass)} · {bp.body.size}";
            Lbl(right, "shipyard-desc").text = Describe(buyModel);
            var stats = Row(right, "shipyard-stats");
            Stat(stats, "shipyard.stat_speed", $"{Mathf.RoundToInt(def.maxSpeed)} m/s");
            Stat(stats, "shipyard.stat_cargo", $"{def.cargoCapacity} t");
            Stat(stats, "shipyard.stat_shield", Mathf.RoundToInt(def.shieldCapacity).ToString());
            if (def.startingHull) Stat(stats, "shipyard.stat_hull", def.startingHull.baseHp.ToString());
            var sizes = ShipSlots.Sizes(bp);
            Stat(stats, "shipyard.stat_slots", sizes.Length == 0 ? "0" : $"{sizes.Length} ({string.Join(", ", sizes.Select(s => s.ToString()))})");
            int price = ShipPricing.ShipPrice(bp);
            Stat(stats, "shipyard.stat_price", price.ToString("N0") + " cr", "shipyard-stat-price");

            var footer = Row(right, "shipyard-footer");
            Lbl(footer, "label-small").text = Loc.T("shipyard.fleet", player.Fleet.Fleet.Count, Fleet.MaxShips);
            var buy = Btn(footer, Loc.T("shipyard.buy"), () => Buy(bp), "btn btn-deliver");
            buy.SetEnabled(player.Wallet.Credits >= price && player.Fleet.Fleet.CanAdd);
        }

        // Descricao curta: fabricante e para que serve.
        static string Describe(ShipModelDef m)
        {
            string own = Loc.T("model." + m.id + ".desc");
            if (!string.IsNullOrEmpty(own) && !own.Contains("model." + m.id + ".desc")) return own;
            var maker = m.body.manufacturer ? Loc.T("maker." + m.body.manufacturer.id) : "?";
            return Loc.T("shipyard.desc_" + m.body.classDef.shipClass, maker, Loc.T("model." + m.id), m.body.size);
        }

        void Buy(ShipBlueprint bp)
        {
            if (!LawRules.AllowsBuying(player.ReputationWith(station.Def.CorpId))) { GameMessages.Post("msg.low_rep_buy"); return; }
            // Sempre na cor de fabrica; o nome e o do modelo (o jogador renomeia nos servicos).
            var copy = Copy(bp);
            copy.paint = null;
            var e = player.Fleet.Buy(copy, Loc.T("model." + buyModel.id), station);
            if (e != ShipyardError.None) GameMessages.Post("shipyard." + e);
            refresh();
        }

        // ---------- ARMAMENTOS ----------

        void BuildWeapons(VisualElement content)
        {
            var loadout = player.Weapons ? player.Weapons.Loadout : null;
            if (loadout == null) return;
            slot = Mathf.Clamp(slot, 0, Mathf.Max(0, loadout.slots.Length - 1));
            var layout = Row(content, "shipyard-layout");
            var left = Row(layout, "shipyard-left");
            Preview(left, "preview-weapons");

            // Previa com a arma escolhida ja no encaixe (ainda sem comprar).
            var shown = new WeaponLoadout(loadout.slots.Length, loadout.sizes);
            for (int i = 0; i < loadout.slots.Length; i++)
            {
                var s = loadout.slots[i];
                shown.slots[i] = new WeaponSlot { kind = s.kind, size = s.size, tier = s.tier, group = s.group };
            }
            if (pick is { } pk && slot < shown.slots.Length) { shown.slots[slot].kind = pk.kind; shown.slots[slot].size = pk.size; shown.slots[slot].tier = pk.tier; }
            ShipPreview.Instance.Show(player.Fleet.ActiveBlueprint, shown);
            if (loadout.slots.Length > 0) ShipPreview.Instance.Focus(slot);

            // Encaixes da nave, embaixo da previa.
            var slots = Row(left, "slot-row");
            if (loadout.slots.Length == 0) Lbl(slots, "label-small").text = Loc.T("shipyard.no_slots");
            for (int i = 0; i < loadout.slots.Length; i++)
            {
                int index = i;
                var s = loadout.slots[i];
                var b = new Button(() => { slot = index; pick = null; confirming = false; refresh(); });
                b.AddToClassList("slot-box");
                if (i == slot) b.AddToClassList("slot-box-selected");
                Lbl(b, "slot-size").text = $"{loadout.SlotSize(i)} {i + 1:00}";
                Lbl(b, "slot-weapon").text = s.Empty ? Loc.T("shipyard.slot_empty") : Short(s.kind, s.size, s.tier);
                slots.Add(b);
            }
            Lbl(left, "label-small shipyard-hint").text = Loc.T("shipyard.slots_hint");
            if (loadout.slots.Length == 0) return;

            var current = loadout.slots[slot];
            var slotSize = loadout.SlotSize(slot);
            var mid = Panel(layout, "shipyard-list", "shipyard.armaments_for", $"{slotSize} {slot + 1:00}");
            var list = new ScrollView();
            list.AddToClassList("shipyard-scroll");
            mid.Add(list);
            foreach (var kind in WeaponRules.ForSale)
            {
                if (kind != WeaponKind.MiningLaser && WeaponCatalog.Get(kind) == null) continue;
                foreach (var size in WeaponRules.SizesOf(kind))
                {
                    if (!WeaponRules.Fits(slotSize, size)) continue;
                    for (int tier = 0; tier < WeaponRules.Tiers; tier++)
                    {
                        var option = (kind, size, tier);
                        bool installed = current.kind == kind && current.size == size && current.tier == tier;
                        Item(list, WeaponCatalog.Name(kind, size, tier),
                            installed ? Loc.T("shipyard.installed") : WeaponCatalog.Price(kind, size, tier).ToString("N0") + " cr",
                            pick is { } p && p == option, () => { pick = option; confirming = false; refresh(); });
                    }
                }
            }

            var right = Panel(layout, "shipyard-info", "shipyard.description");
            if (pick is not { } choice)
            {
                Lbl(right, "shipyard-stat-title").text = current.Empty ? Loc.T("shipyard.slot_empty") : WeaponCatalog.Name(current);
                Lbl(right, "shipyard-desc").text = Loc.T("shipyard.pick_weapon");
                if (!current.Empty) WeaponStats(right, current.kind, current.size, current.tier);
                return;
            }
            Lbl(right, "shipyard-stat-title").text = WeaponCatalog.Name(choice.kind, choice.size, choice.tier);
            Lbl(right, "shipyard-desc").text = Loc.T("weapon_desc." + choice.kind);
            WeaponStats(right, choice.kind, choice.size, choice.tier);

            bool same = current.kind == choice.kind && current.size == choice.size && current.tier == choice.tier;
            int price = WeaponCatalog.Price(choice.kind, choice.size, choice.tier);
            int resale = current.Empty ? 0 : Mathf.RoundToInt(WeaponCatalog.Price(current.kind, current.size, current.tier) * ResaleRate);
            int total = Mathf.Max(0, price - resale);
            var footer = Row(right, "shipyard-footer");
            if (same) { Lbl(footer, "label-small").text = Loc.T("shipyard.installed"); return; }
            if (!confirming)
            {
                var buy = Btn(footer, Loc.T("shipyard.buy"), () => { confirming = true; refresh(); }, "btn btn-deliver");
                buy.SetEnabled(player.Wallet.Credits >= total);
                if (player.Wallet.Credits < total) Lbl(footer, "shipyard-warning").text = Loc.T("shipyard.NotEnoughCredits");
                return;
            }
            // Confirmacao: o que paga e, se houver troca, a venda da arma atual.
            var box = Row(right, "confirm-box");
            Lbl(box, "shipyard-stat").text = current.Empty
                ? Loc.T("shipyard.confirm_buy", WeaponCatalog.Name(choice.kind, choice.size, choice.tier), price.ToString("N0"))
                : Loc.T("shipyard.confirm_swap", WeaponCatalog.Name(choice.kind, choice.size, choice.tier), price.ToString("N0"),
                    WeaponCatalog.Name(current), resale.ToString("N0"), total.ToString("N0"));
            var row = Row(box, "shipyard-modes");
            Btn(row, Loc.T("shipyard.confirm"), () => BuyWeapon(loadout, choice, total, resale), "btn btn-deliver");
            Btn(row, Loc.T("shipyard.cancel"), () => { confirming = false; refresh(); }, "btn");
        }

        void WeaponStats(VisualElement parent, WeaponKind kind, DockSize size, int tier)
        {
            var stats = Row(parent, "shipyard-stats");
            if (kind == WeaponKind.MiningLaser)
            {
                Stat(stats, "shipyard.stat_mining", Loc.T("shipyard.mining_rate", MiningSpec.Rate(tier).ToString("0.0")));
                Stat(stats, "shipyard.stat_range", $"{Mathf.RoundToInt(MiningSpec.Range)} m");
            }
            else if (WeaponCatalog.Get(kind, size, tier) is { } d)
            {
                Stat(stats, "shipyard.stat_dps", (d.damage * d.fireRate).ToString("0.#"));
                Stat(stats, "shipyard.stat_range", $"{Mathf.RoundToInt(d.range)} m");
                if (d.UsesAmmo) Stat(stats, "shipyard.stat_ammo", Loc.T("shipyard.ammo_units", d.ammoCapacity));
                else Stat(stats, "shipyard.stat_energy", d.energyPerShot.ToString("0.##"));
            }
            Stat(stats, "shipyard.stat_price", WeaponCatalog.Price(kind, size, tier).ToString("N0") + " cr", "shipyard-stat-price");
        }

        void BuyWeapon(WeaponLoadout loadout, (WeaponKind kind, DockSize size, int tier) choice, int total, int resale)
        {
            confirming = false;
            if (!player.Wallet.TrySpend(total)) { GameMessages.Post("shipyard.NotEnoughCredits"); refresh(); return; }
            var s = loadout.slots[slot];
            bool hadWeapon = !s.Empty;
            s.kind = choice.kind;
            s.size = choice.size;
            s.tier = choice.tier;
            var def = WeaponCatalog.Get(s);
            s.ammo = def ? def.ammoCapacity : 0;
            s.cooldown = 0f;
            if (!hadWeapon) s.group = WeaponLoadout.DefaultGroup(slot);
            GameMessages.Post(hadWeapon ? "msg.weapon_swapped" : "msg.weapon_installed", WeaponCatalog.Name(s), total, resale);
            pick = null;
            player.Weapons.RefreshVisuals();
            refresh();
        }

        static string Short(WeaponKind kind, DockSize size, int tier) => kind switch
        {
            WeaponKind.MiningLaser => Loc.T("shipyard.short_mining", WeaponRules.Roman(tier)),
            _ => $"{Loc.T("shipyard.short_" + kind)} MK-{WeaponRules.Roman(tier)}",
        };

        // ---------- CUSTOMIZACAO ----------

        void ResetModify()
        {
            mode = Mode.Modify;
            modifyingId = player.Fleet.Fleet.Active?.id;
            draft = Copy(player.Fleet.ActiveBlueprint);
            customPaint = draft.paint != null;
            cyan = false;
            if (customPaint)
            {
                colors[0] = Nearest(draft.paint.body.primary);
                colors[1] = Nearest(draft.paint.body.secondary);
                cyan = ShipPaint.IsCyan(draft.paint.body.accent);
            }
            startCustom = customPaint;
            Array.Copy(colors, startColors, 2);
            startCyan = cyan;
        }

        bool PaintChanged => customPaint != startCustom || (customPaint && (!colors.SequenceEqual(startColors) || cyan != startCyan));

        void BuildModify(VisualElement content)
        {
            var layout = Row(content, "shipyard-layout");
            var left = Row(layout, "shipyard-left shipyard-left-wide");
            Preview(left, "preview-modify");
            ShipPreview.Instance.Show(WithPaint(draft));
            Lbl(left, "shipyard-stat-title").text = $"{player.ShipName} · {Loc.T("class." + draft.body.classDef.shipClass)} · {draft.body.size}";

            var right = Panel(layout, "shipyard-info", "shipyard.colors");
            var toggle = Row(right, "shipyard-modes");
            Btn(toggle, Loc.T("shipyard.paint_factory"), () => { customPaint = false; refresh(); }, "tab" + (!customPaint ? " tab-active" : ""));
            Btn(toggle, Loc.T("shipyard.paint_custom"), () => { customPaint = true; refresh(); }, "tab" + (customPaint ? " tab-active" : ""));
            if (customPaint)
            {
                Swatches(right, "shipyard.color_primary", Palette, colors[0], i => colors[0] = i);
                Swatches(right, "shipyard.color_secondary", Palette, colors[1], i => colors[1] = i);
                Swatches(right, "shipyard.color_thrusters", new[] { ShipPaint.Amber, ShipPaint.Cyan }, cyan ? 1 : 0, i => cyan = i == 1);
            }
            int price = player.Fleet.ModifyPrice(WithPaint(draft), PaintChanged);
            var footer = Row(right, "shipyard-footer");
            Lbl(footer, "shipyard-price").text = Loc.T("shipyard.value", price.ToString("N0"));
            var apply = Btn(footer, Loc.T("shipyard.apply"), Apply, "btn btn-deliver");
            apply.SetEnabled(price > 0 && player.Wallet.Credits >= price);
        }

        void Swatches(VisualElement parent, string key, Color[] palette, int selected, Action<int> set)
        {
            Lbl(parent, "swatch-title").text = Loc.T(key);
            var row = Row(parent, "swatch-row");
            for (int i = 0; i < palette.Length; i++)
            {
                int c = i;
                var sw = new VisualElement();
                sw.AddToClassList("swatch");
                if (selected == i) sw.AddToClassList("swatch-selected");
                sw.style.backgroundColor = palette[i];
                sw.RegisterCallback<ClickEvent>(_ => { set(c); refresh(); });
                row.Add(sw);
            }
        }

        void Apply()
        {
            var e = player.Fleet.Modify(WithPaint(draft), PaintChanged);
            if (e != ShipyardError.None) GameMessages.Post("shipyard." + e);
            else ResetModify();
            refresh();
        }

        ShipBlueprint WithPaint(ShipBlueprint bp)
        {
            var copy = Copy(bp);
            copy.paint = null;
            if (customPaint)
            {
                var p = new BlockPaint { primary = Palette[colors[0]], secondary = Palette[colors[1]], accent = cyan ? ShipPaint.Cyan : ShipPaint.Amber };
                copy.paint = new PaintScheme { cockpit = p, body = p, tail = p, wing = p };
            }
            return copy;
        }

        static ShipBlueprint Copy(ShipBlueprint bp) => new()
        {
            cockpit = bp.cockpit, body = bp.body, tail = bp.tail, wing = bp.wing, paint = bp.paint,
        };

        static int Nearest(Color c)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < Palette.Length; i++)
            {
                var p = Palette[i];
                float d = (p.r - c.r) * (p.r - c.r) + (p.g - c.g) * (p.g - c.g) + (p.b - c.b) * (p.b - c.b);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // Troca esperando doca: so a faixa de "preparando" e o botao de cancelar.
        bool PreparingBanner(VisualElement content)
        {
            if (!player.Fleet.Preparing) return false;
            var box = Row(content, "preparing");
            Lbl(box, "preparing-title").text = Loc.T("shipyard.preparing");
            Lbl(box, "label").text = Loc.T("shipyard.preparing_queue", player.Fleet.PreparingQueuePosition);
            Btn(box, Loc.T("shipyard.cancel"), () => { player.Fleet.CancelPreparing(); refresh(); }, "btn btn-danger");
            return true;
        }

        // Painel com titulo (colunas do meio e da direita).
        static VisualElement Panel(VisualElement parent, string cls, string titleKey, params object[] args)
        {
            var p = Row(parent, "shipyard-panel " + cls);
            Lbl(p, "shipyard-panel-title").text = Loc.T(titleKey, args);
            return p;
        }

        // Linha da lista: nome e, embaixo, a linha menor (classe, preco...).
        static void Item(VisualElement parent, string name, string sub, bool selected, Action onClick)
        {
            var b = new Button(onClick);
            b.AddToClassList("list-item");
            if (selected) b.AddToClassList("list-item-selected");
            Lbl(b, "list-item-name").text = name;
            Lbl(b, "list-item-sub").text = sub;
            parent.Add(b);
        }

        static void Stat(VisualElement parent, string key, string value, string extra = null)
        {
            var row = Row(parent, "stat-line");
            Lbl(row, "stat-name").text = Loc.T(key);
            Lbl(row, "stat-value" + (extra != null ? " " + extra : "")).text = value;
        }

        // ---------- ARMAZENAMENTO ----------

        public void BuildStorage(VisualElement content, Station current)
        {
            Hide();
            if (PreparingBanner(content)) return;
            var service = player.Fleet;
            var fleet = service.Fleet;
            Lbl(content, "section-title").text = Loc.T("storage.title", fleet.Count, Fleet.MaxShips);

            ShipRow(content, fleet.Active, true, current);
            foreach (var s in fleet.Stored.Where(s => s.stationId == current.DisplayId)) ShipRow(content, s, false, current);
            foreach (var s in fleet.Stored.Where(s => s.stationId != current.DisplayId)) ShipRow(content, s, false, current);
            if (fleet.Stored.Count == 0) Lbl(content, "label-small").text = Loc.T("storage.empty");
        }

        string sellConfirm;

        void ShipRow(VisualElement parent, ShipRecord ship, bool active, Station current)
        {
            var service = player.Fleet;
            var body = service.Block(ship.body);
            var row = Row(parent, "storage-row");
            var thumb = new Image { image = ShipPreview.Instance.Thumbnail(body), scaleMode = ScaleMode.ScaleToFit };
            thumb.AddToClassList("storage-thumb");
            row.Add(thumb);
            var info = Row(row, "storage-info");
            Lbl(info, "label").text = active ? player.ShipName : ship.name;
            Lbl(info, "label-small").text = body
                ? $"{Loc.T("model." + body.ModelId)} · {Loc.T("class." + body.classDef.shipClass)} · {body.size}"
                : ship.body;
            int cargo = active ? player.Ship.Cargo.Used : ship.cargo.Sum(c => c.count);
            Lbl(info, "label-small").text = Loc.T("storage.cargo", cargo);

            if (active)
            {
                Lbl(row, "storage-state").text = Loc.T("storage.in_use");
                return;
            }
            bool here = ship.stationId == current.DisplayId;
            Lbl(row, "storage-state").text = here ? Loc.T("storage.here") : Loc.T("storage.at", Loc.T("target." + ship.stationId));
            if (here)
            {
                Btn(row, Loc.T("storage.use"), () =>
                {
                    var e = service.Swap(ship.id, current);
                    if (e != ShipyardError.None) GameMessages.Post("shipyard." + e);
                    refresh();
                }, "btn btn-deliver");
                // Vender (ALPHA 2): so vazia, com confirmacao no segundo clique.
                int sell = service.SellPrice(ship);
                bool confirm = sellConfirm == ship.id;
                Btn(row, confirm ? Loc.T("storage.sell_confirm", sell.ToString("N0")) : Loc.T("storage.sell", sell.ToString("N0")), () =>
                {
                    if (sellConfirm != ship.id) { sellConfirm = ship.id; refresh(); return; }
                    sellConfirm = null;
                    var e = service.Sell(ship.id, current);
                    if (e == ShipyardError.CargoTooBig) GameMessages.Post("storage.sell_cargo");
                    else if (e != ShipyardError.None) GameMessages.Post("shipyard." + e);
                    refresh();
                }, confirm ? "btn btn-danger" : "btn");
                return;
            }
            // Em outra estacao: transporte ate este estaleiro por uma taxa pela distancia.
            var galaxy = player.Route ? player.Route.Galaxy : null;
            int fee = service.TransportFee(ship, current, galaxy);
            if (fee < 0) return;
            var bring = Btn(row, Loc.T("storage.transport", fee.ToString("N0")), () =>
            {
                var e = service.Transport(ship.id, current, galaxy);
                if (e != ShipyardError.None) GameMessages.Post("shipyard." + e);
                refresh();
            }, "btn");
            bring.SetEnabled(player.Wallet.Credits >= fee);
        }

        // ---------- Elementos ----------

        static void Section(VisualElement parent, string key, params object[] args) => Lbl(parent, "shipyard-section").text = Loc.T(key, args);

        static void Card(VisualElement parent, BlockDef thumbOf, string label, string price, bool selected, Action onClick)
        {
            var card = new Button(onClick);
            card.AddToClassList("part-card");
            if (selected) card.AddToClassList("part-card-selected");
            var img = new Image { image = ShipPreview.Instance.Thumbnail(thumbOf), scaleMode = ScaleMode.ScaleToFit };
            img.AddToClassList("part-thumb");
            card.Add(img);
            Lbl(card, "part-name").text = label;
            Lbl(card, "part-price").text = price;
            parent.Add(card);
        }

        static VisualElement Row(VisualElement parent, string cls)
        {
            var e = new VisualElement();
            foreach (var c in cls.Split(' ')) e.AddToClassList(c);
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

        static Button Btn(VisualElement parent, string text, Action onClick, string classes)
        {
            var b = new Button(onClick) { text = text };
            foreach (var c in classes.Split(' ')) b.AddToClassList(c);
            parent.Add(b);
            return b;
        }
    }
}
