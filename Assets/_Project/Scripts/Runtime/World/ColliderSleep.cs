using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Desliga os colisores de uma estrutura grande (estacao, campo de asteroides) enquanto o jogador esta longe.
    // Medido em 2026-11-22: em dobra a origem flutuante muda a cada quadro e cada colisor ligado precisa ser
    // reposicionado na fisica; com o Anel Ptolemy e os campos isso derrubava o jogo para 3 FPS.
    public class ColliderSleep : MonoBehaviour
    {
        public float WakeDistance = 25000f; // m do centro da estrutura
        public System.Func<Vector3> CenterOf;  // centro na cena (padrao: o proprio transform)

        readonly List<Collider> colliders = new();
        bool awake = true;
        float timer;

        void Start()
        {
            foreach (var c in GetComponentsInChildren<Collider>(true))
                if (c.enabled) colliders.Add(c);
            Check(true);
        }

        void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.25f;
            Check(false);
        }

        // Colisores criados depois (ex.: docas novas) entram na lista.
        public void Refresh()
        {
            colliders.Clear();
            foreach (var c in GetComponentsInChildren<Collider>(true)) colliders.Add(c);
            Check(true);
        }

        void Check(bool force)
        {
            var focus = FloatingOrigin.Instance ? FloatingOrigin.Instance.Focus : null;
            var center = CenterOf != null ? CenterOf() : transform.position;
            bool near = !focus || Vector3.Distance(focus.position, center) < WakeDistance;
            if (!force && near == awake) return;
            awake = near;
            foreach (var c in colliders) if (c) c.enabled = near;
        }
    }
}
