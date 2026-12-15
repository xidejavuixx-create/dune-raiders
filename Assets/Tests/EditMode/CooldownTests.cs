using DuneRaiders.Combat;
using NUnit.Framework;

namespace DuneRaiders.Tests
{
    public class CooldownTests
    {
        [Test]
        public void ConsumesChargesAndRechargesOneAtATime()
        {
            var cd = new Cooldown(8f, 2);
            Assert.IsTrue(cd.TryConsume());
            Assert.IsTrue(cd.TryConsume());
            Assert.IsFalse(cd.TryConsume());
            cd.Tick(7.9f);
            Assert.AreEqual(0, cd.Charges);
            cd.Tick(0.2f);
            Assert.AreEqual(1, cd.Charges);
            cd.Tick(8f);
            Assert.AreEqual(2, cd.Charges);
            Assert.AreEqual(0f, cd.Progress);
        }

        [Test]
        public void RefundAdvancesByFractionOfCooldown()
        {
            var cd = new Cooldown(10f);
            cd.TryConsume();
            cd.Refund(0.10f);
            Assert.AreEqual(1f, cd.Progress, 1e-4);
            cd.Refund(0.95f);
            Assert.IsTrue(cd.IsReady);
        }
    }
}
