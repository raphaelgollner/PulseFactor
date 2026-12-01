using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Colisao so por fora (pedido do autor, 2026-11-25): a estacao vira uma grade de cubos; o que a nave alcanca
    // de fora (enchendo a partir das bordas) e vazio; todo o resto (casco e interiores inacessiveis) e solido e e
    // juntado em poucas caixas. Os colisores das pecas saem. Assim a nave nao atravessa nada e a fisica nao paga
    // pelos milhares de colisores internos do kit. Buracos maiores que um cubo (vao do anel, portal) continuam
    // abertos porque a geometria entra pelos triangulos, nao pela caixa de cada peca.
    public static class CollisionShell
    {
        public const string Name = "CollisionShell";

        public struct Grid
        {
            public int nx, ny, nz;
            public float cell;
            public Vector3 origin; // canto minimo, no espaco da raiz
            public bool[] solid;
            public int Index(int x, int y, int z) => (z * ny + y) * nx + x;
        }

        public static bool HasShell(GameObject root) => root.transform.Find(Name);

        // Gera a casca e tira os outros colisores. immediate = editor (DestroyImmediate). Retorna o numero de caixas.
        // clear: volumes (no espaco do mundo) que ficam sempre abertos — a coluna acima de cada plataforma, por onde
        // o pouso automatico desce, mesmo que a plataforma fique num hangar.
        public static int Build(GameObject root, float minCell = 6f, int maxCells = 60, bool immediate = false, IEnumerable<Bounds> clear = null)
        {
            var old = root.transform.Find(Name);
            if (old) Kill(old.gameObject, immediate);
            var boxes = Boxes(Voxelize(root, minCell, maxCells, clear));
            foreach (var c in root.GetComponentsInChildren<Collider>(true))
                if (!c.isTrigger) Kill(c, immediate);
            var shell = new GameObject(Name).transform;
            shell.SetParent(root.transform, false);
            foreach (var b in boxes)
            {
                var box = shell.gameObject.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }
            return boxes.Count;
        }

        static void Kill(Object o, bool immediate)
        {
            if (immediate) Object.DestroyImmediate(o);
            else Object.Destroy(o);
        }

        // ---------- Grade ----------

        public static Grid Voxelize(GameObject root, float minCell, int maxCells, IEnumerable<Bounds> clear = null)
        {
            var inv = root.transform.worldToLocalMatrix;
            var shapes = new List<(Mesh mesh, Matrix4x4 m)>();
            var bounds = new Bounds();
            bool any = false;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh || Spins(r.transform, root.transform)) continue;
                var m = inv * r.transform.localToWorldMatrix;
                var local = Transform(f.sharedMesh.bounds, m);
                if (!any) { bounds = local; any = true; } else bounds.Encapsulate(local);
                shapes.Add((f.sharedMesh, m));
            }
            var g = new Grid();
            if (!any) return g;
            float largest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            g.cell = Mathf.Max(minCell, largest / maxCells);
            // Uma camada vazia em volta (o enchimento comeca por ela). A grade fica alinhada a raiz (multiplos do cubo):
            // pisos em y = 0 (plataformas, deck) caem na borda de um cubo e a colisao fica rente a eles.
            var start = bounds.min - Vector3.one * g.cell;
            g.origin = new Vector3(Mathf.Floor(start.x / g.cell), Mathf.Floor(start.y / g.cell), Mathf.Floor(start.z / g.cell)) * g.cell;
            g.nx = Mathf.CeilToInt((bounds.max.x - g.origin.x) / g.cell) + 2;
            g.ny = Mathf.CeilToInt((bounds.max.y - g.origin.y) / g.cell) + 2;
            g.nz = Mathf.CeilToInt((bounds.max.z - g.origin.z) / g.cell) + 2;
            var hit = new bool[g.nx * g.ny * g.nz];

            foreach (var (mesh, m) in shapes)
            {
                var b = Transform(mesh.bounds, m);
                bool small = b.size.x <= g.cell * 2f && b.size.y <= g.cell * 2f && b.size.z <= g.cell * 2f;
                // No editor (fora do play) da para ler a malha mesmo sem Read/Write: as pecas do POLYGON vem assim, e
                // pela caixa inteira a colisao sobrava muito (relato do autor, 2026-11-27).
                bool readable = mesh.isReadable || (Application.isEditor && !Application.isPlaying);
                if (small || !readable) { MarkBox(g, hit, b.min, b.max); continue; }
                // Peca grande: pelos triangulos (cada triangulo marca os cubos que a caixa dele toca).
                var v = mesh.vertices;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var t = mesh.GetTriangles(s);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        Vector3 a = m.MultiplyPoint3x4(v[t[i]]), c = m.MultiplyPoint3x4(v[t[i + 1]]), d = m.MultiplyPoint3x4(v[t[i + 2]]);
                        MarkTriangle(g, hit, a, c, d);
                    }
                }
            }

            // Volumes sempre abertos (em espaco local da raiz).
            if (clear != null)
                foreach (var w in clear)
                {
                    var local = Transform(w, inv);
                    var a = Cell(g, local.min);
                    var b = Cell(g, local.max);
                    for (int z = a.z; z <= b.z; z++)
                        for (int y = a.y; y <= b.y; y++)
                            for (int x = a.x; x <= b.x; x++)
                                hit[g.Index(x, y, z)] = false;
                }

            // Enche o espaco de fora a partir das bordas; o que sobra e solido.
            var outside = new bool[hit.Length];
            var queue = new Queue<int>();
            void Push(int x, int y, int z)
            {
                if (x < 0 || y < 0 || z < 0 || x >= g.nx || y >= g.ny || z >= g.nz) return;
                int i = g.Index(x, y, z);
                if (outside[i] || hit[i]) return;
                outside[i] = true;
                queue.Enqueue(i);
            }
            for (int x = 0; x < g.nx; x++)
                for (int y = 0; y < g.ny; y++) { Push(x, y, 0); Push(x, y, g.nz - 1); }
            for (int x = 0; x < g.nx; x++)
                for (int z = 0; z < g.nz; z++) { Push(x, 0, z); Push(x, g.ny - 1, z); }
            for (int y = 0; y < g.ny; y++)
                for (int z = 0; z < g.nz; z++) { Push(0, y, z); Push(g.nx - 1, y, z); }
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                int x = i % g.nx, y = i / g.nx % g.ny, z = i / (g.nx * g.ny);
                Push(x + 1, y, z); Push(x - 1, y, z); Push(x, y + 1, z); Push(x, y - 1, z); Push(x, y, z + 1); Push(x, y, z - 1);
            }
            g.solid = new bool[hit.Length];
            for (int i = 0; i < hit.Length; i++) g.solid[i] = !outside[i];
            return g;
        }

        // Peca que gira (script Turn_Move do kit): o centro do portal e as partes moveis nao entram na casca.
        static bool Spins(Transform t, Transform root)
        {
            for (var p = t; p && p != root; p = p.parent)
                foreach (var mb in p.GetComponents<MonoBehaviour>())
                    if (mb && mb.GetType().Name == "Turn_Move") return true;
            return false;
        }

        static void MarkBox(Grid g, bool[] hit, Vector3 min, Vector3 max)
        {
            // Encostar na borda de um cubo nao conta como entrar nele: um piso exatamente em y = 0 marca o cubo de
            // baixo (a colisao fica rente ao piso), nao o de cima (que a ergueria um cubo inteiro).
            var e = Vector3.one * (g.cell * 1e-3f);
            var a = Cell(g, min + e);
            var b = Cell(g, max - e);
            a = Vector3Int.Min(a, b);
            for (int z = a.z; z <= b.z; z++)
                for (int y = a.y; y <= b.y; y++)
                    for (int x = a.x; x <= b.x; x++)
                        hit[g.Index(x, y, z)] = true;
        }

        // Triangulo maior que um cubo e dividido ate caber (a caixa de um triangulo inclinado e grande demais).
        static void MarkTriangle(Grid g, bool[] hit, Vector3 a, Vector3 b, Vector3 c, int depth = 0)
        {
            float longest = Mathf.Max((a - b).sqrMagnitude, Mathf.Max((b - c).sqrMagnitude, (c - a).sqrMagnitude));
            if (longest > g.cell * g.cell && depth < 10)
            {
                Vector3 ab = (a + b) * 0.5f, bc = (b + c) * 0.5f, ca = (c + a) * 0.5f;
                MarkTriangle(g, hit, a, ab, ca, depth + 1);
                MarkTriangle(g, hit, ab, b, bc, depth + 1);
                MarkTriangle(g, hit, ca, bc, c, depth + 1);
                MarkTriangle(g, hit, ab, bc, ca, depth + 1);
                return;
            }
            MarkBox(g, hit, Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)));
        }

        static Vector3Int Cell(Grid g, Vector3 p)
        {
            var q = (p - g.origin) / g.cell;
            return new Vector3Int(Mathf.Clamp(Mathf.FloorToInt(q.x), 0, g.nx - 1), Mathf.Clamp(Mathf.FloorToInt(q.y), 0, g.ny - 1),
                Mathf.Clamp(Mathf.FloorToInt(q.z), 0, g.nz - 1));
        }

        static Bounds Transform(Bounds b, Matrix4x4 m)
        {
            var c = m.MultiplyPoint3x4(b.center);
            var e = b.extents;
            var x = m.MultiplyVector(new Vector3(e.x, 0, 0));
            var y = m.MultiplyVector(new Vector3(0, e.y, 0));
            var z = m.MultiplyVector(new Vector3(0, 0, e.z));
            var ext = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return new Bounds(c, ext * 2f);
        }

        // ---------- Caixas (junta cubos solidos vizinhos: x, depois y, depois z) ----------

        public static List<Bounds> Boxes(Grid g)
        {
            var list = new List<Bounds>();
            if (g.solid == null) return list;
            var used = new bool[g.solid.Length];
            bool Free(int x, int y, int z) { int i = g.Index(x, y, z); return g.solid[i] && !used[i]; }
            for (int z = 0; z < g.nz; z++)
                for (int y = 0; y < g.ny; y++)
                    for (int x = 0; x < g.nx; x++)
                    {
                        if (!Free(x, y, z)) continue;
                        int w = 1;
                        while (x + w < g.nx && Free(x + w, y, z)) w++;
                        int h = 1;
                        while (y + h < g.ny && Row(x, y + h, z, w)) h++;
                        int d = 1;
                        while (z + d < g.nz && Slab(x, y, z + d, w, h)) d++;
                        for (int dz = 0; dz < d; dz++)
                            for (int dy = 0; dy < h; dy++)
                                for (int dx = 0; dx < w; dx++)
                                    used[g.Index(x + dx, y + dy, z + dz)] = true;
                        var min = g.origin + new Vector3(x, y, z) * g.cell;
                        var size = new Vector3(w, h, d) * g.cell;
                        list.Add(new Bounds(min + size * 0.5f, size));
                    }
            return list;

            bool Row(int x0, int y0, int z0, int w)
            {
                for (int dx = 0; dx < w; dx++) if (!Free(x0 + dx, y0, z0)) return false;
                return true;
            }
            bool Slab(int x0, int y0, int z0, int w, int h)
            {
                for (int dy = 0; dy < h; dy++) if (!Row(x0, y0 + dy, z0, w)) return false;
                return true;
            }
        }
    }
}
