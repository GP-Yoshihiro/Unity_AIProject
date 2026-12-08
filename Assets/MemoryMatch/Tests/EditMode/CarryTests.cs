using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class CarryTests
    {
        // EASY: 0,0,1,1,2,2,...。カード0と2はミス、0と1は成立
        private static int[] Deck => new[] { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5 };

        private static void Pick(MemoryLogic logic, int index)
        {
            logic.MoveCursor(index % logic.Spec.Columns - logic.Cursor % logic.Spec.Columns, index / logic.Spec.Columns - logic.Cursor / logic.Spec.Columns);
            logic.PressSpace();
        }

        private static void Miss(MemoryLogic logic)
        {
            if (logic.Phase == GamePhase.ShowingMiss) logic.PressSpace();
            Pick(logic, 0);
            Pick(logic, 2);
        }

        [Test]
        public void UT26_MissLimitZeroMeansNoGameOver()
        {
            var logic = new MemoryLogic(Deck, 1, BoardSpec.Easy, missLimit: 0);
            for (int i = 0; i < 30; i++) Miss(logic);
            Assert.That(logic.Misses, Is.EqualTo(30));
            Assert.That(logic.Phase, Is.EqualTo(GamePhase.ShowingMiss));
            Assert.That(logic.MissLimit, Is.EqualTo(0));
        }

        [Test]
        public void UT26_MissLimitCanBeReplaced()
        {
            var logic = new MemoryLogic(Deck, 1, BoardSpec.Easy, missLimit: 3);
            Miss(logic);
            Miss(logic);
            Assert.That(logic.Phase, Is.EqualTo(GamePhase.ShowingMiss));
            Miss(logic);
            Assert.That(logic.Phase, Is.EqualTo(GamePhase.GameOver));
        }

        [Test]
        public void UT26_OmittedMissLimitUsesTheBoard()
        {
            var logic = new MemoryLogic(Deck, 1, BoardSpec.Easy);
            Assert.That(logic.MissLimit, Is.EqualTo(BoardSpec.Easy.MissLimit));
            for (int i = 0; i < 5; i++) Miss(logic);
            Assert.That(logic.Phase, Is.EqualTo(GamePhase.GameOver));
        }

        [Test]
        public void UT26_CarriedScoreAndComboContinue()
        {
            var logic = new MemoryLogic(Deck, 1, BoardSpec.Easy, missLimit: 0);
            logic.Carry(500, 4);
            Assert.That(logic.Score, Is.EqualTo(500));
            Assert.That(logic.Combo, Is.EqualTo(4));
            Pick(logic, 0);
            Pick(logic, 1);
            Assert.That(logic.Score, Is.EqualTo(1000), "5連続目なので +500");
            Assert.That(logic.Combo, Is.EqualTo(5));
        }

        [Test]
        public void UT26_TimeUpEndsTheGameAndKeepsFaceUpCards()
        {
            var logic = new MemoryLogic(Deck, 1, BoardSpec.Easy, missLimit: 0);
            Pick(logic, 0);
            Pick(logic, 2);
            logic.TimeUp();
            Assert.That(logic.Phase, Is.EqualTo(GamePhase.GameOver));
            Assert.That(logic.FaceAt(0), Is.EqualTo(CardFace.Up));
            Assert.That(logic.FaceAt(2), Is.EqualTo(CardFace.Up));
        }

        [Test]
        public void UT26_TimeUpAfterTheEndDoesNothing()
        {
            var logic = new MemoryLogic(Deck, 1, BoardSpec.Easy);
            for (int i = 0; i < 12; i += 2)
            {
                Pick(logic, i);
                Pick(logic, i + 1);
            }
            Assert.That(logic.Phase, Is.EqualTo(GamePhase.Cleared));
            logic.TimeUp();
            Assert.That(logic.Phase, Is.EqualTo(GamePhase.Cleared));
        }
    }
}
