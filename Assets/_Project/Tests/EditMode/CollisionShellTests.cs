using NUnit.Framework;
using UnityEngine;

namespace PulseFactor.Tests
{
    public class CollisionShellTests
    {
        GameObject root;

        [TearDown]
        public void Clean()
        {
            if (root) Object.DestroyImmediate(root);
        }

        static GameObject Cube(Transform parent, Vector3 pos, Vector3 scale)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            c.transform.localScale = scale;
            return c;
        }

        [Test]
        public void Hollow_box_becomes_solid_and_inner_colliders_go_away()
        {
            root = new GameObject("Station");
            // Caixa oca de 40 m (paredes de 2 m) com um objeto dentro (inacessivel).
            Cube(root.transform, new Vector3(0, 0, -20), new Vector3(40, 40, 2));
            Cube(root.transform, new Vector3(0, 0, 20), new Vector3(40, 40, 2));
            Cube(root.transform, new Vector3(-20, 0, 0), new Vector3(2, 40, 40));
            Cube(root.transform, new Vector3(20, 0, 0), new Vector3(2, 40, 40));
            Cube(root.transform, new Vector3(0, -20, 0), new Vector3(40, 2, 40));
            Cube(root.transform, new Vector3(0, 20, 0), new Vector3(40, 2, 40));
            var inner = Cube(root.transform, Vector3.zero, new Vector3(4, 4, 4));
            int boxes = CollisionShell.Build(root, 4f, 140, immediate: true);
            // Grade alinhada a raiz (ALPHA 2): paredes fora do alinhamento rendem uma caixa a mais.
            Assert.Less(boxes, 8, "o volume cheio vira poucas caixas");
            Assert.IsNull(inner.GetComponent<Collider>(), "colisor interno removido");
            Physics.SyncTransforms();
            Assert.Greater(Physics.OverlapBox(Vector3.zero, Vector3.one).Length, 0, "o miolo fica solido (a nave nao entra)");
        }

        [Test]
        public void Ring_keeps_its_hole()
        {
            root = new GameObject("Ring");
            // Quadrado vazado de 100 m com vao de 60 m no meio.
            Cube(root.transform, new Vector3(0, 0, 40), new Vector3(100, 10, 20));
            Cube(root.transform, new Vector3(0, 0, -40), new Vector3(100, 10, 20));
            Cube(root.transform, new Vector3(40, 0, 0), new Vector3(20, 10, 60));
            Cube(root.transform, new Vector3(-40, 0, 0), new Vector3(20, 10, 60));
            var g = CollisionShell.Voxelize(root, 4f, 140);
            var center = new Vector3Int(Mathf.FloorToInt((0 - g.origin.x) / g.cell), Mathf.FloorToInt((0 - g.origin.y) / g.cell), Mathf.FloorToInt((0 - g.origin.z) / g.cell));
            Assert.IsFalse(g.solid[g.Index(center.x, center.y, center.z)], "vao do anel continua aberto");
            var wall = new Vector3Int(Mathf.FloorToInt((0 - g.origin.x) / g.cell), center.y, Mathf.FloorToInt((40 - g.origin.z) / g.cell));
            Assert.IsTrue(g.solid[g.Index(wall.x, wall.y, wall.z)], "o aro e solido");
        }
    }
}
