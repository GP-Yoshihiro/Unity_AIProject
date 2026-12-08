using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class RunSessionTests
    {
        [TestCase(GameMode.Solo)]
        [TestCase(GameMode.TimeAttack)]
        public void UT27_SingleBoardModesEndWhenTheBoardIsCleared(GameMode mode)
        {
            var s = new RunSession(mode, BoardSpec.Normal);
            Assert.That(s.NextSpec(), Is.SameAs(BoardSpec.Normal));
            s.OnBoardCleared(1);
            Assert.That(s.IsOver, Is.True);
            Assert.That(s.Cleared, Is.True);
            Assert.That(s.Continues, Is.False);
        }

        [Test]
        public void UT27_TimeLimitContinuesOnTheSameBoard()
        {
            var s = new RunSession(GameMode.TimeLimit, BoardSpec.Hard);
            s.OnBoardCleared(2);
            Assert.That(s.IsOver, Is.False);
            Assert.That(s.Continues, Is.True);
            Assert.That(s.Stage, Is.EqualTo(2));
            Assert.That(s.NextSpec(), Is.SameAs(BoardSpec.Hard));
            s.End();
            Assert.That(s.IsOver, Is.True);
            Assert.That(s.Cleared, Is.False);
        }

        [Test]
        public void UT27_EndlessGrowsTheBoard()
        {
            var s = new RunSession(GameMode.Endless, BoardSpec.Easy);
            Assert.That(s.NextSpec(), Is.SameAs(BoardSpec.Easy));
            s.OnBoardCleared(0);
            Assert.That(s.NextSpec(), Is.SameAs(BoardSpec.Normal));
            s.OnBoardCleared(0);
            Assert.That(s.NextSpec(), Is.SameAs(BoardSpec.Hard));
            s.OnBoardCleared(0);
            Assert.That(s.Stage, Is.EqualTo(4));
            Assert.That(s.NextSpec(), Is.SameAs(BoardSpec.Hard));
        }

        [Test]
        public void UT27_MissLimitForEachBoard()
        {
            Assert.That(new RunSession(GameMode.Solo, BoardSpec.Easy).MissLimitForBoard(), Is.Null);
            Assert.That(new RunSession(GameMode.TimeAttack, BoardSpec.Easy).MissLimitForBoard(), Is.EqualTo(0));
            Assert.That(new RunSession(GameMode.TimeLimit, BoardSpec.Easy).MissLimitForBoard(), Is.EqualTo(0));
            Assert.That(new RunSession(GameMode.VsCpu, BoardSpec.Trump, 2).MissLimitForBoard(), Is.Null);
            Assert.That(new RunSession(GameMode.Endless, BoardSpec.Easy).MissLimitForBoard(), Is.EqualTo(10));
        }

        [Test]
        public void UT27_EndlessMissesAreCountedAcrossBoardsAndRecoverOnClear()
        {
            var s = new RunSession(GameMode.Endless, BoardSpec.Easy);
            Assert.That(s.MissesLeft, Is.EqualTo(ModeRules.EndlessMisses));
            for (int i = 0; i < 8; i++) s.RecordMiss();
            Assert.That(s.MissesLeft, Is.EqualTo(2));
            s.OnBoardCleared(8);
            Assert.That(s.MissesLeft, Is.EqualTo(5));
            Assert.That(s.MissLimitForBoard(), Is.EqualTo(5));
            s.RecordMiss();
            s.OnBoardCleared(1);
            Assert.That(s.MissesLeft, Is.EqualTo(7));
            s.OnBoardCleared(0);
            s.OnBoardCleared(0);
            Assert.That(s.MissesLeft, Is.EqualTo(10), "上限は10");
        }

        [Test]
        public void UT27_NonEndlessModesHaveNoMissesLeft()
        {
            var s = new RunSession(GameMode.TimeLimit, BoardSpec.Easy);
            s.RecordMiss();
            Assert.That(s.MissesLeft, Is.EqualTo(-1));
        }

        [Test]
        public void UT27_TotalsAreAccumulated()
        {
            var s = new RunSession(GameMode.TimeLimit, BoardSpec.Easy);
            s.RecordMatch(1);
            s.RecordMatch(2);
            s.RecordMiss();
            s.RecordMatch(1);
            s.RecordMatch(4);
            s.RecordMatch(3);
            Assert.That(s.TotalPairs, Is.EqualTo(5));
            Assert.That(s.TotalMisses, Is.EqualTo(1));
            Assert.That(s.MaxCombo, Is.EqualTo(4));
        }

        [Test]
        public void UT27_CpuMatchesCountAsPairsButNotAsCombo()
        {
            var s = new RunSession(GameMode.VsCpu, BoardSpec.Trump, 2);
            s.RecordMatch(1);
            s.RecordMatch(7, human: false);
            Assert.That(s.TotalPairs, Is.EqualTo(2));
            Assert.That(s.MaxCombo, Is.EqualTo(1));
        }

        [Test]
        public void UT27_PerfectBoardIsOnlyForASoloBoardClearedWithoutMisses()
        {
            var s = new RunSession(GameMode.TimeLimit, BoardSpec.Easy);
            s.OnBoardCleared(1);
            Assert.That(s.HadPerfectBoard, Is.False);
            s.OnBoardCleared(0);
            Assert.That(s.HadPerfectBoard, Is.True);

            var v = new RunSession(GameMode.VsHuman, BoardSpec.Trump, 2);
            v.OnBoardCleared(0);
            Assert.That(v.HadPerfectBoard, Is.False);
        }

        [Test]
        public void UT27_StartsAtStageOne()
        {
            var s = new RunSession(GameMode.Endless, BoardSpec.Easy);
            Assert.That(s.Stage, Is.EqualTo(1));
            Assert.That(s.IsOver, Is.False);
            Assert.That(s.PlayerCount, Is.EqualTo(1));
        }
    }
}
