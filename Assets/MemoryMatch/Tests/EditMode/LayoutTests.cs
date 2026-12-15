using MemoryMatch.Rules;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // 001 D1: 難易度ごとの枚数と並び
    public class LayoutTests
    {
        [TestCase(Difficulty.Easy, 4, 3, 6)]
        [TestCase(Difficulty.Normal, 4, 4, 8)]
        [TestCase(Difficulty.Hard, 6, 4, 12)]
        public void DifficultyHasTableLayout(Difficulty d, int cols, int rows, int pairs)
        {
            var layout = Layout.ForDifficulty(d);
            Assert.AreEqual(cols, layout.Cols);
            Assert.AreEqual(rows, layout.Rows);
            Assert.AreEqual(pairs, layout.Pairs);
        }
    }
}
