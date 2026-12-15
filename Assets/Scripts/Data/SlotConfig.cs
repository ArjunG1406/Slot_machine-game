using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Data
{
    /// <summary>All tunable numbers of the game in one asset.</summary>
    [CreateAssetMenu(menuName = "Slot Game/Config", fileName = "SlotConfig")]
    public sealed class SlotConfig : ScriptableObject
    {
        [Header("Rules")]
        [Tooltip("Changing this needs Slot Game > Build Project to rebuild the scene.")]
        [SerializeField, Range(2, 5)] private int reelCount = SlotDefaults.ReelCount;
        [SerializeField, Min(1)] private int bet = SlotDefaults.Bet;
        [SerializeField, Min(0)] private int startCredits = SlotDefaults.StartCredits;

        [Header("Symbols")]
        [SerializeField] private SymbolData[] symbols = new SymbolData[0];
        [SerializeField] private PayTable payTable;

        [Header("Reel motion")]
        [SerializeField, Min(0.3f)] private float spinDuration = 1.2f;     // seconds at full speed, first reel
        [SerializeField, Min(0f)] private float reelStagger = 0.35f;       // extra seconds per following reel
        [SerializeField, Min(100f)] private float spinSpeed = 2500f;       // pixels per second
        [SerializeField, Min(0f)] private float windUpTime = 0.12f;
        [SerializeField, Min(0f)] private float windUpDistance = 15f;
        [SerializeField, Min(0f)] private float settleTime = 0.15f;
        [SerializeField, Min(0f)] private float overshoot = 12f;

        [Header("Feedback")]
        [Tooltip("Wins paying at least this multiple of the bet count as big wins. 0 turns the tier off.")]
        [SerializeField, Min(0)] private int bigWinMultiplier = 25;
        [Tooltip("Wins paying at least this multiple of the bet count as jackpots. 0 turns the tier off.")]
        [SerializeField, Min(0)] private int jackpotMultiplier = 100;

        [Header("Debug")]
        [Tooltip("Non-zero fixes the outcome seed. Ignored outside the editor and development builds.")]
        [SerializeField] private int forcedSeed;

        public int ReelCount { get { return reelCount; } }
        public int Bet { get { return bet; } }
        public int StartCredits { get { return startCredits; } }
        public IReadOnlyList<SymbolData> Symbols { get { return symbols; } }
        public PayTable PayTable { get { return payTable; } }
        public float SpinDuration { get { return spinDuration; } }
        public float ReelStagger { get { return reelStagger; } }
        public float SpinSpeed { get { return spinSpeed; } }
        public float WindUpTime { get { return windUpTime; } }
        public float WindUpDistance { get { return windUpDistance; } }
        public float SettleTime { get { return settleTime; } }
        public float Overshoot { get { return overshoot; } }
        public int ForcedSeed { get { return forcedSeed; } }
        public int BigWinMultiplier { get { return bigWinMultiplier; } }
        public int JackpotMultiplier { get { return jackpotMultiplier; } }

        public int[] BuildWeights()
        {
            var weights = new int[symbols.Length];
            for (int i = 0; i < symbols.Length; i++) weights[i] = symbols[i].Weight;
            return weights;
        }

        public int[] BuildMultipliers()
        {
            var multipliers = new int[symbols.Length];
            for (int i = 0; i < symbols.Length; i++) multipliers[i] = payTable.GetMultiplier(symbols[i].Id);
            return multipliers;
        }

        /// <summary>Checks the setup and explains the first problem found.</summary>
        public bool Validate(out string error)
        {
            if (symbols == null || symbols.Length < 2) { error = "SlotConfig needs at least two symbols."; return false; }
            if (payTable == null) { error = "SlotConfig has no pay table."; return false; }

            var seen = new HashSet<string>();
            int totalWeight = 0;
            for (int i = 0; i < symbols.Length; i++)
            {
                SymbolData s = symbols[i];
                if (s == null) { error = "SlotConfig symbol " + i + " is empty."; return false; }
                if (s.Sprite == null) { error = "Symbol '" + s.name + "' has no sprite."; return false; }
                if (string.IsNullOrEmpty(s.Id)) { error = "Symbol '" + s.name + "' has no id."; return false; }
                if (!seen.Add(s.Id)) { error = "Two symbols share the id '" + s.Id + "'."; return false; }
                totalWeight += s.Weight;
            }

            if (totalWeight <= 0) { error = "Total symbol weight must be above zero."; return false; }
            error = null;
            return true;
        }
    }
}
