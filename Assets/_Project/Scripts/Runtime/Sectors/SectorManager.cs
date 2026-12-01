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
        // Saida do portal (2026-11-28): de 500 m a 1 km na frente dele, no eixo (a abertura fica livre).
        public const double ArrivalMin = 500, ArrivalMax = 1000;
        public static double ArrivalDistance => ArrivalMin + UnityEngine.Random.value * (ArrivalMax - ArrivalMin);

        // Ponto de saida do portal: na frente dele (500 m a 1 km) e, para as naves nao sairem todas no mesmo lugar
        // (o jogador batia nelas), altura sorteada dentro da abertura e um pouco de desvio para o lado (2026-11-28).
        public static WorldPosition ArrivalPoint(JumpGate gate)
        {
            var t = gate.transform;
            float r = gate.OpeningRadius;
            var side = t.up * UnityEngine.Random.Range(-0.85f, 0.85f) * r + t.right * UnityEngine.Random.Range(-0.3f, 0.3f) * r;
            return gate.Position + (double3)(float3)(t.forward * (float)ArrivalDistance + side);
        }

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
            // Portais antes dos campos (revisao 2026-10-31): um erro no conteudo dos piratas nao pode deixar o setor
            // sem saida. Piratas e trafego ficam protegidos: se falharem, o setor carrega sem eles.
            var planetPos = bodies.Count > 0 ? bodies[sector.bodies[0].id] : double3.zero;
            foreach (var g in sector.gates) BuildGate(g, SectorDef.Resolve(g.at, bodies), planetPos);
            if (sector.dormantGates != null)
                foreach (var g in sector.dormantGates) BuildGate(g, SectorDef.Resolve(g.at, bodies), planetPos, dormant: true);

            foreach (var f in sector.fields) BuildField(f, SectorDef.Resolve(f.at, bodies));

            if (Context.Catalog.Count > 0 && Context.SmallTraders.Count > 0)
            {
                try { StartTraffic(sector); }
                catch (System.Exception e) { Debug.LogException(e); }
            }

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
                // Malhas, materiais e texturas gerados para o setor (asteroides, planetas, estacoes) ficam soltos na
                // memoria depois do Destroy: libera o que ninguem mais usa (revisao 10-31).
                if (Application.isPlaying) Resources.UnloadUnusedAssets();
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
            var arrival = ArrivalPoint(gate);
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
            if (b.rock)
            {
                proxy.Tilt = Quaternion.Euler(78f, 35f, 12f); // Grande Asteroide deitado (comprido no Y da malha)
                body.Rock = true;
                AddRockFog(go.transform, pos, b.radius);
            }
            if (b.mesh && b.material)
            {
                proxy.SetModel(b.mesh, b.material, b.ring);
                if (b.rock) proxy.KeepModelFar();
            }
            else if (Context.PlanetMaterial)
            {
                var m = new Material(Context.PlanetMaterial) { color = b.color };
                m.SetColor("_BaseColor", b.color);
                proxy.SetMaterial(m);
            }
            // So o planeta do setor tem atmosfera; luas ficam secas.
            if (string.IsNullOrEmpty(b.parentId) && !b.isStar && !b.rock)
                proxy.AddAtmosphere(Color.Lerp(new Color(0.3f, 0.6f, 1f), b.color, 0.25f));
        }

        void BuildField(FieldPlacement f, WorldPosition center)
        {
            var go = new GameObject("Field");
            go.transform.SetParent(root.transform, false);
            var field = go.AddComponent<AsteroidField>();
            field.Build(f.def, center, Context.AsteroidMaterial);
            Fields.Add(field);
            AddFieldDust(go.transform, f.def, center);
            var sleep = go.AddComponent<ColliderSleep>();
            sleep.WakeDistance = f.def.radius + 20000f;
            sleep.CenterOf = () => FloatingOrigin.Instance ? field.Center.ToLocal(FloatingOrigin.Instance.Origin) : Vector3.zero;
            if (!f.pirates || Context.Catalog.Count == 0) return;
            var spawner = go.AddComponent<PirateSpawner>();
            spawner.Field = field;
            spawner.Catalog = Context.Catalog;
            spawner.Seed = f.def.seed + 17;
            spawner.ChanceScale = Current ? Current.pirateSpawnScale : 1f;
            try { spawner.Spawn(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // Poeira dos campos de asteroides (pacote visual 4, 2026-12-01): um volume achatado como o proprio campo
        // (FogVolume), na cor da nebulosa do setor, que acende olhando contra o sol. Some na borda do campo.
        void AddFieldDust(Transform parent, AsteroidFieldDef def, WorldPosition center)
        {
            var shader = Resources.Load<Shader>("FogVolume");
            if (!shader || !GraphicsOptions.FieldDust) return;
            var palette = SkyDirector.For(Current ? Current.id : null);
            var look = SkyDirector.LookFor(Current ? Current.id : null);
            var grey = new Color(0.42f, 0.4f, 0.38f);
            var m = new Material(shader) { name = "FieldDust" };
            m.SetColor("_Color", Color.Lerp(grey, Color.Lerp(palette.a, palette.b, 0.5f), 0.35f) * 0.18f);
            m.SetColor("_GlowColor", Color.Lerp(grey, look.sun, 0.6f) * 0.45f);
            m.SetFloat("_Density", 0.0014f);
            m.SetFloat("_NoiseScale", 1f / 900f);
            m.SetFloat("_Hole", 0f);
            m.SetFloat("_Drift", 18f);
            m.SetFloat("_Bottom", 0f);
            m.SetFloat("_SunScatter", 1.5f);
            m.SetFloat("_Absorb", 0.08f);
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = "FieldDust";
            sphere.transform.SetParent(parent, false);
            float d = def.radius * 2.3f;
            sphere.transform.localScale = new Vector3(d, d * 0.5f, d);
            var mr = sphere.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            sphere.AddComponent<WorldAnchor>().SetWorld(center);
        }

        // Nevoa densa em volta do Grande Asteroide (autor, 2026-12-01): cobre o halo de rochas (ate ~2,6 raios) e
        // esconde o que esta do outro lado. Mesmo volume da poeira dos campos, mais denso e mais opaco.
        void AddRockFog(Transform parent, double3 center, double radius)
        {
            var shader = Resources.Load<Shader>("FogVolume");
            if (!shader || !GraphicsOptions.FieldDust) return;
            var palette = SkyDirector.For(Current ? Current.id : null);
            var look = SkyDirector.LookFor(Current ? Current.id : null);
            var grey = new Color(0.42f, 0.4f, 0.38f);
            var m = new Material(shader) { name = "RockFog" };
            m.SetColor("_Color", Color.Lerp(grey, Color.Lerp(palette.a, palette.b, 0.5f), 0.4f) * 0.32f);
            m.SetColor("_GlowColor", Color.Lerp(grey, look.sun, 0.6f) * 0.5f);
            m.SetFloat("_Density", (float)(4.5 / radius));
            m.SetFloat("_NoiseScale", (float)(1.0 / (radius * 0.35)));
            m.SetFloat("_Hole", 0.02f);
            m.SetFloat("_Drift", 40f);
            m.SetFloat("_Bottom", 0f);
            m.SetFloat("_SunScatter", 1.2f);
            m.SetFloat("_Absorb", 0.55f);
            m.SetFloat("_Steps", 20f); // tela cheia por dentro: menos passos (FPS, playtest 2026-12-01)
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = "RockFog";
            sphere.transform.SetParent(parent, false);
            sphere.transform.localScale = Vector3.one * (float)(radius * 2.8 * 2.0);
            var mr = sphere.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            sphere.AddComponent<WorldAnchor>().SetWorld(new WorldPosition(center));
        }

        void BuildGate(GatePlacement g, WorldPosition pos, double3 planetPos, bool dormant = false)
        {
            var go = new GameObject("Gate");
            go.transform.SetParent(root.transform, false);
            var gate = go.AddComponent<JumpGate>();
            // O anel "olha" para o planeta: quem chega sai de frente para o interior do setor.
            var toPlanet = planetPos - pos.value;
            if (math.lengthsq(toPlanet) > 1) go.transform.rotation = Quaternion.LookRotation((float3)math.normalize(toPlanet), Vector3.up);
            go.GetComponent<WorldAnchor>().SetWorld(pos);
            gate.Initialize(g, this, Context.GateMaterial, Context.PortalMaterial, Context.GatePrefab);
            if (dormant) gate.PowerDown(); // fora da lista Gates: o trafego nao entra nem sai por ele
            else Gates.Add(gate);
        }
    }
}
