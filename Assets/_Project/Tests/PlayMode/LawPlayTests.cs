#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    // Fase 5, etapa 2: tiro de raspao nao conta; passando de 25% a nave revida e cai a multa.
    public class LawPlayTests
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
        public IEnumerator Assault_over_a_quarter_fines_and_turns_the_ship_hostile()
        {
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Cena Slice ainda nao gerada");
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var player = boot.Player;

            NpcLaw target = null;
            foreach (var law in Object.FindObjectsByType<NpcLaw>(FindObjectsSortMode.None))
                if (law.TryGetComponent<CombatBrain>(out var b) && b.CanEngage()) { target = law; break; } // em voo (docada nao luta)
            if (!target) Assert.Ignore("nenhuma nave armada de corporacao no setor inicial");
            var health = target.GetComponent<ShipHealth>();
            var brain = target.GetComponent<CombatBrain>();
            float pool = health.State.MaxShield + health.State.MaxHull;
            string corp = target.Corp;
            int repBefore = player.ReputationWith(corp);

            health.TakeDamage(pool * 0.2f, player.Health);
            yield return null;
            Assert.AreEqual(0, player.Fines.Owed(corp), "raspao: sem multa");
            Assert.IsFalse(target.HostileToPlayer);
            Assert.AreNotEqual(player.Health, brain.Target, "raspao: nao revida");

            health.TakeDamage(pool * 0.1f, player.Health);
            yield return null;
            Assert.AreEqual(LawRules.AssaultFine, player.Fines.Owed(corp));
            Assert.AreEqual(repBefore - LawRules.AssaultRepLoss, player.ReputationWith(corp));
            Assert.IsTrue(target.HostileToPlayer);
            Assert.AreEqual(player.Health, brain.Target, "revida contra o jogador");
        }
    }
}
#endif
