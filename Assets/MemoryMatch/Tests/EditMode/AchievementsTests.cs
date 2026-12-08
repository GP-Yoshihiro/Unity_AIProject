using System.Linq;
using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class AchievementsTests
    {
        private static bool Has(PlayResult r, string id) => Achievements.Evaluate(r).Any(a => a.Id == id);

        private static PlayResult Solo(GameMode mode = GameMode.Solo, string difficulty = "EASY", bool cleared = true) => new PlayResult
        {
            Mode = mode, Difficulty = difficulty, Cleared = cleared,
        };

        private static PlayResult VsCpu(params int[] ranks) => new PlayResult
        {
            Mode = GameMode.VsCpu, PlayerCount = ranks.Length, Ranks = ranks, Scores = new int[ranks.Length],
            IsCpu = Enumerable.Range(0, ranks.Length).Select(p => p > 0).ToArray(),
        };

        [Test]
        public void UT32_ThereAreTwelveAchievements()
        {
            Assert.That(Achievements.All.Select(a => a.Id), Is.EqualTo(Enumerable.Range(1, 12).Select(i => $"H{i:00}")));
            Assert.That(Achievements.All.All(a => a.Name != "" && a.Condition != ""), Is.True);
        }

        [TestCase("EASY", true)]
        [TestCase("NORMAL", true)]
        [TestCase("HARD", true)]
        public void UT32_H01_AnyClassicClear(string difficulty, bool expected)
        {
            Assert.That(Has(Solo(difficulty: difficulty), "H01"), Is.EqualTo(expected));
            Assert.That(Has(Solo(difficulty: difficulty, cleared: false), "H01"), Is.False);
            Assert.That(Has(Solo(GameMode.TimeAttack, difficulty), "H01"), Is.False, "クラシックだけ");
        }

        [Test]
        public void UT32_H02_H03_NeedTheirDifficulty()
        {
            Assert.That(Has(Solo(difficulty: "NORMAL"), "H02"), Is.True);
            Assert.That(Has(Solo(difficulty: "EASY"), "H02"), Is.False);
            Assert.That(Has(Solo(difficulty: "HARD"), "H03"), Is.True);
            Assert.That(Has(Solo(difficulty: "NORMAL"), "H03"), Is.False);
        }

        [Test]
        public void UT32_H04_PerfectBoardOnlyInSolo()
        {
            var r = Solo(GameMode.TimeLimit, cleared: false);
            Assert.That(Has(r, "H04"), Is.False);
            r.HadPerfectBoard = true;
            Assert.That(Has(r, "H04"), Is.True);
            var v = VsCpu(1, 2);
            v.HadPerfectBoard = true;
            Assert.That(Has(v, "H04"), Is.False);
        }

        [Test]
        public void UT32_H05_H06_ComboInAnyMode()
        {
            var r = VsCpu(2, 1);
            r.MaxCombo = 4;
            Assert.That(Has(r, "H05"), Is.False);
            r.MaxCombo = 5;
            Assert.That(Has(r, "H05"), Is.True);
            Assert.That(Has(r, "H06"), Is.False);
            r.MaxCombo = 9;
            Assert.That(Has(r, "H06"), Is.False);
            r.MaxCombo = 10;
            Assert.That(Has(r, "H06"), Is.True);
        }

        [Test]
        public void UT32_H07_TimeAttackEasyWithinThirtySeconds()
        {
            var r = Solo(GameMode.TimeAttack);
            r.Tenths = 300;
            Assert.That(Has(r, "H07"), Is.True);
            r.Tenths = 301;
            Assert.That(Has(r, "H07"), Is.False);
            var normal = Solo(GameMode.TimeAttack, "NORMAL");
            normal.Tenths = 100;
            Assert.That(Has(normal, "H07"), Is.False);
        }

        [Test]
        public void UT32_H08_FifteenPairsInTimeLimit()
        {
            var r = Solo(GameMode.TimeLimit, cleared: false);
            r.TotalPairs = 14;
            Assert.That(Has(r, "H08"), Is.False);
            r.TotalPairs = 15;
            Assert.That(Has(r, "H08"), Is.True);
        }

        [Test]
        public void UT32_H09_EndlessStageFive()
        {
            var r = Solo(GameMode.Endless, "", false);
            r.Stage = 4;
            Assert.That(Has(r, "H09"), Is.False);
            r.Stage = 5;
            Assert.That(Has(r, "H09"), Is.True);
        }

        [Test]
        public void UT32_H10_H11_WinAgainstCpu()
        {
            Assert.That(Has(VsCpu(1, 1), "H10"), Is.True, "同率1位も含む");
            Assert.That(Has(VsCpu(2, 1), "H10"), Is.False);
            Assert.That(Has(VsCpu(1, 2, 3, 4), "H11"), Is.True);
            Assert.That(Has(VsCpu(1, 1, 3, 4), "H11"), Is.False, "単独1位だけ");
            Assert.That(Has(VsCpu(1, 2, 3), "H11"), Is.False, "4人だけ");
            var human = VsCpu(1, 2, 3, 4);
            human.Mode = GameMode.VsHuman;
            Assert.That(Has(human, "H10"), Is.False);
        }

        [Test]
        public void UT32_H12_IsNotFromTheResult()
        {
            var r = Solo();
            r.MaxCombo = 99;
            Assert.That(Has(r, "H12"), Is.False);
        }
    }
}
