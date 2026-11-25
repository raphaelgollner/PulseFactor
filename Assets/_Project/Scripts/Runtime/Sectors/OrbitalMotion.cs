using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Movimento do setor (pedido do autor, 2026-11-25), pelo relogio do jogo (o save so guarda o relogio):
    // - planetas giram no proprio eixo (visual);
    // - luas orbitam o planeta e ficam com a mesma face voltada para ele;
    // - estacoes orbitam o corpo que acompanham (planeta, lua ou o asteroide grande) e nao giram no proprio eixo.
    // Uma estacao a 20.000 km dando uma volta em 45 min anda dezenas de km/s: ninguem docaria. Por isso, perto de
    // uma estacao (RideRadius) as naves "andam junto" com ela: a do jogador pela origem flutuante (a fisica local
    // nao ve o movimento; o ceu e que gira), as outras somando o deslocamento da estacao.
    [DefaultExecutionOrder(-200)]
    public class OrbitalMotion : MonoBehaviour
    {
        public const double StationPeriod = 2700;   // 45 min
        public const double MoonPeriod = 7200 / 0.7; // ~2 h 51 min (30% mais lenta que a primeira versao)
        public const double PlanetSpinPeriod = 2400; // 40 min
        public const double RideRadius = 30000;

        public static OrbitalMotion Instance { get; private set; }

        SectorDef sector;
        readonly Dictionary<string, CelestialBody> bodies = new();
        readonly List<(Station station, Placement at)> stations = new();
        Func<bool> canRide = () => true;
        Func<ITargetable> warpTarget = () => null;
        readonly Dictionary<string, double3> lastBody = new();
        WorldAnchor player;
        double time;

        public double Time => time;
        public Station Frame { get; private set; }

        public static double MoonAngle(double t) => 360.0 * t / MoonPeriod;
        public static double StationAngle(double t) => 360.0 * t / StationPeriod;
        public static double SpinAngle(double t) => 360.0 * t / PlanetSpinPeriod;

        // Corpos no instante t: planeta (sem pai) parado; luas andando em volta do pai.
        public static Dictionary<string, double3> BodyPositions(SectorDef s, double t)
        {
            var moving = new List<SolarSystemDef.Body>(s.bodies.Count);
            foreach (var b in s.bodies)
            {
                // Copia: Body e classe (alterar o angulo do original mexia no setor e somava a cada passo).
                var copy = new SolarSystemDef.Body { id = b.id, parentId = b.parentId, radius = b.radius, orbitDistance = b.orbitDistance, orbitAngleDeg = b.orbitAngleDeg, isStar = b.isStar };
                if (!string.IsNullOrEmpty(b.parentId)) copy.orbitAngleDeg = (float)((b.orbitAngleDeg + MoonAngle(t)) % 360.0);
                moving.Add(copy);
            }
            return Orbits.Resolve(moving);
        }

        public static WorldPosition StationPosition(Placement at, Dictionary<string, double3> bodyPositions, double t)
        {
            var moving = at;
            moving.angleDeg = (float)((at.angleDeg + StationAngle(t)) % 360.0);
            return SectorDef.Resolve(moving, bodyPositions);
        }

        public void Init(SectorDef s, IEnumerable<CelestialBody> bodyList, IEnumerable<(Station, Placement)> stationList, double now, WorldAnchor playerAnchor, Func<bool> rideAllowed, Func<ITargetable> warpingTo = null)
        {
            if (warpingTo != null) warpTarget = warpingTo;
            Instance = this;
            sector = s;
            foreach (var b in bodyList) if (b) bodies[b.Id] = b;
            stations.AddRange(stationList);
            player = playerAnchor;
            if (rideAllowed != null) canRide = rideAllowed;
            time = now;
            var pos = BodyPositions(sector, time);
            foreach (var (st, at) in stations) if (st) st.GetComponent<WorldAnchor>().SetWorld(StationPosition(at, pos, time));
            UpdateBodies(pos);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void UpdateBodies(Dictionary<string, double3> pos)
        {
            foreach (var b in sector.bodies)
            {
                if (b.isStar || !bodies.TryGetValue(b.id, out var body)) continue;
                body.SetPosition(new WorldPosition(pos[b.id]));
                bool moon = !string.IsNullOrEmpty(b.parentId);
                // Lua: mesma face para o planeta (gira junto com a orbita). Planeta: dia de 40 min.
                body.SpinDegrees = (float)((moon ? -MoonAngle(time) : SpinAngle(time)) % 360.0);
            }
        }

        void FixedUpdate()
        {
            if (sector == null) return;
            time += UnityEngine.Time.fixedDeltaTime;
            var pos = BodyPositions(sector, time);
            UpdateBodies(pos);
            var bodyDelta = new Dictionary<string, double3>();
            foreach (var kv in pos)
            {
                if (lastBody.TryGetValue(kv.Key, out var before)) bodyDelta[kv.Key] = kv.Value - before;
                lastBody[kv.Key] = kv.Value;
            }

            // Deslocamento de cada estacao neste passo e quem anda junto (naves a menos de RideRadius dela).
            var deltas = new Dictionary<Station, double3>(stations.Count);
            var targets = new Dictionary<Station, WorldPosition>(stations.Count);
            foreach (var (st, at) in stations)
            {
                if (!st) continue;
                var next = StationPosition(at, pos, time);
                deltas[st] = next.value - st.Position.value;
                targets[st] = next;
            }
            var origin = FloatingOrigin.Instance;
            var riders = new List<(WorldAnchor a, Station s)>();
            Frame = null;
            foreach (var a in WorldAnchor.All)
            {
                if (!a || !a.dynamic) continue;
                var w = a.World;
                Station best = null;
                double bestD = RideRadius;
                foreach (var kv in targets)
                {
                    double d = WorldPosition.Distance(w, kv.Key.Position);
                    if (d < bestD) { bestD = d; best = kv.Key; }
                }
                if (!best) continue;
                if (a == player)
                {
                    if (!canRide()) continue;
                    Frame = best;
                }
                riders.Add((a, best));
            }

            foreach (var kv in targets) kv.Key.GetComponent<WorldAnchor>().SetWorld(kv.Value, origin);

            double3 frameDelta = Frame ? deltas[Frame] : double3.zero;
            var riding = new HashSet<WorldAnchor>();
            foreach (var (a, s) in riders)
            {
                if (Frame && s == Frame) { riding.Add(a); continue; } // andam com a origem
                a.MoveWorld(deltas[s]);
                if (!Frame && origin) a.Place(origin.Origin);
            }
            if (Frame && origin) origin.ShiftFrame(frameDelta, riding);

            // Em dobra para uma estacao ou lua, a nave acompanha o movimento do alvo (a dobra freia perto do fim
            // e, sem isso, nunca alcancava uma lua ou estacao em orbita).
            if (!Frame && player && origin)
            {
                double3 follow = double3.zero;
                switch (warpTarget())
                {
                    case Station st when deltas.TryGetValue(st, out var d): follow = d; break;
                    case DockTarget dt when dt.Station && deltas.TryGetValue(dt.Station, out var d2): follow = d2; break;
                    case CelestialBody b when bodyDelta.TryGetValue(b.Id, out var d3): follow = d3; break;
                }
                if (math.lengthsq(follow) > 0)
                {
                    player.MoveWorld(follow);
                    player.Place(origin.Origin);
                }
            }
        }
    }
}
