using System;

namespace MemoryMatch.Rules
{
    /// <summary>アプリ起動ごとに 1 つの乱数列。同じシードなら開始時と R 後の配置の順が再現される（001 FR-07）。</summary>
    public sealed class SeedSource
    {
        readonly Random random;

        public SeedSource(int seed)
        {
            random = new Random(seed);
        }

        public SeedSource() : this(Environment.TickCount)
        {
        }

        public int Next(int maxExclusive) => random.Next(maxExclusive);
        public double NextDouble() => random.NextDouble();
    }

    public static class Dealer
    {
        public const int SymbolKinds = 12;

        public static Card[] DealSymbols(int pairs, SeedSource rng)
        {
            var cards = new Card[pairs * 2];
            for (int i = 0; i < cards.Length; i++) cards[i] = new Card(Face.Symbol(i / 2));
            Shuffle(cards, rng);
            return cards;
        }

        public static Card[] DealTrump(SeedSource rng)
        {
            var cards = new Card[52];
            for (int suit = 0; suit < 4; suit++)
                for (int rank = 1; rank <= 13; rank++)
                    cards[suit * 13 + rank - 1] = new Card(Face.Trump(suit, rank));
            Shuffle(cards, rng);
            return cards;
        }

        static void Shuffle(Card[] cards, SeedSource rng)
        {
            for (int i = cards.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }
    }
}
