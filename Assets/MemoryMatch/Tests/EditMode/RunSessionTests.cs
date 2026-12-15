using System.Linq;
using MemoryMatch.Rules;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // セッション（モードごとの終わり方・時間・盤面の切り替え）。001 M5/M6/D1〜D3/B1/B4/B7/B8, 003 A/T/N
    public class RunSessionTests
    {
        static RunSession Start(RunMode mode, Difficulty d = Difficulty.Easy, int players = 2, int seed = 3) =>
            new RunSession(new RunConfig(mode, d, players), new SeedSource(seed));

        /// <summary>盤面の答えを使ってペアを 1 組そろえる。</summary>
        static void MatchOne(RunSession s)
        {
            var g = s.Game;
            for (int i = 0; i < g.Cards.Length; i++)
            {
                if (g.Cards[i].State != CardState.Down) continue;
                for (int j = i + 1; j < g.Cards.Length; j++)
                {
                    if (g.Cards[j].State == CardState.Down && g.Cards[i].Face.Pairs(g.Cards[j].Face))
                    {
                        s.PressAt(i);
                        s.PressAt(j);
                        return;
                    }
                }
            }
        }

        /// <summary>違う 2 枚をめくってミスし、戻せるなら戻す。</summary>
        static void MissOne(RunSession s, bool hide = true)
        {
            var g = s.Game;
            int a = -1, b = -1;
            for (int i = 0; i < g.Cards.Length && b < 0; i++)
            {
                if (g.Cards[i].State != CardState.Down) continue;
                if (a < 0) { a = i; continue; }
                if (!g.Cards[a].Face.Pairs(g.Cards[i].Face)) b = i;
            }
            s.PressAt(a);
            s.PressAt(b);
            if (hide && g.HidePending) s.Press();
        }

        static void ClearBoard(RunSession s)
        {
            while (s.Game.Phase == GamePhase.Playing) MatchOne(s);
        }

        [TestCase(Difficulty.Easy, 4, 3, 5)]
        [TestCase(Difficulty.Normal, 4, 4, 10)]
        [TestCase(Difficulty.Hard, 6, 4, 20)]
        public void D1_D2_ClassicLayoutAndMissLimit(Difficulty d, int cols, int rows, int limit)
        {
            var s = Start(RunMode.Classic, d);
            Assert.AreEqual(cols, s.Game.Layout.Cols);
            Assert.AreEqual(rows, s.Game.Layout.Rows);
            Assert.IsTrue(s.Game.Cards.All(c => !c.Face.IsTrump));
            for (int i = 0; i < limit - 1; i++) MissOne(s);
            Assert.IsFalse(s.Finished);
            MissOne(s, hide: false);
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(SessionEnd.GameOver, s.End);
        }

        [Test]
        public void D2_ClassicClear()
        {
            var s = Start(RunMode.Classic, Difficulty.Normal);
            ClearBoard(s);
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(SessionEnd.Cleared, s.End);
            Assert.IsTrue(s.Result().Cleared);
        }

        [Test]
        public void M6_D3_RestartKeepsConfigWithNewDealAndZeroState()
        {
            var rng = new SeedSource(9);
            var cfg = new RunConfig(RunMode.Classic, Difficulty.Hard, 2);
            var s = new RunSession(cfg, rng);
            MatchOne(s);
            MissOne(s);
            var before = string.Join(",", s.Game.Cards.Select(c => c.Face.PairKey));
            var r = new RunSession(cfg, rng);
            Assert.AreEqual(24, r.Game.Cards.Length);
            Assert.AreEqual(0, r.Game.Seats[0].Score + r.Game.Seats[0].Misses + r.Game.Seats[0].Pairs + r.Game.Seats[0].Combo);
            Assert.AreEqual(0, r.Game.Cursor);
            Assert.AreNotEqual(before, string.Join(",", r.Game.Cards.Select(c => c.Face.PairKey)));
        }

        [Test]
        public void B1_VsCpuSeatsAreOneHumanAndCpus()
        {
            var s = Start(RunMode.VsCpu, players: 4);
            CollectionAssert.AreEqual(new[] { false, true, true, true }, s.Game.Seats.Select(x => x.IsCpu).ToArray());
            CollectionAssert.AreEqual(new[] { "P1", "CPU 1", "CPU 2", "CPU 3" }, s.Game.Seats.Select(x => x.Name).ToArray());
            var h = Start(RunMode.VsHuman, players: 3);
            CollectionAssert.AreEqual(new[] { "P1", "P2", "P3" }, h.Game.Seats.Select(x => x.Name).ToArray());
            Assert.IsTrue(h.Game.Seats.All(x => !x.IsCpu));
        }

        [Test]
        public void B8_VersusUsesTrumpAndEndsAfter26Pairs()
        {
            var s = Start(RunMode.VsHuman, players: 2);
            Assert.AreEqual(52, s.Game.Cards.Length);
            Assert.AreEqual(13, s.Game.Layout.Cols);
            Assert.IsTrue(s.Game.Cards.All(c => c.Face.IsTrump));
            for (int i = 0; i < 25; i++) MatchOne(s);
            Assert.IsFalse(s.Finished);
            MatchOne(s);
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(SessionEnd.Completed, s.End);
            Assert.AreEqual(26, s.Game.Seats.Sum(x => x.Pairs));
        }

        [Test]
        public void B4_RanksByFinalScore()
        {
            var s = Start(RunMode.VsHuman, players: 3);
            MatchOne(s);
            MissOne(s); // P1 → P2
            MatchOne(s); MatchOne(s);
            MissOne(s); // P2 → P3
            while (!s.Finished) { MatchOne(s); }
            var res = s.Result();
            var scores = s.Game.Seats.Select(x => x.Score).ToArray();
            CollectionAssert.AreEqual(Standings.Rank(scores), res.Ranks);
        }

        [Test]
        public void TA_A1_A3_ClockFromGoPenaltyAndStopOnLastPair()
        {
            var s = Start(RunMode.TimeAttack);
            s.Tick(1.0);
            Assert.AreEqual(0.0, s.DisplayTime, 1e-9, "GO の前は進まない");
            s.ClockRunning = true;
            s.Tick(2.0);
            Assert.AreEqual(2.0, s.DisplayTime, 1e-9);
            MissOne(s);
            Assert.AreEqual(7.0, s.DisplayTime, 1e-9);
            Assert.IsFalse(s.Finished, "ミスでゲームオーバーにならない");
            for (int i = 0; i < 30; i++) MissOne(s);
            Assert.IsFalse(s.Finished);
            ClearBoard(s);
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(SessionEnd.Cleared, s.End);
            double t = s.DisplayTime;
            s.Tick(5.0);
            Assert.AreEqual(t, s.DisplayTime, 1e-9, "最後の成立で止まる");
            Assert.AreEqual(31, s.Result().Misses);
            Assert.AreEqual((int)System.Math.Floor(t * 10 + 1e-6), s.Result().TimeTenths);
        }

        [Test]
        public void TL_T1_T2_StartsAt60AndMatchAddsThree()
        {
            var s = Start(RunMode.TimeLimit, Difficulty.Normal);
            Assert.AreEqual(16, s.Game.Cards.Length);
            Assert.AreEqual(60.0, s.DisplayTime, 1e-9);
            s.ClockRunning = true;
            s.Tick(10.0);
            MatchOne(s);
            Assert.AreEqual(53.0, s.DisplayTime, 1e-9);
            MissOne(s);
            Assert.AreEqual(53.0, s.DisplayTime, 1e-9, "ミスで時間は減らない");
        }

        [Test]
        public void TL_T3_RedealSameLayoutKeepsComboAndScore()
        {
            var s = Start(RunMode.TimeLimit);
            s.ClockRunning = true;
            ClearBoard(s);
            Assert.IsTrue(s.AwaitingNextBoard);
            Assert.IsFalse(s.Finished);
            Assert.IsFalse(s.ClockRunning, "配り直しの間は止まる");
            int combo = s.Game.Seats[0].Combo, score = s.Game.Seats[0].Score;
            s.StartNextBoard();
            Assert.IsFalse(s.AwaitingNextBoard);
            Assert.AreEqual(12, s.Game.Cards.Length);
            Assert.IsTrue(s.Game.Cards.All(c => c.State == CardState.Down));
            Assert.AreEqual(combo, s.Game.Seats[0].Combo);
            Assert.AreEqual(score, s.Game.Seats[0].Score);
            s.ClockRunning = true;
            MatchOne(s);
            Assert.AreEqual(combo + 1, s.Game.Seats[0].Combo);
            Assert.AreEqual(7, s.Result().TotalPairs);
        }

        [Test]
        public void TL_T4_TimeUpEndsImmediatelyEvenWithMissShown()
        {
            var s = Start(RunMode.TimeLimit);
            s.ClockRunning = true;
            MatchOne(s);
            MissOne(s, hide: false);
            Assert.IsTrue(s.Game.HidePending);
            s.Tick(62.9);
            Assert.IsFalse(s.Finished);
            s.Tick(0.2);
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(SessionEnd.TimeUp, s.End);
            Assert.AreEqual(0.0, s.DisplayTime, 1e-9);
            Assert.IsEmpty(s.Press());
            Assert.AreEqual(1, s.Result().TotalPairs);
        }

        [Test]
        public void TL_T4_HalfFlippedCardNotCounted()
        {
            var s = Start(RunMode.TimeLimit);
            s.ClockRunning = true;
            s.PressAt(0);
            s.Tick(61);
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(0, s.Result().TotalPairs);
        }

        [Test]
        public void N1_N2_EndlessStagesGrowAndCarryScore()
        {
            var s = Start(RunMode.Endless);
            Assert.AreEqual(1, s.Stage);
            Assert.AreEqual(12, s.Game.Cards.Length);
            ClearBoard(s);
            Assert.IsTrue(s.AwaitingNextBoard);
            int score = s.Game.Seats[0].Score;
            s.StartNextBoard();
            Assert.AreEqual(2, s.Stage);
            Assert.AreEqual(16, s.Game.Cards.Length);
            Assert.AreEqual(score, s.Game.Seats[0].Score);
            ClearBoard(s); s.StartNextBoard();
            Assert.AreEqual(24, s.Game.Cards.Length);
            ClearBoard(s); s.StartNextBoard();
            Assert.AreEqual(4, s.Stage);
            Assert.AreEqual(24, s.Game.Cards.Length);
        }

        [Test]
        public void N3_EndlessMissesRecoverAndGameOver()
        {
            var s = Start(RunMode.Endless);
            Assert.AreEqual(10, s.MissesLeft);
            for (int i = 0; i < 9; i++) MissOne(s);
            Assert.AreEqual(1, s.MissesLeft);
            ClearBoard(s);
            Assert.AreEqual(4, s.MissesLeft, "残り 1 でクリア → 回復してから次へ");
            s.StartNextBoard();
            MissOne(s);
            ClearBoard(s);
            Assert.AreEqual(6, s.MissesLeft);
            s.StartNextBoard();
            ClearBoard(s);
            Assert.AreEqual(9, s.MissesLeft);
            s.StartNextBoard();
            ClearBoard(s);
            Assert.AreEqual(10, s.MissesLeft, "上限 10");
            s.StartNextBoard();
            for (int i = 0; i < 9; i++) MissOne(s);
            Assert.IsFalse(s.Finished);
            MissOne(s, hide: false);
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(SessionEnd.GameOver, s.End);
            Assert.AreEqual(5, s.Result().Stage);
        }

        [Test]
        public void PerfectBoardIsPerBoard()
        {
            var s = Start(RunMode.Endless);
            MissOne(s);
            ClearBoard(s);
            Assert.IsFalse(s.Result().PerfectBoard);
            s.StartNextBoard();
            ClearBoard(s);
            Assert.IsTrue(s.Result().PerfectBoard);
        }

        [Test]
        public void SessionEventsForTimeChanges()
        {
            var ta = Start(RunMode.TimeAttack);
            ta.ClockRunning = true;
            ta.PressAt(0);
            int other = Enumerable.Range(1, 11).First(i => !ta.Game.Cards[i].Face.Pairs(ta.Game.Cards[0].Face));
            Assert.IsTrue(ta.PressAt(other).Any(e => e.Kind == GameEventKind.TimePenalty && e.Gained == 5));

            var tl = Start(RunMode.TimeLimit);
            tl.ClockRunning = true;
            tl.PressAt(0);
            int mate = Enumerable.Range(1, 11).First(i => tl.Game.Cards[i].Face.Pairs(tl.Game.Cards[0].Face));
            Assert.IsTrue(tl.PressAt(mate).Any(e => e.Kind == GameEventKind.TimeBonus && e.Gained == 3));
        }
    }
}
