using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Data
{
    [Serializable]
    public sealed class PayEntry
    {
        [SerializeField] private string symbolId;
        [SerializeField, Min(0)] private int multiplier;

        public string SymbolId { get { return symbolId; } }
        public int Multiplier { get { return multiplier; } }
    }

    /// <summary>What a full line of one symbol pays, as a multiple of the bet.</summary>
    [CreateAssetMenu(menuName = "Slot Game/Pay Table", fileName = "PayTable")]
    public sealed class PayTable : ScriptableObject
    {
        [SerializeField] private PayEntry[] entries = new PayEntry[0];

        public IReadOnlyList<PayEntry> Entries { get { return entries; } }

        /// <summary>Multiplier for a symbol id, or 0 when the symbol has no entry.</summary>
        public int GetMultiplier(string symbolId)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] != null && entries[i].SymbolId == symbolId) return entries[i].Multiplier;
            }
            return 0;
        }
    }
}
