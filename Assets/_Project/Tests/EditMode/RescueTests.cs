using NUnit.Framework;

namespace PulseFactor.Tests
{
    public class RescueTests
    {
        [Test]
        public void Fee_base_plus_distance()
        {
            Assert.AreEqual(300, Rescue.Fee(0));
            Assert.AreEqual(400, Rescue.Fee(2e9)); // 2 milhoes de km
        }

        [Test]
        public void Enough_credits_pays_all()
        {
            Assert.AreEqual((400L, 0L), Rescue.Split(1000, 400));
        }

        [Test]
        public void Partial_credits_become_debt()
        {
            Assert.AreEqual((120L, 280L), Rescue.Split(120, 400));
            Assert.AreEqual((0L, 400L), Rescue.Split(0, 400));
        }

        [Test]
        public void Picks_nearest_and_nearest_shipyard()
        {
            var list = new[] { (5000.0, false), (2000.0, false), (9000.0, true) };
            Assert.AreEqual(1, Rescue.Nearest(list, false));
            Assert.AreEqual(2, Rescue.Nearest(list, true));
        }

        [Test]
        public void No_shipyard_in_sector_falls_back()
        {
            var list = new[] { (5000.0, false), (2000.0, false) };
            Assert.AreEqual(-1, Rescue.Nearest(list, true));
        }

        [Test]
        public void Debt_paid_only_at_its_station()
        {
            var debts = new DebtBook();
            debts.Add("apollo", "aster", 280);
            var wallet = new Wallet(1000);
            Assert.IsFalse(debts.Pay("gollner", wallet));
            Assert.AreEqual(280, debts.Owed("apollo"));
            Assert.IsTrue(debts.Pay("apollo", wallet));
            Assert.AreEqual(0, debts.Owed("apollo"));
            Assert.AreEqual(720, wallet.Credits);
        }

        [Test]
        public void Debt_adds_up_and_survives_reload()
        {
            var debts = new DebtBook();
            debts.Add("apollo", "aster", 100);
            debts.Add("apollo", "aster", 50);
            var copy = new DebtBook();
            copy.Load(debts.All);
            Assert.AreEqual(150, copy.Owed("apollo"));
            Assert.IsFalse(copy.Pay("apollo", new Wallet(10)), "sem dinheiro nao paga");
            Assert.AreEqual(150, copy.Owed("apollo"));
        }
    }
}
