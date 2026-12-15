using System;
using NUnit.Framework;

namespace SlotGame.Tests
{
    public sealed class WinEvaluatorTests
    {
        private static WinEvaluator Evaluator()
        {
            return new WinEvaluator(SlotDefaults.Multipliers);
        }

        [Test]
        public void ThreeEqualSymbolsWin()
        {
            Assert.IsTrue(WinEvaluator.IsWin(new[] { 2, 2, 2 }));
        }

        [Test]
        public void AnyMismatchLoses()
        {
            Assert.IsFalse(WinEvaluator.IsWin(new[] { 2, 2, 3 }));
            Assert.IsFalse(WinEvaluator.IsWin(new[] { 3, 2, 2 }));
            Assert.IsFalse(WinEvaluator.IsWin(new[] { 1, 2, 1 }));
        }

        [Test]
        public void SingleReelOrEmptyLineNeverWins()
        {
            Assert.IsFalse(WinEvaluator.IsWin(new[] { 1 }));
            Assert.IsFalse(WinEvaluator.IsWin(new int[0]));
        }

        [Test]
        public void PayoutIsBetTimesMultiplier()
        {
            SpinResult r = Evaluator().Evaluate(new[] { 4, 4, 4 }, 10); // Seven pays x150
            Assert.IsTrue(r.IsWin);
            Assert.AreEqual(150, r.Multiplier);
            Assert.AreEqual(1500, r.Payout);
        }

        [Test]
        public void LossPaysNothing()
        {
            SpinResult r = Evaluator().Evaluate(new[] { 0, 1, 0 }, 10);
            Assert.IsFalse(r.IsWin);
            Assert.AreEqual(0, r.Payout);
        }

        [Test]
        public void SymbolWithZeroMultiplierIsNotAWin()
        {
            var evaluator = new WinEvaluator(new[] { 0, 5 });
            Assert.IsFalse(evaluator.Evaluate(new[] { 0, 0, 0 }, 10).IsWin);
            Assert.IsTrue(evaluator.Evaluate(new[] { 1, 1, 1 }, 10).IsWin);
        }
    }

    public sealed class CreditWalletTests
    {
        [Test]
        public void DebitBelowZeroIsRefused()
        {
            var wallet = new CreditWallet(5);
            Assert.IsFalse(wallet.TryDebit(10));
            Assert.AreEqual(5, wallet.Balance);
        }

        [Test]
        public void DebitTakesExactAmount()
        {
            var wallet = new CreditWallet(100);
            Assert.IsTrue(wallet.TryDebit(10));
            Assert.AreEqual(90, wallet.Balance);
        }

        [Test]
        public void DebitingTheWholeBalanceIsAllowed()
        {
            var wallet = new CreditWallet(10);
            Assert.IsTrue(wallet.TryDebit(10));
            Assert.AreEqual(0, wallet.Balance);
        }

        [Test]
        public void CreditAddsExactAmount()
        {
            var wallet = new CreditWallet(100);
            wallet.Credit(250);
            Assert.AreEqual(350, wallet.Balance);
        }

        [Test]
        public void NegativeCreditThrows()
        {
            var wallet = new CreditWallet(100);
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Credit(-1));
        }

        [Test]
        public void ChangesRaiseEventWithOldAndNewBalance()
        {
            var wallet = new CreditWallet(100);
            int oldSeen = -1, newSeen = -1;
            wallet.BalanceChanged += (o, n) => { oldSeen = o; newSeen = n; };
            wallet.TryDebit(10);
            Assert.AreEqual(100, oldSeen);
            Assert.AreEqual(90, newSeen);
        }
    }

    public sealed class RngTests
    {
        [Test]
        public void SameSeedGivesSameSequence()
        {
            var a = new RngService(42);
            var b = new RngService(42);
            for (int i = 0; i < 1000; i++) Assert.AreEqual(a.NextInt(1000), b.NextInt(1000));
        }

        [Test]
        public void PickNeverLeavesTheSymbolList()
        {
            var picker = new SymbolPicker(SlotDefaults.Weights);
            var rng = new RngService(7);
            for (int i = 0; i < 100000; i++)
            {
                int pick = picker.Pick(rng);
                Assert.IsTrue(pick >= 0 && pick < SlotDefaults.Weights.Length);
            }
        }

        [Test]
        public void ZeroWeightSymbolIsNeverPicked()
        {
            var picker = new SymbolPicker(new[] { 5, 0, 5 });
            var rng = new RngService(3);
            for (int i = 0; i < 50000; i++) Assert.AreNotEqual(1, picker.Pick(rng));
        }

        [Test]
        public void AllZeroWeightsAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new SymbolPicker(new[] { 0, 0 }));
        }

        [Test]
        public void DefaultConstructorsDoNotRepeat()
        {
            var a = new RngService();
            var b = new RngService();
            bool differs = false;
            for (int i = 0; i < 20 && !differs; i++) differs = a.NextInt(1000000) != b.NextInt(1000000);
            Assert.IsTrue(differs);
        }
    }

    public sealed class OutcomeBuilderTests
    {
        [Test]
        public void ColumnsHaveThreeRowsAndValidSymbols()
        {
            var picker = new SymbolPicker(SlotDefaults.Weights);
            var rng = new RngService(11);
            for (int n = 0; n < 2000; n++)
            {
                int[][] columns = OutcomeBuilder.Build(3, picker, rng, rng);
                Assert.AreEqual(3, columns.Length);
                foreach (int[] column in columns)
                {
                    Assert.AreEqual(3, column.Length);
                    foreach (int symbol in column) Assert.IsTrue(symbol >= 0 && symbol < picker.Count);
                }
            }
        }

        [Test]
        public void TopAndBottomRowsNeverShowAFullMatch()
        {
            var picker = new SymbolPicker(SlotDefaults.Weights);
            var rng = new RngService(5);
            for (int n = 0; n < 20000; n++)
            {
                int[][] c = OutcomeBuilder.Build(3, picker, rng, rng);
                Assert.IsFalse(c[0][0] == c[1][0] && c[1][0] == c[2][0], "top row matched");
                Assert.IsFalse(c[0][2] == c[1][2] && c[1][2] == c[2][2], "bottom row matched");
            }
        }

        [Test]
        public void PaylineComesFromTheOutcomeRngOnly()
        {
            var picker = new SymbolPicker(SlotDefaults.Weights);
            int[][] a = OutcomeBuilder.Build(3, picker, new RngService(99), new RngService(1));
            int[][] b = OutcomeBuilder.Build(3, picker, new RngService(99), new RngService(2));
            for (int r = 0; r < 3; r++) Assert.AreEqual(a[r][1], b[r][1]);
        }
    }

    public sealed class ReelMotionTests
    {
        private static int _next;

        private static ReelMotion NewReel()
        {
            _next = 0;
            return new ReelMotion(new ReelMotionSettings(), () => (_next++) % 5, new[] { 0, 1, 2 });
        }

        private static void Run(ReelMotion reel, float dt)
        {
            int guard = 0;
            while (reel.IsSpinning && guard++ < 1000000) reel.Update(dt);
            Assert.IsFalse(reel.IsSpinning, "reel never stopped");
        }

        [Test]
        public void LandsOnTheDecidedSymbolsAtSixtyFps()
        {
            var rng = new RngService(21);
            for (int n = 0; n < 300; n++)
            {
                ReelMotion reel = NewReel();
                int[] result = { rng.NextInt(5), rng.NextInt(5), rng.NextInt(5) };
                reel.Start(result, 1.2f + (n % 3) * 0.35f);
                Run(reel, 1f / 60f);

                Assert.AreEqual(result[0], reel.GetCell(1));
                Assert.AreEqual(result[1], reel.GetCell(2));
                Assert.AreEqual(result[2], reel.GetCell(3));
            }
        }

        [Test]
        public void LandsCorrectlyForAnyFrameTime()
        {
            var rng = new RngService(8);
            float[] steps = { 1f / 240f, 1f / 144f, 1f / 60f, 1f / 30f, 0.1f, 0.37f, 2f, 10f };
            foreach (float dt in steps)
            {
                for (int n = 0; n < 50; n++)
                {
                    ReelMotion reel = NewReel();
                    int[] result = { rng.NextInt(5), rng.NextInt(5), rng.NextInt(5) };
                    reel.Start(result, 1.2f);
                    Run(reel, dt);
                    Assert.AreEqual(result[0], reel.GetCell(1), "top at dt=" + dt);
                    Assert.AreEqual(result[1], reel.GetCell(2), "middle at dt=" + dt);
                    Assert.AreEqual(result[2], reel.GetCell(3), "bottom at dt=" + dt);
                }
            }
        }

        [Test]
        public void RestsExactlyOnTheGrid()
        {
            ReelMotion reel = NewReel();
            reel.Start(new[] { 1, 2, 3 }, 1.2f);
            Run(reel, 1f / 60f);

            Assert.AreEqual(0f, reel.Scroll);
            Assert.AreEqual(0f, reel.Offset);
            Assert.AreEqual(-100f, reel.CellCenterY(1)); // top row centre
            Assert.AreEqual(-300f, reel.CellCenterY(2)); // middle row centre
            Assert.AreEqual(-500f, reel.CellCenterY(3)); // bottom row centre
        }

        [Test]
        public void ScrollStaysInsideOneCellWhileSpinning()
        {
            ReelMotion reel = NewReel();
            reel.Start(new[] { 1, 2, 3 }, 1.5f);
            int guard = 0;
            while (reel.IsSpinning && guard++ < 100000)
            {
                reel.Update(1f / 60f);
                Assert.IsTrue(reel.Scroll >= 0f && reel.Scroll < 200f, "scroll " + reel.Scroll);
            }
        }

        [Test]
        public void StopTakesAboutHalfASecond()
        {
            ReelMotion reel = NewReel();
            reel.Start(new[] { 1, 2, 3 }, 1.2f);
            float dt = 1f / 240f, stopStart = -1f, t = 0f;
            while (reel.IsSpinning)
            {
                reel.Update(dt);
                t += dt;
                if (stopStart < 0f && reel.Phase == ReelPhase.Stop) stopStart = t;
                if (reel.Phase == ReelPhase.Settle) break;
            }
            float stopSeconds = t - stopStart;
            Assert.IsTrue(stopSeconds > 0.45f && stopSeconds < 0.7f, "stop took " + stopSeconds);
        }

        [Test]
        public void CannotStartWhileSpinning()
        {
            ReelMotion reel = NewReel();
            reel.Start(new[] { 1, 2, 3 }, 1.2f);
            Assert.Throws<InvalidOperationException>(() => reel.Start(new[] { 1, 2, 3 }, 1.2f));
        }

        [Test]
        public void CanSpinAgainAfterStopping()
        {
            ReelMotion reel = NewReel();
            reel.Start(new[] { 1, 2, 3 }, 1.2f);
            Run(reel, 1f / 60f);
            reel.Start(new[] { 4, 0, 4 }, 1.2f);
            Run(reel, 1f / 60f);
            Assert.AreEqual(4, reel.GetCell(1));
            Assert.AreEqual(0, reel.GetCell(2));
            Assert.AreEqual(4, reel.GetCell(3));
        }
    }

    public sealed class SimulationTests
    {
        // Fixed seed: a million spins swing about 0.6 points of RTP between random runs,
        // so an unseeded assertion at +/-1 point would fail one run in ten.
        private const int Seed = 12345;
        private const long Spins = 1000000;

        private static SimulationResult Simulate()
        {
            var picker = new SymbolPicker(SlotDefaults.Weights);
            var evaluator = new WinEvaluator(SlotDefaults.Multipliers);
            return SlotSimulator.Run(Spins, SlotDefaults.ReelCount, picker, evaluator, SlotDefaults.Bet, new RngService(Seed));
        }

        [Test]
        public void TheoreticalNumbersMatchTheDesign()
        {
            double rtp = SlotMath.TheoreticalRtp(SlotDefaults.Weights, SlotDefaults.Multipliers, SlotDefaults.ReelCount);
            double hit = SlotMath.HitRate(SlotDefaults.Weights, SlotDefaults.Multipliers, SlotDefaults.ReelCount);
            Assert.AreEqual(0.905375, rtp, 0.000001);
            Assert.AreEqual(0.055, hit, 0.000001);
        }

        [Test]
        public void SimulatedReturnIsWithinOnePointOfTheory()
        {
            SimulationResult r = Simulate();
            double theory = SlotMath.TheoreticalRtp(SlotDefaults.Weights, SlotDefaults.Multipliers, SlotDefaults.ReelCount);
            Assert.AreEqual(theory, r.Rtp, 0.01);
        }

        [Test]
        public void SimulatedHitRateIsNearFivePointFivePercent()
        {
            SimulationResult r = Simulate();
            Assert.AreEqual(0.055, r.HitRate, 0.002);
        }

        [Test]
        public void SymbolSharesMatchTheirWeights()
        {
            SimulationResult r = Simulate();
            double draws = (double)r.Spins * SlotDefaults.ReelCount;
            for (int i = 0; i < SlotDefaults.Weights.Length; i++)
            {
                double expected = SlotDefaults.Weights[i] / 100.0;
                Assert.AreEqual(expected, r.SymbolCounts[i] / draws, 0.005);
            }
        }
    }
}
