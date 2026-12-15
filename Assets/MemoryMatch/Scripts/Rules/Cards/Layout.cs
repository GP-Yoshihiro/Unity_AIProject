namespace MemoryMatch.Rules
{
    public readonly struct Layout
    {
        public readonly int Cols;
        public readonly int Rows;

        public Layout(int cols, int rows)
        {
            Cols = cols;
            Rows = rows;
        }

        public int Count => Cols * Rows;
        public int Pairs => Count / 2;

        public static Layout ForDifficulty(Difficulty d) => d switch
        {
            Difficulty.Easy => new Layout(4, 3),
            Difficulty.Normal => new Layout(4, 4),
            _ => new Layout(6, 4),
        };
    }

    public enum Difficulty { Easy, Normal, Hard }
}
