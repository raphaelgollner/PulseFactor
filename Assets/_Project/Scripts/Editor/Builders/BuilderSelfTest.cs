using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Teste em batch dos construtores (a janela em si precisa de mouse): monta, espelha, salva, reabre e fotografa.
    // -executeMethod PulseFactor.EditorTools.BuilderSelfTest.Run  ->  "[BuilderTest] PASS/FAIL ..." no log e
    // Logs/Snapshots/builder_test.png. Os arquivos de teste saem no fim; as cenas de montagem ficam vazias.
    public static class BuilderSelfTest
    {
        static int fails;

        static void Check(bool ok, string what)
        {
            if (!ok) fails++;
            Debug.Log($"[BuilderTest] {(ok ? "PASS" : "FAIL")} {what}");
        }

        public static void Run()
        {
            fails = 0;
            var shots = new List<GameObject>();
            // ---------- Nave ----------
            var root = BuilderCore.OpenScene(ShipBuild.ScenePath, ShipBuild.RootName);
            Check(root, "cena de montagem de nave aberta");
            var pal = ShipBuild.Palette();
            foreach (var c in ShipBuild.Categories) Debug.Log($"[BuilderTest] nave/{c}: {pal.Count(i => i.category == c)} peças");
            Check(pal.Count(i => i.category == "Cockpits") >= 3 && pal.Count(i => i.category == "Asas") >= 8, "lista de peças de nave");

            ShipBuild.Import(ModularShipFactory.All.First(d => d.name == "Viper"), root);
            var parts = BuilderCore.Parts(root).GetComponentsInChildren<BuilderPart>();
            var copy = parts.FirstOrDefault(p => p.mirrorOf);
            Check(copy, "Viper importada com espelhos");
            if (copy)
            {
                copy.mirrorOf.transform.localPosition += new Vector3(0.5f, 0.2f, 0f);
                BuilderCore.Sync(copy);
                var a = copy.mirrorOf.transform.localPosition; var b = copy.transform.localPosition;
                Check(Mathf.Abs(a.x + b.x) < 1e-4f && Mathf.Abs(a.y - b.y) < 1e-4f, "espelho acompanha a original");
                copy.mirrorOf.transform.localPosition -= new Vector3(0.5f, 0.2f, 0f);
                BuilderCore.Sync(copy);
            }
            // Peca nova da lista e espelho por escala (sem par no kit).
            var tank = pal.First(i => i.id == "ship:kit:P_Ship_Fuel_Tank_01");
            var t = BuilderCore.Spawn(tank, root, new Vector3(-2f, 0f, 2f));
            var tm = BuilderCore.Mirror(t.GetComponent<BuilderPart>(), root);
            Check(tm && tm.transform.localScale.x < 0f && Mathf.Abs(tm.transform.position.x - 2f) < 1e-3f, "espelho por escala");
            var r1 = ShipBuild.Save(root, "BuilderTest_Viper");
            Check(r1.error == null && r1.eye && r1.panels == 3 && r1.hardpoints == 2 && r1.thrusters == 2, "Viper salva: " + r1);
            shots.Add(AssetDatabase.LoadAssetAtPath<GameObject>(r1.path));

            ShipBuild.Import(ModularShipFactory.All.First(d => d.name == "Mule"), root);
            Check(root.transform.Find(ShipBuild.EyeMarker) && root.transform.Find(ShipBuild.PanelMarker), "Mule importada com marcadores da cabine");
            var r2 = ShipBuild.Save(root, "BuilderTest_Mule");
            Check(r2.error == null && r2.eye && r2.panels == 3 && r2.thrusters == 2, "Mule salva (cabine do kit): " + r2);
            shots.Add(AssetDatabase.LoadAssetAtPath<GameObject>(r2.path));
            int count = BuilderCore.Parts(root).childCount;
            var reopened = BuilderCore.OpenSource($"{ShipBuild.SourceFolder}/BuilderTest_Mule.prefab", ShipBuild.RootName);
            Check(reopened && BuilderCore.Parts(reopened).childCount == count && reopened.transform.Find(ShipBuild.EyeMarker), "fonte reaberta igual");
            Clear(reopened);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            // ---------- Estacao ----------
            var sroot = BuilderCore.OpenScene(StationBuild.ScenePath, StationBuild.RootName);
            var spal = StationBuild.Palette();
            foreach (var c in StationBuild.Categories) Debug.Log($"[BuilderTest] estacao/{c}: {spal.Count(i => i.category == c)} peças");
            StationBuild.ThemeIndex = 2; // Nova
            var core = spal.First(i => i.id == "station:kit:P_Base_Biobase_A");
            BuilderCore.Spawn(core, sroot, Vector3.zero);
            var padP = spal.First(i => i.id == "station:gen:pad_p");
            var padM = spal.First(i => i.id == "station:gen:pad_mg");
            BuilderCore.Spawn(padP, sroot, new Vector3(-110f, 0f, 30f));
            BuilderCore.Spawn(padP, sroot, new Vector3(-110f, 0f, -30f));
            BuilderCore.Spawn(padM, sroot, new Vector3(0f, 0f, 140f));
            BuilderCore.Spawn(spal.First(i => i.id == "station:gen:beacon"), sroot, new Vector3(-80f, 8f, 60f));
            BuilderCore.Spawn(spal.First(i => i.id == "station:gen:cargo"), sroot, new Vector3(60f, 0f, -60f));
            var r3 = StationBuild.Save(sroot, "builder_test");
            Check(r3.error == null && r3.padsP == 2 && r3.padsM == 1 && r3.colliders > 0, "estação salva: " + r3);
            shots.Add(AssetDatabase.LoadAssetAtPath<GameObject>(r3.path));
            Clear(sroot);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            // ---------- Fotos e limpeza ----------
            var (cam, rt, light) = KitStationFactory.Studio(800, 500);
            var tex = new List<Texture2D>();
            foreach (var prefab in shots.Where(s => s))
            {
                var go = Object.Instantiate(prefab);
                var b = KitStationFactory.BoundsOf(go.transform);
                tex.Add(KitStationFactory.Render(cam, rt, b, 35f, 24f, 1.3f));
                tex.Add(KitStationFactory.Render(cam, rt, b, 150f, 18f, 1.3f));
                Object.DestroyImmediate(go);
            }
            KitStationFactory.SaveSheet(tex, 2, "builder_test.png");
            KitStationFactory.CloseStudio(cam, rt, light);
            foreach (var p in new[] { r1.path, r2.path, r3.path, $"{ShipBuild.SourceFolder}/BuilderTest_Viper.prefab",
                         $"{ShipBuild.SourceFolder}/BuilderTest_Mule.prefab", $"{StationBuild.SourceFolder}/Station_builder_test.prefab" })
                if (p != null) AssetDatabase.DeleteAsset(p);
            foreach (var m in AssetDatabase.FindAssets("built_builder_test", new[] { "Assets/_Project/Prefabs/Stations/Corp/Meshes" }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(m));
            Debug.Log($"[BuilderTest] {(fails == 0 ? "TUDO OK" : fails + " FALHA(S)")}");
        }

        static void Clear(GameObject root)
        {
            if (!root) return;
            var parts = BuilderCore.Parts(root);
            for (int i = parts.childCount - 1; i >= 0; i--) Object.DestroyImmediate(parts.GetChild(i).gameObject);
            foreach (var n in new[] { ShipBuild.EyeMarker, ShipBuild.PanelMarker })
            {
                var m = root.transform.Find(n);
                if (m) Object.DestroyImmediate(m.gameObject);
            }
        }
    }
}
