using System;
using System.Collections.Generic;

namespace PulseFactor
{
    public enum ContractType { Delivery, Requisition, Hunt }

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
