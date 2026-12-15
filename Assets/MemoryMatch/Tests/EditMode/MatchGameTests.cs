using System.Collections.Generic;
using System.Linq;
using MemoryMatch.Rules;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // 001 M1〜M5, A1〜A3, B2/B3/B6 の盤面上の判定
    public class MatchGameTests
    {
        // 4×3 の並び: 0 1 2 3 / 4 5 6 7 / 8 9 10 11。ペアは (0,1)(2,3)(4,5)(6,7)(8,9)(10,11)
        static Card[] Ordered() => Enumerable.Range(0, 12).Select(i => new Card(Face.Symbol(i / 2))).ToArray();

        static MatchGame Solo(int? missLimit = 5) =>
            new MatchGame(Ordered(), new Layout(4, 3), new[] { new Seat("P1", false) }, missLimit);

        static MatchGame Versus(int players) =>
            new MatchGame(Ordered(), new Layout(4, 3),
                Enumerable.Range(0, players).Select(i => new Seat("P" + (i + 1), false)).ToArray(), null);

        static void Pick(MatchGame g, int index) => g.PressAt(index);

        [Test]
        public void M1_InitialState()
        {
            var g = Solo();
            Assert.IsTrue(g.Cards.All(c => c.State == CardState.Down));
            Assert.AreEqual(0, g.Seats[0].Pairs);
            Assert.AreEqual(0, g.Seats[0].Misses);
            Assert.AreEqual(0, g.Seats[0].Score);
            Assert.AreEqual(GamePhase.Playing, g.Phase);
            Assert.AreEqual(0, g.Cursor);
        }

        [Test]
        public void CursorStopsAtEdges()
        {
            var g = Solo();
            Assert.IsFalse(g.Move(-1, 0));
            Assert.IsFalse(g.Move(0, -1));
            g.Move(1, 0); g.Move(1, 0); g.Move(1, 0);
            Assert.AreEqual(3, g.Cursor);
            Assert.IsFalse(g.Move(1, 0));
            g.Move(0, 1); g.Move(0, 1);
            Assert.AreEqual(11, g.Cursor);
            Assert.IsFalse(g.Move(0, 1));
        }

        [Test]
        public void M2_FlipOneThenTwo_ThirdNotFlipped()
        {
            var g = Solo();
            var ev = g.Press();
            Assert.AreEqual(CardState.Up, g.Cards[0].State);
            Assert.AreEqual(1, g.Cards.Count(c => c.State != CardState.Down));
            Assert.AreEqual(GameEventKind.Flipped, ev[0].Kind);
            Pick(g, 2);
            Assert.IsTrue(g.HidePending);
            g.Move(1, 0);
            g.Press();
            Assert.AreEqual(0, g.Cards.Count(c => c.State == CardState.Up), "3 枚目はめくれず、戻すだけ");
        }

        [Test]
        public void M3_Match()
        {
            var g = Solo();
            Pick(g, 0);
            var ev = g.PressAt(1);
            Assert.AreEqual(CardState.Matched, g.Cards[0].State);
            Assert.AreEqual(CardState.Matched, g.Cards[1].State);
            Assert.AreEqual(1, g.Seats[0].Pairs);
            Assert.AreEqual(100, g.Seats[0].Score);
            var m = ev.Single(e => e.Kind == GameEventKind.Matched);
            Assert.AreEqual(1, m.Combo);
            Assert.AreEqual(100, m.Gained);
        }

        [Test]
        public void M3_MissPenaltyAndHideOnNextSpace()
        {
            var g = Solo();
            Pick(g, 0); Pick(g, 1);
            Pick(g, 2);
            var ev = g.PressAt(4);
            Assert.AreEqual(1, g.Seats[0].Misses);
            Assert.AreEqual(90, g.Seats[0].Score);
            Assert.IsTrue(ev.Any(e => e.Kind == GameEventKind.Missed));
            Assert.AreEqual(CardState.Up, g.Cards[2].State);
            Assert.AreEqual(CardState.Up, g.Cards[4].State);
            var hide = g.Press();
            Assert.AreEqual(CardState.Down, g.Cards[2].State);
            Assert.AreEqual(CardState.Down, g.Cards[4].State);
            Assert.IsTrue(hide.Any(e => e.Kind == GameEventKind.Hidden));
            Assert.IsFalse(g.HidePending);
        }

        [Test]
        public void ScoreNeverBelowZero()
        {
            var g = Solo();
            Pick(g, 0); Pick(g, 2);
            Assert.AreEqual(0, g.Seats[0].Score);
        }

        [Test]
        public void M4_PressingFaceUpOrMatchedDoesNothing()
        {
            var g = Solo();
            Pick(g, 0); Pick(g, 1);
            Assert.IsEmpty(g.PressAt(0));
            Pick(g, 2);
            Assert.IsEmpty(g.PressAt(2), "1 枚目自身は 2 枚目に選べない");
            Assert.AreEqual(CardState.Up, g.Cards[2].State);
            Assert.AreEqual(0, g.Seats[0].Misses);
        }

        [Test]
        public void M5_ClearOnLastPair()
        {
            var g = Solo();
            List<GameEvent> last = null;
            for (int i = 0; i < 12; i += 2) { Pick(g, i); last = g.PressAt(i + 1); }
            Assert.AreEqual(GamePhase.BoardComplete, g.Phase);
            Assert.IsTrue(last.Any(e => e.Kind == GameEventKind.BoardComplete));
            Assert.IsFalse(g.HidePending);
            Assert.IsEmpty(g.PressAt(0));
            var c = g.Cursor;
            Assert.IsFalse(g.Move(-1, 0));
            Assert.AreEqual(c, g.Cursor, "終了後はカーソルも動かない");
        }

        [Test]
        public void M5_GameOverOnMissLimitKeepsLastTwoUp()
        {
            var g = Solo(5);
            for (int i = 0; i < 4; i++) { Pick(g, 0); Pick(g, 2); g.Press(); }
            Pick(g, 0);
            var ev = g.PressAt(2);
            Assert.AreEqual(5, g.Seats[0].Misses);
            Assert.AreEqual(GamePhase.MissedOut, g.Phase);
            Assert.AreEqual(CardState.Up, g.Cards[0].State);
            Assert.AreEqual(CardState.Up, g.Cards[2].State);
            Assert.IsFalse(g.HidePending);
            Assert.IsTrue(ev.Any(e => e.Kind == GameEventKind.MissedOut));
            Assert.IsEmpty(g.Press());
        }

        [Test]
        public void A1_ComboMultiplierCappedAtFive()
        {
            var g = Solo(null);
            var gains = new int[6];
            for (int i = 0; i < 6; i++)
            {
                Pick(g, i * 2);
                gains[i] = g.PressAt(i * 2 + 1).Single(e => e.Kind == GameEventKind.Matched).Gained;
            }
            CollectionAssert.AreEqual(new[] { 100, 200, 300, 400, 500, 500 }, gains);
            Assert.AreEqual(6, g.Seats[0].Combo);
            Assert.AreEqual(6, g.Seats[0].MaxCombo);
        }

        [Test]
        public void A2_MissResetsComboFlatPenalty()
        {
            var g = Solo(null);
            Pick(g, 0); Pick(g, 1);
            Pick(g, 2); Pick(g, 3);
            Pick(g, 4); Pick(g, 6);
            Assert.AreEqual(0, g.Seats[0].Combo);
            Assert.AreEqual(290, g.Seats[0].Score);
            g.Press();
            Pick(g, 4);
            Assert.AreEqual(100, g.PressAt(5).Single(e => e.Kind == GameEventKind.Matched).Gained);
        }

        [Test]
        public void B2_MatchGoesToCurrentSeatWhoContinues()
        {
            var g = Versus(2);
            Pick(g, 0); Pick(g, 1);
            Assert.AreEqual(0, g.Cards[0].Owner);
            Assert.AreEqual(1, g.Seats[0].Pairs);
            Assert.AreEqual(0, g.Turn);
        }

        [Test]
        public void B3_MissPassesTurnAfterHiding()
        {
            var g = Versus(2);
            Pick(g, 0); Pick(g, 2);
            Assert.AreEqual(0, g.Turn, "戻すまでは同じ手番");
            var ev = g.Press();
            Assert.AreEqual(1, g.Turn);
            Assert.IsTrue(ev.Any(e => e.Kind == GameEventKind.TurnChanged && e.Seat == 1));
            Pick(g, 0); Pick(g, 2); g.Press();
            Assert.AreEqual(0, g.Turn, "最後の人の次は 1 人目");
        }

        [Test]
        public void B6_AllSeatsGetTurns()
        {
            var g = Versus(4);
            var seen = new List<int> { g.Turn };
            for (int i = 0; i < 4; i++) { Pick(g, 0); Pick(g, 2); g.Press(); seen.Add(g.Turn); }
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 0 }, seen);
        }

        [Test]
        public void VersusHasNoMissLimit()
        {
            var g = Versus(2);
            for (int i = 0; i < 30; i++) { Pick(g, 0); Pick(g, 2); g.Press(); }
            Assert.AreEqual(GamePhase.Playing, g.Phase);
        }

        [Test]
        public void StopEndsImmediatelyAndBlocksInput()
        {
            var g = Solo(null);
            Pick(g, 0);
            g.Stop();
            Assert.AreEqual(GamePhase.Stopped, g.Phase);
            Assert.IsEmpty(g.PressAt(1));
            Assert.AreEqual(0, g.Seats[0].Pairs);
        }
    }
}
