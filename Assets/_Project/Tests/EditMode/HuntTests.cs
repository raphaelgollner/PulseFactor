using NUnit.Framework;

namespace PulseFactor.Tests
{
    public class HuntTests
    {
        static Contract Hunt(int size = 3)
        {
            var issuer = new StationInfo { id = "federal_aster", corpId = "federation", sectorId = "aster" };
            var c = ContractGenerator.Hunt(issuer, "aster_belt", new System.Random(1), 0);
            c.quantity = size;
            c.reward = HuntRules.Reward(size);
            return c;
        }

        [Test]
        public void Hunt_offer_follows_the_rules()
        {
            var issuer = new StationInfo { id = "federal_aster", corpId = "federation", sectorId = "aster" };
            for (int seed = 0; seed < 20; seed++)
            {
                var c = ContractGenerator.Hunt(issuer, "aster_belt", new System.Random(seed), 0);
                Assert.AreEqual(ContractType.Hunt, c.type);
                Assert.That(c.quantity, Is.InRange(3, 5));
                Assert.AreEqual(1500 + 500 * c.quantity, c.reward);
                Assert.AreEqual(1800, c.duration);
                Assert.AreEqual(3, c.repGain);
                Assert.AreEqual(2, c.repLoss);
                Assert.AreEqual(0, c.fine);
                Assert.AreEqual("aster_belt", c.huntFieldId);
                Assert.AreEqual("aster", c.huntSectorId);
            }
        }

        [Test]
        public void Accepting_a_hunt_needs_no_cargo()
        {
            var log = new ContractLog();
            var c = Hunt();
            Assert.AreEqual(AcceptResult.Ok, log.Accept(c, new CargoHold(0), _ => null, 0));
        }

        [Test]
        public void Killing_the_group_pays_on_the_spot()
        {
            var log = new ContractLog();
            var c = Hunt(3);
            log.Accept(c, new CargoHold(0), _ => null, 0);
            var wallet = new Wallet(0);
            var rep = new Reputation();
            Assert.IsFalse(log.RecordHuntKill(c.id, wallet, rep));
            Assert.IsFalse(log.RecordHuntKill(c.id, wallet, rep));
            Assert.IsTrue(log.RecordHuntKill(c.id, wallet, rep));
            Assert.AreEqual(3000, wallet.Credits);
            Assert.AreEqual(3, rep.Get("federation"));
            Assert.AreEqual(0, log.Active.Count);
        }

        [Test]
        public void Expired_hunt_costs_reputation_but_no_fine()
        {
            var log = new ContractLog();
            var c = Hunt();
            log.Accept(c, new CargoHold(0), _ => null, 0);
            var wallet = new Wallet(1000);
            var rep = new Reputation();
            log.Tick(1801, new CargoHold(0), wallet, rep, _ => null);
            Assert.AreEqual(1000, wallet.Credits);
            Assert.AreEqual(-2, rep.Get("federation"));
        }

        [Test]
        public void Kill_permit_from_federation_reputation_5()
        {
            Assert.IsFalse(HuntRules.HasPermit(4));
            Assert.IsTrue(HuntRules.HasPermit(5));
            Assert.AreEqual(300, HuntRules.Bounty);
            Assert.AreEqual(0, HuntRules.RepFromKills(2));
            Assert.AreEqual(1, HuntRules.RepFromKills(3));
        }
    }
}
