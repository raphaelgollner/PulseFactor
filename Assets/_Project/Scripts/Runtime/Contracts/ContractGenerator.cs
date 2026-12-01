using System;
using System.Collections.Generic;
using System.Linq;

namespace PulseFactor
{
    public static class ContractGenerator
    {
        public const double RequisitionSeconds = 7200;

        // 30 min dentro do setor + 25 min por salto de gate.
        public static double DeliveryDuration(int jumps) => 1800 + 1500 * Math.Max(jumps, 0);

        // 3 a 6 ofertas. Entrega: algo que a emissora vende, para outra estacao.
        // Requisicao: algo que a emissora compra, entregue nela mesma.
        // Caca: grupo de 3-5 piratas num campo do setor da estacao.
        public static Contract Hunt(StationInfo issuer, string fieldId, Random rng, double now)
        {
            int size = rng.Next(HuntRules.MinGroup, HuntRules.MaxGroup + 1);
            return new Contract
            {
                id = $"hunt-{issuer.id}-{(long)now}-{rng.Next(100000)}",
                type = ContractType.Hunt,
                issuerStationId = issuer.id,
                issuerCorpId = issuer.corpId,
                quantity = size,
                reward = HuntRules.Reward(size),
                duration = HuntRules.Duration,
                repGain = HuntRules.RepGain,
                repLoss = HuntRules.RepLoss,
                huntFieldId = fieldId,
                huntSectorId = issuer.sectorId,
                state = ContractState.Available,
            };
        }

        public static Contract Escort(StationInfo issuer, string fieldId, Random rng, double now) => new Contract
        {
            id = $"escort-{issuer.id}-{(long)now}-{rng.Next(100000)}",
            type = ContractType.Escort,
            issuerStationId = issuer.id,
            issuerCorpId = issuer.corpId,
            quantity = EscortRules.ConvoySize,
            reward = EscortRules.Reward,
            duration = EscortRules.Duration,
            repGain = EscortRules.RepGain,
            repLoss = EscortRules.RepLoss,
            huntFieldId = fieldId,
            huntSectorId = issuer.sectorId,
            state = ContractState.Available,
        };

        public static List<Contract> Generate(StationInfo issuer, IReadOnlyList<StationInfo> others,
            Func<string, string, int> jumps, Func<string, int> price, double now, Random rng)
        {
            // Contrabando (Smoosh) nao entra em contrato.
            var sells = issuer.market.Where(m => m.sells && m.resource && !m.resource.illegal).Select(m => m.resource.id).ToList();
            var buys = issuer.market.Where(m => m.buys && m.resource && !m.resource.illegal).Select(m => m.resource.id).ToList();
            var targets = others.Where(o => o.id != issuer.id).ToList();

            var list = new List<Contract>();
            int count = rng.Next(3, 7);
            for (int i = 0; i < count; i++)
            {
                bool canDeliver = sells.Count > 0 && targets.Count > 0;
                bool canRequest = buys.Count > 0;
                if (!canDeliver && !canRequest) break;
                bool delivery = canDeliver && (!canRequest || rng.NextDouble() < 0.5);
                var c = delivery
                    ? Delivery(issuer, sells[rng.Next(sells.Count)], targets[rng.Next(targets.Count)], jumps, price, rng)
                    : Requisition(issuer, buys[rng.Next(buys.Count)], price, rng);
                if (c == null) continue;
                c.id = $"{issuer.id}-{(long)now}-{i}-{rng.Next(100000)}";
                list.Add(c);
            }
            return list;
        }

        public const string PirateCorp = "pirates";

        // Contrabando (playtest ALPHA 2): o covil que vende Smoosh paga para levar ate outro covil que compra.
        // Paga bem mais que uma entrega comum (risco de escaneamento e multa no caminho).
        public static List<Contract> Smuggle(StationInfo issuer, IReadOnlyList<StationInfo> others,
            Func<string, string, int> jumps, Func<string, int> price, double now, Random rng)
        {
            var list = new List<Contract>();
            var goods = issuer.market.Where(m => m.sells && m.resource && m.resource.illegal).Select(m => m.resource.id).ToList();
            foreach (var res in goods)
                foreach (var dest in others.Where(o => o.id != issuer.id && o.corpId == PirateCorp
                             && o.market.Any(m => m.buys && m.resource && m.resource.id == res)))
                {
                    var c = Delivery(issuer, res, dest, jumps, price, rng);
                    if (c == null) continue;
                    c.id = $"smuggle-{issuer.id}-{(long)now}-{list.Count}-{rng.Next(100000)}";
                    c.quantity = rng.Next(8, 25);
                    long value = (long)c.quantity * price(res);
                    c.reward = (long)Math.Round(value * 0.6) + 1500 + 1500 * Math.Max(0, jumps(issuer.sectorId, dest.sectorId));
                    c.fine = (long)Math.Round(value * 0.8);
                    list.Add(c);
                }
            return list;
        }

        static Contract Delivery(StationInfo issuer, string resource, StationInfo dest,
            Func<string, string, int> jumps, Func<string, int> price, Random rng)
        {
            int j = jumps(issuer.sectorId, dest.sectorId);
            if (j < 0) return null;
            int qty = rng.Next(10, 41);
            long value = (long)qty * price(resource);
            return new Contract
            {
                type = ContractType.Delivery,
                issuerStationId = issuer.id,
                issuerCorpId = issuer.corpId,
                destinationStationId = dest.id,
                resourceId = resource,
                quantity = qty,
                reward = (long)Math.Round(value * 0.25) + 400 + 600 * j,
                fine = (long)Math.Round(value * 0.5),
                duration = DeliveryDuration(j),
                repGain = 3 + j,
                repLoss = 5,
                state = ContractState.Available,
            };
        }

        // Missao humanitaria (ALPHA 2): so pedidos de recursos de primeira necessidade, um pequeno e um grande de
        // cada, pagando mais (2x) e dando mais reputacao.
        public static readonly string[] AidGoods = { "water", "construction", "medical", "rations" };

        public static List<Contract> Aid(StationInfo issuer, Func<string, int> price, double now, Random rng)
        {
            var list = new List<Contract>();
            int i = 0;
            foreach (var res in AidGoods)
                foreach (bool large in new[] { false, true })
                {
                    int qty = large ? rng.Next(150, 301) : rng.Next(20, 61);
                    list.Add(new Contract
                    {
                        id = $"aid-{issuer.id}-{(long)now}-{i++}-{rng.Next(100000)}",
                        type = ContractType.Requisition,
                        issuerStationId = issuer.id,
                        issuerCorpId = issuer.corpId,
                        destinationStationId = issuer.id,
                        resourceId = res,
                        quantity = qty,
                        reward = (long)Math.Round(qty * Math.Max(1, price(res)) * 2.0),
                        duration = 3600,
                        repGain = large ? 8 : 4,
                        repLoss = 2,
                        state = ContractState.Available,
                    });
                }
            return list;
        }

        static Contract Requisition(StationInfo issuer, string resource, Func<string, int> price, Random rng)
        {
            int qty = rng.Next(40, 151);
            return new Contract
            {
                type = ContractType.Requisition,
                issuerStationId = issuer.id,
                issuerCorpId = issuer.corpId,
                destinationStationId = issuer.id,
                resourceId = resource,
                quantity = qty,
                reward = (long)Math.Round(qty * price(resource) * 1.6),
                fine = 0,
                duration = RequisitionSeconds,
                repGain = 5,
                repLoss = 6,
                state = ContractState.Available,
            };
        }
    }
}
