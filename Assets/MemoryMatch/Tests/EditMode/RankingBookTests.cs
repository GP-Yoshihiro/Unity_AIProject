using System.Linq;
using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class RankingBookTests
    {
        private static RecordCategory Score => RecordCategory.Find("Solo-EASY");
        private static RecordCategory Time => RecordCategory.Find("TimeAttack-EASY");

        private static RecordEntry E(string initials, int value) => new RecordEntry(initials, value, 0, "2026-12-08");

        [Test]
        public void UT29_ThereAreSixteenCategories()
        {
            var keys = RecordCategory.All.Select(c => c.Key).ToArray();
            Assert.That(keys, Is.EqualTo(new[]
            {
                "Solo-EASY", "Solo-NORMAL", "Solo-HARD",
                "TimeAttack-EASY", "TimeAttack-NORMAL", "TimeAttack-HARD",
                "TimeLimit-EASY", "TimeLimit-NORMAL", "TimeLimit-HARD",
                "Endless",
                "VsCpu-2", "VsCpu-3", "VsCpu-4",
                "VsHuman-2", "VsHuman-3", "VsHuman-4",
            }));
            Assert.That(RecordCategory.All.Where(c => c.LowerIsBetter).Select(c => c.Mode).Distinct(), Is.EqualTo(new[] { GameMode.TimeAttack }));
        }

        [Test]
        public void UT29_CategoryIsFoundFromModeAndOption()
        {
            Assert.That(RecordCategory.For(GameMode.TimeLimit, "HARD", 1).Key, Is.EqualTo("TimeLimit-HARD"));
            Assert.That(RecordCategory.For(GameMode.Endless, "", 1).Key, Is.EqualTo("Endless"));
            Assert.That(RecordCategory.For(GameMode.VsCpu, "", 3).Key, Is.EqualTo("VsCpu-3"));
        }

        [Test]
        public void UT29_HigherScoresRankFirstAndTiesKeepTheEarlierRecordAbove()
        {
            var book = new RankingBook();
            Assert.That(book.Insert(Score, E("AAA", 500)), Is.EqualTo(1));
            Assert.That(book.Insert(Score, E("BBB", 900)), Is.EqualTo(1));
            Assert.That(book.Insert(Score, E("CCC", 500)), Is.EqualTo(3));
            Assert.That(book.Of(Score).Select(e => e.Initials), Is.EqualTo(new[] { "BBB", "AAA", "CCC" }));
        }

        [Test]
        public void UT29_ShorterTimesRankFirst()
        {
            var book = new RankingBook();
            book.Insert(Time, E("AAA", 300));
            Assert.That(book.Insert(Time, E("BBB", 250)), Is.EqualTo(1));
            Assert.That(book.Insert(Time, E("CCC", 300)), Is.EqualTo(3));
        }

        [Test]
        public void UT29_OnlyTenAreKept()
        {
            var book = new RankingBook();
            for (int i = 1; i <= 10; i++) book.Insert(Score, E("AAA", i * 100));
            Assert.That(book.Qualifies(Score, 100), Is.False, "10位と同じ値は入らない");
            Assert.That(book.Insert(Score, E("BBB", 100)), Is.EqualTo(0));
            Assert.That(book.Qualifies(Score, 101), Is.True);
            Assert.That(book.Insert(Score, E("CCC", 101)), Is.EqualTo(10));
            Assert.That(book.Of(Score).Count, Is.EqualTo(10));
            Assert.That(book.Of(Score).Last().Value, Is.EqualTo(101));
        }

        [Test]
        public void UT29_BestAndNewRecord()
        {
            var book = new RankingBook();
            Assert.That(book.Best(Score), Is.Null);
            Assert.That(book.IsNewRecord(Score, 0), Is.True, "記録がなければ新記録");
            book.Insert(Score, E("AAA", 500));
            Assert.That(book.Best(Score), Is.EqualTo(500));
            Assert.That(book.IsNewRecord(Score, 500), Is.False);
            Assert.That(book.IsNewRecord(Score, 501), Is.True);
            book.Insert(Time, E("AAA", 300));
            Assert.That(book.IsNewRecord(Time, 299), Is.True);
            Assert.That(book.IsNewRecord(Time, 301), Is.False);
        }

        [Test]
        public void UT29_CategoriesAreSeparate()
        {
            var book = new RankingBook();
            book.Insert(Score, E("AAA", 500));
            Assert.That(book.Of(RecordCategory.Find("Solo-NORMAL")), Is.Empty);
        }

        [Test]
        public void UT29_TimesAreFormatted()
        {
            Assert.That(Time.Format(287), Is.EqualTo("28.7"));
            Assert.That(Score.Format(1580), Is.EqualTo("1,580"));
        }
    }
}
