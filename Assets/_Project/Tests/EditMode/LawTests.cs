using NUnit.Framework;

namespace PulseFactor.Tests
{
    public class LawTests
    {
        [Test]
        public void Grazing_shots_are_ignored()
        {
            var t = new AggressionTracker();
            Assert.IsFalse(t.Hit(20, 0, 200));
            Assert.IsFalse(t.Hit(30, 1, 200), "50 de 200 = 25%: ainda nao passou");
            Assert.IsFalse(t.Hostile);
        }

        [Test]
        public void Crossing_25_percent_turns_hostile_once()
        {
            var t = new AggressionTracker();
            t.Hit(50, 0, 200);
            Assert.IsTrue(t.Hit(1, 1, 200));
            Assert.IsTrue(t.Hostile);
            Assert.IsFalse(t.Hit(100, 2, 200), "a multa cai uma vez por incidente");
        }

        [Test]
        public void Forgets_after_two_minutes_without_hits()
        {
            var t = new AggressionTracker();
            t.Hit(60, 0, 200);
            Assert.IsTrue(t.Hostile);
            Assert.IsFalse(t.Forget(119));
            Assert.IsTrue(t.Forget(121));
            Assert.IsFalse(t.Hostile);
            Assert.IsFalse(t.Hit(40, 125, 200), "contador recomecou");
        }

        [Test]
        public void Fines_add_up_per_corporation()
        {
            var f = new FineBook();
            f.Add("nova", LawRules.AssaultFine, "gollner");
            f.Add("nova", LawRules.KillFine, "apollo");
            f.Add("magna", LawRules.AssaultFine, "magna_hub");
            Assert.AreEqual(2500, f.Owed("nova"));
            Assert.AreEqual("apollo", f.Get("nova").payAtStationId);
            Assert.AreEqual(500, f.Owed("magna"));
        }

        [Test]
        public void Paying_needs_the_whole_amount()
        {
            var f = new FineBook();
            f.Add("nova", 500, "gollner");
            Assert.IsFalse(f.Pay("nova", new Wallet(100)));
            var w = new Wallet(600);
            Assert.IsTrue(f.Pay("nova", w));
            Assert.AreEqual(100, w.Credits);
            Assert.AreEqual(0, f.Owed("nova"));
        }

        [Test]
        public void Death_clears_fines()
        {
            var f = new FineBook();
            f.Add("nova", 500, "gollner");
            Assert.IsTrue(f.Clear());
            Assert.AreEqual(0, f.Owed("nova"));
        }

        [Test]
        public void Negative_reputation_limits_buying_and_contracts()
        {
            Assert.IsTrue(LawRules.AllowsBuying(0));
            Assert.IsFalse(LawRules.AllowsBuying(-1));
            Assert.IsTrue(LawRules.AllowsContract(-5, 2500));
            Assert.IsFalse(LawRules.AllowsContract(-5, 2501));
            Assert.IsTrue(LawRules.AllowsContract(0, 99999));
        }

        [Test]
        public void Fines_survive_reload()
        {
            var f = new FineBook();
            f.Add("nova", 500, "gollner");
            var g = new FineBook();
            g.Load(f.All);
            Assert.AreEqual(500, g.Owed("nova"));
            Assert.AreEqual("gollner", g.Get("nova").payAtStationId);
        }

        [Test]
        public void Trader_drops_a_fifth_of_capacity()
        {
            var items = LootTable.Cargo(new System.Random(1), 50);
            int total = 0;
            foreach (var i in items) total += i.count;
            Assert.AreEqual(10, total);
        }
    }
}
