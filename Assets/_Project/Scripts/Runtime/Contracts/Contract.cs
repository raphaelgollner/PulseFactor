using System;
using System.Collections.Generic;

namespace PulseFactor
{
    public enum ContractType { Delivery, Requisition, Hunt, Escort }

    // Escolta de comboio (ALPHA 2): um comboio de cargueiros espera no ponto de encontro, a 6 km da estacao, enquanto
    // transfere carga (2,5 min). Piratas atacam em duas ondas (2 e 3 naves). Se ao menos um cargueiro sobreviver ate
    // o fim, o contrato paga. Os piratas vem do campo pirata do setor. [decisoes do Claude]
    public static class EscortRules
    {
        public const int ConvoySize = 2;
        public const float HoldSeconds = 150f, StartDistance = 15000f, RendezvousDistance = 6000f;
        public static readonly float[] WaveTimes = { 20f, 80f };
        public static readonly int[] WaveSizes = { 2, 3 };
        public const long Reward = 3500;
        public const double Duration = 1800;
        public const int RepGain = 3, RepLoss = 2;
    }

    // Caca a piratas (fase 5, etapa 4).
    public static class HuntRules
    {
        public const int MinGroup = 3, MaxGroup = 5;
        public const long BaseReward = 1500, PerPirate = 500;
        public const double Duration = 1800;
        public const int RepGain = 3, RepLoss = 2;
        public const int PermitReputation = 5, Bounty = 300, KillsPerRep = 3;
        public const string PermitCorp = "federation";

        public static long Reward(int pirates) => BaseReward + PerPirate * pirates;
        public static bool HasPermit(int federationRep) => federationRep >= PermitReputation;
        public static int RepFromKills(int kills) => kills / KillsPerRep;
    }
    public enum ContractState { Available, Active, Completed, Failed }

    // Entrega: a estacao fornece a carga e o jogador leva ao destino.
    // Requisicao: a estacao pede um recurso; o jogador consegue como quiser e entrega nela (varias viagens).
    [Serializable]
    public class Contract
    {
        public string id;
        public ContractType type;
        public string issuerStationId;
        public string issuerCorpId;
        public string destinationStationId;
        public string resourceId;
        public int quantity;
        public int delivered;
        public long reward;
        public long fine;
        public double duration; // segundos de jogo
        public double deadline; // segundos de jogo (absoluto), definido ao aceitar
        public int repGain;
        public int repLoss;
        public ContractState state;
        public string huntFieldId, huntSectorId; // caca: campo e setor do grupo pirata

        public int Remaining => quantity - delivered;
        public double TimeLeft(double now) => deadline - now;
    }

    // Dados de uma estacao para gerar contratos (sem MonoBehaviour).
    public class StationInfo
    {
        public string id;
        public string corpId;
        public string sectorId;
        public IReadOnlyList<MarketEntry> market;
    }
}
