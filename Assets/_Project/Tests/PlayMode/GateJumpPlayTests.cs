#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    // Bug do playtest (2026-11-25): nenhum portal levava para o outro setor (a casca de colisao fechava o meio).
    public class GateJumpPlayTests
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
        public IEnumerator Flying_through_a_gate_jumps_to_the_next_sector()
        {
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            string start = player.Sectors.Current.id;
            var gate = player.Sectors.Gates[0];
            var ship = player.Ship;
            // 600 m na frente do portal, apontando para o meio, a 250 m/s.
            var anchor = ship.GetComponent<WorldAnchor>();
            var from = gate.Position + (Unity.Mathematics.double3)(Unity.Mathematics.float3)(gate.transform.forward * 600f);
            anchor.SetWorld(from);
            FloatingOrigin.Instance.Rebase(from);
            yield return null;
            ship.transform.rotation = Quaternion.LookRotation(-gate.transform.forward);
            for (int i = 0; i < 400 && player.Sectors.Current.id == start; i++)
            {
                ship.SetVelocity(-gate.transform.forward * 250f);
                yield return new WaitForFixedUpdate();
            }
            Assert.AreNotEqual(start, player.Sectors.Current.id, "atravessou o portal e trocou de setor");
        }
    }
}
#endif
