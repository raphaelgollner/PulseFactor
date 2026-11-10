using UnityEngine;

namespace PulseFactor
{
    // Giro lento e constante (camera do menu principal passeando pelo ceu). Nao depende do timeScale.
    public class SlowTurn : MonoBehaviour
    {
        public Vector3 degreesPerSecond = new(0.25f, 1.1f, 0f);

        void Update() => transform.Rotate(degreesPerSecond * Time.unscaledDeltaTime, Space.World);
    }
}
