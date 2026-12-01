using UnityEngine;

namespace PulseFactor
{
    // Gira o objeto em volta do proprio eixo (Z: vortice dos portais; Y: anuncios giratorios do Worlds).
    public class Spin : MonoBehaviour
    {
        public float degreesPerSecond = 6f;
        public Vector3 axis = Vector3.forward;
        void Update() => transform.localRotation *= Quaternion.AngleAxis(degreesPerSecond * Time.deltaTime, axis);
    }
}
