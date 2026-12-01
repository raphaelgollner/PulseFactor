using UnityEngine;

namespace PulseFactor
{
    // Porta de hangar de duas folhas (POLYGON SM_Bld_Hangar_01, 2026-11-27): abre deslizando para os lados quando
    // uma nave chega perto da boca do hangar e fecha quando todas saem. Checa a cada 0,4 s (OverlapSphere).
    public class HangarDoor : MonoBehaviour
    {
        public Transform left, right;     // folhas (filhas do hangar)
        public Vector3 axis = Vector3.right; // direcao de abrir da folha "left", no espaco do pai dela
        public float travel = 25f;        // quanto cada folha anda (no espaco do pai)
        public Transform mouth;           // centro da porta, olhando para fora
        public float radius = 450f;
        public float seconds = 3f;
        public bool forceOpen;

        Vector3 leftClosed, rightClosed;
        float open, target, nextCheck;
        static readonly Collider[] hits = new Collider[64];

        public float Openness => open;

        void Awake()
        {
            if (left) leftClosed = left.localPosition;
            if (right) rightClosed = right.localPosition;
        }

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.4f;
                target = forceOpen || ShipNear() ? 1f : 0f;
            }
            if (Mathf.Approximately(open, target)) return;
            open = Mathf.MoveTowards(open, target, Time.deltaTime / Mathf.Max(0.1f, seconds));
            Apply(Mathf.SmoothStep(0f, 1f, open));
        }

        bool ShipNear()
        {
            var at = mouth ? mouth.position : transform.position;
            int n = Physics.OverlapSphereNonAlloc(at, radius, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = hits[i].attachedRigidbody;
                if (rb && rb.GetComponent<ShipController>()) return true;
            }
            return false;
        }

        void Apply(float k)
        {
            if (left) left.localPosition = leftClosed + axis * (travel * k);
            if (right) right.localPosition = rightClosed - axis * (travel * k);
        }

        [ContextMenu("Abrir")]
        public void OpenNow() { if (!Application.isPlaying) Awake(); open = target = 1f; Apply(1f); }

        [ContextMenu("Fechar")]
        public void CloseNow() { open = target = 0f; Apply(0f); }
    }
}
