using System.Collections.Generic;
using DuneRaiders.Combat;
using NUnit.Framework;

namespace DuneRaiders.Tests
{
    public class BurstFireControllerTests
    {
        static BurstFireController Make(List<ShotEvent> shots, int mag = 18)
        {
            var c = new BurstFireController(new BurstFireSettings
            {
                BurstCount = 3, RoundSpacingSeconds = 0.07f, BurstIntervalSeconds = 0.55f,
                Magazine = mag, ReloadSeconds = 1.4f, MaxSpreadDegrees = 4f, MinSpreadDegrees = 0.5f, SteadySeconds = 1f
            });
            c.OnShot += shots.Add;
            return c;
        }

        static void Run(BurstFireController c, float seconds, bool held, float dt = 0.01f)
        {
            for (float t = 0; t < seconds; t += dt) c.Tick(dt, held);
        }

        [Test]
        public void OneTriggerPullFiresThreeRoundsWithFinalFlag()
        {
            var shots = new List<ShotEvent>();
            var c = Make(shots);
            c.Tick(0.01f, true);
            Run(c, 0.3f, false);
            Assert.AreEqual(3, shots.Count);
            Assert.IsFalse(shots[0].IsFinalRound);
            Assert.IsFalse(shots[1].IsFinalRound);
            Assert.IsTrue(shots[2].IsFinalRound);
            Assert.AreEqual(15, c.Ammo);
        }

        [Test]
        public void HoldingTriggerRespectsBurstInterval()
        {
            var shots = new List<ShotEvent>();
            var c = Make(shots);
            Run(c, 1.0f, true);  // bursts start at ~0, ~0.55
            Assert.AreEqual(6, shots.Count);
        }

        [Test]
        public void EmptyMagazineReloadsAutomatically()
        {
            var shots = new List<ShotEvent>();
            var c = Make(shots, mag: 3);
            bool reloaded = false;
            c.OnReloadFinished += () => reloaded = true;
            c.Tick(0.01f, true);
            Run(c, 0.2f, false);
            Assert.IsTrue(c.IsReloading);
            Run(c, 1.5f, false);
            Assert.IsTrue(reloaded);
            Assert.AreEqual(3, c.Ammo);
        }

        [Test]
        public void PartialBurstWhenFewRoundsLeftIsNotFinalRound()
        {
            var shots = new List<ShotEvent>();
            var c = Make(shots, mag: 4);
            Run(c, 0.6f, true);
            Assert.AreEqual(4, shots.Count);
            Assert.IsFalse(shots[3].IsFinalRound, "a 1-round partial burst must not get the final-round bonus");
        }

        [Test]
        public void SpreadTightensWhileHeld()
        {
            var shots = new List<ShotEvent>();
            var c = Make(shots);
            float initial = c.CurrentSpread;
            Run(c, 1.2f, true);
            Assert.AreEqual(4f, initial, 1e-4);
            Assert.AreEqual(0.5f, c.CurrentSpread, 1e-4);
        }

        [Test]
        public void InfiniteAmmoNeverReloads()
        {
            var shots = new List<ShotEvent>();
            var c = Make(shots, mag: 3);
            c.InfiniteAmmo = true;
            Run(c, 3f, true);
            Assert.IsFalse(c.IsReloading);
            Assert.Greater(shots.Count, 3);
        }
    }
}
