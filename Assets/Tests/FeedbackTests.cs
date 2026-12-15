using System;
using NUnit.Framework;

namespace SlotGame.Tests
{
    public sealed class LeverModelTests
    {
        private static LeverModel NewLever()
        {
            return new LeverModel(60f, -60f);
        }

        private static void Run(LeverModel lever, float seconds, float dt)
        {
            for (float t = 0f; t < seconds; t += dt) lever.Update(dt);
        }

        [Test]
        public void StartsAtRestWithNoPull()
        {
            LeverModel lever = NewLever();
            Assert.AreEqual(LeverState.Rest, lever.State);
            Assert.AreEqual(0f, lever.Pull);
        }

        [Test]
        public void DraggingDeepFiresTriggerOnce()
        {
            LeverModel lever = NewLever();
            int fired = 0;
            lever.Triggered += () => fired++;

            Assert.IsTrue(lever.Grab());
            lever.DragTo(0f);
            Assert.AreEqual(0, fired);
            lever.DragTo(-55f);
            lever.DragTo(-60f);
            lever.DragTo(-58f);
            Assert.AreEqual(1, fired);
        }

        [Test]
        public void ShallowPullDoesNotFire()
        {
            LeverModel lever = NewLever();
            int fired = 0;
            lever.Triggered += () => fired++;
            lever.Grab();
            lever.DragTo(-20f);
            lever.Release();
            Run(lever, 2f, 1f / 60f);
            Assert.AreEqual(0, fired);
        }

        [Test]
        public void ReleasedLeverReturnsToRest()
        {
            LeverModel lever = NewLever();
            lever.Grab();
            lever.DragTo(-60f);
            lever.Release();
            Run(lever, 3f, 1f / 60f);
            Assert.AreEqual(LeverState.Rest, lever.State);
            Assert.AreEqual(60f, lever.Angle);
        }

        [Test]
        public void SpringBouncesPastRestOnTheWayBack()
        {
            LeverModel lever = NewLever();
            lever.Grab();
            lever.DragTo(-60f);
            lever.Release();
            float highest = lever.Angle;
            for (int i = 0; i < 240; i++)
            {
                lever.Update(1f / 60f);
                highest = Math.Max(highest, lever.Angle);
            }
            Assert.IsTrue(highest > 60f, "no overshoot, highest was " + highest);
            Assert.IsTrue(highest < 80f, "overshoot too large: " + highest);
        }

        [Test]
        public void AutoPullFiresAndReturns()
        {
            LeverModel lever = NewLever();
            int fired = 0;
            lever.Triggered += () => fired++;
            Assert.IsTrue(lever.AutoPull());
            Run(lever, 3f, 1f / 60f);
            Assert.AreEqual(1, fired);
            Assert.AreEqual(LeverState.Rest, lever.State);
        }

        [Test]
        public void LockedLeverCannotBeGrabbedOrAutoPulled()
        {
            LeverModel lever = NewLever();
            lever.SetLocked(true);
            Assert.IsFalse(lever.Grab());
            Assert.IsFalse(lever.AutoPull());
        }

        [Test]
        public void LockingWhileDraggingReleasesTheHandle()
        {
            LeverModel lever = NewLever();
            lever.Grab();
            lever.DragTo(-60f);
            lever.SetLocked(true);
            Assert.AreEqual(LeverState.Returning, lever.State);
        }

        [Test]
        public void RearmsAfterReturningSoItCanFireAgain()
        {
            LeverModel lever = NewLever();
            int fired = 0;
            lever.Triggered += () => fired++;

            lever.AutoPull();
            Run(lever, 3f, 1f / 60f);
            lever.AutoPull();
            Run(lever, 3f, 1f / 60f);
            Assert.AreEqual(2, fired);
        }

        [Test]
        public void SameResultAtAnyFrameRate()
        {
            float[] steps = { 1f / 240f, 1f / 60f, 1f / 30f, 0.1f };
            foreach (float dt in steps)
            {
                LeverModel lever = NewLever();
                int fired = 0;
                lever.Triggered += () => fired++;
                lever.AutoPull();
                Run(lever, 3f, dt);
                Assert.AreEqual(1, fired, "dt=" + dt);
                Assert.AreEqual(LeverState.Rest, lever.State, "dt=" + dt);
            }
        }
    }

    public sealed class ParticleSimTests
    {
        [Test]
        public void ParticlesDieAfterTheirLifetime()
        {
            var sim = new ParticleSim(10);
            sim.Emit(ParticleKind.Soft, 0, 0, 0, 0, 0.5f, 10, 1, 1, 1, 1, 0, 0, 0, 0);
            Assert.AreEqual(1, sim.AliveCount);
            sim.Update(0.4f);
            Assert.AreEqual(1, sim.AliveCount);
            sim.Update(0.2f);
            Assert.AreEqual(0, sim.AliveCount);
        }

        [Test]
        public void GravityPullsDownAndVelocityMoves()
        {
            var sim = new ParticleSim(4);
            int i = sim.Emit(ParticleKind.Coin, 0, 0, 100, 0, 5f, 10, 1, 1, 1, 1, 1000, 0, 0, 0);
            for (int n = 0; n < 60; n++) sim.Update(1f / 60f);
            Assert.IsTrue(sim.X[i] > 90f && sim.X[i] < 110f, "x was " + sim.X[i]);
            Assert.IsTrue(sim.Y[i] < -400f, "y was " + sim.Y[i]);
        }

        [Test]
        public void FullPoolRefusesNewParticles()
        {
            var sim = new ParticleSim(3);
            for (int n = 0; n < 3; n++) Assert.IsTrue(sim.Emit(ParticleKind.Soft, 0, 0, 0, 0, 1f, 1, 1, 1, 1, 1, 0, 0, 0, 0) >= 0);
            Assert.AreEqual(-1, sim.Emit(ParticleKind.Soft, 0, 0, 0, 0, 1f, 1, 1, 1, 1, 1, 0, 0, 0, 0));
            Assert.AreEqual(3, sim.AliveCount);
        }

        [Test]
        public void SlotsAreReusedAfterDeath()
        {
            var sim = new ParticleSim(2);
            sim.Emit(ParticleKind.Soft, 0, 0, 0, 0, 0.1f, 1, 1, 1, 1, 1, 0, 0, 0, 0);
            sim.Emit(ParticleKind.Soft, 0, 0, 0, 0, 0.1f, 1, 1, 1, 1, 1, 0, 0, 0, 0);
            sim.Update(0.2f);
            Assert.AreEqual(0, sim.AliveCount);
            Assert.IsTrue(sim.Emit(ParticleKind.Soft, 0, 0, 0, 0, 1f, 1, 1, 1, 1, 1, 0, 0, 0, 0) >= 0);
        }

        [Test]
        public void AlphaFadesInAndOutAndStaysInRange()
        {
            var sim = new ParticleSim(1);
            int i = sim.Emit(ParticleKind.Soft, 0, 0, 0, 0, 1f, 1, 1, 1, 1, 0.8f, 0, 0, 0, 0);
            float peak = 0f;
            for (int n = 0; n < 99; n++)
            {
                sim.Update(0.01f);
                float a = sim.Alpha(i);
                Assert.IsTrue(a >= 0f && a <= 0.8001f, "alpha " + a);
                peak = Math.Max(peak, a);
            }
            Assert.IsTrue(peak > 0.79f);
            Assert.IsTrue(sim.Alpha(i) < 0.1f);
        }

        [Test]
        public void BurstEmitsTheRequestedCountInsideTheAngleRange()
        {
            var sim = new ParticleSim(100);
            var spec = new BurstSpec { Count = 40, AngleMin = 60f, AngleMax = 120f, SpeedMin = 100f, SpeedMax = 200f };
            ParticleBurst.Emit(sim, new RngService(3), spec, 0f, 0f);
            Assert.AreEqual(40, sim.AliveCount);
            for (int i = 0; i < 40; i++) Assert.IsTrue(sim.Vy[i] > 0f, "particle " + i + " is not moving upward");
        }

        [Test]
        public void BurstIsRepeatableWithAFixedSeed()
        {
            var a = new ParticleSim(50);
            var b = new ParticleSim(50);
            var spec = new BurstSpec { Count = 30, Palette = new[] { 1f, 0f, 0f, 0f, 1f, 0f } };
            ParticleBurst.Emit(a, new RngService(9), spec, 5f, 5f);
            ParticleBurst.Emit(b, new RngService(9), spec, 5f, 5f);
            for (int i = 0; i < 30; i++)
            {
                Assert.AreEqual(a.X[i], b.X[i]);
                Assert.AreEqual(a.Vy[i], b.Vy[i]);
                Assert.AreEqual(a.R[i], b.R[i]);
            }
        }
    }

    public sealed class FeedbackMathTests
    {
        [Test]
        public void WinTiersFollowTheMultiplier()
        {
            Assert.AreEqual(WinTier.None, WinTiers.FromMultiplier(0, 25, 100));
            Assert.AreEqual(WinTier.Small, WinTiers.FromMultiplier(8, 25, 100));
            Assert.AreEqual(WinTier.Small, WinTiers.FromMultiplier(24, 25, 100));
            Assert.AreEqual(WinTier.Big, WinTiers.FromMultiplier(25, 25, 100));
            Assert.AreEqual(WinTier.Big, WinTiers.FromMultiplier(99, 25, 100));
            Assert.AreEqual(WinTier.Jackpot, WinTiers.FromMultiplier(100, 25, 100));
            Assert.AreEqual(WinTier.Jackpot, WinTiers.FromMultiplier(150, 25, 100));
        }

        [Test]
        public void DefaultPayTableGivesEachTierAtLeastOneSymbol()
        {
            bool small = false, big = false, jackpot = false;
            foreach (int m in SlotDefaults.Multipliers)
            {
                WinTier tier = WinTiers.FromMultiplier(m, 25, 100);
                small |= tier == WinTier.Small;
                big |= tier == WinTier.Big;
                jackpot |= tier == WinTier.Jackpot;
            }
            Assert.IsTrue(small && big && jackpot);
        }

        [Test]
        public void ShakeDecaysToZero()
        {
            var shake = new ShakeModel();
            shake.AddTrauma(1f);
            for (int i = 0; i < 200; i++) shake.Update(1f / 60f);
            Assert.AreEqual(0f, shake.Trauma);
            Assert.AreEqual(0f, shake.OffsetX);
            Assert.AreEqual(0f, shake.OffsetY);
        }

        [Test]
        public void ShakeStaysInsideItsLimits()
        {
            var shake = new ShakeModel();
            for (int i = 0; i < 600; i++)
            {
                if (i % 50 == 0) shake.AddTrauma(1f);
                shake.Update(1f / 60f);
                Assert.IsTrue(Math.Abs(shake.OffsetX) <= shake.MaxOffset + 0.001f);
                Assert.IsTrue(Math.Abs(shake.OffsetY) <= shake.MaxOffset + 0.001f);
                Assert.IsTrue(Math.Abs(shake.Angle) <= shake.MaxAngle + 0.001f);
                Assert.IsTrue(shake.Trauma >= 0f && shake.Trauma <= 1f);
            }
        }

        [Test]
        public void SmallHitsMoveLessThanBigHits()
        {
            var small = new ShakeModel();
            var big = new ShakeModel();
            small.AddTrauma(0.2f);
            big.AddTrauma(0.9f);
            float smallMax = 0f, bigMax = 0f;
            for (int i = 0; i < 20; i++)
            {
                small.Update(1f / 120f);
                big.Update(1f / 120f);
                smallMax = Math.Max(smallMax, Math.Abs(small.OffsetX));
                bigMax = Math.Max(bigMax, Math.Abs(big.OffsetX));
            }
            Assert.IsTrue(bigMax > smallMax * 4f, "small " + smallMax + " big " + bigMax);
        }

        [Test]
        public void MarqueeBrightnessStaysInRange()
        {
            MarqueeMode[] modes = { MarqueeMode.Idle, MarqueeMode.Spin, MarqueeMode.Win, MarqueeMode.Jackpot };
            foreach (MarqueeMode mode in modes)
            {
                for (int i = 0; i < 50; i++)
                {
                    for (float t = 0f; t < 5f; t += 0.07f)
                    {
                        float v = MarqueePattern.Brightness(i, 50, t, mode);
                        Assert.IsTrue(v >= 0f && v <= 1f, mode + " gave " + v);
                    }
                }
            }
        }

        private static int BrightestBulb(int count, float t)
        {
            int best = 0;
            for (int i = 1; i < count; i++)
            {
                if (MarqueePattern.Brightness(i, count, t, MarqueeMode.Spin) > MarqueePattern.Brightness(best, count, t, MarqueeMode.Spin)) best = i;
            }
            return best;
        }

        [Test]
        public void SpinChaseMovesAroundTheFrame()
        {
            int a = BrightestBulb(40, 0.5f);
            int b = BrightestBulb(40, 0.6f);
            Assert.AreNotEqual(a, b);
        }

        [Test]
        public void MarqueePositionsLieOnTheRectangleOutline()
        {
            int count = 56;
            var xs = new float[count];
            var ys = new float[count];
            MarqueePattern.Positions(640f, 600f, count, xs, ys);
            for (int k = 0; k < count; k++)
            {
                bool onVertical = Math.Abs(Math.Abs(xs[k]) - 320f) < 0.01f && Math.Abs(ys[k]) <= 300.01f;
                bool onHorizontal = Math.Abs(Math.Abs(ys[k]) - 300f) < 0.01f && Math.Abs(xs[k]) <= 320.01f;
                Assert.IsTrue(onVertical || onHorizontal, "point " + k + " at " + xs[k] + "," + ys[k]);
            }
        }
    }
}
