using System.Linq;
using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class ResultScriptTests
    {
        [Test]
        public void UT20_SoloClearListsHeadingPairsMissesAndScore()
        {
            var r = ResultScript.Solo(true, 6, 6, 2, 5, 1230);
            Assert.That(r.Lines, Is.EqualTo(new[] { "CLEAR!", "PAIRS  6 / 6", "MISS  2 / 5", "SCORE  1,230" }));
            Assert.That(r.Count, Is.EqualTo(4));
            Assert.That(r.Score, Is.EqualTo(1230));
            Assert.That(r.Celebrate, Is.True);
        }

        [Test]
        public void UT20_SoloGameOverDoesNotCelebrate()
        {
            var r = ResultScript.Solo(false, 3, 6, 5, 5, 250);
            Assert.That(r.Lines[0], Is.EqualTo("GAME OVER"));
            Assert.That(r.Celebrate, Is.False);
        }

        [Test]
        public void UT20_VersusAnnouncesFromTheBottomAndFirstPlaceLast()
        {
            // P1: 2位, P2: 1位, P3: 3位
            var r = ResultScript.Versus(new[] { 2, 1, 3 }, new[] { false, false, false });
            Assert.That(r.Groups.Select(g => g.Rank), Is.EqualTo(new[] { 3, 2, 1 }));
            Assert.That(r.Groups.Select(g => g.Players.Single()), Is.EqualTo(new[] { 2, 0, 1 }));
            Assert.That(r.Count, Is.EqualTo(3));
        }

        [Test]
        public void UT20_TiedPlayersAreAnnouncedTogether()
        {
            var r = ResultScript.Versus(new[] { 1, 3, 1, 3 }, new[] { false, false, false, false });
            Assert.That(r.Count, Is.EqualTo(2));
            Assert.That(r.Groups[0].Rank, Is.EqualTo(3));
            Assert.That(r.Groups[0].Players, Is.EqualTo(new[] { 1, 3 }));
            Assert.That(r.Groups[1].Players, Is.EqualTo(new[] { 0, 2 }));
        }

        [Test]
        public void UT20_AllTiedIsOneGroup()
        {
            var r = ResultScript.Versus(new[] { 1, 1, 1 }, new[] { false, true, true });
            Assert.That(r.Count, Is.EqualTo(1));
            Assert.That(r.Groups[0].Players, Is.EqualTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void UT20_CelebratesWhenAHumanIsAmongTheWinners()
        {
            Assert.That(ResultScript.Versus(new[] { 1, 2 }, new[] { false, true }).Celebrate, Is.True);
            Assert.That(ResultScript.Versus(new[] { 1, 1 }, new[] { false, true }).Celebrate, Is.True);
        }

        [Test]
        public void UT20_NoCelebrationWhenOnlyCpusWin()
        {
            Assert.That(ResultScript.Versus(new[] { 2, 1, 1 }, new[] { false, true, true }).Celebrate, Is.False);
        }
    }
}
