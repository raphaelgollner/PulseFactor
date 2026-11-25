using NUnit.Framework;

namespace PulseFactor.Tests
{
    public class ShipTransportTests
    {
        [Test]
        public void Fee_starts_at_500_and_grows_with_distance_and_jumps()
        {
            Assert.AreEqual(500, ShipTransport.Fee(0, 0));
            Assert.AreEqual(1000, ShipTransport.Fee(1e9, 0));          // 1 milhao de km
            Assert.AreEqual(500 + 250 + 2000, ShipTransport.Fee(5e8, 2)); // 500.000 km e dois portais
        }

        [Test]
        public void Move_puts_the_stored_ship_at_the_new_station()
        {
            var fleet = new Fleet();
            fleet.Restore(new ShipRecord { id = "ship_1" }, new[] { new ShipRecord { id = "ship_2", stationId = "apollo" } });
            Assert.AreEqual(FleetError.None, fleet.Move("ship_2", "federal"));
            Assert.AreEqual("federal", fleet.Stored[0].stationId);
            Assert.AreEqual(FleetError.Unknown, fleet.Move("ship_9", "federal"));
        }
    }
}
