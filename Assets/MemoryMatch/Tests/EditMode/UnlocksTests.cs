using System.Linq;
using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class UnlocksTests
    {
        [Test]
        public void UT33_InitiallyOnlyTheBasicsAreOpen()
        {
            var u = Unlocks.From(new string[0]);
            Assert.That(u.IsModeOpen(GameMode.Solo), Is.True);
            Assert.That(u.IsModeOpen(GameMode.VsCpu), Is.True);
            Assert.That(u.IsModeOpen(GameMode.VsHuman), Is.True);
            Assert.That(u.IsModeOpen(GameMode.TimeAttack), Is.False);
            Assert.That(u.IsModeOpen(GameMode.TimeLimit), Is.False);
            Assert.That(u.IsModeOpen(GameMode.Endless), Is.False);
            Assert.That(u.IsDifficultyOpen(0), Is.True);
            Assert.That(u.IsDifficultyOpen(1), Is.False);
            Assert.That(u.IsDifficultyOpen(2), Is.False);
            Assert.That(u.IsOpen(CardBack.Red), Is.True);
            Assert.That(u.IsOpen(TableColor.Green), Is.True);
            Assert.That(new[] { CardBack.Blue, CardBack.Gold, CardBack.Black }.Any(u.IsOpen), Is.False);
            Assert.That(new[] { TableColor.Red, TableColor.Blue, TableColor.Purple }.Any(u.IsOpen), Is.False);
            Assert.That(u.Items, Is.Empty);
        }

        [TestCase("H01", new[] { Unlockable.Normal, Unlockable.TimeAttack })]
        [TestCase("H02", new[] { Unlockable.Hard, Unlockable.TimeLimit })]
        [TestCase("H03", new[] { Unlockable.Endless })]
        [TestCase("H04", new[] { Unlockable.BackBlue })]
        [TestCase("H05", new[] { Unlockable.TableRed })]
        [TestCase("H06", new[] { Unlockable.BackGold })]
        [TestCase("H07", new[] { Unlockable.TableBlue })]
        [TestCase("H08", new[] { Unlockable.TablePurple })]
        [TestCase("H09", new[] { Unlockable.BackBlack })]
        [TestCase("H10", new Unlockable[0])]
        [TestCase("H11", new Unlockable[0])]
        [TestCase("H12", new Unlockable[0])]
        public void UT33_EachAchievementOpensItsRewards(string id, Unlockable[] expected)
        {
            Assert.That(Unlocks.From(new[] { id }).Items, Is.EquivalentTo(expected));
        }

        [Test]
        public void UT33_RewardsMapToModesDifficultiesAndLooks()
        {
            var u = Unlocks.From(new[] { "H01", "H02", "H04", "H08" });
            Assert.That(u.IsModeOpen(GameMode.TimeAttack), Is.True);
            Assert.That(u.IsModeOpen(GameMode.TimeLimit), Is.True);
            Assert.That(u.IsModeOpen(GameMode.Endless), Is.False);
            Assert.That(u.IsDifficultyOpen(1), Is.True);
            Assert.That(u.IsDifficultyOpen(2), Is.True);
            Assert.That(u.IsOpen(CardBack.Blue), Is.True);
            Assert.That(u.IsOpen(CardBack.Gold), Is.False);
            Assert.That(u.IsOpen(TableColor.Purple), Is.True);
        }

        [Test]
        public void UT33_AllOpensEverything()
        {
            Assert.That(Unlocks.All.IsModeOpen(GameMode.Endless), Is.True);
            Assert.That(Unlocks.All.IsDifficultyOpen(2), Is.True);
            Assert.That(Unlocks.All.IsOpen(CardBack.Black), Is.True);
            Assert.That(Unlocks.All.Items.Count(), Is.EqualTo(System.Enum.GetValues(typeof(Unlockable)).Length));
        }

        [Test]
        public void UT33_ReasonsComeFromTheAchievement()
        {
            Assert.That(Unlocks.ReasonFor(Unlockable.Hard), Is.EqualTo("クラシック NORMAL をクリアで解放"));
            Assert.That(Unlocks.ReasonFor(Unlockable.TableBlue), Is.EqualTo("タイムアタック EASY を30.0秒以内にクリアで解放"));
        }

        [Test]
        public void UT33_UnknownIdsAreIgnored()
        {
            Assert.That(Unlocks.From(new[] { "H99" }).Items, Is.Empty);
        }
    }
}
