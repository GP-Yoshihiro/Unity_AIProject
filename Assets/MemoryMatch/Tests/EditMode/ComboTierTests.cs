using MemoryMatch.Rules;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // 001 E1: 段階は min(n,5)。段階が上がるほど粒・文字・揺れ・閃光が必ず増える
    public class ComboTierTests
    {
        [TestCase(1, 1)]
        [TestCase(4, 4)]
        [TestCase(5, 5)]
        [TestCase(9, 5)]
        public void TierIsCappedAtFive(int combo, int tier) => Assert.AreEqual(tier, ComboTier.Tier(combo));

        [Test]
        public void EveryQuantityStrictlyIncreases()
        {
            for (int t = 1; t < 5; t++)
            {
                Assert.Less(ComboTier.Particles(t), ComboTier.Particles(t + 1));
                Assert.Less(ComboTier.TextScale(t), ComboTier.TextScale(t + 1));
                Assert.Less(ComboTier.Shake(t), ComboTier.Shake(t + 1));
                Assert.Less(ComboTier.Flash(t), ComboTier.Flash(t + 1));
            }
            Assert.LessOrEqual(ComboTier.Flash(5), 0.35f, "閃光は弱いもの");
        }

        [Test]
        public void ComboLabelFromSecondMatch()
        {
            Assert.AreEqual("", ComboTier.Label(1));
            Assert.AreEqual("2 COMBO!", ComboTier.Label(2));
            Assert.AreEqual("7 COMBO!", ComboTier.Label(7));
        }

        [Test]
        public void CountUpInterpolatesAndEnds()
        {
            var c = new CountUp(0);
            c.SetTarget(500);
            Assert.AreEqual(0, c.Value);
            c.Advance(CountUp.Duration / 2);
            Assert.That(c.Value, Is.GreaterThan(0).And.LessThan(500));
            c.Advance(CountUp.Duration);
            Assert.AreEqual(500, c.Value);
            Assert.IsTrue(c.Rising == false);
            c.SetTarget(490);
            c.Advance(CountUp.Duration);
            Assert.AreEqual(490, c.Value, "減るときは数え下がる");
        }
    }
}
