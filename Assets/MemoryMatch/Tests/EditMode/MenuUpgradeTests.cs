using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class MenuUpgradeTests
    {
        private static readonly GameMode[] ModeLines =
        {
            GameMode.Solo, GameMode.TimeAttack, GameMode.TimeLimit, GameMode.Endless, GameMode.VsCpu, GameMode.VsHuman,
        };

        private static readonly MenuRow[] RowLines =
        {
            MenuRow.Ranking, MenuRow.Achievements, MenuRow.CardBack, MenuRow.Table, MenuRow.Bgm, MenuRow.Se,
        };

        private static MenuState AtLine(int line)
        {
            var m = new MenuState();
            for (int i = 0; i < line; i++) m.Move(0, 1);
            return m;
        }

        [Test]
        public void UT25_LinesAreModesThenScreensThenLookThenVolume()
        {
            for (int i = 0; i < ModeLines.Length; i++)
            {
                var m = AtLine(i);
                Assert.That(m.Row, Is.EqualTo(MenuRow.Mode), $"line {i}");
                Assert.That(m.Mode, Is.EqualTo(ModeLines[i]), $"line {i}");
            }
            for (int i = 0; i < RowLines.Length; i++)
            {
                var m = AtLine(ModeLines.Length + i);
                Assert.That(m.Row, Is.EqualTo(RowLines[i]), $"line {ModeLines.Length + i}");
                Assert.That(m.Mode, Is.EqualTo(GameMode.VsHuman), $"line {ModeLines.Length + i}");
            }
        }

        [Test]
        public void UT25_StopsAtBothEnds()
        {
            var m = new MenuState();
            m.Move(0, -1);
            Assert.That(m.Mode, Is.EqualTo(GameMode.Solo));
            m = AtLine(20);
            Assert.That(m.Row, Is.EqualTo(MenuRow.Se));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void UT25_TimedModesChooseDifficulty(int line)
        {
            var m = AtLine(line);
            Assert.That(m.Spec, Is.SameAs(BoardSpec.Easy));
            m.Move(1, 0);
            Assert.That(m.Spec, Is.SameAs(BoardSpec.Normal));
            Assert.That(m.DifficultyName, Is.EqualTo("NORMAL"));
            Assert.That(m.PlayerCount, Is.EqualTo(1));
        }

        [Test]
        public void UT25_EndlessHasNoDifficulty()
        {
            var m = AtLine(3);
            Assert.That(m.HasDifficulty, Is.False);
            m.Move(1, 0);
            Assert.That(m.DifficultyName, Is.EqualTo(""));
            m.Move(0, -1);
            Assert.That(m.Spec, Is.SameAs(BoardSpec.Easy), "Endless の左右は難易度を変えない");
            Assert.That(m.PlayerCount, Is.EqualTo(1));
        }

        [Test]
        public void UT25_VersusChoosesPlayers()
        {
            var m = AtLine(4);
            m.Move(1, 0);
            m.Move(1, 0);
            m.Move(1, 0);
            Assert.That(m.PlayerCount, Is.EqualTo(4));
            Assert.That(m.Spec, Is.SameAs(BoardSpec.Trump));
            Assert.That(m.IsCpu(1), Is.True);
        }

        [Test]
        public void UT25_ScreenAndLookRowsDoNotChangeModeOptions()
        {
            var m = new MenuState();
            m.Move(1, 0); // NORMAL
            for (int i = 0; i < 6; i++) m.Move(0, 1); // Ranking
            m.Move(1, 0);
            m.Move(0, 1); // Achievements
            m.Move(1, 0);
            for (int i = 0; i < 7; i++) m.Move(0, -1);
            Assert.That(m.Mode, Is.EqualTo(GameMode.Solo));
            Assert.That(m.Spec, Is.SameAs(BoardSpec.Normal));
        }
    }
}
