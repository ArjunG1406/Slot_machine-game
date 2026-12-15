using System;
using System.Collections.Generic;

namespace SlotGame
{
    public sealed class SpinResult
    {
        public int[] Line;
        public bool IsWin;
        public int Multiplier;
        public int Payout;
    }

    /// <summary>
    /// Decides wins and payouts for the payline. Symbols are identified by their index in the
    /// symbol list; the Unity layer guarantees one index per unique symbol id.
    /// </summary>
    public sealed class WinEvaluator
    {
        private readonly int[] _multipliers;

        /// <param name="multipliers">Payout multiplier per symbol index (0 = pays nothing).</param>
        public WinEvaluator(IReadOnlyList<int> multipliers)
        {
            if (multipliers == null) throw new ArgumentNullException("multipliers");
            _multipliers = new int[multipliers.Count];
            for (int i = 0; i < multipliers.Count; i++)
            {
                if (multipliers[i] < 0) throw new ArgumentException("Multipliers cannot be negative.", "multipliers");
                _multipliers[i] = multipliers[i];
            }
        }

        /// <summary>True when every reel shows the same symbol.</summary>
        public static bool IsWin(IReadOnlyList<int> line)
        {
            if (line == null || line.Count < 2) return false;
            for (int i = 1; i < line.Count; i++)
            {
                if (line[i] != line[0]) return false;
            }
            return true;
        }

        public SpinResult Evaluate(IReadOnlyList<int> line, int bet)
        {
            if (line == null) throw new ArgumentNullException("line");
            if (bet < 0) throw new ArgumentOutOfRangeException("bet");

            var result = new SpinResult { Line = new int[line.Count] };
            for (int i = 0; i < line.Count; i++) result.Line[i] = line[i];

            if (!IsWin(line)) return result;

            int symbol = line[0];
            if (symbol < 0 || symbol >= _multipliers.Length)
                throw new ArgumentOutOfRangeException("line", "Symbol index has no pay table entry.");

            result.Multiplier = _multipliers[symbol];
            result.Payout = checked(bet * result.Multiplier);
            result.IsWin = result.Multiplier > 0;
            return result;
        }
    }
}
