using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Estacao montada a mao (StationDef.prefab). Plataformas pelos nomes do prefab:
    // Landing_Area_P / Landing_Area_M_G sao usadas direto. Landing_Bay_* sem area marcada usa o piso:
    // bay P = o P_Floor_05_B mais longe do centro (onde as areas marcadas estao); bay M_G = o maior piso.
    // Plataformas M_G servem M e G: como a doca tem um tamanho so, elas alternam M e G.
    public static class PrefabStationBuilder
    {
        const string AreaP = "Landing_Area_P", AreaMG = "Landing_Area_M_G", BayP = "Landing_Bay_P", BayMG = "Landing_Bay_M_G", Floor = "P_Floor_05_B";
        const float MinPadSize = 40f; // area em que o pouso automatico engata (pisos do kit sao estreitos)

        public static List<DockSize> PadSizes(GameObject prefab)
        {
            var sizes = new List<DockSize>();
            int big = 0;
            foreach (var (_, large) in FindPads(prefab.transform))
                sizes.Add(!large ? DockSize.P : big++ % 2 == 0 ? DockSize.M : DockSize.G);
            return sizes;
        }

        // Coluna livre acima de cada plataforma (piso ate 160 m acima), no espaco do mundo.
        public static List<Bounds> PadColumns(GameObject go)
        {
            var list = new List<Bounds>();
            foreach (var (pad, _) in FindPads(go.transform))
            {
                var b = PadBounds(pad);
                float size = Mathf.Max(Mathf.Max(b.size.x, b.size.z), MinPadSize);
                var top = b.max.y;
                list.Add(new Bounds(new Vector3(b.center.x, top + 80f + 1f, b.center.z), new Vector3(size, 160f, size)));
            }
            return list;
        }

        public static Station Build(StationDef def, GameConfig config, Reputation reputation, WorldPosition position, Material hull, Economy economy = null)
        {
            // Entra inativa para os scripts do kit nao rodarem antes de sair (alguns usam o input antigo).
            var holder = new GameObject("SpawnHolder");
            holder.SetActive(false);
            var go = UnityEngine.Object.Instantiate(def.prefab, holder.transform, false);
            ShipModelSetup.StripScripts(go);
            go.transform.SetParent(null, false);
            UnityEngine.Object.Destroy(holder);
            go.name = "Station_" + def.id;
            // Muitos colisores: um corpo cinematico evita recalcular tudo a cada mudanca da origem flutuante.
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var anchor = go.AddComponent<WorldAnchor>();
            var station = go.AddComponent<Station>();
            Optimize(go);

            var docks = new List<Dock>();
            int big = 0;
            foreach (var (pad, large) in FindPads(go.transform))
            {
                var size = !large ? DockSize.P : big++ % 2 == 0 ? DockSize.M : DockSize.G;
                var bounds = PadBounds(pad);
                var local = go.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
                float yaw = (Quaternion.Inverse(go.transform.rotation) * pad.rotation).eulerAngles.y;
                float padSize = Mathf.Max(Mathf.Max(bounds.size.x, bounds.size.z), MinPadSize);
                docks.Add(PadBuilder.BuildOnSurface(go.transform, docks.Count, size, local, yaw, padSize, hull));
            }
            station.Initialize(def, config, docks.ToArray(), reputation, economy);
            anchor.SetWorld(position);
            return station;
        }

        // Medido em 2026-11-22: o Anel Ptolemy custava ~380 ms por quadro. As pecas que giram (Turn_Move do kit)
        // levavam milhares de colisores, e mexer colisores dentro do corpo da estacao refaz a fisica dela inteira
        // a cada quadro. Pecas que giram ficam sem colisor; audio do kit sai; luzes do kit sem sombra; e a
        // estacao some (LOD) quando vira um ponto na tela.
        public static void Optimize(GameObject go)
        {
            foreach (var script in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!script || script.GetType().Name != "Turn_Move") continue;
                foreach (var c in script.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.Destroy(c);
            }
            foreach (var audio in go.GetComponentsInChildren<AudioSource>(true)) UnityEngine.Object.Destroy(audio);
            // Colisao so por fora (2026-11-25): os prefabs ja vem com a casca gravada; sem ela, gera aqui.
            if (!CollisionShell.HasShell(go)) CollisionShell.Build(go, clear: PadColumns(go));
            foreach (var light in go.GetComponentsInChildren<Light>(true))
            {
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.Auto;
            }
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.002f, renderers) });
            lod.RecalculateBounds();
        }

        static Bounds PadBounds(Transform pad)
        {
            // A area marcada fica dentro do piso: o tamanho vem do piso inteiro.
            var source = pad.parent && pad.parent.name == Floor ? pad.parent : pad;
            var renderers = source.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return new Bounds(pad.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        static IEnumerable<(Transform pad, bool large)> FindPads(Transform root)
        {
            var bays = new List<Transform>();
            var areas = new List<(Transform, bool)>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == AreaP) areas.Add((t, false));
                else if (t.name == AreaMG) areas.Add((t, true));
                else if (t.name == BayP || t.name == BayMG) bays.Add(t);
            }
            foreach (var a in areas) yield return a;
            foreach (var bay in bays)
            {
                bool marked = false;
                foreach (var t in bay.GetComponentsInChildren<Transform>(true))
                    if (t.name == AreaP || t.name == AreaMG) { marked = true; break; }
                if (marked) continue;

                bool large = bay.name == BayMG;
                Transform best = null;
                float score = float.MinValue;
                foreach (var t in bay.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != Floor) continue;
                    float s = large ? t.lossyScale.x : Vector3.Distance(Flat(t.position), Flat(root.position));
                    if (s > score) { score = s; best = t; }
                }
                if (best) yield return (best, large);
            }
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
    }
}
