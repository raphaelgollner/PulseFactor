using NUnit.Framework;
using PulseFactor.EditorTools;
using UnityEngine;

namespace PulseFactor.Tests
{
    // Encaixe do modo construcao dos construtores (estilo No Man's Sky).
    public class BuildSnapTests
    {
        static readonly Bounds Floor = new(new Vector3(0f, 0.25f, 0f), new Vector3(10f, 0.5f, 10f));

        [Test]
        public void Floor_next_to_floor_lines_up_side_by_side()
        {
            // Mouse na face +X do piso, um pouco fora do centro: o piso igual encaixa ao lado, centro com centro.
            var c = BuildSnap.OnFace(Floor, 0, 1f, Floor.size, new Vector3(5f, 0.3f, 1.4f), 0f);
            Assert.That(c, Is.EqualTo(new Vector3(10f, 0.25f, 0f)));
        }

        [Test]
        public void Wall_sits_on_floor_top_flush_with_nearest_edge()
        {
            var wall = new Vector3(0.4f, 4f, 10f);
            var c = BuildSnap.OnFace(Floor, 1, 1f, wall, new Vector3(4.3f, 0.5f, 0.6f), 0f);
            Assert.That(c.y, Is.EqualTo(0.5f + 2f).Within(1e-4f), "base no topo do piso");
            Assert.That(c.x, Is.EqualTo(5f - 0.2f).Within(1e-4f), "rente a borda +X");
            Assert.That(c.z, Is.EqualTo(0f).Within(1e-4f), "mesmo comprimento: centralizada");
            Assert.That(BuildSnap.IsThin(wall));
            Assert.That(BuildSnap.NearestEdgeAxis(Floor, new Vector3(4.3f, 0.5f, 0.6f)), Is.EqualTo(0));
        }

        [Test]
        public void Small_piece_steps_along_the_grid_inside_the_neighbor()
        {
            float v = BuildSnap.Align(-5f, 5f, 2f, 0.1f, 2f);
            Assert.That(v, Is.EqualTo(0f).Within(1e-4f));
            v = BuildSnap.Align(-5f, 5f, 2f, -2.2f, 2f);
            Assert.That(v, Is.EqualTo(-2f).Within(1e-4f));
        }

        [Test]
        public void Empty_space_snaps_corner_to_grid_and_base_to_plane()
        {
            var c = BuildSnap.OnGrid(new Vector3(7.2f, 0f, -3.1f), new Vector3(10f, 0.5f, 10f), 5f, 0f, Vector3.zero);
            Assert.That(c, Is.EqualTo(new Vector3(5f, 0.25f, -5f)));
        }

        [Test]
        public void Ray_enters_box_through_the_face_it_hits()
        {
            Assert.That(BuildSnap.RayBox(new Ray(new Vector3(0f, 20f, 0f), Vector3.down), Floor, out float d, out int axis, out float side));
            Assert.That(axis, Is.EqualTo(1));
            Assert.That(side, Is.EqualTo(1f));
            Assert.That(d, Is.EqualTo(19.5f).Within(1e-4f));
            Assert.That(BuildSnap.RayBox(new Ray(new Vector3(-30f, 0.2f, 1f), Vector3.right), Floor, out _, out axis, out side));
            Assert.That(axis, Is.EqualTo(0));
            Assert.That(side, Is.EqualTo(-1f));
            Assert.That(BuildSnap.RayBox(new Ray(new Vector3(-30f, 20f, 0f), Vector3.right), Floor, out _, out _, out _), Is.False);
        }

        [Test]
        public void Rotated_box_swaps_width_and_depth()
        {
            var b = BuildSnap.Rotated(new Bounds(Vector3.zero, new Vector3(0.4f, 4f, 10f)), Quaternion.Euler(0f, 90f, 0f));
            Assert.That(b.size.x, Is.EqualTo(10f).Within(1e-3f));
            Assert.That(b.size.z, Is.EqualTo(0.4f).Within(1e-3f));
        }

        // Corredor redondo como os do Sci-Fi Worlds: anel de 5 m (centro a 1,61 m) nas duas pontas, de z = -10 a 0.
        static System.Collections.Generic.List<Vector3> Corridor()
        {
            var v = new System.Collections.Generic.List<Vector3>();
            foreach (float z in new[] { -10f, -5f, 0f })
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI * 2f / 16f;
                    float r = z == -5f ? 1.8f : 2.5f; // no meio o tubo e mais fino que as bocas
                    v.Add(new Vector3(Mathf.Cos(a) * r, 1.61f + Mathf.Sin(a) * r, z));
                }
            return v;
        }

        [Test]
        public void Corridor_has_a_socket_at_each_mouth_only()
        {
            var s = BuildSnap.Sockets(Corridor());
            Assert.That(s.Count, Is.EqualTo(2), "so as duas bocas (as laterais sao curvas, sem faixa grande)");
            Assert.That(s.Exists(x => x.normal == Vector3.back && Mathf.Abs(x.center.z + 10f) < 1e-3f && Mathf.Abs(x.center.y - 1.61f) < 1e-3f));
            Assert.That(s.Exists(x => x.normal == Vector3.forward && Mathf.Abs(x.center.z) < 1e-3f));
        }

        [Test]
        public void Corridor_continues_from_the_mouth_of_another()
        {
            var s = BuildSnap.Sockets(Corridor());
            var mouth = s.Find(x => x.normal == Vector3.forward); // boca +Z do corredor posto na origem
            Assert.That(BuildSnap.Mate(s, Quaternion.identity, Vector3.forward, mouth, out var rot, out var mine));
            Assert.That(rot.eulerAngles.y, Is.EqualTo(0f).Within(0.01f), "ja de frente: nao gira");
            var pos = BuildSnap.MatePosition(mine, rot, mouth.center);
            Assert.That(Vector3.Distance(pos, new Vector3(0f, 0f, 10f)), Is.LessThan(1e-3f), "o novo vai de z = 0 a 10");

            // Girado 90 graus pelo autor: o encaixe gira o menor possivel para uma boca ficar de frente.
            Assert.That(BuildSnap.Mate(s, Quaternion.Euler(0f, 90f, 0f), Vector3.forward, mouth, out rot, out mine));
            Assert.That(Vector3.Dot(rot * mine.normal, Vector3.forward), Is.LessThan(-0.99f));
        }

        [Test]
        public void Very_different_openings_do_not_connect()
        {
            var big = new BuildSnap.Socket { size = new Vector2(10f, 0.93f) };   // ponta da ponte
            var rail = new BuildSnap.Socket { size = new Vector2(0.97f, 1.62f) }; // ponta do corrimao
            var hub = new BuildSnap.Socket { size = new Vector2(5f, 4.3f) };
            var corridor = new BuildSnap.Socket { size = new Vector2(5f, 4.76f) };
            Assert.That(BuildSnap.Compatible(big, rail), Is.False);
            Assert.That(BuildSnap.Compatible(hub, corridor), Is.True);
        }
    }
}
