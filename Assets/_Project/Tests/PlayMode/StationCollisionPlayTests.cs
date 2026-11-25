#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    // Colisao so por fora (2026-11-25): as estacoes tem poucas caixas e o caminho do pouso fica livre.
    public class StationCollisionPlayTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Slice.unity";

        [UnityTearDown]
        public IEnumerator Unload()
        {
            var old = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("Empty_" + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            if (old.IsValid() && old != empty) yield return SceneManager.UnloadSceneAsync(old);
        }

        [UnityTest]
        public IEnumerator Stations_have_a_shell_and_a_clear_landing_path()
        {
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            Physics.SyncTransforms();
            var sectors = Object.FindAnyObjectByType<GameBootstrap>().Player.Sectors;
            foreach (var gate in sectors.Gates)
            {
                if (!gate) continue;
                var c = gate.transform.position;
                var f = gate.transform.forward;
                bool hit = Physics.Linecast(c - f * 400f, c + f * 400f, out var h, ~0, QueryTriggerInteraction.Ignore) && h.transform.IsChildOf(gate.transform);
                Assert.IsFalse(hit, gate.DisplayId + ": o meio do portal tem que ficar livre (" + (hit ? h.collider.name : "") + ")");
            }
            foreach (var station in sectors.Stations)
            {
                if (!station || station.Def.style != StationStyle.Prefab) continue;
                Assert.IsTrue(CollisionShell.HasShell(station.gameObject), station.DisplayId + ": casca de colisao");
                Assert.Less(station.GetComponentsInChildren<Collider>(true).Length, 800, station.DisplayId + ": poucas caixas");
                foreach (var dock in station.Docks)
                {
                    var from = dock.ApproachPoint.position;
                    var to = dock.LandingPoint.position + Vector3.up * 8f;
                    bool blocked = Physics.Linecast(from, to, out var hit, ~0, QueryTriggerInteraction.Ignore) && hit.transform.IsChildOf(station.transform);
                    Assert.IsFalse(blocked, $"{station.DisplayId} doca {dock.index + 1}: caminho do pouso bloqueado em {(blocked ? hit.collider.name : "")}");
                }
            }
        }
    }
}
#endif
