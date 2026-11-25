using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // O que o SectorManager precisa para construir um setor (materiais podem ser nulos em testes).
    public class SectorBuildContext
    {
        public GameConfig Config;
        public List<BlockDef> Catalog = new();
        public Material PlanetMaterial, SunMaterial, HullMaterial, LightMaterial, AsteroidMaterial, GateMaterial, PortalMaterial;
        public Camera Camera;
        public Reputation Reputation;
        public Economy Economy;
        public GameObject GatePrefab;
        public List<ShipModelDef> SmallTraders = new();
        public ShipModelDef MediumTrader;
        public List<CorporationDef> Corporations = new();
        public Func<double> Clock = () => 0;          // relogio do jogo (orbitas)
        public Func<bool> CanRideOrbit = () => true;  // o jogador anda junto com a estacao (nao em dobra)
        public Func<ITargetable> WarpTarget = () => null; // alvo da dobra em andamento (a nave acompanha o alvo)
    }

    // Carrega um setor por vez: corpos celestes, sol, estacoes, campos (com piratas) e jump gates.
    public class SectorManager : MonoBehaviour
    {
        public const double ArrivalDistance = 4000; // fora da estrutura do portal (raio 2 km)

        public Transform Player;
        public SectorBuildContext Context = new();

        public SectorDef Current { get; private set; }
        public readonly List<Station> Stations = new();
        public readonly List<AsteroidField> Fields = new();
        public readonly List<JumpGate> Gates = new();

        public event Action<SectorDef> Loaded;

        GameObject root;

        public void Load(SectorDef sector, string arrivalGateId)
        {
            Unload();
            Current = sector;
            root = new GameObject("Sector_" + sector.id);
            var bodies = sector.BodyPositions();

            BuildSun(sector);
            foreach (var b in sector.bodies) BuildBody(b, bodies[b.id]);
            foreach (var s in sector.stations)
            {
                var pos = SectorDef.Resolve(s.at, bodies);
                var station = s.def.style switch
                {
                    StationStyle.Prefab => PrefabStationBuilder.Build(s.def, Context.Config, Context.Reputation, pos, Context.HullMaterial, Context.Economy),
                    StationStyle.Outpost => OutpostBuilder.Build(s.def, Context.Config, Context.Reputation, pos, Context.HullMaterial, Context.AsteroidMaterial, Context.Economy),
                    StationStyle.Industrial => IndustrialStationBuilder.Build(s.def, Context.Config, Context.Reputation, pos, Context.HullMaterial, Context.Economy),
                    StationStyle.IndustrialOutpost or StationStyle.ScienceOutpost or StationStyle.MilitaryOutpost =>
                        ModularOutpostBuilder.Build(s.def, Context.Config, Context.Reputation, pos, Context.HullMaterial, Context.Economy),
                    _ => StationBuilder.Build(s.def, Context.Config, Context.Reputation, pos, Context.HullMaterial, Context.LightMaterial, Context.Economy),
                };
                station.transform.SetParent(root.transform, true);
                station.gameObject.AddComponent<ColliderSleep>();
                Stations.Add(station);
            }
            OrientStations(sector);
            // Orbitas: luas em volta do planeta, estacoes em volta do corpo que acompanham.
            var motion = root.AddComponent<OrbitalMotion>();
            var stationList = new List<(Station, Placement)>();
            foreach (var s in sector.stations)
            {
                var st = Stations.Find(x => x && x.DisplayId == s.def.id);
                if (st) stationList.Add((st, s.at));
            }
            motion.Init(sector, root.GetComponentsInChildren<CelestialBody>(), stationList, Context.Clock(),
                Player ? Player.GetComponent<WorldAnchor>() : null, Context.CanRideOrbit, Context.WarpTarget);
            foreach (var f in sector.fields) BuildField(f, SectorDef.Resolve(f.at, bodies));

            var planetPos = bodies.Count > 0 ? bodies[sector.bodies[0].id] : double3.zero;
            foreach (var g in sector.gates) BuildGate(g, SectorDef.Resolve(g.at, bodies), planetPos);

            if (Context.Catalog.Count > 0 && Context.SmallTraders.Count > 0) StartTraffic(sector);

            if (!string.IsNullOrEmpty(arrivalGateId)) PlaceAtGate(arrivalGateId);
            Loaded?.Invoke(sector);
        }

        public void Jump(SectorDef target, string arrivalGateId)
        {
            float speed = 0f;
            var body = Player ? Player.GetComponent<Rigidbody>() : null;
            if (body && !body.isKinematic) speed = body.linearVelocity.magnitude;

            Load(target, arrivalGateId);

            if (body && !body.isKinematic) body.linearVelocity = Player.forward * speed;
            GameMessages.Post("msg.gate_jump", Loc.T("sector.name", Loc.T("body." + target.bodies[0].id)));
        }

        public void Unload()
        {
            Stations.Clear();
            Fields.Clear();
            Gates.Clear();
            if (root)
            {
                root.SetActive(false); // tira do TargetRegistry ja
                Destroy(root);
            }
            root = null;
            Current = null;
        }

        public JumpGate FindGate(string id) => Gates.Find(g => g.DisplayId == id);

        // Trafego NPC do setor (patrulhas e comercio); vive dentro do root do setor e some junto.
        void StartTraffic(SectorDef sector)
        {
            var traffic = root.AddComponent<TrafficSpawner>();
            traffic.Sectors = this;
            traffic.Catalog = Context.Catalog;
            traffic.SmallTraders = Context.SmallTraders;
            traffic.MediumTrader = Context.MediumTrader;
            traffic.Corporations = Context.Corporations;
            traffic.Seed = sector.id.GetHashCode();
            traffic.Begin();
        }

        // Estacoes com faceTowardStationId ficam com o topo virado para a outra estacao.
        void OrientStations(SectorDef sector)
        {
            foreach (var p in sector.stations)
            {
                if (string.IsNullOrEmpty(p.faceTowardStationId) || !p.def) continue;
                var me = Stations.Find(s => s.DisplayId == p.def.id);
                var other = Stations.Find(s => s.DisplayId == p.faceTowardStationId);
                if (!me || !other) continue;
                var d = other.Position - me.Position;
                var dir = (Vector3)(float3)math.normalize(d);
                me.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            }
        }

        void PlaceAtGate(string gateId)
        {
            var gate = FindGate(gateId);
            if (!gate || !Player) return;
            var arrival = gate.Position + (double3)(float3)gate.transform.forward * ArrivalDistance;
            var anchor = Player.GetComponent<WorldAnchor>();
            Player.rotation = gate.transform.rotation;
            if (anchor) anchor.SetWorld(arrival);
            if (FloatingOrigin.Instance) FloatingOrigin.Instance.Rebase(arrival);
        }

        void BuildSun(SectorDef sector)
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(root.transform, false);
            var dir = math.normalize((double3)(float3)sector.sunDirection);
            var body = go.AddComponent<CelestialBody>();
            body.Configure("sun", sector.sunRadius, new WorldPosition(dir * sector.sunDistance), true);
            var proxy = go.AddComponent<ScaledProxy>();
            proxy.Camera = Context.Camera;
            if (Context.SunMaterial) proxy.SetMaterial(Context.SunMaterial);
            TargetRegistry.Unregister(body); // o sol nao e alvo de dobra
            proxy.AddGlow(new Color(1f, 0.86f, 0.62f) * 2.5f);
            go.AddComponent<SunLight>();
            SunFlare.Attach(proxy.Visual);
        }

        void BuildBody(SolarSystemDef.Body b, double3 pos)
        {
            var go = new GameObject(b.id);
            go.transform.SetParent(root.transform, false);
            var body = go.AddComponent<CelestialBody>();
            body.Configure(b.id, b.radius, new WorldPosition(pos), b.isStar);
            var proxy = go.AddComponent<ScaledProxy>();
            proxy.Camera = Context.Camera;
            if (b.mesh && b.material) proxy.SetModel(b.mesh, b.material, b.ring);
            else if (Context.PlanetMaterial)
            {
                var m = new Material(Context.PlanetMaterial) { color = b.color };
                m.SetColor("_BaseColor", b.color);
                proxy.SetMaterial(m);
            }
            // So o planeta do setor tem atmosfera; luas ficam secas.
            if (string.IsNullOrEmpty(b.parentId) && !b.isStar)
                proxy.AddAtmosphere(Color.Lerp(new Color(0.3f, 0.6f, 1f), b.color, 0.25f));
        }

        void BuildField(FieldPlacement f, WorldPosition center)
        {
            var go = new GameObject("Field");
            go.transform.SetParent(root.transform, false);
            var field = go.AddComponent<AsteroidField>();
            field.Build(f.def, center, Context.AsteroidMaterial);
            Fields.Add(field);
            var sleep = go.AddComponent<ColliderSleep>();
            sleep.WakeDistance = f.def.radius + 20000f;
            sleep.CenterOf = () => FloatingOrigin.Instance ? field.Center.ToLocal(FloatingOrigin.Instance.Origin) : Vector3.zero;
            if (!f.pirates || Context.Catalog.Count == 0) return;
            var spawner = go.AddComponent<PirateSpawner>();
            spawner.Field = field;
            spawner.Catalog = Context.Catalog;
            spawner.Seed = f.def.seed + 17;
            spawner.Spawn();
        }

        void BuildGate(GatePlacement g, WorldPosition pos, double3 planetPos)
        {
            var go = new GameObject("Gate");
            go.transform.SetParent(root.transform, false);
            var gate = go.AddComponent<JumpGate>();
            // O anel "olha" para o planeta: quem chega sai de frente para o interior do setor.
            var toPlanet = planetPos - pos.value;
            if (math.lengthsq(toPlanet) > 1) go.transform.rotation = Quaternion.LookRotation((float3)math.normalize(toPlanet), Vector3.up);
            go.GetComponent<WorldAnchor>().SetWorld(pos);
            gate.Initialize(g, this, Context.GateMaterial, Context.PortalMaterial, Context.GatePrefab);
            Gates.Add(gate);
        }
    }
}
