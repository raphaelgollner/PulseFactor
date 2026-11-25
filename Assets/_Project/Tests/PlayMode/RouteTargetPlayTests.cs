#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    // Bug do playtest (2026-11-25): com a Gollner marcada, escolher outro destino no mapa nao trocava o alvo
    // da nave e a dobra ia para a Gollner. O destino do mapa passa a ser o alvo.
    public class RouteTargetPlayTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Slice.unity";

        // Descarrega a fatia (senao os testes seguintes rodam em cima da cena do jogo).
        [UnityTearDown]
        public IEnumerator Unload()
        {
            var old = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("Empty_" + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            if (old.IsValid() && old != empty) yield return SceneManager.UnloadSceneAsync(old);
        }

        [UnityTest]
        public IEnumerator Map_destination_becomes_the_ship_target()
        {
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var player = Object.FindAnyObjectByType<GameBootstrap>().Player;
            var stations = player.Sectors.Stations;
            var gollner = stations.Find(s => s.DisplayId == "gollner");
            var other = stations.Find(s => s.DisplayId != "gollner");
            player.Targets.Select(gollner);
            player.Route.SetDestination(player.Sectors.Current.id, other.DisplayId);
            yield return null;
            Assert.AreEqual(other.DisplayId, player.Targets.Current.DisplayId);
            Assert.AreEqual(other.DisplayId, player.Warp.Target.DisplayId, "a dobra vai para o destino do mapa");
        }
    }
}
#endif
