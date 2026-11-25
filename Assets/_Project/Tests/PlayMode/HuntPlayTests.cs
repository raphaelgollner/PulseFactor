#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    // Fase 5, etapa 4: contrato de caca poe o grupo no campo; destruido o grupo, paga na hora.
    public class HuntPlayTests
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
        public IEnumerator Hunt_group_spawns_and_pays_when_destroyed()
        {
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;
            // Setor com campo de piratas e estacao (Aster nao tem piratas no campo).
            var sector = boot.galaxy.sectors.Find(s => s.stations.Count > 0 && s.fields.Exists(f => f.pirates && f.def));
            if (!sector) Assert.Ignore("nenhum setor com piratas e estacao");
            player.Sectors.Load(sector, null);
            yield return null;
            var c = player.Contracts.DebugHunt(sector.stations[0].def.id);
            Assert.IsNotNull(c, "contrato de caca gerado");
            long before = player.Wallet.Credits;
            yield return new WaitForSeconds(1.5f);

            var tags = Object.FindObjectsByType<HuntTag>(FindObjectsSortMode.None);
            int mine = 0;
            foreach (var t in tags) if (t.ContractId == c.id) mine++;
            Assert.AreEqual(c.quantity, mine, "grupo do contrato no campo");

            foreach (var t in tags)
                if (t.ContractId == c.id) t.GetComponent<ShipHealth>().TakeDamage(1e6f, null); // outra nave matou: conta igual
            yield return null;
            Assert.AreEqual(0, player.Contracts.Log.Active.Count, "contrato concluido");
            Assert.AreEqual(before + c.reward, player.Wallet.Credits, "pago na hora");
        }
    }
}
#endif
