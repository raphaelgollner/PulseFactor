using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Asteroides soltos pelo setor, so de enfeite (nao mineraveis, sem colisao): uma grade de celulas em volta da
    // camera, cada celula com rochas sorteadas pela posicao dela (sempre as mesmas no mesmo lugar). Desenhados
    // direto na GPU (RenderMeshInstanced), sem GameObjects; nivel de detalhe pela distancia.
    // Ficam fora das zonas de estacoes e portais e longe da superficie dos corpos.
    public class AsteroidScatter : MonoBehaviour
    {
        const double Cell = 4000;           // m
        const int Reach = 4, ReachY = 1;    // celulas em volta da camera (9 x 3 x 9)
        const double ClearOfStructures = 9000;
        static readonly float[] LodDistance = { 2500f, 9000f }; // ate aqui: nivel 0; ate aqui: nivel 1; depois: nivel 2

        public Camera Camera;
        public SectorManager Sectors;

        struct Rock { public double3 pos; public quaternion rot; public float3 scale; }

        readonly List<Rock> rocks = new();
        readonly List<Matrix4x4>[] batches = { new(), new(), new() };
        int3 lastCell = new(int.MinValue);
        SectorDef lastSector;
        int lastTargets = -1;
        RenderParams[] renderParams;

        public int RockCount => rocks.Count;

        void LateUpdate()
        {
            if (!AsteroidLooks.Ready || !Camera || !Sectors || !Sectors.Current || !FloatingOrigin.Instance) return;
            var origin = FloatingOrigin.Instance.Origin;
            var cam = WorldPosition.FromLocal(Camera.transform.position, origin).value;
            var cell = (int3)math.floor(cam / Cell);
            // Recalcula ao trocar de celula/setor ou quando estacoes e portais terminam de carregar.
            int targets = TargetRegistry.All.Count;
            if (!cell.Equals(lastCell) || Sectors.Current != lastSector || targets != lastTargets)
            {
                lastCell = cell;
                lastSector = Sectors.Current;
                lastTargets = targets;
                Rebuild(cell);
            }
            Draw(origin, cam);
        }

        float Density(SectorDef s) => s.id switch
        {
            "cinturao" => 1.6f,
            "nulus" => 0.7f,
            "centaurus" => 0.5f,
            _ => 0.4f,
        };

        void Rebuild(int3 center)
        {
            rocks.Clear();
            var sector = Sectors.Current;
            float density = Density(sector);
            var blockers = new List<(double3 c, double r)>();
            foreach (var t in TargetRegistry.All)
            {
                if (t is CelestialBody b) blockers.Add((b.Position.value, b.Radius * 1.3 + 5000));
                else if (t.Kind is TargetKind.Station or TargetKind.Gate) blockers.Add((t.Position.value, ClearOfStructures));
            }
            int seed = Hash(sector.id);
            for (int x = -Reach; x <= Reach; x++)
            for (int y = -ReachY; y <= ReachY; y++)
            for (int z = -Reach; z <= Reach; z++)
            {
                var c = center + new int3(x, y, z);
                var rng = new Unity.Mathematics.Random((uint)(Hash(c, seed) | 1));
                int count = rng.NextFloat() < density ? 1 + (rng.NextFloat() < density * 0.5f ? 1 : 0) : 0;
                for (int i = 0; i < count; i++)
                {
                    var pos = ((double3)c + new double3(rng.NextFloat(), rng.NextFloat(), rng.NextFloat())) * Cell;
                    bool blocked = false;
                    foreach (var (bc, br) in blockers) if (math.distance(pos, bc) < br) { blocked = true; break; }
                    if (blocked) continue;
                    float size = math.lerp(18f, 240f, math.pow(rng.NextFloat(), 3f));
                    rocks.Add(new Rock
                    {
                        pos = pos,
                        rot = rng.NextQuaternionRotation(),
                        scale = size * new float3(rng.NextFloat(0.7f, 1.3f), rng.NextFloat(0.6f, 1.1f), rng.NextFloat(0.7f, 1.3f)),
                    });
                }
            }
        }

        void Draw(WorldPosition origin, double3 cam)
        {
            if (renderParams == null)
            {
                renderParams = new RenderParams[AsteroidLooks.Lods.Length];
                for (int i = 0; i < renderParams.Length; i++)
                    renderParams[i] = new RenderParams(AsteroidLooks.Material)
                    {
                        shadowCastingMode = i == 0 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off,
                        receiveShadows = true,
                        worldBounds = new Bounds(Vector3.zero, Vector3.one * 1e6f),
                    };
            }
            foreach (var b in batches) b.Clear();
            int last = Mathf.Min(AsteroidLooks.Lods.Length, batches.Length) - 1;
            foreach (var r in rocks)
            {
                float d = (float)math.distance(r.pos, cam);
                int lod = d < LodDistance[0] ? 0 : d < LodDistance[1] ? 1 : 2;
                lod = Mathf.Min(lod, last);
                var mesh = AsteroidLooks.Lods[lod];
                var (offset, unit) = AsteroidLooks.Fit(mesh);
                var local = new WorldPosition(r.pos).ToLocal(origin);
                var m = Matrix4x4.TRS(local, r.rot, r.scale) * Matrix4x4.TRS(offset, Quaternion.identity, Vector3.one * unit);
                batches[lod].Add(m);
            }
            for (int i = 0; i <= last; i++)
                if (batches[i].Count > 0) Graphics.RenderMeshInstanced(renderParams[i], AsteroidLooks.Lods[i], 0, batches[i]);
        }

        static int Hash(string s)
        {
            unchecked
            {
                int h = 17;
                foreach (var ch in s) h = h * 31 + ch;
                return h;
            }
        }

        static int Hash(int3 c, int seed)
        {
            unchecked
            {
                uint h = (uint)seed;
                h ^= (uint)c.x * 0x8da6b343u;
                h ^= (uint)c.y * 0xd8163841u;
                h ^= (uint)c.z * 0xcb1ab31fu;
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (int)h;
            }
        }
    }
}
