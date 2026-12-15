using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SlotGame
{
    public sealed class SimulationResult
    {
        public long Spins;
        public long Wins;
        public long TotalBet;
        public long TotalPaid;
        public long[] SymbolCounts;   // every payline symbol drawn, per symbol index
        public long[] WinsBySymbol;

        public double Rtp { get { return TotalBet == 0 ? 0.0 : (double)TotalPaid / TotalBet; } }
        public double HitRate { get { return Spins == 0 ? 0.0 : (double)Wins / Spins; } }
    }

    public static class SlotMath
    {
        /// <summary>Chance that all reels show the same symbol: sum of (weight/total)^reels.</summary>
        public static double HitRate(IReadOnlyList<int> weights, IReadOnlyList<int> multipliers, int reels)
        {
            double total = Total(weights);
            double sum = 0.0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (multipliers[i] <= 0) continue;
                sum += Math.Pow(weights[i] / total, reels);
            }
            return sum;
        }

        /// <summary>Expected return per credit bet: sum of (weight/total)^reels * multiplier.</summary>
        public static double TheoreticalRtp(IReadOnlyList<int> weights, IReadOnlyList<int> multipliers, int reels)
        {
            double total = Total(weights);
            double sum = 0.0;
            for (int i = 0; i < weights.Count; i++)
                sum += Math.Pow(weights[i] / total, reels) * multipliers[i];
            return sum;
        }

        private static double Total(IReadOnlyList<int> weights)
        {
            double total = 0.0;
            for (int i = 0; i < weights.Count; i++) total += weights[i];
            return total;
        }
    }

    public static class SlotSimulator
    {
        /// <summary>Plays the payline only, which is all that decides money.</summary>
        public static SimulationResult Run(long spins, int reels, SymbolPicker picker, WinEvaluator evaluator, int bet, IRng rng)
        {
            var result = new SimulationResult
            {
                SymbolCounts = new long[picker.Count],
                WinsBySymbol = new long[picker.Count]
            };

            var line = new int[reels];
            for (long n = 0; n < spins; n++)
            {
                for (int r = 0; r < reels; r++)
                {
                    line[r] = picker.Pick(rng);
                    result.SymbolCounts[line[r]]++;
                }

                result.Spins++;
                result.TotalBet += bet;

                SpinResult spin = evaluator.Evaluate(line, bet);
                if (spin.IsWin)
                {
                    result.Wins++;
                    result.TotalPaid += spin.Payout;
                    result.WinsBySymbol[line[0]]++;
                }
            }
            return result;
        }
    }

    public static class SimulationReport
    {
        public static string ToMarkdown(SimulationResult r, IReadOnlyList<string> names, IReadOnlyList<int> weights,
                                        IReadOnlyList<int> multipliers, int reels, int bet)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            double theoRtp = SlotMath.TheoreticalRtp(weights, multipliers, reels);
            double theoHit = SlotMath.HitRate(weights, multipliers, reels);
            double totalWeight = 0.0;
            for (int i = 0; i < weights.Count; i++) totalWeight += weights[i];
            long draws = r.Spins * reels;

            var sb = new StringBuilder();
            sb.AppendLine("# Slot simulation report");
            sb.AppendLine();
            sb.AppendLine(string.Format(c, "Spins: {0:N0}, reels: {1}, bet: {2}", r.Spins, reels, bet));
            sb.AppendLine();
            sb.AppendLine("| Measure | Theory | Simulated |");
            sb.AppendLine("|---|---|---|");
            sb.AppendLine(string.Format(c, "| Return to player | {0:P2} | {1:P2} |", theoRtp, r.Rtp));
            sb.AppendLine(string.Format(c, "| Hit rate | {0:P3} | {1:P3} |", theoHit, r.HitRate));
            sb.AppendLine();
            sb.AppendLine("| Symbol | Weight | Pays | Share of draws (theory) | Share of draws (simulated) | Wins |");
            sb.AppendLine("|---|---|---|---|---|---|");
            for (int i = 0; i < names.Count; i++)
            {
                double theoShare = weights[i] / totalWeight;
                double simShare = draws == 0 ? 0.0 : (double)r.SymbolCounts[i] / draws;
                sb.AppendLine(string.Format(c, "| {0} | {1} | x{2} | {3:P2} | {4:P2} | {5:N0} |",
                    names[i], weights[i], multipliers[i], theoShare, simShare, r.WinsBySymbol[i]));
            }
            sb.AppendLine();
            sb.AppendLine("A single run of one million spins swings about 0.6 percentage points of RTP either way (one standard deviation), so two runs will not match to the decimal.");
            return sb.ToString();
        }
    }
}
