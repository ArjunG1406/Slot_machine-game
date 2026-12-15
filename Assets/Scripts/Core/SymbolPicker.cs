using System;
using System.Collections.Generic;

namespace SlotGame
{
    /// <summary>
    /// Weighted symbol selection. Weights are integers, so the roll is an exact integer
    /// draw in [0, total) with no floating-point rounding.
    /// </summary>
    public sealed class SymbolPicker
    {
        private readonly int[] _cumulative;

        public int Count { get { return _cumulative.Length; } }
        public int TotalWeight { get; private set; }

        public SymbolPicker(IReadOnlyList<int> weights)
        {
            if (weights == null) throw new ArgumentNullException("weights");
            if (weights.Count == 0) throw new ArgumentException("At least one symbol is required.", "weights");

            _cumulative = new int[weights.Count];
            long sum = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] < 0) throw new ArgumentException("Weights cannot be negative.", "weights");
                sum += weights[i];
                if (sum > int.MaxValue) throw new ArgumentException("Total weight is too large.", "weights");
                _cumulative[i] = (int)sum;
            }

            if (sum == 0) throw new ArgumentException("Total weight must be above zero.", "weights");
            TotalWeight = (int)sum;
        }

        /// <summary>Returns a symbol index. Symbols with weight 0 are never returned.</summary>
        public int Pick(IRng rng)
        {
            int roll = rng.NextInt(TotalWeight);
            for (int i = 0; i < _cumulative.Length; i++)
            {
                if (roll < _cumulative[i]) return i;
            }
            return _cumulative.Length - 1;
        }
    }
}
