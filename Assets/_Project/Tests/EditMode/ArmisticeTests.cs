using NUnit.Framework;
using Unity.Mathematics;

namespace PulseFactor.Tests
{
    public class ArmisticeTests
    {
        [Test]
        public void Inside_station_lock_is_armistice()
        {
            var anchors = new[] { new double3(0, 0, 0) };
            Assert.IsTrue(Armistice.Contains(new double3(0, 0, 1999), anchors));
            Assert.IsFalse(Armistice.Contains(new double3(0, 0, 2001), anchors));
        }

        [Test]
        public void Persistent_alert_shows_and_clears()
        {
            CriticalAlerts.Clear();
            CriticalAlerts.Set("armistice", true, "alert.armistice", false);
            Assert.AreEqual("alert.armistice", CriticalAlerts.Current.Value.key);
            CriticalAlerts.Set("armistice", false, "alert.armistice", false);
            Assert.IsFalse(CriticalAlerts.Current.HasValue);
        }
    }
}
