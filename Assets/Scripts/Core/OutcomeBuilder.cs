namespace SlotGame
{
    /// <summary>
    /// Builds the symbols each reel will land on, decided before any animation starts.
    /// The payline (middle row) comes from the outcome RNG. The top and bottom rows are
    /// cosmetic: they never pay, and they are re-rolled if a whole row would match so the
    /// screen never shows a "win" that does not pay.
    /// </summary>
    public static class OutcomeBuilder
    {
        public const int Rows = 3;
        public const int PaylineRow = 1;

        /// <returns>columns[reel] = { top, middle, bottom } as symbol indices.</returns>
        public static int[][] Build(int reels, SymbolPicker picker, IRng outcomeRng, IRng cosmeticRng)
        {
            var columns = new int[reels][];
            for (int r = 0; r < reels; r++)
            {
                columns[r] = new int[Rows];
                columns[r][PaylineRow] = picker.Pick(outcomeRng);
            }

            FillCosmeticRow(columns, 0, picker, cosmeticRng);
            FillCosmeticRow(columns, 2, picker, cosmeticRng);
            return columns;
        }

        private static void FillCosmeticRow(int[][] columns, int row, SymbolPicker picker, IRng rng)
        {
            for (int r = 0; r < columns.Length; r++) columns[r][row] = picker.Pick(rng);

            if (columns.Length < 2 || picker.Count < 2) return;
            for (int attempt = 0; attempt < 64 && AllEqual(columns, row); attempt++)
                columns[columns.Length - 1][row] = picker.Pick(rng);
        }

        private static bool AllEqual(int[][] columns, int row)
        {
            for (int r = 1; r < columns.Length; r++)
            {
                if (columns[r][row] != columns[0][row]) return false;
            }
            return true;
        }
    }
}
