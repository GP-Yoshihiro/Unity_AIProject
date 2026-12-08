using System.Linq;
using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class SaveCodecTests
    {
        private const string Date = "2026-12-08";

        private static ProgressBook Sample()
        {
            var book = new ProgressBook();
            foreach (var c in RecordCategory.All)
            {
                for (int i = 0; i < 3; i++) book.Rankings.Insert(c, new RecordEntry("K" + (char)('A' + i) + "Y", 100 + i * 10, c.Mode == GameMode.Endless ? i + 2 : 0, Date));
            }
            book.MarkAchieved("H01", "2026-12-07");
            book.MarkAchieved("H05", Date);
            book.MarkAchieved("H04", Date); // 青い裏
            book.MarkAchieved("H08", Date); // 紫のテーブル
            book.SetLook(CardBack.Blue, TableColor.Purple);
            book.SetLastInitials("KOY");
            return book;
        }

        private static string Valid => "MMPROGRESS\t1\nLOOK\tRed\tGreen\n";

        [Test]
        public void UT31_RoundTripKeepsEverything()
        {
            var book = Sample();
            Assert.That(SaveCodec.TryDecode(SaveCodec.Encode(book), out var back), Is.True);
            foreach (var c in RecordCategory.All)
            {
                var a = book.Rankings.Of(c).Select(e => $"{e.Initials} {e.Value} {e.Stage} {e.Date}");
                var b = back.Rankings.Of(c).Select(e => $"{e.Initials} {e.Value} {e.Stage} {e.Date}");
                Assert.That(b, Is.EqualTo(a), c.Key);
            }
            Assert.That(back.Achieved, Is.EquivalentTo(book.Achieved));
            Assert.That(back.CardBack, Is.EqualTo(CardBack.Blue));
            Assert.That(back.Table, Is.EqualTo(TableColor.Purple));
            Assert.That(back.LastInitials, Is.EqualTo("KOY"));
        }

        [Test]
        public void UT31_StartsWithTheHeader()
        {
            Assert.That(SaveCodec.Encode(new ProgressBook()).Split('\n')[0], Is.EqualTo("MMPROGRESS\t1"));
        }

        [Test]
        public void UT31_RecordsAreReorderedByRank()
        {
            string text = Valid + "REC\tSolo-EASY\t2\tBBB\t500\t0\t2026-12-08\nREC\tSolo-EASY\t1\tAAA\t900\t0\t2026-12-08\n";
            Assert.That(SaveCodec.TryDecode(text, out var book), Is.True);
            Assert.That(book.Rankings.Of(RecordCategory.Find("Solo-EASY")).Select(e => e.Initials), Is.EqualTo(new[] { "AAA", "BBB" }));
        }

        [TestCase("MMPROGRESS\t2\n")]
        [TestCase("HELLO\n")]
        [TestCase("MMPROGRESS\t1\nWHAT\tx\n")]
        [TestCase("MMPROGRESS\t1\nLOOK\tRed\n")]
        [TestCase("MMPROGRESS\t1\nLOOK\tPink\tGreen\n")]
        [TestCase("MMPROGRESS\t1\nINITIALS\tab\n")]
        [TestCase("MMPROGRESS\t1\nACH\tH13\t2026-12-08\n")]
        [TestCase("MMPROGRESS\t1\nACH\tH01\tyesterday\n")]
        [TestCase("MMPROGRESS\t1\nREC\tSolo-EASY\t1\tAAA\tmany\t0\t2026-12-08\n")]
        [TestCase("MMPROGRESS\t1\nREC\tSolo-VERYHARD\t1\tAAA\t100\t0\t2026-12-08\n")]
        [TestCase("MMPROGRESS\t1\nREC\tSolo-EASY\t1\taaa\t100\t0\t2026-12-08\n")]
        [TestCase("MMPROGRESS\t1\nREC\tSolo-EASY\t11\tAAA\t100\t0\t2026-12-08\n")]
        [TestCase("MMPROGRESS\t1\nREC\tSolo-EASY\t1\tAAA\t100\t0\t2026-12-08\nREC\tSolo-EASY\t1\tBBB\t90\t0\t2026-12-08\n")]
        [TestCase("MMPROGRESS\t1\nREC\tSolo-EASY\t1\tAAA\t-5\t0\t2026-12-08\n")]
        public void UT31_AnyBrokenLineDiscardsTheWholeFile(string text)
        {
            Assert.That(SaveCodec.TryDecode(text + "ACH\tH01\t2026-12-08\n", out var book), Is.False);
            Assert.That(book.Achieved, Is.Empty);
            Assert.That(book.Rankings.Of(RecordCategory.Find("Solo-EASY")), Is.Empty);
        }

        [TestCase(null)]
        [TestCase("")]
        public void UT31_EmptyIsAnEmptyBook(string text)
        {
            Assert.That(SaveCodec.TryDecode(text, out var book), Is.False);
            Assert.That(book, Is.Not.Null);
            Assert.That(book.CardBack, Is.EqualTo(CardBack.Red));
        }

        [Test]
        public void UT31_CarriageReturnsAndBlankLinesAreAccepted()
        {
            Assert.That(SaveCodec.TryDecode("MMPROGRESS\t1\r\n\r\nACH\tH02\t2026-12-08\r\n", out var book), Is.True);
            Assert.That(book.Achieved.Keys, Is.EqualTo(new[] { "H02" }));
        }
    }
}
