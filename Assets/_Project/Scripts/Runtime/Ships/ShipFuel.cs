using System;
using UnityEngine;

namespace PulseFactor
{
    // Combustivel da nave do jogador: gasta pela distancia em voo livre (fora da dobra e da docagem automatica),
    // avisa no feed a 25%, 10% e 0%, e com o tanque vazio corta os propulsores (a nave freia e so gira).
    [RequireComponent(typeof(ShipController))]
    public class ShipFuel : MonoBehaviour
    {
        public FuelTank Tank { get; private set; }
        public Func<bool> Consuming = () => true;
        public PlayerShipInput Input;

        // Tanque zerou (o socorro se liga aqui).
        public event Action Emptied;

        ShipController ship;
        bool wasEmpty;

        void Awake() => ship = GetComponent<ShipController>();

        // amount < 0 = cheio (nave nova ou save antigo).
        public void Configure(DockSize size, float amount)
        {
            if (Tank != null) Tank.Crossed -= OnCrossed;
            Tank = FuelTank.For(size, amount);
            Tank.Crossed += OnCrossed;
            wasEmpty = Tank.Empty;
        }

        static void OnCrossed(int percent) =>
            CriticalAlerts.Flash(percent == 0 ? "msg.fuel_0" : percent == 10 ? "msg.fuel_10" : "msg.fuel_25", percent <= 10, 4f);

        void Update()
        {
            if (Tank == null || !ship) return;
            if (Consuming()) Tank.Travel(ship.Velocity.magnitude * Time.deltaTime);
            bool empty = Tank.Empty;
            if (Input) Input.NoFuel = empty;
            if (empty && !wasEmpty) Emptied?.Invoke();
            wasEmpty = empty;
        }
    }
}
