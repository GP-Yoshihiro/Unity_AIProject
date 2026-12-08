using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class MenuLockTests
    {
        private static readonly GameMode[] ModeLines =
        {
            GameMode.Solo, GameMode.TimeAttack, GameMode.TimeLimit, GameMode.Endless, GameMode.VsCpu, GameMode.VsHuman,
        };

        private static MenuState AtLine(int line, UnlockSet unlocks = null)
        {
            var m = new MenuState(null, unlocks);
            for (int i = 0; i < line; i++) m.Move(0, 1);
            return m;
        }

        [Test]
        public void UT25_NothingIsLockedByDefault()
        {
            for (int i = 0; i < ModeLines.Length; i++)
            {
                var m = AtLine(i);
                m.Move(1, 0);
                m.Move(1, 0);
                Assert.That(m.IsLocked, Is.False, $"line {i}");
            }
        }

        [Test]
        public void UT25_LockedModesAndDifficultiesShowTheirCondition()
        {
            var none = Unlocks.From(new string[0]);
            var m = new MenuState(null, none);
            Assert.That(m.IsLocked, Is.False, "CLASSIC EASY は最初から遊べる");
            m.Move(1, 0);
            Assert.That(m.IsLocked, Is.True, "NORMAL は未解放");
            Assert.That(m.LockReason, Is.EqualTo("クラシックをクリアで解放"));
            m.Move(-1, 0);
            m.Move(0, 1);
            Assert.That(m.IsLocked, Is.True, "TIME ATTACK は未解放");
            Assert.That(m.LockReason, Is.EqualTo("クラシックをクリアで解放"));
            m.Move(0, 1);
            m.Move(0, 1);
            Assert.That(m.LockReason, Is.EqualTo("クラシック HARD をクリアで解放"));
            m.Move(0, 1);
            Assert.That(m.IsLocked, Is.False, "VS CPU は最初から遊べる");
            m.Move(0, 1);
            Assert.That(m.IsLocked, Is.False, "VS PLAYERS は最初から遊べる");
            m.Move(0, 1);
            Assert.That(m.IsLocked, Is.False, "画面の行に鍵はない");
        }

        [Test]
        public void UT25_DifficultyUnlockIsSharedByAllSoloModes()
        {
            var m = AtLine(1, Unlocks.From(new[] { "H01" }));
            Assert.That(m.IsLocked, Is.False, "TIME ATTACK EASY");
            m.Move(1, 0);
            Assert.That(m.IsLocked, Is.False, "TIME ATTACK NORMAL");
            m.Move(1, 0);
            Assert.That(m.IsLocked, Is.True, "TIME ATTACK HARD");
        }

        [Test]
        public void UT25_LookRowsCycleOnlyThroughUnlockedChoicesAndStopAtEnds()
        {
            var m = AtLine(8, Unlocks.From(new[] { "H04", "H09" }));
            Assert.That(m.Row, Is.EqualTo(MenuRow.CardBack));
            Assert.That(m.CardBack, Is.EqualTo(CardBack.Red));
            m.Move(1, 0);
            Assert.That(m.CardBack, Is.EqualTo(CardBack.Blue));
            m.Move(1, 0);
            Assert.That(m.CardBack, Is.EqualTo(CardBack.Black), "金は未解放なので飛ばす");
            m.Move(1, 0);
            Assert.That(m.CardBack, Is.EqualTo(CardBack.Black));
            m.Move(0, 1);
            m.Move(1, 0);
            Assert.That(m.Table, Is.EqualTo(TableColor.Green), "テーブルは緑しかない");
        }
    }
}
