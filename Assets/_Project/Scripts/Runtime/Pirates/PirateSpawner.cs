using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Gera grupos de 1-5 piratas no campo de asteroides, sempre longe das estacoes.
    public class PirateSpawner : MonoBehaviour
    {
        [SerializeField] double minDistanceFromStations = 50000;
        [SerializeField] Vector2Int groupSize = new(1, 5);
        [SerializeField] int groups = 2;
        [SerializeField] float respawnSeconds = 120f;

        public AsteroidField Field;
        public List<BlockDef> Catalog = new();
        public int Seed = 7;

        public readonly List<PiratePatrol> Pirates = new();

        System.Random rng;
        PirateShipGenerator generator;
        float respawnTimer;

        public void Spawn()
        {
            rng ??= new System.Random(Seed);
            generator ??= new PirateShipGenerator(Catalog);
            if (!Field || !FarFromStations(Field.Center)) return;
            for (int g = 0; g < groups; g++) SpawnGroup();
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
            generator ??= new PirateShipGenerator(Catalog);
            if (!Field || size <= 0) return;
            foreach (var p in SpawnGroup(size)) p.gameObject.AddComponent<HuntTag>().ContractId = contractId;
        }

        void SpawnGroup() => SpawnGroup(rng.Next(groupSize.x, groupSize.y + 1));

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
            var weapons = visual.AddComponent<WeaponSystem>();
            weapons.Loadout = WeaponLoadout.Npc(ShipSlots.Count(bp), WeaponKind.PulseLaser, WeaponKind.Gatling);
            weapons.Configure(bp.body.classDef);
            weapons.DamageScale = 0.7f;
            weapons.InfiniteAmmo = true;
            weapons.AimErrorDeg = 0.4f;
            var brain = visual.AddComponent<CombatBrain>();
            brain.FleesWhenDamaged = true;
            visual.AddComponent<NpcDeath>().LootSeed = rng.Next();
            visual.AddComponent<EngineTrails>();

            var patrol = visual.AddComponent<PiratePatrol>();
            patrol.Field = Field;
            patrol.Leader = leader;
            patrol.FormationOffset = formation;
            patrol.Rng = new System.Random(rng.Next());
            Pirates.Add(patrol);
            return patrol;
        }

        void Update()
        {
            Pirates.RemoveAll(p => !p);
            if (Pirates.Count > 0 || generator == null) return;
            respawnTimer += Time.deltaTime;
            if (respawnTimer >= respawnSeconds) { respawnTimer = 0; Spawn(); }
        }
    }
}
