using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Efeito solto no espaco local (explosoes, destrocos): so desconta o pulo da origem, como os tiros. Um
    // WorldAnchor o prenderia no mundo, e perto de estacao (referencial em orbita) ele escapava a dezenas de km/s
    // (2026-12-01, pacote visual 6).
    public class FollowsRebase : MonoBehaviour
    {
        static readonly List<FollowsRebase> live = new();
        static FloatingOrigin hookedTo;

        void OnEnable()
        {
            live.Add(this);
            var origin = FloatingOrigin.Instance;
            if (!origin || hookedTo == origin) return;
            hookedTo = origin;
            origin.Rebased += offset =>
            {
                foreach (var f in live) if (f) f.transform.position -= offset;
            };
        }

        void OnDisable() => live.Remove(this);
    }
}
