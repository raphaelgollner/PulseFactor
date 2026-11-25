using System;
using System.Collections.Generic;

namespace PulseFactor
{
    // Lei (fase 5, etapa 2): valores combinados com o autor.
    public static class LawRules
    {
        public const float AssaultFraction = 0.25f;   // dano do jogador (sobre escudo + casco maximos) que vira agressao
        public const float ForgetSeconds = 120f;      // sem novo tiro do jogador, a nave esquece
        public const int AssaultFine = 500, KillFine = 2000;
        public const int AssaultRepLoss = 3, KillRepLoss = 10;
        public const long SmallContractReward = 2500;  // reputacao negativa: so contratos ate este valor

        public static bool AllowsBuying(int reputation) => reputation >= 0;
        public static bool AllowsContract(int reputation, long reward) => reputation >= 0 || reward <= SmallContractReward;
    }

    // Quanto dano uma nave levou do jogador; passa a hostil ao cruzar o limite e esquece depois de um tempo.
    public class AggressionTracker
    {
        float total, lastHit = float.NegativeInfinity;

        public bool Hostile { get; private set; }
        public float Total => total;

        // true so no instante em que cruza o limite (para aplicar a multa uma vez).
        public bool Hit(float amount, float now, float pool)
        {
            if (amount <= 0f) return false;
            Forget(now);
            lastHit = now;
            total += amount;
            if (Hostile || pool <= 0f || total <= pool * LawRules.AssaultFraction) return false;
            Hostile = true;
            return true;
        }

        // Escolta/lider de quem foi atacado: hostil sem multa propria.
        public void ForceHostile(float now)
        {
            Hostile = true;
            lastHit = now;
        }

        // true quando acabou de esquecer.
        public bool Forget(float now)
        {
            if (now - lastHit <= LawRules.ForgetSeconds) return false;
            bool was = Hostile || total > 0f;
            total = 0f;
            Hostile = false;
            return was;
        }
    }

    // Multas em aberto, por corporacao (somam numa so); "pagar em" guarda a estacao sugerida.
    public class FineBook
    {
        [Serializable]
        public class Entry
        {
            public string corpId, payAtStationId;
            public long amount;
        }

        readonly List<Entry> entries = new();

        public IReadOnlyList<Entry> All => entries;

        public void Add(string corpId, long amount, string payAtStationId)
        {
            if (amount <= 0 || string.IsNullOrEmpty(corpId)) return;
            var e = entries.Find(x => x.corpId == corpId);
            if (e == null) entries.Add(e = new Entry { corpId = corpId });
            e.amount += amount;
            if (!string.IsNullOrEmpty(payAtStationId)) e.payAtStationId = payAtStationId;
        }

        public long Owed(string corpId) => entries.Find(x => x.corpId == corpId)?.amount ?? 0;

        public Entry Get(string corpId) => entries.Find(x => x.corpId == corpId);

        // Qualquer estacao da corporacao aceita o pagamento.
        public bool Pay(string corpId, Wallet wallet)
        {
            var e = entries.Find(x => x.corpId == corpId);
            if (e == null || wallet == null || !wallet.TrySpend(e.amount)) return false;
            entries.Remove(e);
            return true;
        }

        public void Remove(string corpId) => entries.RemoveAll(x => x.corpId == corpId);

        // Morte do jogador: as multas somem (a reputacao perdida fica).
        public bool Clear()
        {
            bool any = entries.Count > 0;
            entries.Clear();
            return any;
        }

        public void Load(IEnumerable<Entry> saved)
        {
            entries.Clear();
            if (saved == null) return;
            foreach (var e in saved) Add(e.corpId, e.amount, e.payAtStationId);
        }
    }
}
