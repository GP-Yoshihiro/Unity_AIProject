using System.Linq;
using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class ProgressBookTests
    {
        private const string Date = "2026-12-08";

        private static PlayResult Solo(int score, GameMode mode = GameMode.Solo, string difficulty = "EASY", int tenths = 0) => new PlayResult
        {
            Mode = mode, Difficulty = difficulty, Score = score, Tenths = tenths, Scores = new[] { score }, Cleared = true,
        };

        private static PlayResult Versus(GameMode mode, int[] scores, int[] ranks) => new PlayResult
        {
            Mode = mode, PlayerCount = scores.Length, Scores = scores, Ranks = ranks,
            IsCpu = Enumerable.Range(0, scores.Length).Select(p => mode == GameMode.VsCpu && p > 0).ToArray(),
        };

        [Test]
        public void UT34_SoloCandidateIsThePlayerWhileThereIsRoom()
        {
            var book = new ProgressBook();
            Assert.That(book.Candidates(Solo(0)), Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void UT34_NoCandidateWhenTheRecordDoesNotEnterTheTopTen()
        {
            var book = new ProgressBook();
            for (int i = 0; i < 10; i++) book.Register(Solo(1000), 0, "AAA", Date);
            Assert.That(book.Candidates(Solo(1000)), Is.Empty);
            Assert.That(book.Candidates(Solo(1001)), Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void UT34_VsCpuCandidateIsTheHumanWhateverTheRank()
        {
            var book = new ProgressBook();
            Assert.That(book.Candidates(Versus(GameMode.VsCpu, new[] { 100, 900, 500 }, new[] { 3, 1, 2 })), Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void UT34_VsHumanCandidatesAreEveryWinner()
        {
            var book = new ProgressBook();
            Assert.That(book.Candidates(Versus(GameMode.VsHuman, new[] { 100, 900, 900 }, new[] { 3, 1, 1 })), Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void UT34_RegisterUsesTheCategoryAndValueOfTheMode()
        {
            var book = new ProgressBook();
            var ta = Solo(700, GameMode.TimeAttack, "NORMAL", 287);
            Assert.That(book.Register(ta, 0, "KOY", Date), Is.EqualTo(1));
            var entry = book.Rankings.Of(RecordCategory.Find("TimeAttack-NORMAL")).Single();
            Assert.That(entry.Value, Is.EqualTo(287));
            Assert.That(entry.Initials, Is.EqualTo("KOY"));
            Assert.That(book.LastInitials, Is.EqualTo("KOY"));

            var vs = Versus(GameMode.VsHuman, new[] { 100, 900 }, new[] { 2, 1 });
            book.Register(vs, 1, "ABC", Date);
            Assert.That(book.Rankings.Of(RecordCategory.Find("VsHuman-2")).Single().Value, Is.EqualTo(900));
        }

        [Test]
        public void UT34_EndlessKeepsTheStage()
        {
            var book = new ProgressBook();
            var r = Solo(3000, GameMode.Endless, "");
            r.Stage = 4;
            book.Register(r, 0, "AAA", Date);
            Assert.That(book.Rankings.Of(RecordCategory.Find("Endless")).Single().Stage, Is.EqualTo(4));
        }
    }
}
