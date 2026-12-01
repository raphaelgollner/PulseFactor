using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Fonte editavel do Ship Builder a partir de uma nave pronta (2026-12-01, pedido do autor: a Cargox Mule foi
    // montada por codigo e nao tinha fonte). Cada peca do casco vira a peca do pacote com o mesmo nome, na mesma
    // posicao; encaixes viram marcadores. O que o acabamento gera ao salvar (cabine padrao, telas, luzes, propulsores,
    // luzes de navegacao) fica de fora: sai de novo quando a nave for salva no builder.
    public static class ShipSourceFromBuilt
    {
        static readonly string[] Generated = { "Painel_", "Terminal_", "CabinLight", "EyePoint", "NavLight", "Thruster", "Hardpoint",
            "SM_Veh_POV_Cockpit_Frame", "Cockpit_Tech", "ScreenMount_" };

        public static void MakeMule() => Make("Magna_Cargox_Mule");

        public static string Make(string builtName)
        {
            string builtPath = $"{ShipBuild.OutFolder}/{builtName}.prefab";
            var built = PrefabUtility.LoadPrefabContents(builtPath);
            if (!built) { Debug.LogError("[ShipSource] nave nao encontrada: " + builtPath); return null; }
            ShipBuild.Palette();
            var space = ShipBuild.Prefabs().ToDictionary(Path.GetFileNameWithoutExtension, p => p);
            var worlds = StationBuild.WorldsPrefabs().GroupBy(Path.GetFileNameWithoutExtension).ToDictionary(g => g.Key, g => g.First());

            var root = new GameObject(ShipBuild.RootName);
            var parts = BuilderCore.Parts(root);
            var hull = built.transform.Find("Hull") ?? built.transform;
            int n = 0, markers = 0;
            var missing = new System.Collections.Generic.List<string>();
            foreach (Transform t in hull)
            {
                if (Generated.Any(g => t.name.StartsWith(g))) continue;
                string baseName = Regex.Replace(t.name, @"( \((\d+|espelho)\))+$", "");
                string id, path;
                if (space.TryGetValue(baseName, out path)) id = "ship:poly:" + baseName;
                else if (worlds.TryGetValue(baseName, out path)) id = "ship:worlds:" + baseName;
                else { missing.Add(t.name); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parts);
                go.name = t.name;
                go.transform.SetPositionAndRotation(t.position, t.rotation);
                go.transform.localScale = t.localScale; // casco e montagem sem escala
                var part = go.AddComponent<BuilderPart>();
                part.item = id;
                part.kind = baseName.StartsWith("SM_Veh_Part_Engine") ? "engine" : "";
                n++;
            }
            // Encaixes de arma da nave pronta (filhos da raiz) viram marcadores.
            var marker = BuilderCore.Registry.TryGetValue("ship:hardpoint", out var hp) ? hp : null;
            foreach (Transform t in built.transform)
            {
                if (!t.name.StartsWith("Hardpoint") || marker?.create == null) continue;
                var m = marker.create(parts);
                m.transform.SetPositionAndRotation(t.position, t.rotation);
                var part = m.AddComponent<BuilderPart>();
                part.item = "ship:hardpoint";
                part.kind = "weapon";
                markers++;
            }
            PrefabUtility.UnloadPrefabContents(built);
            string sourceName = builtName;
            string sourcePath = $"{ShipBuild.SourceFolder}/{sourceName}.prefab";
            BuilderCore.SaveSource(root, sourcePath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ShipSource] {sourcePath}: {n} pecas, {markers} encaixes" + (missing.Count > 0 ? " · sem peca do pacote: " + string.Join(", ", missing) : ""));
            return sourcePath;
        }
    }
}
