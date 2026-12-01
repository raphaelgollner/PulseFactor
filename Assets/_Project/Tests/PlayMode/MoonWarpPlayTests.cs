#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    // Bug do playtest (2026-11-25): em quase 10 min de dobra a nave nunca alcancava a estacao da Luna (a lua andava
    // mais rapido que a dobra freando no fim). Agora a nave acompanha o alvo em dobra e chega.
    public class MoonWarpPlayTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Slice.unity";

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Time.timeScale = 1f;
            var old = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("Empty_" + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            if (old.IsValid() && old != empty) yield return SceneManager.UnloadSceneAsync(old);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Guided_warp_reaches_the_station_orbiting_the_moon()
        {
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            var apollo = player.Sectors.Stations.Find(s => s.DisplayId == "luna_nova_station"); // a estacao de Luna (2026-11-28)
            Assert.IsNotNull(apollo);
            player.Targets.Select(apollo);
            Time.timeScale = 4f;
            bool started = false;
            float t0 = Time.time;
            double best = double.MaxValue;
            while (Time.time - t0 < 400f)
            {
                var ship = player.Ship.transform;
                // Mira no Apollo como o jogador faria: gira o corpo fisico (so o transform a fisica desfaz no
                // proximo passo, com a nave interpolada) enquanto a dobra alinha; depois a dobra conduz a nave.
                if (!started || player.Warp.Drive.State == WarpState.Aligning)
                {
                    var look = Quaternion.LookRotation(apollo.transform.position - ship.position);
                    ship.rotation = look;
                    var body = player.Ship.GetComponent<Rigidbody>();
                    if (body) body.rotation = look;
                }
                if (!started && player.Warp.Drive.State == WarpState.Idle) { player.Warp.StartGuided(); started = true; }
                double d = WorldPosition.Distance(FloatingOrigin.Instance.ToWorld(ship.position), apollo.Position);
                if (d < best) best = d;
                if (started && player.Warp.Drive.State == WarpState.Idle && d < 6000) break;
                yield return null;
            }
            Assert.Less(best, 6000, $"chegou perto do Apollo (menor distancia {best:0} m)");
        }
    }
}
#endif
