using UnityEngine;

namespace SlotGame.Data
{
    /// <summary>One symbol: a unique id, its picture, and how often it is drawn.</summary>
    [CreateAssetMenu(menuName = "Slot Game/Symbol", fileName = "Symbol")]
    public sealed class SymbolData : ScriptableObject
    {
        [SerializeField] private string id = "Symbol";
        [SerializeField] private Sprite sprite;
        [Tooltip("Relative draw weight. Only the ratio between symbols matters.")]
        [SerializeField, Min(0)] private int weight = 10;

        public string Id { get { return id; } }
        public Sprite Sprite { get { return sprite; } }
        public int Weight { get { return weight; } }
    }
}
