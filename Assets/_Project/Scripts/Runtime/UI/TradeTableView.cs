using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Aba "Tabela comercial" do terminal (ALPHA 2, pedido do autor): precos de todos os produtos em todas as
    // estacoes. Sub-abas: o setor atual (ex.: ASTER) e SISTEMA (todos os setores juntos). Colunas PRODUTO, COMPRA
    // (a estacao vende), VENDA (a estacao compra), DEMANDA e LOCAL (sistema · setor · astro · estacao); clicar no
    // titulo ordena (de novo inverte). Cada linha tem o botao quadrado de tracar rota ate a estacao.
    // Os precos vem do mesmo calculo do mercado (estoque, demanda e desconto de reputacao), inclusive de setores
    // que nao estao carregados (a economia roda para a galaxia inteira).
    public class TradeTableView
    {
        enum Col { Product, Buy, Sell, Demand, Place }

        readonly PlayerContext player;
        readonly System.Action refresh;
        bool system;
        Col sort = Col.Product;
        bool descending;

        public TradeTableView(PlayerContext player, System.Action refresh)
        {
            this.player = player;
            this.refresh = refresh;
        }

        struct Row
        {
            public string product, place, sectorId, stationId;
            public int buy, sell; // -1 = nao negocia
            public int demand;     // -1 = sem demanda (nao compra ou sem estoque)
        }

        public void Build(VisualElement content, Station here)
        {
            var galaxy = player.Contracts ? player.Contracts.Galaxy : null;
            var current = player.Sectors ? player.Sectors.Current : null;
            if (!galaxy || !current) return;

            var subtabs = new VisualElement();
            subtabs.AddToClassList("terminal-tabs");
            subtabs.AddToClassList("trade-subtabs");
            content.Add(subtabs);
            Tab(subtabs, Loc.T("body." + current.id).ToUpperInvariant(), !system, () => { system = false; refresh(); });
            Tab(subtabs, Loc.T("trade.system"), system, () => { system = true; refresh(); });

            var rows = Rows(galaxy, system ? galaxy.sectors : new List<SectorDef> { current });
            rows = Sorted(rows).ToList();

            var header = new VisualElement();
            header.AddToClassList("market-row");
            header.AddToClassList("trade-row");
            content.Add(header);
            Header(header, Col.Product, "trade.col_product", "cell cell-wide");
            Header(header, Col.Buy, "trade.col_buy", "cell");
            Header(header, Col.Sell, "trade.col_sell", "cell");
            Header(header, Col.Demand, "trade.col_demand", "cell cell-narrow");
            Header(header, Col.Place, "trade.col_place", "cell trade-place");

            var route = player.Route;
            foreach (var r in rows)
            {
                var row = new VisualElement();
                row.AddToClassList("market-row");
                row.AddToClassList("trade-row");
                if (here && r.stationId == here.DisplayId) row.AddToClassList("trade-here");
                content.Add(row);
                Cell(row, "cell cell-wide", r.product);
                Cell(row, "cell", r.buy >= 0 ? r.buy.ToString("N0") : "—");
                Cell(row, "cell", r.sell >= 0 ? r.sell.ToString("N0") : "—");
                var d = Cell(row, "cell cell-narrow", r.demand >= 0 ? Loc.T("demand." + (DemandLevel)r.demand) : "—");
                if (r.demand >= 0) d.AddToClassList("demand-" + ((DemandLevel)r.demand).ToString().ToLowerInvariant());
                Cell(row, "cell trade-place", r.place);
                var sectorId = r.sectorId; var stationId = r.stationId;
                bool routed = route && route.HasRoute && route.DestinationId == stationId;
                var b = new Button(() =>
                {
                    if (!route) return;
                    route.SetDestination(sectorId, stationId);
                    GameMessages.Post("msg.route_set", Loc.T("target." + stationId));
                    refresh();
                }) { tooltip = Loc.T("trade.plot_route") };
                b.AddToClassList("btn");
                b.AddToClassList("btn-route");
                b.EnableInClassList("btn-route-on", routed);
                UiIcon.Add(b, "map", routed ? 2 : 1);
                row.Add(b);
            }
        }

        List<Row> Rows(GalaxyDef galaxy, IEnumerable<SectorDef> sectors)
        {
            var list = new List<Row>();
            var service = player.Contracts;
            string systemName = Loc.T("system.name");
            foreach (var sector in sectors)
            {
                if (!sector) continue;
                foreach (var st in sector.stations)
                {
                    if (st?.def == null) continue;
                    var market = new Market(st.def, player.Config, service.Reputation, service.Economy);
                    var parts = new List<string> { systemName, Loc.T("body." + sector.id) };
                    if (!string.IsNullOrEmpty(st.at.parentId) && st.at.parentId != sector.id) parts.Add(Loc.T("target." + st.at.parentId));
                    parts.Add(Loc.T("target." + st.def.id));
                    string place = string.Join(" · ", parts);
                    foreach (var e in st.def.market)
                    {
                        if (!e.resource || (!e.buys && !e.sells)) continue;
                        bool stocked = market.HasStock(e.resource);
                        list.Add(new Row
                        {
                            product = Loc.T("target." + e.resource.id),
                            buy = e.sells ? market.BuyPriceOf(e.resource) : -1,
                            sell = e.buys ? market.PriceOf(e.resource) : -1,
                            demand = e.buys && stocked ? (int)market.Demand(e.resource) : -1,
                            place = place, sectorId = sector.id, stationId = st.def.id,
                        });
                    }
                }
            }
            return list;
        }

        // Sem preco (—) vai sempre para o fim, nos dois sentidos.
        IEnumerable<Row> Sorted(List<Row> rows)
        {
            System.Func<Row, int> missing = sort switch
            {
                Col.Buy => r => r.buy < 0 ? 1 : 0,
                Col.Sell => r => r.sell < 0 ? 1 : 0,
                Col.Demand => r => r.demand < 0 ? 1 : 0,
                _ => _ => 0,
            };
            var first = rows.OrderBy(missing);
            return sort switch
            {
                Col.Buy => descending ? first.ThenByDescending(r => r.buy) : first.ThenBy(r => r.buy),
                Col.Sell => descending ? first.ThenByDescending(r => r.sell) : first.ThenBy(r => r.sell),
                Col.Demand => descending ? first.ThenByDescending(r => r.demand) : first.ThenBy(r => r.demand),
                Col.Place => descending ? first.ThenByDescending(r => r.place) : first.ThenBy(r => r.place),
                _ => (descending ? first.ThenByDescending(r => r.product) : first.ThenBy(r => r.product)).ThenBy(r => r.place),
            };
        }

        void Header(VisualElement row, Col col, string key, string classes)
        {
            string arrow = sort == col ? (descending ? " ▼" : " ▲") : "";
            var b = new Button(() =>
            {
                if (sort == col) descending = !descending;
                else { sort = col; descending = col is Col.Sell or Col.Demand; }
                refresh();
            }) { text = Loc.T(key) + arrow };
            foreach (var c in classes.Split(' ')) b.AddToClassList(c);
            b.AddToClassList("trade-sort");
            b.EnableInClassList("trade-sort-on", sort == col);
            row.Add(b);
        }

        static void Tab(VisualElement parent, string text, bool active, System.Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("tab");
            b.EnableInClassList("tab-active", active);
            parent.Add(b);
        }

        static Label Cell(VisualElement row, string classes, string text)
        {
            var l = new Label(text);
            foreach (var c in classes.Split(' ')) l.AddToClassList(c);
            row.Add(l);
            return l;
        }
    }
}
