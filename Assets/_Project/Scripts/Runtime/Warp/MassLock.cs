using System.Collections.Generic;
using Unity.Mathematics;

namespace PulseFactor
{
    public struct MassSource
    {
        // 2026-11-28 (pedido do autor): bloqueio maior nas estacoes (7 km) para ver as naves NPC chegando e saindo;
        // portais continuam com 2 km.
        public const double StationLockRadius = 7000;
        // Estacoes piratas (autor, 2026-12-01; todas, inclusive as futuras): bloqueio de 3 km, como o armisticio.
        public const double PirateStationLockRadius = 3000;
        public const double GateLockRadius = 2000;
        public const double BodyLockFactor = 1.1; // dentro da zona de perigo (1,2 R do centro): quem sai do alerta pode dobrar

        public double3 position;
        public double radius;
        public double lockRadius;

        public static MassSource Station(double3 p) => new() { position = p, radius = 0, lockRadius = StationLockRadius };
        public static MassSource Station(ITargetable t) => new() { position = t.Position.value, radius = 0, lockRadius = StationLock(t) };

        // Raio do bloqueio de uma estacao: as piratas (covis com faccao) tem 3 km; as demais, 7 km.
        public static double StationLock(ITargetable t) => IsPirateStation(t) ? PirateStationLockRadius : StationLockRadius;
        public static bool IsPirateStation(ITargetable t) =>
            t is Station s && s.Def && (!string.IsNullOrEmpty(s.Def.factionId) || s.Def.CorpId == "pirates");
        public static MassSource Gate(double3 p) => new() { position = p, radius = 0, lockRadius = GateLockRadius };
        public static MassSource Body(double3 p, double r) => new() { position = p, radius = r, lockRadius = r * BodyLockFactor };
    }

    public static class MassLock
    {
        // Indice da fonte que bloqueia (para dizer no feed quem tirou da dobra); -1 se nenhuma.
        public static int LockingIndex(double3 ship, IReadOnlyList<MassSource> sources)
        {
            for (int i = 0; i < sources.Count; i++)
                if (math.distance(ship, sources[i].position) < sources[i].lockRadius) return i;
            return -1;
        }

        public static bool IsLocked(double3 ship, IEnumerable<MassSource> sources)
        {
            foreach (var s in sources)
                if (math.distance(ship, s.position) < s.lockRadius) return true;
            return false;
        }

        // Distancia ate a superficie da massa mais proxima.
        public static double NearestDistance(double3 ship, IEnumerable<MassSource> sources)
        {
            double best = double.PositiveInfinity;
            foreach (var s in sources)
                best = math.min(best, math.max(0, math.distance(ship, s.position) - s.radius));
            return best;
        }
    }
}
