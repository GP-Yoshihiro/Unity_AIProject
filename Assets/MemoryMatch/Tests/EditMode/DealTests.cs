using System.Linq;
using MemoryMatch.Rules;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // 001 FR-01, FR-07, FR-14 (B8)
    public class DealTests
    {
        [Test]
        public void SymbolDealHasTwoOfEachPair()
        {
            var cards = Dealer.DealSymbols(6, new SeedSource(1));
            Assert.AreEqual(12, cards.Length);
            foreach (var g in cards.GroupBy(c => c.Face.PairKey)) Assert.AreEqual(2, g.Count());
            Assert.AreEqual(6, cards.Select(c => c.Face.PairKey).Distinct().Count());
            Assert.IsTrue(cards.All(c => c.State == CardState.Down && c.Owner == -1));
        }

        [Test]
        public void TrumpDealHas52CardsWithoutJokers()
        {
            var cards = Dealer.DealTrump(new SeedSource(1));
            Assert.AreEqual(52, cards.Length);
            Assert.AreEqual(52, cards.Select(c => c.Face.Suit * 100 + c.Face.Rank).Distinct().Count());
            Assert.IsTrue(cards.All(c => c.Face.Rank >= 1 && c.Face.Rank <= 13 && c.Face.Suit >= 0 && c.Face.Suit <= 3));
            foreach (var g in cards.GroupBy(c => c.Face.PairKey)) Assert.AreEqual(4, g.Count());
        }

        [Test]
        public void SameRankDifferentSuitIsPair()
        {
            Assert.IsTrue(Face.Trump(0, 7).Pairs(Face.Trump(2, 7)));
            Assert.IsFalse(Face.Trump(0, 7).Pairs(Face.Trump(0, 8)));
            Assert.IsTrue(Face.Symbol(3).Pairs(Face.Symbol(3)));
            Assert.IsFalse(Face.Symbol(3).Pairs(Face.Symbol(4)));
        }

        [Test]
        public void FixedSeedReproducesDealSequence()
        {
            var a = new SeedSource(42);
            var b = new SeedSource(42);
            var a1 = Keys(Dealer.DealSymbols(6, a));
            var a2 = Keys(Dealer.DealSymbols(6, a));
            Assert.AreEqual(a1, Keys(Dealer.DealSymbols(6, b)));
            Assert.AreEqual(a2, Keys(Dealer.DealSymbols(6, b)));
            Assert.AreNotEqual(a1, a2, "R 後は別の配置");
        }

        [Test]
        public void DealIsShuffled()
        {
            var keys = Keys(Dealer.DealSymbols(12, new SeedSource(7)));
            var sorted = string.Join(",", Enumerable.Range(0, 12).SelectMany(i => new[] { i, i }));
            Assert.AreNotEqual(sorted, keys);
        }

        static string Keys(Card[] cards) => string.Join(",", cards.Select(c => c.Face.PairKey));
    }
}
