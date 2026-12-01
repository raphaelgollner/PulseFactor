using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Asteroides soltos pelo setor, so de enfeite (nao mineraveis, sem colisao): uma grade de celulas em volta da
    // camera, cada celula com rochas sorteadas pela posicao dela (sempre as mesmas no mesmo lugar). Desenhados
    // direto na GPU (RenderMeshInstanced), sem GameObjects; nivel de detalhe pela distancia.
    // Ficam fora das zonas de estacoes e portais e longe da superficie dos corpos.
    // Halo do Grande Asteroide (autor, 2026-12-01): conjunto fixo de rochas em volta dele (sorteado uma vez por
    // setor, concentrado perto da superficie; no playtest as celulas cheias derrubavam o FPS e a nave batia o tempo
    // todo). Rochas do halo sao mineraveis. Perto da camera (PromoteDistance) cada rocha do halo vira um asteroide de verdade (colisor e
    // jazida sorteada pela composicao dos campos do setor); a esgotada nao volta nesta sessao. As rochas de enfeite
    // do resto do setor continuam so visuais.
    public class AsteroidScatter : MonoBehaviour
    {
        const double Cell = 4000;           // m
        const int Reach = 4, ReachY = 1;    // celulas em volta da camera (9 x 3 x 9)
        const double ClearOfStructures = 9000;
        static readonly float[] LodDistance = { 2500f, 9000f }; // ate aqui: nivel 0; ate aqui: nivel 1; depois: nivel 2
        const double HaloInner = 1.05, HaloOuter = 2.6;   // em raios do Grande Asteroide
        const int HaloRocks = 1500;
        const float PromoteDistance = 1500f, DemoteDistance = 2000f;

        // Rochas do halo esgotadas (chave da rocha) e o que sobrou das que ja foram mineradas em parte.
        static readonly HashSet<ulong> minedOut = new();
        static readonly Dictionary<ulong, int> remaining = new();

        public Camera Camera;
        public SectorManager Sectors;

        struct Rock { public double3 pos; public quaternion rot; public float3 scale; public ulong key; public bool halo; public ResourceDef ore; public int amount; }

        readonly Dictionary<ulong, Asteroid> promoted = new();
        readonly List<ulong> drop = new();

        readonly List<Rock> rocks = new();
        readonly List<Rock> halo = new();
        // Lotes por material (rocha padrao e um por minerio) e por nivel de detalhe.
        readonly Dictionary<Material, List<Matrix4x4>[]> batches = new();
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
                if (t is CelestialBody b && b.Rock)
                {
                    blockers.Add((b.Position.value, b.Radius * HaloOuter)); // dentro do halo so as rochas dele
                }
                else if (t is CelestialBody b2) blockers.Add((b2.Position.value, b2.Radius * 1.3 + 5000));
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
                    ulong key = ((ulong)(uint)Hash(c, seed) << 16) ^ (ulong)i;
                    bool blocked = false;
                    foreach (var (bc, br) in blockers) if (math.distance(pos, bc) < br) { blocked = true; break; }
                    if (blocked) continue;
                    float size = math.lerp(18f, 240f, math.pow(rng.NextFloat(), 3f));
                    rocks.Add(new Rock
                    {
                        pos = pos,
                        rot = rng.NextQuaternionRotation(),
                        scale = size * new float3(rng.NextFloat(0.7f, 1.3f), rng.NextFloat(0.6f, 1.1f), rng.NextFloat(0.7f, 1.3f)),
                        key = key,
                    });
                }
            }
        }

        // Halo fixo: as mesmas rochas sempre (semente do setor), mais perto da superficie que longe.
        SectorDef haloSector;
        int haloTargets = -1;
        void BuildHalo()
        {
            int targets = TargetRegistry.All.Count;
            if (haloSector == Sectors.Current && haloTargets == targets) return;
            haloSector = Sectors.Current;
            haloTargets = targets;
            halo.Clear();
            foreach (var t in TargetRegistry.All)
            {
                if (t is not CelestialBody b || !b.Rock) continue;
                var rng = new Unity.Mathematics.Random((uint)(Hash(b.Id) | 1));
                for (int i = 0; i < HaloRocks; i++)
                {
                    float u = rng.NextFloat();
                    double dist = b.Radius * (HaloInner + (HaloOuter - HaloInner) * u * u);
                    var dir = rng.NextFloat3Direction();
                    dir.y *= 0.6f; // um pouco achatado, como um cinturao em volta
                    float size = math.lerp(20f, 400f, math.pow(rng.NextFloat(), 3f));
                    // Jazida pela composicao do campo do setor (sempre a mesma para a mesma rocha): a cor ja mostra.
                    ulong key = (ulong)(uint)Hash(b.Id) << 20 | (uint)i;
                    var def = Sectors.Fields.Count > 0 ? Sectors.Fields[0].Def : null;
                    var dr = new System.Random((int)(key ^ (key >> 32)));
                    var ore = def ? def.PickResource(dr) : null;
                    halo.Add(new Rock
                    {
                        ore = ore,
                        amount = def ? def.PickAmount(ore, dr) : 0,
                        pos = b.Position.value + (double3)math.normalize(dir) * dist,
                        rot = rng.NextQuaternionRotation(),
                        scale = size * new float3(rng.NextFloat(0.7f, 1.3f), rng.NextFloat(0.6f, 1.1f), rng.NextFloat(0.7f, 1.3f)),
                        key = key,
                        halo = true,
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
            foreach (var b in batches.Values) foreach (var l in b) l.Clear();
            int last = Mathf.Min(AsteroidLooks.Lods.Length, 3) - 1;
            BuildHalo();
            Promote(origin, cam);
            foreach (var r in halo) Batch(r, origin, cam, last);
            if (!NearStation(cam)) foreach (var r in rocks) Batch(r, origin, cam, last);
            foreach (var (mat, lists) in batches)
                for (int i = 0; i <= last; i++)
                {
                    if (lists[i].Count == 0) continue;
                    var rp = renderParams[i];
                    rp.material = mat;
                    Graphics.RenderMeshInstanced(rp, AsteroidLooks.Lods[i], 0, lists[i]);
                }
        }

        // Perto de estacao (RideRadius, 30 km) a nave anda junto com a orbita dela, a dezenas de km/s: as rochas de
        // enfeite, paradas no mundo, passavam voando pela cabine, ate docado (playtest 2026-12-01). Ali elas somem.
        static bool NearStation(double3 cam)
        {
            foreach (var t in TargetRegistry.All)
                if (t.Kind == TargetKind.Station && math.distance(cam, t.Position.value) < OrbitalMotion.RideRadius)
                    return true;
            return false;
        }

        void Batch(Rock r, WorldPosition origin, double3 cam, int last)
        {
            if (r.halo && (promoted.ContainsKey(r.key) || minedOut.Contains(r.key))) return; // ja e asteroide de verdade, ou esgotou
            float d = (float)math.distance(r.pos, cam);
            if (d > MaxDrawDistance) return;
            int lod = d < LodDistance[0] ? 0 : d < LodDistance[1] ? 1 : 2;
            lod = Mathf.Min(lod, last);
            var mesh = AsteroidLooks.Lods[lod];
            var (offset, unit) = AsteroidLooks.Fit(mesh);
            var local = new WorldPosition(r.pos).ToLocal(origin);
            var m = Matrix4x4.TRS(local, r.rot, r.scale) * Matrix4x4.TRS(offset, Quaternion.identity, Vector3.one * unit);
            var mat = r.halo ? AsteroidLooks.MaterialFor(r.ore) : AsteroidLooks.Material; // enfeite: rocha padrao
            if (!batches.TryGetValue(mat, out var lists)) batches[mat] = lists = new[] { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
            lists[lod].Add(m);
        }

        const float MaxDrawDistance = 60000f; // halo do outro lado do asteroide nao e desenhado

        // Rochas do halo perto da camera viram asteroides mineraveis; longe, voltam a ser so desenho.
        void Promote(WorldPosition origin, double3 cam)
        {
            drop.Clear();
            foreach (var (key, a) in promoted)
            {
                if (!a) { minedOut.Add(key); remaining.Remove(key); drop.Add(key); continue; } // esgotou
                if (math.distance(a.Position.value, cam) > DemoteDistance)
                {
                    if (a.Deposit != null && a.Deposit.Resource) remaining[key] = a.Deposit.Remaining;
                    Destroy(a.gameObject);
                    drop.Add(key);
                }
            }
            foreach (var k in drop) promoted.Remove(k);
            foreach (var r in halo)
            {
                if (promoted.ContainsKey(r.key) || minedOut.Contains(r.key)) continue;
                if (math.distance(r.pos, cam) > PromoteDistance) continue;
                promoted[r.key] = Make(r, origin);
            }
        }

        Asteroid Make(Rock r, WorldPosition origin)
        {
            var go = new GameObject("HaloAsteroid");
            go.transform.SetParent(transform, false);
            go.AddComponent<SphereCollider>().radius = 0.5f;
            AsteroidLooks.Dress(go, math.cmax(r.scale) > 60f, AsteroidLooks.MaterialFor(r.ore));
            go.transform.SetPositionAndRotation(new WorldPosition(r.pos).ToLocal(origin), r.rot);
            go.transform.localScale = r.scale;
            go.AddComponent<WorldAnchor>().SetWorld(new WorldPosition(r.pos));
            var a = go.AddComponent<Asteroid>();
            int amount = remaining.TryGetValue(r.key, out int left) ? left : r.amount;
            a.Initialize(new AsteroidDeposit(r.ore, amount));
            return a;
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
