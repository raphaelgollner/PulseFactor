using System;
using System.Collections.Generic;

namespace PulseFactor
{
    // Socorro com o tanque vazio (fase 5): taxa = base + distancia; quem nao tem o valor paga o que tem,
    // fica devendo o resto e vai para a estacao com estaleiro mais proxima.
    public static class Rescue
    {
        public const int BaseFee = 300, FeePerMillionKm = 50;
        public const float ArrivalFuel = 0.25f;

        public static int Fee(double meters) => BaseFee + (int)Math.Ceiling(Math.Max(0, meters) / 1e9 * FeePerMillionKm);

        public static (long paid, long debt) Split(long credits, int fee)
        {
            long have = Math.Max(0, credits);
            return have >= fee ? (fee, 0) : (have, fee - have);
        }

        // Indice da estacao mais proxima (com estaleiro, se pedido); -1 = nenhuma no setor.
        public static int Nearest(IList<(double distance, bool shipyard)> stations, bool needShipyard)
        {
            int best = -1;
            for (int i = 0; i < stations.Count; i++)
            {
                if (needShipyard && !stations[i].shipyard) continue;
                if (best < 0 || stations[i].distance < stations[best].distance) best = i;
            }
            return best;
        }
    }

    // Dividas do socorro, por estacao: so podem ser pagas na estacao onde foram feitas.
    public class DebtBook
    {
        [Serializable]
        public class Entry
        {
            public string stationId, sectorId;
            public long amount;
        }

        readonly List<Entry> entries = new();

        public IReadOnlyList<Entry> All => entries;

        public void Add(string stationId, string sectorId, long amount)
        {
            if (amount <= 0 || string.IsNullOrEmpty(stationId)) return;
            var e = entries.Find(x => x.stationId == stationId);
            if (e != null) e.amount += amount;
            else entries.Add(new Entry { stationId = stationId, sectorId = sectorId, amount = amount });
        }

        public long Owed(string stationId) => entries.Find(x => x.stationId == stationId)?.amount ?? 0;

        public void Clear() => entries.Clear();

        // Paga a divida inteira desta estacao; false se nao houver divida ou faltar dinheiro.
        public bool Pay(string stationId, Wallet wallet)
        {
            var e = entries.Find(x => x.stationId == stationId);
            if (e == null || wallet == null || !wallet.TrySpend(e.amount)) return false;
            entries.Remove(e);
            return true;
        }

        public void Load(IEnumerable<Entry> saved)
        {
            entries.Clear();
            if (saved == null) return;
            foreach (var e in saved) Add(e.stationId, e.sectorId, e.amount);
        }
    }
}
