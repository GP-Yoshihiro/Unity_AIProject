using System;
using System.Linq;
using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class JazzLoopTests
    {
        private const int Rate = 22050;

        [Test]
        public void UT22_LengthIsSixteenBarsAtOneHundredFourBpm()
        {
            var s = JazzLoop.Render(Rate);
            int expected = (int)Math.Round(JazzLoop.Bars * 4 * 60.0 / JazzLoop.Bpm * Rate);
            Assert.That(JazzLoop.Bars, Is.EqualTo(16));
            Assert.That(JazzLoop.Bpm, Is.EqualTo(104));
            Assert.That(s.Length, Is.EqualTo(expected));
        }

        [Test]
        public void UT22_StaysWithinRangeAndIsNotSilent()
        {
            var s = JazzLoop.Render(Rate);
            Assert.That(s.Max(x => Math.Abs(x)), Is.LessThanOrEqualTo(1f));
            Assert.That(s.Average(x => Math.Abs(x)), Is.GreaterThan(0.01f));
        }

        [Test]
        public void UT22_LoopSeamIsQuiet()
        {
            var s = JazzLoop.Render(Rate);
            Assert.That(s.Take(32).Max(x => Math.Abs(x)), Is.LessThan(0.05f));
            Assert.That(s.Skip(s.Length - 32).Max(x => Math.Abs(x)), Is.LessThan(0.05f));
        }

        [Test]
        public void UT22_SameRateGivesTheSameLoop()
        {
            Assert.That(JazzLoop.Render(Rate), Is.EqualTo(JazzLoop.Render(Rate)));
        }
    }
}
