using System.Linq;
using UnityEngine;

namespace PulseFactor
{
    // Moldura de anuncio com o ciclo escolhido no inspetor (2026-11-28). Passa a lista do ciclo para todas as telas da
    // peca: tela em pe recebe os verticais, deitada os horizontais; cada face comeca num anuncio diferente.
    // Sem ciclo, as telas ficam com a lista que ja tinham.
    [DisallowMultipleComponent]
    public class AdBoard : MonoBehaviour
    {
        public AdCycle cycle;

        void Awake() => Apply();

#if UNITY_EDITOR
        void OnValidate()
        {
            if (Application.isPlaying) return;
            Apply();
            foreach (var s in GetComponentsInChildren<AdScreen>(true)) UnityEditor.EditorUtility.SetDirty(s);
        }
#endif

        public void Apply()
        {
            if (!cycle) return;
            int k = 0;
            foreach (var s in GetComponentsInChildren<AdScreen>(true))
            {
                if (s.frames) continue; // terminal animado: quadros proprios
                bool vertical = Vertical(s);
                var list = vertical ? cycle.tall : cycle.wide;
                var tints = vertical ? cycle.tallTints : cycle.wideTints;
                if (list == null || list.Length == 0) { list = vertical ? cycle.wide : cycle.tall; tints = vertical ? cycle.wideTints : cycle.tallTints; }
                if (list == null || list.Length == 0) continue;
                int start = k++ % list.Length;
                var order = Enumerable.Range(0, list.Length).Select(i => (i + start) % list.Length).ToArray();
                s.vertical = vertical;
                s.orientationKnown = true;
                s.ads = order.Select(i => list[i]).ToArray();
                s.tints = order.Select(i => tints != null && i < tints.Length ? tints[i] : Color.white).ToArray();
                s.glitchy = cycle.pirate;
                s.interval = cycle.interval;
            }
        }

        // Em pe ou deitada: o que o gerador marcou; nas pecas antigas, pelo formato do primeiro anuncio.
        static bool Vertical(AdScreen s)
        {
            if (s.orientationKnown) return s.vertical;
            var t = s.ads != null && s.ads.Length > 0 ? s.ads[0] : null;
            return t && t.height > t.width;
        }
    }
}
