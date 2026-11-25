using System;

namespace PulseFactor
{
    // Transporte de uma nave guardada em outra estacao ate o estaleiro onde o jogador esta (pedido do autor,
    // 2026-11-25). Taxa = 500 cr + distancia da rota (pelos portais) + cada salto de portal. A nave chega na hora.
    public static class ShipTransport
    {
        public const int BaseFee = 500, FeePerMillionKm = 500, FeePerJump = 1000;

        public static int Fee(double meters, int jumps) =>
            BaseFee + (int)Math.Ceiling(Math.Max(0, meters) / 1e9 * FeePerMillionKm) + FeePerJump * Math.Max(0, jumps);

        // Rota de uma estacao a outra: em linha reta no mesmo setor; entre setores, ate o portal do caminho mais
        // curto, salto, e do portal de chegada em diante. (-1, -1) se nao ha caminho.
        public static (double meters, int jumps) Route(GalaxyDef galaxy, string fromStationId, string toStationId)
        {
            if (!galaxy) return (-1, -1);
            var a = galaxy.FindStation(fromStationId);
            var b = galaxy.FindStation(toStationId);
            if (a == null || b == null) return (-1, -1);
            var sector = a.Value.sector;
            var pos = sector.Resolve(a.Value.placement.at);
            double meters = 0;
            int jumps = 0;
            while (sector != b.Value.sector)
            {
                var gate = galaxy.NextGate(sector, b.Value.sector);
                if (gate == null || !gate.target || ++jumps > 64) return (-1, -1);
                meters += WorldPosition.Distance(pos, sector.Resolve(gate.at));
                var arrive = gate.target.Gate(gate.targetGateId);
                sector = gate.target;
                pos = arrive != null ? sector.Resolve(arrive.at) : pos;
            }
            meters += WorldPosition.Distance(pos, sector.Resolve(b.Value.placement.at));
            return (meters, jumps);
        }

        // Taxa da rota (-1 se nao ha caminho).
        public static int FeeBetween(GalaxyDef galaxy, string fromStationId, string toStationId)
        {
            var (meters, jumps) = Route(galaxy, fromStationId, toStationId);
            return jumps < 0 ? -1 : Fee(meters, jumps);
        }
    }
}
