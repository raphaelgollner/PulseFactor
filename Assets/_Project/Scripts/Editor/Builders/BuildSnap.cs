using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Conta do encaixe do modo construcao (estilo No Man's Sky, pedido do autor em 2026-11-27), sem nada de editor
    // para poder testar: a peca nova encosta na face da vizinha que o mouse aponta e, nos outros dois eixos, alinha
    // pelo centro, por uma das bordas ou por um passo da grade dentro da vizinha (o que estiver mais perto do mouse).
    //   Piso ao lado de piso do mesmo tamanho -> centro com centro: encaixa lado a lado.
    //   Parede em cima do piso -> base no topo do piso, rente a borda mais perto.
    public static class BuildSnap
    {
        // Raio contra caixa: distancia de entrada e a face por onde entra (eixo 0..2 e lado -1/+1).
        public static bool RayBox(Ray ray, Bounds b, out float distance, out int axis, out float side)
        {
            float tMin = float.NegativeInfinity, tMax = float.PositiveInfinity;
            axis = 1; side = 1f; distance = 0f;
            for (int i = 0; i < 3; i++)
            {
                float o = ray.origin[i], d = ray.direction[i];
                if (Mathf.Abs(d) < 1e-8f)
                {
                    if (o < b.min[i] || o > b.max[i]) return false;
                    continue;
                }
                float t1 = (b.min[i] - o) / d, t2 = (b.max[i] - o) / d;
                float s = d > 0f ? -1f : 1f; // entrando pela face de menor valor quando o raio anda para +
                if (t1 > t2) (t1, t2) = (t2, t1);
                if (t1 > tMin) { tMin = t1; axis = i; side = s; }
                tMax = Mathf.Min(tMax, t2);
                if (tMin > tMax) return false;
            }
            if (tMax < 0f) return false;
            if (tMin < 0f)
            {
                // Camera dentro da caixa: usa a face mais perto do ponto onde o raio sai.
                distance = tMax;
                var p = ray.GetPoint(tMax);
                float best = float.MaxValue;
                for (int i = 0; i < 3; i++)
                {
                    float dMin = Mathf.Abs(p[i] - b.min[i]), dMax = Mathf.Abs(p[i] - b.max[i]);
                    if (dMin < best) { best = dMin; axis = i; side = -1f; }
                    if (dMax < best) { best = dMax; axis = i; side = 1f; }
                }
                return true;
            }
            distance = tMin;
            return true;
        }

        // Centro da caixa da peca nova encostada na face (axis, side) da vizinha, alinhada perto do ponto "hit".
        public static Vector3 OnFace(Bounds neighbor, int axis, float side, Vector3 size, Vector3 hit, float grid)
        {
            var c = Vector3.zero;
            c[axis] = (side > 0f ? neighbor.max[axis] : neighbor.min[axis]) + side * size[axis] * 0.5f;
            for (int b = 0; b < 3; b++)
            {
                if (b == axis) continue;
                c[b] = Align(neighbor.min[b], neighbor.max[b], size[b], hit[b], grid);
            }
            return c;
        }

        // Melhor posicao num eixo: centro, borda de baixo, borda de cima ou passos da grade a partir da borda.
        public static float Align(float min, float max, float size, float target, float grid)
        {
            float half = size * 0.5f;
            var options = new List<float> { (min + max) * 0.5f, min + half, max - half };
            if (grid > 0.001f)
            {
                int n = 0;
                for (float v = min + half + grid; v < max - half - 0.001f && n < 400; v += grid, n++) options.Add(v);
            }
            float best = options[0];
            foreach (var v in options)
                if (Mathf.Abs(v - target) < Mathf.Abs(best - target) - 1e-4f) best = v;
            return best;
        }

        // Centro na grade, no espaco vazio: o canto da peca cai numa linha da grade e a base fica no plano.
        public static Vector3 OnGrid(Vector3 hit, Vector3 size, float grid, float planeY, Vector3 origin)
        {
            var c = new Vector3(hit.x, planeY + size.y * 0.5f, hit.z);
            if (grid <= 0.001f) return c;
            for (int b = 0; b < 3; b += 2)
            {
                float corner = hit[b] - size[b] * 0.5f - origin[b];
                c[b] = Mathf.Round(corner / grid) * grid + origin[b] + size[b] * 0.5f;
            }
            return c;
        }

        // Caixa (no mundo) de uma caixa local girada: os 8 cantos.
        public static Bounds Rotated(Bounds local, Quaternion rot)
        {
            var b = new Bounds(rot * local.center, Vector3.zero);
            var e = local.extents;
            for (int i = 0; i < 8; i++)
            {
                var corner = local.center + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                b.Encapsulate(rot * corner);
            }
            return b;
        }

        // ---------- Conexoes (modulos do Sci-Fi Worlds, 2026-11-28) ----------
        // Os corredores, hubs, pods e pontes do Worlds se ligam pelas aberturas: a boca de um corredor tem ~5 m e
        // fica rente a face da caixa da peca. A abertura e achada nos vertices: a faixa fina de vertices encostada
        // em cada face da caixa; se essa faixa e grande (nao so uma quina ou um cano), ela e uma conexao, com centro
        // no meio da faixa. Duas pecas se ligam encostando os centros das conexoes, de frente uma para a outra.

        public struct Socket
        {
            public Vector3 center, normal; // no espaco da peca
            public Vector2 size;           // largura e altura da abertura (eixos da face)
            public float Big => Mathf.Max(size.x, size.y);
            public float Small => Mathf.Min(size.x, size.y);
        }

        public static List<Socket> Sockets(IList<Vector3> verts, float minSide = 0.8f, float minShare = 0.35f)
        {
            var list = new List<Socket>();
            if (verts == null || verts.Count < 3) return list;
            var b = new Bounds(verts[0], Vector3.zero);
            foreach (var v in verts) b.Encapsulate(v);
            for (int ax = 0; ax < 3; ax++)
                foreach (float side in new[] { -1f, 1f })
                {
                    float face = side > 0f ? b.max[ax] : b.min[ax];
                    float eps = Mathf.Max(0.05f, b.size[ax] * 0.02f);
                    bool any = false;
                    var r = new Bounds();
                    foreach (var v in verts)
                    {
                        if (Mathf.Abs(v[ax] - face) > eps) continue;
                        if (!any) { r = new Bounds(v, Vector3.zero); any = true; }
                        else r.Encapsulate(v);
                    }
                    if (!any) continue;
                    int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3;
                    float w = r.size[a1], h = r.size[a2];
                    if (w < minSide || h < minSide || w < minShare * b.size[a1] || h < minShare * b.size[a2]) continue;
                    var c = r.center;
                    c[ax] = face;
                    var n = Vector3.zero;
                    n[ax] = side;
                    list.Add(new Socket { center = c, normal = n, size = new Vector2(w, h) });
                }
            return list;
        }

        // Bocas parecidas: os dois lados de uma nao passam de "ratio" vezes os da outra.
        public static bool Compatible(Socket a, Socket b, float ratio = 2.2f) =>
            Mathf.Max(a.Big, b.Big) <= ratio * Mathf.Max(0.01f, Mathf.Min(a.Big, b.Big)) &&
            Mathf.Max(a.Small, b.Small) <= ratio * Mathf.Max(0.01f, Mathf.Min(a.Small, b.Small));

        // Conexao da peca nova que encaixa na conexao alvo (normal no mundo): a que ja esta de frente com o giro
        // atual; senao gira 90/180 graus em Y (o menor giro). Devolve o giro final e a conexao escolhida.
        public static bool Mate(List<Socket> mine, Quaternion rot, Vector3 targetNormal, Socket target, out Quaternion finalRot, out Socket chosen)
        {
            finalRot = rot;
            chosen = default;
            float best = float.MaxValue;
            foreach (int k in new[] { 0, 1, -1, 2 })
            {
                var r = Quaternion.Euler(0f, 90f * k, 0f) * rot;
                foreach (var s in mine)
                {
                    if (Vector3.Dot(r * s.normal, targetNormal) > -0.95f || !Compatible(s, target)) continue;
                    float score = Mathf.Abs(k) * 10f + Mathf.Abs(s.Big - target.Big) + Mathf.Abs(s.Small - target.Small);
                    if (score < best) { best = score; finalRot = r; chosen = s; }
                }
            }
            return best < float.MaxValue;
        }

        // Posicao do pivo da peca nova para a conexao "mine" (girada por rot) cair em cima do ponto alvo.
        public static Vector3 MatePosition(Socket mine, Quaternion rot, Vector3 targetWorld) => targetWorld - rot * mine.center;

        // Peca fina (parede, grade): o lado fino tem menos de 35% do outro lado horizontal.
        public static bool IsThin(Vector3 size) => Mathf.Min(size.x, size.z) < 0.35f * Mathf.Max(size.x, size.z);

        // Em cima de uma vizinha, qual eixo horizontal a parede deve atravessar (0 = X, 2 = Z): o da borda mais perto.
        public static int NearestEdgeAxis(Bounds top, Vector3 hit)
        {
            float dx = Mathf.Min(Mathf.Abs(hit.x - top.min.x), Mathf.Abs(hit.x - top.max.x));
            float dz = Mathf.Min(Mathf.Abs(hit.z - top.min.z), Mathf.Abs(hit.z - top.max.z));
            return dx <= dz ? 0 : 2;
        }
    }
}
