using DuneRaiders.Combat;
using NUnit.Framework;

namespace DuneRaiders.Tests
{
    public class MeleeAndMovementTests
    {
        [Test]
        public void ParryInsideWindowSucceedsAndStartsCooldown()
        {
            var p = new ParryWindow(0.25f, 6f);
            Assert.IsTrue(p.Open());
            p.Tick(0.2f);
            Assert.IsTrue(p.TryParry());
            Assert.IsFalse(p.Open(), "parry is on cooldown");
            p.Tick(6f);
            Assert.IsTrue(p.Open());
        }

        [Test]
        public void ParryAfterWindowFailsWithoutCooldown()
        {
            var p = new ParryWindow(0.25f, 6f);
            p.Open();
            p.Tick(0.3f);
            Assert.IsFalse(p.TryParry());
            Assert.IsTrue(p.Open(), "a missed parry costs no cooldown");
        }

        [Test]
        public void DodgeRollInvulnerabilityLeadsTheRoll()
        {
            var r = new DodgeRoll(0.5f, 0.3f, 4f);
            Assert.IsTrue(r.TryStart());
            Assert.IsTrue(r.IsInvulnerable);
            r.Tick(0.35f);
            Assert.IsTrue(r.IsRolling);
            Assert.IsFalse(r.IsInvulnerable);
            r.Tick(0.2f);
            Assert.IsFalse(r.IsRolling);
            Assert.IsFalse(r.TryStart(), "on cooldown");
            r.Tick(4f);
            Assert.IsTrue(r.TryStart());
        }

        [Test]
        public void GlideOnlyAfterAirJumpAndLimitedDuration()
        {
            var a = new AirMovement(1, 1.2f);
            a.TickGlide(0.1f, true, true);
            Assert.IsFalse(a.IsGliding, "air jump not yet used");
            Assert.IsTrue(a.TryAirJump());
            Assert.IsFalse(a.TryAirJump());
            for (int i = 0; i < 13; i++) a.TickGlide(0.1f, true, true);
            Assert.IsFalse(a.IsGliding, "glide time exhausted");
            a.Land();
            Assert.AreEqual(1, a.AirJumpsLeft);
        }

        [Test]
        public void DamageStacksPrecisionFinalRoundAndMark()
        {
            var h = new HitContext
            {
                BaseDamage = 42f, IsPrecision = true, PrecisionMultiplier = 1.6f,
                IsFinalRound = true, FinalRoundWeakPointBonus = 0.25f,
                TargetMarked = true, MarkedDamageTakenBonus = 0.25f, FlatMultiplier = 1f
            };
            Assert.AreEqual(42f * 1.6f * 1.25f * 1.25f, DamageCalculator.Compute(h), 1e-3);
            h.IsPrecision = false;
            Assert.AreEqual(42f * 1.25f, DamageCalculator.Compute(h), 1e-3);
        }
    }
}
