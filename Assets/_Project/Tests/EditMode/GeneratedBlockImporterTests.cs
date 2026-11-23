using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PulseFactor.EditorTools;
using UnityEditor;
using UnityEngine;
using static PulseFactor.EditorTools.GeneratedBlockConventions;

namespace PulseFactor.Tests
{
    // Importa as fixtures do SpaceshipMaker (Fixtures~/Generated, geradas por `npm run fixtures`)
    // e confere o contrato: prefab, colisores, pintura, telas, lateralidade e BlockDef.
    public class GeneratedBlockImporterTests
    {
        const string Src = "Assets/_Project/Tests/EditMode/Fixtures~/Generated";
        const string Dst = SourceFolder + "/_Test";
        static readonly string[] Ids =
            { "forja_test_m_body", "forja_test_m_cockpit", "forja_test_m_tail", "forja_test_m_wing", "forja_test_c_body" };

        readonly Dictionary<string, GeneratedBlockImporter.Result> results = new();
        static readonly string[] OutFolders = { SourceFolder, PrefabFolder, "Assets/_Project/Prefabs/Blocks", DataFolder, MaterialFolder };
        readonly List<string> created = new();

        [OneTimeSetUp]
        public void ImportFixtures()
        {
            foreach (var f in OutFolders) if (!AssetDatabase.IsValidFolder(f)) created.Add(f);
            Directory.CreateDirectory(Dst);
            foreach (var id in Ids)
            {
                File.Copy($"{Src}/{id}.glb", $"{Dst}/{id}.glb", true);
                File.Copy($"{Src}/{id}.block.json", $"{Dst}/{id}.block.json", true);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var id in Ids) results[id] = GeneratedBlockImporter.Import($"{Dst}/{id}.glb");
        }

        [OneTimeTearDown]
        public void CleanUp()
        {
            AssetDatabase.DeleteAsset(Dst);
            foreach (var id in Ids)
            {
                AssetDatabase.DeleteAsset($"{PrefabFolder}/{id}.prefab");
                AssetDatabase.DeleteAsset($"{DataFolder}/{id}.asset");
                AssetDatabase.DeleteAsset($"{MaterialFolder}/{id}");
            }
            // pastas criadas só para o teste (as mais internas primeiro)
            foreach (var f in created.OrderByDescending(f => f.Length)) AssetDatabase.DeleteAsset(f);
        }

        static Transform Child(GameObject root, string name) => GeneratedBlockProcessor.Find(root.transform, name);

        [Test]
        public void Body_M_vira_prefab_com_BlockDef_colisores_e_pintura()
        {
            var r = results["forja_test_m_body"];
            Assert.IsNotNull(r.prefab);
            Assert.IsNotNull(r.blockDef);
            Assert.AreEqual(BlockType.Body, r.blockDef.type);
            Assert.AreEqual(DockSize.M, r.blockDef.size);
            Assert.AreEqual(ShipClass.Cargo, r.blockDef.originClass);
            Assert.IsNotNull(r.blockDef.classDef, "corpo sem ShipClassDef");
            Assert.AreEqual(1, r.blockDef.hardpoints);
            Assert.AreSame(r.prefab, r.blockDef.prefab);
            Assert.IsNotNull(r.blockDef.manufacturer, "fabricante cybertech não encontrado");

            var cols = r.prefab.GetComponentsInChildren<Collider>(true);
            Assert.GreaterOrEqual(cols.Length, 1);
            foreach (var mc in cols.OfType<MeshCollider>()) Assert.IsTrue(mc.convex, mc.name);
            foreach (var t in r.prefab.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("COL_")))
                Assert.IsNull(t.GetComponent<Renderer>(), $"{t.name} não deve renderizar");

            var regions = r.prefab.GetComponentsInChildren<PaintableRegion>(true);
            Assert.GreaterOrEqual(regions.Length, 3);
            foreach (var reg in regions)
            {
                var mat = reg.GetComponent<Renderer>().sharedMaterial;
                StringAssert.Contains(new[] { Primary, Secondary, Accent }[reg.channel], mat.name);
                Assert.IsTrue(mat.HasProperty("_BaseColor"), "material sem _BaseColor (o jogo pinta por ele)");
            }
        }

        [Test]
        public void Lateralidade_e_normais_para_fora_apos_glTFast()
        {
            var p = results["forja_test_m_body"].prefab;
            Assert.Less(Child(p, "Socket_WingL").localPosition.x, 0f, "WingL deve ficar à esquerda (x < 0)");
            Assert.Greater(Child(p, "Socket_WingR").localPosition.x, 0f);
            Assert.Greater(Child(p, "Socket_Front").localPosition.z, 0f, "nariz em +Z");
            foreach (var mf in p.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (!mesh || mf.name == Decals) continue;
                var c = mesh.bounds.center;
                var v = mesh.vertices; var n = mesh.normals;
                float sum = 0;
                for (int i = 0; i < v.Length; i++) sum += Vector3.Dot(n[i], v[i] - c);
                Assert.Greater(sum / v.Length, 0f, $"{mf.name}: normais para dentro");
                // winding coerente com as normais
                var tris = mesh.triangles;
                float agree = 0;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    var a = v[tris[i]]; var b = v[tris[i + 1]]; var d = v[tris[i + 2]];
                    agree += Vector3.Dot(Vector3.Cross(b - a, d - a), n[tris[i]]) > 0 ? 1 : -1;
                }
                Assert.Greater(agree, 0f, $"{mf.name}: faces invertidas");
            }
        }

        [Test]
        public void Cockpit_tem_exterior_na_layer_e_tres_telas()
        {
            var p = results["forja_test_m_cockpit"].prefab;
            var ext = Child(p, Exterior);
            Assert.IsNotNull(ext);
            Assert.AreEqual(LayerMask.NameToLayer(PrimitiveBlockFactory.ExteriorCockpitLayer), ext.gameObject.layer);
            var eye = Child(p, "EyePoint");
            Assert.IsNotNull(eye);
            var center = Child(p, "ScreenMount_Center");
            var left = Child(p, "ScreenMount_Left");
            var right = Child(p, "ScreenMount_Right");
            Assert.AreEqual(19f / 8f, center.localScale.x / center.localScale.y, 1e-3f);
            Assert.AreEqual(2f, left.localScale.x / left.localScale.y, 1e-3f);
            Assert.AreEqual(2f, right.localScale.x / right.localScale.y, 1e-3f);
            Assert.Less(p.transform.InverseTransformPoint(left.position).x, p.transform.InverseTransformPoint(right.position).x, "Left à esquerda do piloto");
            foreach (var m in new[] { center, left, right })
            {
                Assert.Greater(Vector3.Dot(m.forward, m.position - eye.position), 0f, $"{m.name}: +Z deve apontar para longe do olho");
                Assert.IsNotNull(m.Find("Display"), $"{m.name} sem Display");
            }
        }

        [Test]
        public void Capital_C_so_gera_prefab()
        {
            var r = results["forja_test_c_body"];
            Assert.IsNotNull(r.prefab);
            Assert.IsNull(r.blockDef);
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<BlockDef>($"{DataFolder}/forja_test_c_body.asset"));
        }

        [Test]
        public void Reimportar_mantem_preco_e_GUID()
        {
            var def = results["forja_test_m_body"].blockDef;
            def.price = 1234;
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssets();
            var prefabPath = $"{PrefabFolder}/forja_test_m_body.prefab";
            var guid = AssetDatabase.AssetPathToGUID(prefabPath);

            var again = GeneratedBlockImporter.Import($"{Dst}/forja_test_m_body.glb");
            Assert.AreEqual(1234, again.blockDef.price);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(prefabPath));
            results["forja_test_m_body"] = again;
        }

        [Test]
        public void ShipAssembler_monta_nave_com_os_blocos_gerados()
        {
            var bp = new ShipBlueprint
            {
                body = results["forja_test_m_body"].blockDef,
                cockpit = results["forja_test_m_cockpit"].blockDef,
                tail = results["forja_test_m_tail"].blockDef,
                wing = results["forja_test_m_wing"].blockDef,
            };
            Assert.IsTrue(BlockRules.IsValid(bp, out var err), err);
            var ship = ShipAssembler.Build(bp, null);
            try
            {
                var a = ship.GetComponent<AssembledShip>();
                Assert.AreEqual(3, a.ScreenMounts.Count);
                Assert.GreaterOrEqual(a.Thrusters.Count, 1);
                Assert.GreaterOrEqual(a.WeaponMounts.Count, 1);
                Assert.IsNotNull(a.EyePoint);
                Assert.Less(a.WingL.position.x, a.WingR.position.x);
            }
            finally { Object.DestroyImmediate(ship); }
        }
    }
}
