namespace MemoryMatch.Rules
{
    /// <summary>カードの面。1人用は絵柄番号、対戦はトランプのスートと数字。</summary>
    public readonly struct Face
    {
        public const int NoSuit = -1;
        public static readonly string[] SuitMarks = { "♠", "♥", "♦", "♣" };
        public static readonly string[] RankLabels = { "", "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };

        public readonly int Suit;
        public readonly int Rank;

        Face(int suit, int rank)
        {
            Suit = suit;
            Rank = rank;
        }

        public static Face Symbol(int index) => new Face(NoSuit, index);
        public static Face Trump(int suit, int rank) => new Face(suit, rank);

        public bool IsTrump => Suit != NoSuit;
        public int PairKey => Rank;
        public bool IsRed => Suit == 1 || Suit == 2;
        public bool Pairs(Face other) => IsTrump == other.IsTrump && PairKey == other.PairKey;

        public override string ToString() => IsTrump ? SuitMarks[Suit] + RankLabels[Rank] : "S" + Rank;
    }
}
