using System;
using UnityEngine;

namespace PulseFactor
{
    // Combustivel por tamanho de nave (fase 5): naves maiores levam mais e gastam um pouco mais por km.
    public static class FuelSpec
    {
        public const float PricePerUnit = 0.05f;

        public static float Capacity(DockSize size) => size switch { DockSize.M => 18000f, DockSize.G => 30000f, _ => 10000f };
        public static float PerKm(DockSize size) => size switch { DockSize.M => 7f, DockSize.G => 10f, _ => 5f };
    }

    // Tanque (regra pura): gasta pela distancia percorrida em voo normal; avisa ao cruzar 25%, 10% e 0%.
    public class FuelTank
    {
        static readonly int[] Marks = { 25, 10, 0 };

        public float Capacity { get; private set; }
        public float PerKm { get; private set; }
        public float Amount { get; private set; }
        public float Fraction => Capacity > 0f ? Amount / Capacity : 0f;
        public bool Empty => Amount <= 0f;

        // Percentual cruzado para baixo (25, 10 ou 0).
        public event Action<int> Crossed;

        public FuelTank(float capacity, float perKm, float amount)
        {
            Capacity = Mathf.Max(0f, capacity);
            PerKm = Mathf.Max(0f, perKm);
            Amount = Mathf.Clamp(amount, 0f, Capacity);
        }

        public static FuelTank For(DockSize size, float amount = -1f)
        {
            float cap = FuelSpec.Capacity(size);
            return new FuelTank(cap, FuelSpec.PerKm(size), amount < 0f ? cap : amount);
        }

        public void Travel(float meters)
        {
            if (meters <= 0f || Amount <= 0f) return;
            float before = Fraction * 100f;
            Amount = Mathf.Max(0f, Amount - meters / 1000f * PerKm);
            float after = Fraction * 100f;
            foreach (var m in Marks)
                if (before > m && after <= m) Crossed?.Invoke(m);
        }

        public void SetAmount(float amount) => Amount = Mathf.Clamp(amount, 0f, Capacity);

        public void SetFraction(float fraction) => SetAmount(Capacity * Mathf.Clamp01(fraction));

        public int RefuelCost() => Mathf.CeilToInt((Capacity - Amount) * FuelSpec.PricePerUnit);

        public void Fill() => Amount = Capacity;
    }
}
