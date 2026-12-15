using DuneRaiders.Combat;
using NUnit.Framework;

namespace DuneRaiders.Tests
{
    public class ControllerCoreTests
    {
        [Test]
        public void CoyoteTimeAllowsJumpShortlyAfterLeavingGround()
        {
            var j = new JumpAssist(0.1f, 0.12f);
            j.Tick(0.016f, grounded: true, jumpPressedThisFrame: false);
            j.Tick(0.08f, grounded: false, jumpPressedThisFrame: true);
            Assert.IsTrue(j.TryConsumeGroundJump());
            Assert.IsFalse(j.TryConsumeGroundJump(), "only once");
        }

        [Test]
        public void CoyoteTimeExpires()
        {
            var j = new JumpAssist(0.1f, 0.12f);
            j.Tick(0.016f, true, false);
            j.Tick(0.2f, false, true);
            Assert.IsFalse(j.TryConsumeGroundJump());
        }

        [Test]
        public void BufferedPressJumpsOnLanding()
        {
            var j = new JumpAssist(0.1f, 0.12f);
            j.Tick(0.016f, false, true);   // pressed in the air (no air jump)
            Assert.IsFalse(j.TryConsumeGroundJump());
            j.Tick(0.08f, true, false);    // lands 80 ms later
            Assert.IsTrue(j.TryConsumeGroundJump());
        }

        [Test]
        public void StaleBufferDoesNotJump()
        {
            var j = new JumpAssist(0.1f, 0.12f);
            j.Tick(0.016f, false, true);
            j.Tick(0.2f, true, false);
            Assert.IsFalse(j.TryConsumeGroundJump());
        }

        [Test]
        public void LaneHopRequiresGroundAndStaysInRange()
        {
            var l = new LaneState(3, 1, 0.25f);
            Assert.IsFalse(l.TryHop(+1, grounded: false));
            Assert.IsTrue(l.TryHop(+1, grounded: true));
            Assert.IsFalse(l.TryHop(+1, grounded: true), "cannot chain while hopping");
            l.Tick(0.125f);
            Assert.AreEqual(1.5f, l.VisualLane, 1e-4);
            Assert.AreEqual(1f, l.HopArc, 1e-4);
            l.Tick(0.2f);
            Assert.AreEqual(2, l.Current);
            Assert.IsFalse(l.TryHop(+1, true), "no lane 3");
        }

        [Test]
        public void LaneHopRespectsBlockedLanes()
        {
            var l = new LaneState(3, 1);
            Assert.IsFalse(l.TryHop(-1, true, lane => lane != 0));
            Assert.AreEqual(1, l.Current);
        }

        [Test]
        public void CameraLooksAheadAndClampsToLevel()
        {
            var c = new CameraFollow { LookAhead = 3f, MinX = 0f, MaxX = 100f };
            c.Snap(10f, 0f);
            for (int i = 0; i < 300; i++) c.Tick(1f / 60f, 10f, 0f, +1, true);
            Assert.AreEqual(13f, c.X, 0.05f);
            for (int i = 0; i < 300; i++) c.Tick(1f / 60f, 99f, 0f, +1, true);
            Assert.AreEqual(100f, c.X, 0.01f);
        }

        [Test]
        public void CameraIgnoresSmallJumpsVertically()
        {
            var c = new CameraFollow { VerticalDeadZone = 1.5f };
            c.Snap(0f, 0f);
            for (int i = 0; i < 30; i++) c.Tick(1f / 60f, 0f, 1.0f, 1, grounded: false);
            Assert.AreEqual(0f, c.Y, 1e-4);
        }

        [Test]
        public void ShakeIsTraumaSquaredAndDecays()
        {
            var s = new ScreenShake { DecayPerSecond = 1f };
            s.Add(0.5f);
            Assert.AreEqual(0.25f, s.Intensity, 1e-4);
            s.Add(2f);
            Assert.AreEqual(1f, s.Trauma, 1e-4);
            s.Tick(2f);
            Assert.AreEqual(0f, s.Trauma, 1e-4);
        }
    }
}
