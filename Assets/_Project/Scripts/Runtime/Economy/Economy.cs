using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    public enum DemandLevel { Low, Medium, High }

    // Estoque de cada estacao por produto. O que a estacao vende ela produz (o estoque sobe com o tempo);
    // o que ela compra ela consome (o estoque desce e a demanda cresce). Taxas por hora de jogo.
    public class Economy
    {
        [Serializable] public class StockEntry { public string stationId; public string resourceId; public float stock; }

        class Slot { public MarketEntry entry; public float stock; }

        readonly Dictionary<(string station, string resource), Slot> slots = new();

        public void Register(StationDef def)
        {
            if (!def) return;
            foreach (var e in def.market)
            {
                if (!e.resource || e.capacity <= 0) continue;
                var key = (def.id, e.resource.id);
                if (!slots.ContainsKey(key)) slots[key] = new Slot { entry = e, stock = Mathf.Clamp(e.startStock, 0, e.capacity) };
            }
        }

        public bool Tracks(string stationId, ResourceDef r) => Find(stationId, r) != null;

        public int Stock(string stationId, ResourceDef r) => Find(stationId, r) is { } s ? (int)(s.stock + 1e-4f) : 0;
        public int Capacity(string stationId, ResourceDef r) => Find(stationId, r)?.entry.capacity ?? 0;
        public int Room(string stationId, ResourceDef r) => Capacity(stationId, r) - Stock(stationId, r);

        public void SetStock(string stationId, ResourceDef r, float value)
        {
            if (Find(stationId, r) is { } s) s.stock = Mathf.Clamp(value, 0, s.entry.capacity);
        }

        public void Add(string stationId, ResourceDef r, int delta)
        {
            if (Find(stationId, r) is { } s) s.stock = Mathf.Clamp(s.stock + delta, 0, s.entry.capacity);
        }

        float Ratio(string stationId, ResourceDef r) => Find(stationId, r) is { } s ? s.stock / s.entry.capacity : 0.5f;

        // Estacao vendendo: estoque cheio = 85% do preco, vazio = 135%.
        public float BuyFactor(string stationId, ResourceDef r) => 1.35f - 0.5f * Ratio(stationId, r);

        // Estacao comprando: demanda alta (estoque vazio) = 140%, estoque cheio = 60%.
        public float SellFactor(string stationId, ResourceDef r) => 1.4f - 0.8f * Ratio(stationId, r);

        public DemandLevel Demand(string stationId, ResourceDef r)
        {
            float ratio = Ratio(stationId, r);
            return ratio < 1f / 3f ? DemandLevel.High : ratio < 2f / 3f ? DemandLevel.Medium : DemandLevel.Low;
        }

        public void Tick(float gameSeconds)
        {
            if (gameSeconds <= 0) return;
            float hours = gameSeconds / 3600f;
            foreach (var s in slots.Values)
            {
                float delta = s.entry.ratePerHour * hours;
                if (s.entry.sells) s.stock += delta;
                else if (s.entry.buys) s.stock -= delta;
                s.stock = Mathf.Clamp(s.stock, 0, s.entry.capacity);
            }
        }

        // ---------- Economia viva (ALPHA 2) ----------
        // Comerciantes NPC da galaxia inteira (mesmo nos setores nao carregados): a cada 5 min de jogo um comboio leva
        // ate 40 unidades de um produto de uma estacao que vende e esta com estoque sobrando para uma que compra e
        // esta precisando. Assim os precos andam sozinhos, nao so quando o jogador negocia. [decisao do Claude]
        public const float TradeInterval = 300f;
        public const int TradeLoad = 40;
        float tradeTimer;

        public struct TradeRun { public string from, to, resourceId; public int units; }

        public List<TradeRun> TradeTick(float gameSeconds, System.Random rng)
        {
            List<TradeRun> runs = null;
            tradeTimer += gameSeconds;
            while (tradeTimer >= TradeInterval)
            {
                tradeTimer -= TradeInterval;
                var run = Trade(rng);
                if (run.units > 0) (runs ??= new List<TradeRun>()).Add(run);
            }
            return runs;
        }

        public TradeRun Trade(System.Random rng)
        {
            var sellers = new Dictionary<string, List<(string station, Slot slot)>>();
            var buyers = new Dictionary<string, List<(string station, Slot slot)>>();
            foreach (var kv in slots)
            {
                var s = kv.Value;
                float ratio = s.stock / Mathf.Max(1, s.entry.capacity);
                if (s.entry.sells && ratio > 0.35f) Add(sellers, kv.Key.resource, (kv.Key.station, s));
                else if (s.entry.buys && !s.entry.sells && ratio < 0.65f) Add(buyers, kv.Key.resource, (kv.Key.station, s));
            }
            var options = new List<string>();
            foreach (var r in sellers.Keys) if (buyers.ContainsKey(r)) options.Add(r);
            if (options.Count == 0) return default;
            options.Sort(string.CompareOrdinal); // ordem fixa: o sorteio repete com a mesma semente
            string res = options[rng.Next(options.Count)];
            var from = Pick(sellers[res], rng, true);
            var to = Pick(buyers[res], rng, false);
            if (from.station == to.station) return default;
            int units = Mathf.Min(TradeLoad, (int)(from.slot.stock * 0.5f), (int)(to.slot.entry.capacity - to.slot.stock));
            if (units <= 0) return default;
            from.slot.stock -= units;
            to.slot.stock += units;
            return new TradeRun { from = from.station, to = to.station, resourceId = res, units = units };
        }

        static void Add(Dictionary<string, List<(string, Slot)>> d, string key, (string, Slot) v)
        {
            if (!d.TryGetValue(key, out var list)) d[key] = list = new List<(string, Slot)>();
            list.Add(v);
        }

        // Quem vende: tende para o mais cheio; quem compra: para o mais vazio (sorteio entre os dois melhores).
        static (string station, Slot slot) Pick(List<(string station, Slot slot)> list, System.Random rng, bool fullest)
        {
            list.Sort((a, b) =>
            {
                float ra = a.slot.stock / Mathf.Max(1, a.slot.entry.capacity), rb = b.slot.stock / Mathf.Max(1, b.slot.entry.capacity);
                int c = fullest ? rb.CompareTo(ra) : ra.CompareTo(rb);
                return c != 0 ? c : string.CompareOrdinal(a.station, b.station);
            });
            return list[Mathf.Min(list.Count - 1, rng.Next(2))];
        }

        // Um comerciante NPC docado no setor atual: vende um pouco do que a estacao compra e leva um pouco do que ela
        // vende. Devolve o produto que entrou (ou null).
        public string TraderVisit(string stationId, System.Random rng, int units = 15)
        {
            string delivered = null;
            var mine = new List<Slot>();
            foreach (var kv in slots) if (kv.Key.station == stationId) mine.Add(kv.Value);
            mine.Sort((a, b) => string.CompareOrdinal(a.entry.resource ? a.entry.resource.id : "", b.entry.resource ? b.entry.resource.id : ""));
            var buys = mine.FindAll(s => s.entry.buys && !s.entry.sells);
            var sells = mine.FindAll(s => s.entry.sells);
            if (buys.Count > 0)
            {
                var b = buys[rng.Next(buys.Count)];
                b.stock = Mathf.Min(b.entry.capacity, b.stock + units);
                delivered = b.entry.resource ? b.entry.resource.id : null;
            }
            if (sells.Count > 0)
            {
                var s = sells[rng.Next(sells.Count)];
                s.stock = Mathf.Max(0, s.stock - units);
            }
            return delivered;
        }

        // Comboio destruido a caminho da estacao: a carga nao chega e a estacao fica precisando (preco sobe).
        // Devolve o produto afetado (ou null).
        public string ConvoyLost(string stationId, System.Random rng, int units = 30)
        {
            var buys = new List<Slot>();
            foreach (var kv in slots)
                if (kv.Key.station == stationId && kv.Value.entry.buys && !kv.Value.entry.sells) buys.Add(kv.Value);
            if (buys.Count == 0) return null;
            buys.Sort((a, b) => string.CompareOrdinal(a.entry.resource ? a.entry.resource.id : "", b.entry.resource ? b.entry.resource.id : ""));
            var s = buys[rng.Next(buys.Count)];
            s.stock = Mathf.Max(0, s.stock - units);
            return s.entry.resource ? s.entry.resource.id : null;
        }

        public List<StockEntry> Snapshot()
        {
            var list = new List<StockEntry>();
            foreach (var kv in slots)
                list.Add(new StockEntry { stationId = kv.Key.station, resourceId = kv.Key.resource, stock = kv.Value.stock });
            return list;
        }

        // Entradas de estacoes/produtos que nao existem mais sao ignoradas.
        public void Restore(IEnumerable<StockEntry> entries)
        {
            if (entries == null) return;
            foreach (var e in entries)
                if (slots.TryGetValue((e.stationId, e.resourceId), out var s))
                    s.stock = Mathf.Clamp(e.stock, 0, s.entry.capacity);
        }

        Slot Find(string stationId, ResourceDef r) =>
            r && stationId != null && slots.TryGetValue((stationId, r.id), out var s) ? s : null;
    }
}
