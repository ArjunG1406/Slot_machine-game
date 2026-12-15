namespace SlotGame
{
    /// <summary>Starting values used by the project builder. Tune them in the assets afterwards.</summary>
    public static class SlotDefaults
    {
        public const int ReelCount = 3;
        public const int Bet = 10;
        public const int StartCredits = 1000;

        public static readonly string[] Names = { "Cherry", "Lemon", "Bell", "Bar", "Seven" };
        public static readonly int[] Weights = { 30, 25, 20, 15, 10 };
        public static readonly int[] Multipliers = { 8, 12, 25, 45, 150 };
    }
}
