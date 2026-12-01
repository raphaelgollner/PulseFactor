using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Piratas do campo de asteroides (2026-11-28, pedido do autor: chegar no campo era encarar um enxame de 5 a 8).
    // Nada nasce ao carregar o setor. Com o jogador na zona do campo, a cada 2 minutos (eram 10 ate 2026-12-01) ha
    // 5% de chance (7,5% no Cinturao) de aparecer UM pirata, a 5-10 km dele. Grupos so nos contratos de caca,
    // emboscadas e invasoes.
    public class PirateSpawner : MonoBehaviour
    {
        [SerializeField] double minDistanceFromStations = 50000;
        [SerializeField] float checkSeconds = 120f; // 2 min (autor, 2026-12-01; eram 10 min)
        [SerializeField, Range(0f, 1f)] float chance = 0.05f;
        public float ChanceScale = 1f; // por setor (SectorDef.pirateSpawnScale)
        public const double MinFromPlayer = 5000, MaxFromPlayer = 10000;

        public AsteroidField Field;
        public List<BlockDef> Catalog = new();
        public int Seed = 7;

        public readonly List<PiratePatrol> Pirates = new();

        System.Random rng;
        PirateShipGenerator generator;
        float checkTimer;
        bool active;

        // Chamado ao carregar o setor: so prepara (o campo longe das estacoes pode ter piratas depois).
        public void Spawn()
        {
            rng ??= new System.Random(Seed);
            generator ??= PirateShipGenerator.ForPirates(Catalog);
            active = Field && FarFromStations(Field.Center);
        }

        bool FarFromStations(WorldPosition p)
        {
            foreach (var t in TargetRegistry.All)
                if (t.Kind == TargetKind.Station && WorldPosition.Distance(p, t.Position) < minDistanceFromStations)
                    return false;
            return true;
        }

        // Grupo de um contrato de caca (marcado com o contrato para contar os abates).
        public void SpawnHuntGroup(int size, string contractId)
        {
            rng ??= new System.Random(Seed);
            generator ??= PirateShipGenerator.ForPirates(Catalog);
            if (!Field || size <= 0) return;
            foreach (var p in SpawnGroup(size)) p.gameObject.AddComponent<HuntTag>().ContractId = contractId;
        }

        // Emboscada (sinal de socorro falso, ALPHA 2): grupo que nasce no ponto dado e patrulha este campo depois.
        public List<PiratePatrol> SpawnAmbush(WorldPosition at, int size)
        {
            rng ??= new System.Random(Seed);
            generator ??= PirateShipGenerator.ForPirates(Catalog);
            var group = new List<PiratePatrol>();
            if (!Field || size <= 0) return group;
            PiratePatrol leader = null;
            for (int i = 0; i < size; i++)
            {
                var offset = i == 0 ? Vector3.zero : new Vector3((i % 2 == 0 ? 1 : -1) * 40f * ((i + 1) / 2), 0, -35f * ((i + 1) / 2));
                var p = SpawnShip(at + (double3)(float3)offset, leader, offset);
                leader ??= p;
                group.Add(p);
            }
            return group;
        }

        List<PiratePatrol> SpawnGroup(int size)
        {
            var group = new List<PiratePatrol>();
            var r = Field.Def.radius;
            var center = Field.Center + new double3((rng.NextDouble() * 2 - 1) * r, 0, (rng.NextDouble() * 2 - 1) * r);
            PiratePatrol leader = null;
            for (int i = 0; i < size; i++)
            {
                var offset = i == 0 ? Vector3.zero : new Vector3((i % 2 == 0 ? 1 : -1) * 40f * ((i + 1) / 2), 0, -35f * ((i + 1) / 2));
                var p = SpawnShip(center + (double3)(float3)offset, leader, offset);
                leader ??= p;
                group.Add(p);
            }
            return group;
        }

        PiratePatrol SpawnShip(WorldPosition pos, PiratePatrol leader, Vector3 formation)
        {
            var bp = generator.Generate(rng);
            var visual = ShipAssembler.Build(bp, transform);
            visual.name = "Pirate";
            var body = visual.AddComponent<Rigidbody>();
            var ship = visual.AddComponent<ShipController>();
            ship.Initialize(bp.body.classDef);
            var anchor = visual.AddComponent<WorldAnchor>();
            anchor.dynamic = true;
            anchor.SetWorld(pos);
            var box = visual.AddComponent<BoxCollider>();
            var b = visual.GetComponent<AssembledShip>().LocalBounds();
            box.center = b.center; box.size = b.size;

            var health = visual.AddComponent<ShipHealth>();
            health.Faction = ShipHealth.PirateFaction;
            health.Setup(bp.body.classDef);
            // Equilibrio (playtest 2026-11-28: ninguem conseguia destruir um pirata): escudo 50%, casco 70% e
            // regeneracao do escudo 30%, que demora o dobro para comecar.
            health.Scale(0.5f, 0.7f, 0.3f, 2f);
            var weapons = visual.AddComponent<WeaponSystem>();
            // Armas novas nos encaixes da nave (tamanho do encaixe, MK-I ou MK-II), com os modelos e as bocas de cano.
            weapons.Loadout = WeaponLoadout.NpcTiered(ShipSlots.Sizes(bp), rng, WeaponKind.PulseLaser, WeaponKind.Autocannon);
            weapons.Configure(bp.body.classDef);
            weapons.DamageScale = 0.5f;
            weapons.InfiniteAmmo = true;
            weapons.AimErrorDeg = 1.5f;
            weapons.ShowVisuals = true;
            var brain = visual.AddComponent<CombatBrain>();
            brain.FleesWhenDamaged = true;
            brain.Inaccuracy = 3f;
            brain.Leader = leader ? leader.transform : null;
            brain.FormationOffset = formation;
            brain.Patterns = true;
            visual.AddComponent<NpcDeath>().LootSeed = rng.Next();
            visual.AddComponent<EngineTrails>();

            var patrol = visual.AddComponent<PiratePatrol>();
            patrol.Field = Field;
            patrol.Leader = leader;
            patrol.FormationOffset = formation;
            patrol.Rng = new System.Random(rng.Next());
            Pirates.Add(patrol);
            weapons.RefreshVisuals();
            return patrol;
        }

        void Update()
        {
            Pirates.RemoveAll(p => !p);
            if (!active || generator == null || !Field || FloatingOrigin.Instance == null) return;
            var player = ShipHealth.All.Find(h => h && h.IsPlayer);
            if (!player) return;
            var at = FloatingOrigin.Instance.ToWorld(player.transform.position);
            if (WorldPosition.Distance(at, Field.Center) > Field.Def.radius + MaxFromPlayer) return; // fora da zona: o relogio para
            checkTimer += Time.deltaTime;
            if (checkTimer < checkSeconds) return;
            checkTimer = 0f;
            if (rng.NextDouble() >= chance * ChanceScale) return;
            SpawnShip(SpawnPointNear(at), null, Vector3.zero);
        }

        // Um pirata agora, a 5-10 km do ponto dado (testes e menu de desenvolvimento).
        public PiratePatrol SpawnOneNear(WorldPosition at)
        {
            rng ??= new System.Random(Seed);
            generator ??= PirateShipGenerator.ForPirates(Catalog);
            return Field ? SpawnShip(SpawnPointNear(at), null, Vector3.zero) : null;
        }

        // Ponto a 5-10 km do jogador, quase no plano dele (o pirata chega pelo horizonte, nao por cima).
        WorldPosition SpawnPointNear(WorldPosition player)
        {
            double a = rng.NextDouble() * math.PI * 2, d = MinFromPlayer + rng.NextDouble() * (MaxFromPlayer - MinFromPlayer);
            double y = (rng.NextDouble() * 2 - 1) * 0.15;
            return player + math.normalize(new double3(math.cos(a), y, math.sin(a))) * d;
        }
    }
}
