using System.Linq;
using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class ProgressBookCommitTests
    {
        private static PlayResult ClassicClear(int score = 600) => new PlayResult
        {
            Mode = GameMode.Solo, Difficulty = "EASY", Score = score, Scores = new[] { score }, Cleared = true,
        };

        [Test]
        public void UT34_CommitReturnsOnlyNewAchievementsAndKeepsTheFirstDate()
        {
            var book = new ProgressBook();
            Assert.That(book.Commit(ClassicClear(), "2026-12-08").Select(a => a.Id), Is.EqualTo(new[] { "H01" }));
            Assert.That(book.Commit(ClassicClear(), "2026-12-09"), Is.Empty);
            Assert.That(book.Achieved["H01"], Is.EqualTo("2026-12-08"));
        }

        [Test]
        public void UT34_RegisteringGivesH12OnceAtTheNextCommit()
        {
            var book = new ProgressBook();
            var r = ClassicClear();
            book.Register(r, 0, "KOY", "2026-12-08");
            Assert.That(book.Commit(r, "2026-12-08").Select(a => a.Id), Is.EquivalentTo(new[] { "H01", "H12" }));
            book.Register(r, 0, "KOY", "2026-12-08");
            Assert.That(book.Commit(r, "2026-12-08"), Is.Empty);
        }

        [Test]
        public void UT34_NoRegistrationNoH12()
        {
            var book = new ProgressBook();
            Assert.That(book.Commit(ClassicClear(), "2026-12-08").Select(a => a.Id), Has.No.Member("H12"));
        }

        [Test]
        public void UT34_UnlockedFollowsAchievements()
        {
            var book = new ProgressBook();
            Assert.That(book.Unlocked.IsDifficultyOpen(1), Is.False);
            book.Commit(ClassicClear(), "2026-12-08");
            Assert.That(book.Unlocked.IsDifficultyOpen(1), Is.True);
            Assert.That(book.Unlocked.IsModeOpen(GameMode.TimeAttack), Is.True);
        }

        [Test]
        public void UT34_LockedLooksFallBackToTheDefaults()
        {
            var book = new ProgressBook();
            book.SetLook(CardBack.Gold, TableColor.Purple);
            Assert.That(book.CardBack, Is.EqualTo(CardBack.Red));
            Assert.That(book.Table, Is.EqualTo(TableColor.Green));
            book.MarkAchieved("H06", "2026-12-08");
            book.SetLook(CardBack.Gold, TableColor.Purple);
            Assert.That(book.CardBack, Is.EqualTo(CardBack.Gold));
            Assert.That(book.Table, Is.EqualTo(TableColor.Green));
        }

        [Test]
        public void UT34_SavedLockedLookIsResetWhenLoaded()
        {
            Assert.That(SaveCodec.TryDecode("MMPROGRESS\t1\nLOOK\tBlack\tBlue\nACH\tH07\t2026-12-08\n", out var book), Is.True);
            Assert.That(book.CardBack, Is.EqualTo(CardBack.Red), "H09 未達成なので黒は使えない");
            Assert.That(book.Table, Is.EqualTo(TableColor.Blue));
        }
    }
}
