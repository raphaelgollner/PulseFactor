using System.Collections.Generic;
using NUnit.Framework;

namespace PulseFactor.Tests
{
    public class FuelTests
    {
        [Test]
        public void Tank_and_rate_by_size()
        {
            Assert.AreEqual(10000f, FuelSpec.Capacity(DockSize.P));
            Assert.AreEqual(5f, FuelSpec.PerKm(DockSize.P));
            Assert.AreEqual(18000f, FuelSpec.Capacity(DockSize.M));
            Assert.AreEqual(7f, FuelSpec.PerKm(DockSize.M));
            Assert.AreEqual(30000f, FuelSpec.Capacity(DockSize.G));
            Assert.AreEqual(10f, FuelSpec.PerKm(DockSize.G));
        }

        [Test]
        public void Consumes_per_km()
        {
            var t = FuelTank.For(DockSize.P);
            t.Travel(1000f);
            Assert.AreEqual(9995f, t.Amount, 0.001f);
        }

        [Test]
        public void Never_negative()
        {
            var t = FuelTank.For(DockSize.P, 3f);
            t.Travel(5000f);
            Assert.AreEqual(0f, t.Amount);
            Assert.IsTrue(t.Empty);
        }

        [Test]
        public void Crossings_fire_once()
        {
            var t = FuelTank.For(DockSize.P, 2600f);
            var seen = new List<int>();
            t.Crossed += seen.Add;
            t.Travel(40000f); // -200: 2400 (24%)
            t.Travel(40000f); // 2200
            t.Travel(300000f); // -1500: 700 (7%), cruza 10
            t.Travel(1000000f); // zera
            CollectionAssert.AreEqual(new[] { 25, 10, 0 }, seen);
        }

        [Test]
        public void Refuel_cost_rounds_up()
        {
            var t = FuelTank.For(DockSize.P, 10000f - 3333f);
            Assert.AreEqual(167, t.RefuelCost());
            t.Fill();
            Assert.AreEqual(0, t.RefuelCost());
        }

        [Test]
        public void Old_save_without_fuel_is_full()
        {
            var record = new ShipRecord();
            Assert.Less(record.fuel, 0f, "registro novo/antigo: -1 = cheio");
            Assert.AreEqual(10000f, FuelTank.For(DockSize.P, record.fuel).Amount);
            var old = UnityEngine.JsonUtility.FromJson<ShipRecord>("{\"id\":\"a\"}");
            Assert.Less(old.fuel, 0f, "JSON sem o campo carrega cheio");
        }
    }
}
