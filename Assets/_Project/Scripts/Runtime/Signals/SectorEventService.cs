using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    public enum SectorEventKind { None, SolarWind, Debris, Invasion, Humanitarian }

    // Eventos de setor (ALPHA 2, backlog): no maximo um por setor, de tempos em tempos (12 a 25 min de jogo).
    // [decisoes do Claude nos numeros]
    //   Vento solar (so em Venera): zona de 60 km entre o planeta e o sol. Dentro: radar embaralhado, marcadores do
    //     HUD falhando e aviso a cada 10 s; depois de 60 s dentro, dano no escudo e depois no casco (4 por segundo).
    //     Dura 15 min.
    //   Detritos: 5 nuvens de destrocos (sinais de sucata) no meio dos asteroides; somem em 10 min.
    //   Invasao pirata: 2 grupos de piratas perto de uma estacao. Contrato de apoio na hora: 400 cr por pirata
    //     abatido pelo jogador; se o jogador ajudou ate o fim, a corporacao atacada da 3.000 cr e +3 de reputacao,
    //     resgatados ao docar numa estacao dela.
    //   Missao humanitaria: uma estacao danificada so oferece pedidos de recursos (agua, materiais de construcao,
    //     medicamentos, racoes), pequenos e grandes, por 1 h.
    public class SectorEventService : MonoBehaviour
    {
        public const float SolarRadius = 60000f, SolarGrace = 60f, SolarDamage = 4f, SolarMinutes = 15f;
        public const int InvasionBounty = 400, InvasionReward = 3000, InvasionRep = 3;
        public const double HumanitarianSeconds = 3600;

        // Leitura do HUD e do radar: 0 = normal, 1 = interferencia total.
        public static float Interference { get; private set; }

        public PlayerContext Player;
        public SectorEventKind Current { get; private set; }
        public string CurrentStationId { get; private set; }

        readonly System.Random rng = new();
        float wait = 900f, left, inZone, warnTimer;
        WorldPosition solarCenter;
        readonly List<PiratePatrol> invaders = new();
        int invasionKills;
        string invasionCorp;
        readonly Dictionary<string, long> pendingRewards = new(); // corp -> creditos a resgatar
        readonly Dictionary<string, double> crisis = new();        // estacao -> fim (segundos de jogo)

        void OnEnable() => NpcDeath.Died += OnDied;
        void OnDisable() { NpcDeath.Died -= OnDied; Interference = 0f; }

        public void SectorLoaded()
        {
            End();
            wait = Mathf.Min(wait, 600f);
        }

        // Estacao em crise (missao humanitaria): o mural so tem pedidos de recursos.
        public bool InCrisis(string stationId, double now) => crisis.TryGetValue(stationId, out var end) && now < end;

        void Update()
        {
            Interference = 0f;
            if (Player == null || !Player.Ship || !Player.Sectors || !Player.Sectors.Current) return;
            float dt = Time.deltaTime;
            if (Current == SectorEventKind.None)
            {
                wait -= dt;
                if (wait <= 0f) { wait = 720f + (float)rng.NextDouble() * 780f; StartRandom(); }
                return;
            }
            left -= dt;
            switch (Current)
            {
                case SectorEventKind.SolarWind: TickSolar(dt); break;
                case SectorEventKind.Invasion:
                    invaders.RemoveAll(p => !p);
                    if (invaders.Count == 0) EndInvasion();
                    break;
            }
            if (left <= 0f) End();
        }

        void StartRandom()
        {
            var sector = Player.Sectors.Current;
            var options = new List<SectorEventKind> { SectorEventKind.Debris, SectorEventKind.Humanitarian };
            if (sector.id == "venera") options.Add(SectorEventKind.SolarWind);
            if (FindAnyObjectByType<PirateSpawner>()) options.Add(SectorEventKind.Invasion);
            Begin(options[rng.Next(options.Count)]);
        }

        // Tambem usado pelos testes e pelo menu F9.
        public bool Begin(SectorEventKind kind)
        {
            End();
            var sector = Player.Sectors.Current;
            switch (kind)
            {
                case SectorEventKind.SolarWind:
                    {
                        var planet = Player.Sectors.Current.bodies.Count > 0 ? PlanetPosition() : default;
                        var toSun = math.normalize((double3)(float3)sector.sunDirection);
                        solarCenter = planet + toSun * 120000;
                        inZone = 0f;
                        left = SolarMinutes * 60f;
                        HudNotice.Show("notice.solar_wind_start", 8f);
                        break;
                    }
                case SectorEventKind.Debris:
                    {
                        var fields = Player.Sectors.Fields;
                        if (fields.Count == 0 || !Player.Signals) return false;
                        var f = fields[rng.Next(fields.Count)];
                        for (int i = 0; i < 5; i++)
                        {
                            double r = f.Def.radius * 0.6;
                            var at = f.Center + new double3((rng.NextDouble() * 2 - 1) * r, (rng.NextDouble() - 0.5) * 1500, (rng.NextDouble() * 2 - 1) * r);
                            SpawnDebris(at);
                        }
                        left = 600f;
                        GameMessages.Post("msg.event_debris", Loc.T("target." + f.DisplayId));
                        break;
                    }
                case SectorEventKind.Invasion:
                    {
                        var station = PickStation();
                        var pirates = FindAnyObjectByType<PirateSpawner>();
                        if (!station || !pirates) return false;
                        invaders.Clear();
                        invasionKills = 0;
                        invasionCorp = station.Def.CorpId;
                        CurrentStationId = station.DisplayId;
                        for (int g = 0; g < 2; g++)
                        {
                            var at = station.Position + new double3((g == 0 ? 1 : -1) * 5000, 600, 3500);
                            foreach (var p in pirates.SpawnAmbush(at, 3)) { p.gameObject.AddComponent<InvasionTag>(); invaders.Add(p); }
                        }
                        left = 1200f;
                        HudNotice.Show("notice.invasion", 10f, Loc.T("target." + station.DisplayId));
                        GameMessages.Post("msg.event_invasion", Loc.T("target." + station.DisplayId), InvasionBounty);
                        break;
                    }
                case SectorEventKind.Humanitarian:
                    {
                        var station = PickStation();
                        if (!station || !Player.Contracts) return false;
                        CurrentStationId = station.DisplayId;
                        crisis[station.DisplayId] = Player.Contracts.Clock.Seconds + HumanitarianSeconds;
                        Player.Contracts.RefreshBoard(station.DisplayId);
                        left = (float)HumanitarianSeconds;
                        GameMessages.Post("msg.event_humanitarian", Loc.T("target." + station.DisplayId));
                        break;
                    }
                default: return false;
            }
            Current = kind;
            return true;
        }

        void End()
        {
            if (Current == SectorEventKind.Invasion) EndInvasion();
            Current = SectorEventKind.None;
            CurrentStationId = null;
            Interference = 0f;
        }

        WorldPosition PlanetPosition()
        {
            var id = Player.Sectors.Current.bodies[0].id;
            foreach (var t in TargetRegistry.All)
                if (t is CelestialBody b && b.Id == id) return b.Position;
            return default;
        }

        Station PickStation()
        {
            var list = Player.Sectors.Stations.FindAll(s => s);
            return list.Count > 0 ? list[rng.Next(list.Count)] : null;
        }

        void SpawnDebris(WorldPosition at)
        {
            var go = new GameObject("EventDebris");
            go.AddComponent<WorldAnchor>().SetWorld(at);
            go.AddComponent<Signal>().Init(Player.Signals, SignalKind.Debris);
        }

        // ---------- Vento solar ----------

        void TickSolar(float dt)
        {
            var ship = FloatingOrigin.Instance ? FloatingOrigin.Instance.ToWorld(Player.Ship.transform.position) : default;
            bool inside = WorldPosition.Distance(ship, solarCenter) < SolarRadius;
            if (!inside) { inZone = 0f; return; }
            inZone += dt;
            Interference = Mathf.Clamp01(0.5f + inZone / SolarGrace * 0.5f);
            warnTimer -= dt;
            if (warnTimer <= 0f) { warnTimer = 10f; HudNotice.Show("notice.solar_wind", 4f); }
            if (inZone > SolarGrace && Player.Health) Player.Health.TakeDamage(SolarDamage * dt, null);
        }

        public bool InSolarZone(WorldPosition p) => Current == SectorEventKind.SolarWind && WorldPosition.Distance(p, solarCenter) < SolarRadius;
        public WorldPosition SolarCenter => solarCenter;

        // ---------- Invasao ----------

        void OnDied(NpcDeath ship, ShipHealth killer)
        {
            if (!ship || !ship.GetComponent<InvasionTag>() || !killer || !killer.IsPlayer) return;
            invasionKills++;
            Player.Wallet.Add(InvasionBounty);
            GameMessages.Post("msg.invasion_bounty", InvasionBounty);
        }

        void EndInvasion()
        {
            if (Current != SectorEventKind.Invasion) return;
            Current = SectorEventKind.None;
            if (invasionKills > 0 && !string.IsNullOrEmpty(invasionCorp))
            {
                pendingRewards[invasionCorp] = (pendingRewards.TryGetValue(invasionCorp, out var v) ? v : 0) + InvasionReward;
                GameMessages.Post("msg.invasion_reward_ready", Loc.T("corp." + invasionCorp), InvasionReward);
            }
            invaders.Clear();
        }

        // Ao docar: recompensa da invasao, se a estacao e da corporacao que foi atacada.
        public void Docked(Station station)
        {
            if (!station) return;
            var corp = station.Def.CorpId;
            if (corp == null || !pendingRewards.TryGetValue(corp, out var amount)) return;
            pendingRewards.Remove(corp);
            Player.Wallet.Add(amount);
            Player.Contracts?.Reputation?.Change(corp, InvasionRep);
            GameMessages.Post("msg.invasion_reward_paid", amount, Loc.T("corp." + corp), InvasionRep);
        }
    }

    // Pirata da invasao (conta o abate do contrato de apoio).
    public class InvasionTag : MonoBehaviour { }
}
