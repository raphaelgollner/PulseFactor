using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    public enum SignalKind { Derelict, Distress, Debris }

    // Sinais no radar (ALPHA 2, backlog): de tempos em tempos aparece um sinal no setor atual, longe das estacoes,
    // marcado no HUD e no radar como alvo. [decisoes do Claude]
    //   Nave abandonada : chegando a 250 m, a carga dela vira 2 conteineres com mercadorias.
    //   Pedido de socorro: chegando a 250 m, a nave agradece e paga (800-2.000 cr). Em setores com piratas, 40% das
    //                      vezes e emboscada: piratas aparecem quando o jogador chega a 2 km.
    //   Destroços        : 3 a 4 conteineres de sucata.
    // Um sinal por vez; o proximo vem 4 a 8 min depois que o anterior acaba (ou some em 10 min sem visita).
    public class SignalService : MonoBehaviour
    {
        public const float ArriveDistance = 250f, AmbushDistance = 2000f, Lifetime = 600f;

        public PlayerContext Player;
        public System.Func<string, ResourceDef> Res;
        public readonly List<string> TradeGoods = new(); // ids das mercadorias que podem vir numa nave abandonada

        readonly System.Random rng = new();
        Signal current;
        float wait = 120f;

        public Signal Current => current;

        void Update()
        {
            if (Player == null || !Player.Ship || !Player.Sectors || !Player.Sectors.Current) return;
            if (current) return;
            wait -= Time.deltaTime;
            if (wait > 0f) return;
            wait = 240f + (float)rng.NextDouble() * 240f;
            Spawn((SignalKind)rng.Next(3));
        }

        // Tambem usado pelos testes e pelo menu F9.
        public Signal Spawn(SignalKind kind, WorldPosition? at = null)
        {
            if (current) Destroy(current.gameObject);
            var pos = at ?? PickSpot();
            if (!pos.HasValue) return null;
            var go = new GameObject("Signal_" + kind);
            go.AddComponent<WorldAnchor>().SetWorld(pos.Value);
            current = go.AddComponent<Signal>();
            current.Init(this, kind);
            GameMessages.Post("msg.signal_" + kind.ToString().ToLowerInvariant());
            return current;
        }

        // 8 a 25 km do jogador, a mais de 10 km de qualquer estacao ou portal.
        WorldPosition? PickSpot()
        {
            var ship = Player.Ship.GetComponent<WorldAnchor>().World;
            for (int tries = 0; tries < 20; tries++)
            {
                double d = 8000 + rng.NextDouble() * 17000;
                double a = rng.NextDouble() * math.PI * 2;
                var p = ship + new double3(math.cos(a) * d, (rng.NextDouble() - 0.5) * 2000, math.sin(a) * d);
                bool ok = true;
                foreach (var t in TargetRegistry.All)
                    if ((t.Kind is TargetKind.Station or TargetKind.Gate) && WorldPosition.Distance(p, t.Position) < 10000) { ok = false; break; }
                if (ok) return p;
            }
            return null;
        }

        internal void Finished(Signal s)
        {
            if (current == s) current = null;
        }

        internal List<LootItem> Cargo(SignalKind kind)
        {
            var list = new List<LootItem>();
            if (kind == SignalKind.Debris)
            {
                int n = 3 + rng.Next(2);
                for (int i = 0; i < n; i++) list.Add(new LootItem { resourceId = "scrap", count = 8 + rng.Next(13) });
                return list;
            }
            for (int i = 0; i < 2 && TradeGoods.Count > 0; i++)
                list.Add(new LootItem { resourceId = TradeGoods[rng.Next(TradeGoods.Count)], count = 10 + rng.Next(21) });
            return list;
        }

        internal int Reward() => 800 + rng.Next(1201);
        internal bool RollAmbush() => rng.NextDouble() < 0.4;

        // Campo com piratas mais perto do ponto (null em setor sem piratas).
        internal PirateSpawner NearestPirates(WorldPosition p)
        {
            PirateSpawner best = null;
            double bestD = double.MaxValue;
            foreach (var f in Player.Sectors.Fields)
            {
                if (!f || !f.TryGetComponent<PirateSpawner>(out var sp)) continue;
                double d = WorldPosition.Distance(p, f.Center);
                if (d < bestD) { bestD = d; best = sp; }
            }
            return best;
        }
    }

    // O sinal em si: marcador no radar, luz piscando e o que acontece quando o jogador chega.
    [RequireComponent(typeof(WorldAnchor))]
    public class Signal : MonoBehaviour, ITargetable
    {
        SignalService service;
        WorldAnchor anchor;
        float life = SignalService.Lifetime;
        bool ambushChecked, done;
        Light beacon;

        public SignalKind SignalType { get; private set; }
        public bool Resolved => done;
        public WorldPosition Position => anchor.World;
        public string DisplayId => "signal_" + SignalType.ToString().ToLowerInvariant();
        public TargetKind Kind => TargetKind.Loot;

        public void Init(SignalService owner, SignalKind kind)
        {
            service = owner;
            SignalType = kind;
            anchor = GetComponent<WorldAnchor>();
            BuildLook();
        }

        void OnEnable() => TargetRegistry.Register(this);
        void OnDisable() { TargetRegistry.Unregister(this); if (service) service.Finished(this); }

        // Casco escuro (nave ou destrocos) com uma luz piscando na cor do sinal.
        void BuildLook()
        {
            var dark = PadBuilder.Tint(null, new Color(0.22f, 0.23f, 0.26f));
            int pieces = SignalType == SignalKind.Debris ? 7 : 1;
            var r = new System.Random(GetInstanceID());
            for (int i = 0; i < pieces; i++)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(part.GetComponent<Collider>());
                part.transform.SetParent(transform, false);
                part.GetComponent<Renderer>().sharedMaterial = dark;
                if (pieces == 1) part.transform.localScale = new Vector3(9f, 4f, 26f);
                else
                {
                    part.transform.localPosition = new Vector3((float)(r.NextDouble() - 0.5) * 60f, (float)(r.NextDouble() - 0.5) * 20f, (float)(r.NextDouble() - 0.5) * 60f);
                    part.transform.localScale = new Vector3(2f + (float)r.NextDouble() * 8f, 1f + (float)r.NextDouble() * 3f, 3f + (float)r.NextDouble() * 10f);
                    part.transform.localRotation = Quaternion.Euler((float)r.NextDouble() * 360f, (float)r.NextDouble() * 360f, 0f);
                }
            }
            transform.rotation = Quaternion.Euler(12f, (float)r.NextDouble() * 360f, 25f);
            beacon = new GameObject("SignalLight").AddComponent<Light>();
            beacon.transform.SetParent(transform, false);
            beacon.transform.localPosition = Vector3.up * 6f;
            beacon.type = LightType.Point;
            beacon.range = 80f;
            beacon.color = SignalType == SignalKind.Distress ? new Color(1f, 0.2f, 0.15f) : new Color(1f, 0.65f, 0.2f);
        }

        void Update()
        {
            beacon.intensity = Mathf.Repeat(Time.time, 1.2f) < 0.25f ? 40f : 0f;
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
            var p = service ? service.Player : null;
            if (done || p == null || !p.Ship) return;
            float dist = Vector3.Distance(p.Ship.transform.position, transform.position);
            if (SignalType == SignalKind.Distress && !ambushChecked && dist < SignalService.AmbushDistance)
            {
                ambushChecked = true;
                var pirates = service.NearestPirates(Position);
                if (pirates && service.RollAmbush())
                {
                    pirates.SpawnAmbush(Position + new double3(300, 80, -300), 3);
                    GameMessages.Post("msg.signal_ambush");
                    done = true;
                    life = 30f;
                    return;
                }
            }
            if (dist > SignalService.ArriveDistance) return;
            done = true;
            switch (SignalType)
            {
                case SignalKind.Distress:
                    int reward = service.Reward();
                    p.Wallet.Add(reward);
                    GameMessages.Post("msg.signal_rescued", reward);
                    break;
                default:
                    var loot = service.Cargo(SignalType);
                    for (int i = 0; i < loot.Count; i++)
                        LootCrate.Spawn(transform.position + new Vector3((i - loot.Count * 0.5f) * 12f, 8f, 20f), new List<LootItem> { loot[i] });
                    GameMessages.Post(SignalType == SignalKind.Debris ? "msg.signal_scrap" : "msg.signal_cargo");
                    break;
            }
            life = 20f;
        }
    }
}
