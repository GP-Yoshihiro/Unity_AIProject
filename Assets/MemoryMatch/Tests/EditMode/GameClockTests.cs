using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class GameClockTests
    {
        [Test]
        public void UT28_ElapsedDoesNotMoveWhileStopped()
        {
            var c = new GameClock(ClockKind.Elapsed);
            c.Advance(3f);
            Assert.That(c.Tenths, Is.EqualTo(0));
        }

        [Test]
        public void UT28_ElapsedCountsUpInTruncatedTenths()
        {
            var c = new GameClock(ClockKind.Elapsed) { Running = true };
            c.Advance(1.25f);
            Assert.That(c.Tenths, Is.EqualTo(12));
            Assert.That(c.Text, Is.EqualTo("1.2"));
        }

        [Test]
        public void UT28_PenaltyAddsFiveSeconds()
        {
            var c = new GameClock(ClockKind.Elapsed) { Running = true };
            c.Advance(1.25f);
            c.AddPenalty();
            Assert.That(c.Tenths, Is.EqualTo(62));
        }

        [Test]
        public void UT28_ManySmallStepsAddUp()
        {
            var c = new GameClock(ClockKind.Elapsed) { Running = true };
            for (int i = 0; i < 300; i++) c.Advance(0.1f);
            Assert.That(c.Tenths, Is.InRange(299, 300));
        }

        [Test]
        public void UT28_RemainingStartsAtSixtyAndStopsAtZero()
        {
            var c = new GameClock(ClockKind.Remaining);
            Assert.That(c.Tenths, Is.EqualTo(600));
            Assert.That(c.IsTimeUp, Is.False);
            c.Running = true;
            c.Advance(59.5f);
            Assert.That(c.Tenths, Is.EqualTo(5));
            c.Advance(5f);
            Assert.That(c.Seconds, Is.EqualTo(0f));
            Assert.That(c.IsTimeUp, Is.True);
        }

        [Test]
        public void UT28_RemainingDoesNotMoveWhileStopped()
        {
            var c = new GameClock(ClockKind.Remaining) { Running = true };
            c.Advance(10f);
            c.Running = false; // 配り直し中
            c.Advance(5f);
            Assert.That(c.Tenths, Is.EqualTo(500));
        }

        [Test]
        public void UT28_BonusAddsThreeSecondsWithoutCap()
        {
            var c = new GameClock(ClockKind.Remaining);
            for (int i = 0; i < 10; i++) c.AddBonus();
            Assert.That(c.Tenths, Is.EqualTo(900));
        }

        [Test]
        public void UT28_ElapsedNeverTimesUp()
        {
            var c = new GameClock(ClockKind.Elapsed) { Running = true };
            c.Advance(1000f);
            Assert.That(c.IsTimeUp, Is.False);
        }

        [Test]
        public void UT28_FormatsTenths()
        {
            Assert.That(GameClock.Format(287), Is.EqualTo("28.7"));
            Assert.That(GameClock.Format(5), Is.EqualTo("0.5"));
        }
    }
}
