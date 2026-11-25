#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    // Diagnostico da fila de docagem: roda o trafego acelerado e registra docas, filas e estado dos NPCs.
    [Explicit]
    public class DockQueueProbeTests
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator Probe_dock_queues()
        {
            GameBootstrap.SkipSave = true;
            GameBootstrap.SkipIntro = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Slice.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            var stateField = typeof(NpcPilot).GetField("state", BindingFlags.NonPublic | BindingFlags.Instance);
            var stationField = typeof(NpcPilot).GetField("station", BindingFlags.NonPublic | BindingFlags.Instance);
            Time.timeScale = 4f;
            float next = 0;
            int docked = 0;
            while (Time.time < 900f)
            {
                if (Time.time >= next)
                {
                    next += 30f;
                    var sb = new System.Text.StringBuilder($"[PROBE] t={Time.time:0}\n");
                    foreach (var s in boot.Player.Sectors.Stations)
                        if (s && s.Docks.Length <= 7) sb.Append($"  {s.DisplayId}: {s.Docking.Describe(Time.time)}\n");
                    foreach (var p in Object.FindObjectsByType<NpcPilot>(FindObjectsSortMode.None))
                    {
                        var st = stationField.GetValue(p) as Station;
                        if (!st) continue;
                        var state = stateField.GetValue(p).ToString();
                        if (state == "Docked") docked++;
                        sb.Append($"  npc {p.name} {state} -> {st.DisplayId} d={st.DistanceTo(p.transform.position):0}\n");
                    }
                    Debug.Log(sb.ToString());
                }
                yield return null;
            }
            Time.timeScale = 1f;
            Debug.Log($"[PROBE] docked samples: {docked}");
        }
    }
}
#endif
