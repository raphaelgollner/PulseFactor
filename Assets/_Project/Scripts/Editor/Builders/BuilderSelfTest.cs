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
            int packPrefabs = ShipBuild.Prefabs().Count();
            // ---------- Nave ----------
            var root = BuilderCore.OpenScene(ShipBuild.ScenePath, ShipBuild.RootName);
            Check(root, "cena de montagem de nave aberta");
            var pal = ShipBuild.Palette();
            foreach (var c in ShipBuild.Categories.Skip(1)) Debug.Log($"[BuilderTest] nave/{c}: {pal.Count(i => i.category == c)} peças");
            Check(pal.Count(i => i.prefab && !i.id.StartsWith("ship:worlds:")) == packPrefabs, $"All da nave com todos os {packPrefabs} prefabs do pacote");
            Check(pal.All(i => !i.prefab || AssetDatabase.GetAssetPath(i.prefab).StartsWith("Assets/PolygonSciFiSpace/")), "so pecas do POLYGON");
            Check(pal.Count(i => i.category == "Cabines") >= 3 && pal.Count(i => i.category == "Asas") >= 8 && pal.Count(i => i.category == "Motores") >= 4, "categorias de nave");

            var pioneer = ShipBuild.Importable().FirstOrDefault(d => d.name == "Pioneer");
            Check(pioneer != null, "Pioneer importavel");
            ShipBuild.Import(pioneer, root);
            var parts = BuilderCore.Parts(root).GetComponentsInChildren<BuilderPart>();
            var copy = parts.FirstOrDefault(p => p.mirrorOf);
            Check(copy && parts.Any(p => p.item == "ship:pioneer_cabin"), "Pioneer importada com espelhos e a cabine");
            if (copy)
            {
                copy.mirrorOf.transform.localPosition += new Vector3(0.5f, 0.2f, 0f);
                BuilderCore.Sync(copy);
                var a = copy.mirrorOf.transform.localPosition; var b = copy.transform.localPosition;
                Check(Mathf.Abs(a.x + b.x) < 1e-4f && Mathf.Abs(a.y - b.y) < 1e-4f, "espelho acompanha a original");
                copy.mirrorOf.transform.localPosition -= new Vector3(0.5f, 0.2f, 0f);
                BuilderCore.Sync(copy);
            }
            // Peca nova da lista e espelho por escala.
            var tank = pal.First(i => i.id == "ship:poly:SM_Veh_Part_Misc_01");
            var t = BuilderCore.Spawn(tank, root, new Vector3(-2f, 1f, 2f));
            var tm = BuilderCore.Mirror(t.GetComponent<BuilderPart>(), root);
            Check(tm && tm.transform.localScale.x < 0f && Mathf.Abs(tm.transform.position.x - 2f) < 1e-3f, "espelho por escala");
            var r1 = ShipBuild.Save(root, "BuilderTest_Pioneer");
            Check(r1.error == null && r1.eye && r1.panels == 3 && r1.terminals == 3 && r1.hardpoints == 4 && r1.thrusters == 2 && r1.navLights == 2,
                "Pioneer salva pelo construtor: " + r1);
            shots.Add(AssetDatabase.LoadAssetAtPath<GameObject>(r1.path));

            // Nave do zero: casco, asas espelhadas, motores e cupula sem cabine POV (marcadores manuais).
            Clear(root);
            BuilderCore.Spawn(pal.First(i => i.id == "ship:poly:SM_Veh_Part_Body_01"), root, Vector3.zero);
            var wing = BuilderCore.Spawn(pal.First(i => i.id == "ship:poly:SM_Veh_Part_Wing_01"), root, new Vector3(-3f, 0f, 1f));
            BuilderCore.Mirror(wing.GetComponent<BuilderPart>(), root);
            var eng = BuilderCore.Spawn(pal.First(i => i.id == "ship:poly:SM_Veh_Part_Engine_01"), root, new Vector3(-1.5f, 0f, 4f));
            BuilderCore.Mirror(eng.GetComponent<BuilderPart>(), root);
            BuilderCore.Spawn(pal.First(i => i.id == "ship:poly:SM_Veh_Part_Cockpit_01"), root, new Vector3(0f, 0.6f, -4f));
            BuilderCore.Spawn(pal.First(i => i.id == "ship:hardpoint"), root, new Vector3(0f, -1f, -2f));
            ShipBuild.AddCabinMarkers(root);
            var r2 = ShipBuild.Save(root, "BuilderTest_Scratch");
            Check(r2.error == null && r2.eye && r2.panels == 3 && r2.thrusters == 2 && r2.hardpoints == 1 && r2.navLights == 2, "nave do zero salva: " + r2);
            shots.Add(AssetDatabase.LoadAssetAtPath<GameObject>(r2.path));
            int count = BuilderCore.Parts(root).childCount;
            var reopened = BuilderCore.OpenSource($"{ShipBuild.SourceFolder}/BuilderTest_Scratch.prefab", ShipBuild.RootName);
            Check(reopened && BuilderCore.Parts(reopened).childCount == count && reopened.transform.Find(ShipBuild.EyeMarker), "fonte reaberta igual");
            Clear(reopened);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            // ---------- Estacao ----------
            var sroot = BuilderCore.OpenScene(StationBuild.ScenePath, StationBuild.RootName);
            var spal = StationBuild.Palette();
            foreach (var c in StationBuild.Categories.Skip(1)) Debug.Log($"[BuilderTest] estacao/{c}: {spal.Count(i => i.category == c)} peças");
            Check(spal.Count(i => i.prefab && i.category != "Anúncios" && !i.id.StartsWith("station:worlds:")) == packPrefabs, "All da estação com todos os prefabs do pacote");
            StationBuild.ThemeIndex = 0;
            BuilderCore.Spawn(spal.First(i => i.id == "station:poly:SM_Env_Asteroid_Large_01"), sroot, new Vector3(0f, -30f, 0f));
            BuilderCore.Spawn(spal.First(i => i.id == "station:poly:SM_Bld_Roof_Exterior_02"), sroot, Vector3.zero);
            BuilderCore.Spawn(spal.First(i => i.id == "station:poly:SM_Bld_Wall_Exterior_01"), sroot, new Vector3(0f, 0f, 6f));
            var padP = spal.First(i => i.id == "station:gen:pad_p");
            var padM = spal.First(i => i.id == "station:gen:pad_mg");
            BuilderCore.Spawn(padP, sroot, new Vector3(-80f, 0f, 30f));
            BuilderCore.Spawn(padP, sroot, new Vector3(-80f, 0f, -30f));
            BuilderCore.Spawn(padM, sroot, new Vector3(0f, 0f, 100f));
            BuilderCore.Spawn(spal.First(i => i.id == "station:gen:beacon"), sroot, new Vector3(10f, 8f, 10f));
            BuilderCore.Spawn(spal.First(i => i.id == "station:gen:flood"), sroot, new Vector3(-20f, 0f, -20f));
            var r3 = StationBuild.Save(sroot, "builder_test");
            Check(r3.error == null && r3.padsP == 2 && r3.padsM == 1 && r3.colliders > 0 && r3.lights >= 20, "estação salva: " + r3);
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
            foreach (var p in new[] { r1.path, r2.path, r3.path, $"{ShipBuild.SourceFolder}/BuilderTest_Pioneer.prefab",
                         $"{ShipBuild.SourceFolder}/BuilderTest_Scratch.prefab", StationBuild.SourceFor("builder_test") })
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
