#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    // Ferramenta: mede o tempo de quadro em cada setor e, no mais pesado, desligando suspeitos um a um.
    // So roda pelo nome (Explicit). Resultado no log com o prefixo [perf].
    [Explicit]
    public class PerformanceProbeTests
    {
        const string SlicePath = "Assets/_Project/Scenes/Slice.unity";

        static IEnumerator Measure(string label, int frames = 12)
        {
            for (int i = 0; i < 3; i++) yield return null;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            float worst = 0f;
            for (int i = 0; i < frames; i++)
            {
                float t0 = (float)sw.Elapsed.TotalMilliseconds;
                yield return null;
                worst = Mathf.Max(worst, (float)sw.Elapsed.TotalMilliseconds - t0);
            }
            Debug.Log($"[perf] {label}: {sw.Elapsed.TotalMilliseconds / frames:0.0} ms/quadro (pior {worst:0.0})");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Frame_time_per_sector()
        {
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(SlicePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var sectors = boot.Player.Sectors;
            foreach (var s in boot.galaxy.sectors)
            {
                var g = s.gates[0];
                sectors.Jump(s, g.id);
                yield return Measure("setor " + s.id);
            }

            // Centaurus perto do Anel Ptolemy (a estacao mais pesada) e no meio de um campo do Cinturao.
            var centaurus = boot.galaxy.sectors.Find(x => x.id == "centaurus");
            sectors.Jump(centaurus, centaurus.gates[0].id);
            yield return null;
            var ring = sectors.Stations.First(x => x.DisplayId == "ptolemy_ring");
            Place(boot, ring.Position + new Unity.Mathematics.double3(0, 600, -3000), ring.transform.position);
            yield return Measure("centaurus perto do Anel Ptolemy");
            var belt = boot.galaxy.sectors.Find(x => x.id == "cinturao");
            sectors.Jump(belt, belt.gates[0].id);
            yield return null;
            var field = sectors.Fields[0];
            Place(boot, field.Center + new Unity.Mathematics.double3(0, 300, -2500), Vector3.zero, field);
            yield return Measure("dentro de um campo do Cinturao");
            Debug.Log($"[perf] rochas soltas em volta da camera: {Object.FindAnyObjectByType<AsteroidScatter>().RockCount}");

            // Em dobra: guiada de um portal de Centaurus ate a lua Nesso (rebase da origem a cada quadro).
            sectors.Jump(centaurus, centaurus.gates[0].id);
            yield return null;
            var nesso = Object.FindObjectsByType<CelestialBody>(FindObjectsSortMode.None).First(b => b.Id == "nesso");
            var warp = boot.Player.Warp;
            boot.Player.Ship.transform.rotation = Quaternion.LookRotation(nesso.Position.ToLocal(FloatingOrigin.Instance.Origin) - boot.Player.Ship.transform.position);
            boot.Player.Targets.Select(nesso);
            warp.StartGuided();
            float wait = 0f;
            var shipT = boot.Player.Ship.transform;
            while (warp.Drive.State != WarpState.Active && wait < 25f)
            {
                // "O jogador mira": mantem o nariz no alvo enquanto alinha.
                if (warp.Drive.State == WarpState.Aligning)
                    shipT.rotation = Quaternion.LookRotation(nesso.Position.ToLocal(FloatingOrigin.Instance.Origin) - shipT.position);
                wait += Time.deltaTime;
                yield return null;
            }
            Debug.Log($"[perf] dobra: estado {warp.Drive.State}, alinhado {warp.Aligned}, bloqueio {warp.MassLocked}, {wait:0.0} s");
            yield return Measure("centaurus em dobra guiada (" + warp.Drive.State + ")", 40);
            if (warp.GuidedBusy) warp.CancelGuided(false);
            Debug.Log($"[perf] objetos ativos: {Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length}, renderers: {Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}, alvos: {TargetRegistry.All.Count()}");
            foreach (var r in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f => f.sharedMesh).OrderByDescending(f => f.sharedMesh.vertexCount).Take(8))
                Debug.Log($"[perf] malha grande: {r.name} {r.sharedMesh.vertexCount} vertices");
        }

        static void Place(GameBootstrap boot, WorldPosition pos, Vector3 lookAt, AsteroidField field = null)
        {
            boot.Player.Ship.GetComponent<WorldAnchor>().SetWorld(pos);
            FloatingOrigin.Instance.Rebase(pos);
            var ship = boot.Player.Ship.transform;
            var target = field ? field.Center.ToLocal(FloatingOrigin.Instance.Origin) : lookAt;
            ship.rotation = Quaternion.LookRotation(target - ship.position);
        }

        static void Set(Component c, bool on)
        {
            if (c is Behaviour bh) bh.enabled = on;
            else if (c is Collider co) co.enabled = on;
            else if (c is Renderer r) r.enabled = on;
        }

        static IEnumerator Toggle<T>(string label, System.Action<GameObject> off = null, System.Action<GameObject> on = null) where T : Behaviour
        {
            var items = Object.FindObjectsByType<T>(FindObjectsSortMode.None);
            foreach (var b in items) { if (off != null) off(b.gameObject); else b.enabled = false; }
            yield return Measure($"{label} ({items.Length})");
            foreach (var b in items) { if (!b) continue; if (on != null) on(b.gameObject); else b.enabled = true; }
        }
    }
}
#endif
