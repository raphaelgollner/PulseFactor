using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Escolta de comboio (ALPHA 2, ver EscortRules): com o contrato ativo e o jogador no setor, o comboio aparece no
    // ponto de encontro quando o jogador chega a 15 km; o relogio da transferencia corre, as ondas de piratas chegam
    // e no fim o contrato paga (algum cargueiro vivo) ou falha (todos destruidos). O ponto de encontro e marcado
    // como alvo (sinal) para o jogador achar.
    public class EscortService : MonoBehaviour
    {
        public PlayerContext Player;

        class Run
        {
            public Contract contract;
            public readonly List<NpcShip> ships = new();
            public float time;
            public int wave;
            public bool started;
            public EscortPoint point;
        }

        readonly Dictionary<string, Run> runs = new();
        float timer;

        public void SectorLoaded()
        {
            foreach (var r in runs.Values) if (r.point) Destroy(r.point.gameObject);
            runs.Clear(); // o comboio fica no setor; ao voltar, comeca de novo
        }

        public static WorldPosition Rendezvous(Station station, string contractId)
        {
            int h = contractId.GetHashCode();
            double a = (h & 0xffff) / 65535.0 * math.PI * 2;
            return station.Position + new double3(math.cos(a) * EscortRules.RendezvousDistance, 400, math.sin(a) * EscortRules.RendezvousDistance);
        }

        void Update()
        {
            if (Player == null || !Player.Contracts || !Player.Sectors || !Player.Sectors.Current || !Player.Ship) return;
            float dt = Time.deltaTime;
            timer -= dt;
            if (timer <= 0f)
            {
                timer = 1f;
                foreach (var c in Player.Contracts.Log.Active)
                {
                    if (c.type != ContractType.Escort || c.huntSectorId != Player.Sectors.Current.id || runs.ContainsKey(c.id)) continue;
                    var station = Player.Sectors.Stations.Find(s => s && s.DisplayId == c.issuerStationId);
                    if (!station) continue;
                    var run = new Run { contract = c };
                    var go = new GameObject("EscortPoint");
                    go.AddComponent<WorldAnchor>().SetWorld(Rendezvous(station, c.id));
                    run.point = go.AddComponent<EscortPoint>();
                    runs[c.id] = run;
                }
            }
            var done = new List<string>();
            foreach (var kv in runs)
            {
                var r = kv.Value;
                if (!Player.Contracts.Log.Active.Contains(r.contract)) { done.Add(kv.Key); continue; }
                if (!r.started)
                {
                    double d = WorldPosition.Distance(Player.Ship.GetComponent<WorldAnchor>().World, r.point.Position);
                    if (d < EscortRules.StartDistance) Launch(r);
                    continue;
                }
                r.time += dt;
                r.ships.RemoveAll(s => !s);
                if (r.wave < EscortRules.WaveTimes.Length && r.time >= EscortRules.WaveTimes[r.wave])
                {
                    var pirates = PiratesFor(r.contract.huntFieldId);
                    if (pirates) pirates.SpawnAmbush(r.point.Position + new double3(2500, 300, 1800 * (r.wave % 2 == 0 ? 1 : -1)), EscortRules.WaveSizes[r.wave]);
                    GameMessages.Post("msg.escort_wave", r.wave + 1);
                    r.wave++;
                }
                if (r.ships.Count == 0)
                {
                    Player.Contracts.Log.FinishEscort(r.contract.id, false, Player.Ship.Cargo, Player.Wallet, Player.Contracts.Reputation, Player.Contracts.Res);
                    done.Add(kv.Key);
                }
                else if (r.time >= EscortRules.HoldSeconds)
                {
                    foreach (var s in r.ships) if (s) Destroy(s.gameObject, 1f); // saltam embora
                    Player.Contracts.Log.FinishEscort(r.contract.id, true, Player.Ship.Cargo, Player.Wallet, Player.Contracts.Reputation, Player.Contracts.Res);
                    done.Add(kv.Key);
                }
                r.point.Status = r.started ? Mathf.Max(0f, EscortRules.HoldSeconds - r.time) : -1f;
            }
            foreach (var id in done)
            {
                if (runs.TryGetValue(id, out var r) && r.point) Destroy(r.point.gameObject);
                runs.Remove(id);
            }
        }

        void Launch(Run r)
        {
            r.started = true;
            var traffic = FindAnyObjectByType<TrafficSpawner>();
            for (int i = 0; i < EscortRules.ConvoySize && traffic; i++)
            {
                var ship = traffic.SpawnConvoyShip(r.point.Position + new double3(i * 60, 0, i * 40), i, r.contract.issuerCorpId);
                if (ship) r.ships.Add(ship);
            }
            GameMessages.Post("msg.escort_started", Mathf.RoundToInt(EscortRules.HoldSeconds));
        }

        static PirateSpawner PiratesFor(string fieldId)
        {
            foreach (var s in FindObjectsByType<PirateSpawner>(FindObjectsSortMode.None))
                if (s.Field && s.Field.DisplayId == fieldId) return s;
            return null;
        }

        // Quantos cargueiros ainda vivos (testes).
        public int ConvoyAlive(string contractId) => runs.TryGetValue(contractId, out var r) ? r.ships.FindAll(s => s).Count : 0;
        public bool Started(string contractId) => runs.TryGetValue(contractId, out var r) && r.started;
    }

    // Ponto de encontro da escolta: aparece no radar como alvo.
    [RequireComponent(typeof(WorldAnchor))]
    public class EscortPoint : MonoBehaviour, ITargetable
    {
        WorldAnchor anchor;
        public float Status = -1f;
        public WorldPosition Position => anchor ? anchor.World : default;
        public string DisplayId => "escort_point";
        public TargetKind Kind => TargetKind.Loot;

        void Awake() => anchor = GetComponent<WorldAnchor>();
        void OnEnable() => TargetRegistry.Register(this);
        void OnDisable() => TargetRegistry.Unregister(this);
    }
}
