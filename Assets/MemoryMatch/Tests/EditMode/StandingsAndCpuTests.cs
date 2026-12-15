using System.Linq;
using MemoryMatch.Rules;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // 001 B4（順位）, B5（CPU）
    public class StandingsAndCpuTests
    {
        [Test]
        public void RanksHighestFirstWithTies()
        {
            CollectionAssert.AreEqual(new[] { 2, 1, 3 }, Standings.Rank(new[] { 300, 500, 100 }));
            CollectionAssert.AreEqual(new[] { 1, 1, 3, 4 }, Standings.Rank(new[] { 500, 500, 200, 0 }));
            CollectionAssert.AreEqual(new[] { 1, 1 }, Standings.Rank(new[] { 0, 0 }));
        }

        // 盤面: 0 1 2 3 / 4 5 6 7 / 8 9 10 11、ペア (0,1)(2,3)…
        static MatchGame Board()
        {
            var cards = Enumerable.Range(0, 12).Select(i => new Card(Face.Symbol(i / 2))).ToArray();
            return new MatchGame(cards, new Layout(4, 3), new[] { new Seat("P1", false), new Seat("CPU 1", true) }, null);
        }

        [Test]
        public void PicksKnownPairFromMemory()
        {
            var g = Board();
            var cpu = new CpuPlayer();
            cpu.Observe(4, g.Cards[4].Face);
            cpu.Observe(9, g.Cards[9].Face);
            cpu.Observe(5, g.Cards[5].Face);
            int first = cpu.ChooseFirst(g, new SeedSource(1));
            Assert.That(first, Is.EqualTo(4).Or.EqualTo(5));
            g.PressAt(first);
            Assert.AreEqual(first == 4 ? 5 : 4, cpu.ChooseSecond(g, new SeedSource(1)));
        }

        [Test]
        public void RemembersOnlyLastFour()
        {
            var g = Board();
            var cpu = new CpuPlayer();
            foreach (var i in new[] { 0, 2, 4, 6, 1 }) cpu.Observe(i, g.Cards[i].Face);
            Assert.AreEqual(4, cpu.Memory.Count);
            Assert.IsFalse(cpu.Memory.Any(m => m.Index == 0), "最も古い 1 枚は忘れる");
            for (int seed = 0; seed < 50; seed++)
            {
                int first = cpu.ChooseFirst(g, new SeedSource(seed));
                Assert.AreNotEqual(1, first, "0 を忘れたので 1 は既知のペアではない");
            }
        }

        [Test]
        public void UnknownPickAvoidsRememberedCards()
        {
            var g = Board();
            var cpu = new CpuPlayer();
            foreach (var i in new[] { 0, 2, 4, 6 }) cpu.Observe(i, g.Cards[i].Face);
            for (int seed = 0; seed < 50; seed++)
            {
                int first = cpu.ChooseFirst(g, new SeedSource(seed));
                Assert.IsFalse(new[] { 0, 2, 4, 6 }.Contains(first));
            }
        }

        [Test]
        public void SecondPickUsesMemoryOfFirstsMate()
        {
            var g = Board();
            var cpu = new CpuPlayer();
            cpu.Observe(11, g.Cards[11].Face);
            g.PressAt(10);
            cpu.Observe(10, g.Cards[10].Face);
            Assert.AreEqual(11, cpu.ChooseSecond(g, new SeedSource(5)));
        }

        [Test]
        public void ForgetsMatchedCardsAndNeverPicksFaceUp()
        {
            var g = Board();
            var cpu = new CpuPlayer();
            cpu.Observe(0, g.Cards[0].Face);
            cpu.Observe(1, g.Cards[1].Face);
            g.PressAt(0); g.PressAt(1);
            cpu.Forget(0); cpu.Forget(1);
            Assert.AreEqual(0, cpu.Memory.Count);
            for (int seed = 0; seed < 30; seed++)
                Assert.AreEqual(CardState.Down, g.Cards[cpu.ChooseFirst(g, new SeedSource(seed))].State);
        }

        [Test]
        public void ChoiceDoesNotDependOnHiddenFaces()
        {
            // 同じ記憶・同じ乱数なら、裏の絵柄が違っても同じ位置を選ぶ（覗かない）
            var a = Board();
            var swapped = Enumerable.Range(0, 12).Select(i => new Card(Face.Symbol((11 - i) / 2))).ToArray();
            var b = new MatchGame(swapped, new Layout(4, 3), new[] { new Seat("P1", false), new Seat("CPU 1", true) }, null);
            Assert.AreEqual(new CpuPlayer().ChooseFirst(a, new SeedSource(8)), new CpuPlayer().ChooseFirst(b, new SeedSource(8)));
        }
    }
}
