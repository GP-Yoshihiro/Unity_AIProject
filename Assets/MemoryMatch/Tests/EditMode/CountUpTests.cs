using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class CountUpTests
    {
        [Test]
        public void UT19_CountsTowardTheTargetWithoutOvershooting()
        {
            var c = new CountUp(0);
            c.SetTarget(100);
            c.Advance(0.25f);
            Assert.That(c.Shown, Is.GreaterThan(0).And.LessThan(100));
            c.Advance(0.25f);
            Assert.That(c.Shown, Is.EqualTo(100));
            c.Advance(1f);
            Assert.That(c.Shown, Is.EqualTo(100));
            Assert.That(c.IsCounting, Is.False);
        }

        [TestCase(10)]
        [TestCase(500)]
        [TestCase(5000)]
        public void UT19_CatchesUpInHalfASecondWhateverTheGap(int target)
        {
            var c = new CountUp(0);
            c.SetTarget(target);
            c.Advance(0.49f);
            Assert.That(c.IsCounting, Is.True);
            c.Advance(0.02f);
            Assert.That(c.Shown, Is.EqualTo(target));
        }

        [Test]
        public void UT19_RisingOnlyWhenTheValueGoesUp()
        {
            var c = new CountUp(100);
            c.SetTarget(150);
            Assert.That(c.Rising, Is.True);
            c.Advance(1f);
            c.SetTarget(140);
            Assert.That(c.Rising, Is.False);
            c.Advance(0.25f);
            Assert.That(c.Shown, Is.GreaterThan(140).And.LessThan(150));
            c.Advance(0.25f);
            Assert.That(c.Shown, Is.EqualTo(140));
        }

        [Test]
        public void UT19_SnapJumpsToTheTarget()
        {
            var c = new CountUp(0);
            c.SetTarget(300);
            c.Snap();
            Assert.That(c.Shown, Is.EqualTo(300));
            Assert.That(c.IsCounting, Is.False);
        }

        [Test]
        public void UT19_SameTargetDoesNotRestart()
        {
            var c = new CountUp(0);
            c.SetTarget(100);
            c.Advance(0.25f);
            int shown = c.Shown;
            c.SetTarget(100);
            Assert.That(c.Shown, Is.EqualTo(shown));
            c.Advance(0.25f);
            Assert.That(c.Shown, Is.EqualTo(100));
        }
    }
}
