using MemoryMatch.Rules;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // 001 B1/D1, 002 S4, 003 FR-001, R3, L2, L4, SC-004
    public class MenuAndInputTests
    {
        static Progress AllOpen()
        {
            var p = new Progress();
            foreach (var id in new[] { "H01", "H02", "H03", "H04", "H05", "H06", "H07", "H08", "H09" }) p.Achieved[id] = "2026-12-15";
            return p;
        }

        [Test]
        public void RowsInOrderAndStopAtEnds()
        {
            var m = new MenuModel(new Progress(), 5, 7);
            Assert.AreEqual(MenuRow.Classic, m.Row);
            Assert.IsFalse(m.Up());
            for (int i = 0; i < 20; i++) m.Down();
            Assert.AreEqual(MenuRow.Se, m.Row);
            Assert.AreEqual(12, MenuModel.Rows.Length);
            CollectionAssert.AreEqual(new[]
            {
                MenuRow.Classic, MenuRow.TimeAttack, MenuRow.TimeLimit, MenuRow.Endless, MenuRow.VsCpu, MenuRow.VsHuman,
                MenuRow.Ranking, MenuRow.Achievements, MenuRow.CardBack, MenuRow.Table, MenuRow.Bgm, MenuRow.Se,
            }, MenuModel.Rows);
        }

        [Test]
        public void SoloLeftRightIsDifficultyVersusIsPlayers()
        {
            var m = new MenuModel(AllOpen(), 5, 7);
            m.Right(); m.Right(); m.Right();
            Assert.AreEqual(Difficulty.Hard, m.Difficulty);
            var a = m.Confirm();
            Assert.AreEqual(MenuActionKind.Start, a.Kind);
            Assert.AreEqual(new RunConfig(RunMode.Classic, Difficulty.Hard, 2).Difficulty, a.Config.Difficulty);
            while (m.Row != MenuRow.VsCpu) m.Down();
            Assert.AreEqual(2, m.Players);
            m.Left();
            Assert.AreEqual(2, m.Players, "端で止まる");
            m.Right(); m.Right(); m.Right();
            Assert.AreEqual(4, m.Players);
            var v = m.Confirm();
            Assert.AreEqual(RunMode.VsCpu, v.Config.Mode);
            Assert.AreEqual(4, v.Config.Players);
        }

        [Test]
        public void L2_LockedModeAndDifficultyCannotStart()
        {
            var m = new MenuModel(new Progress(), 5, 7);
            m.Right();
            Assert.AreEqual(Difficulty.Normal, m.Difficulty, "鍵を見せるため選択はできる");
            Assert.AreEqual("クラシックをクリアで解放", m.LockText());
            Assert.AreEqual(MenuActionKind.Locked, m.Confirm().Kind);
            m.Left();
            Assert.IsNull(m.LockText());
            Assert.AreEqual(MenuActionKind.Start, m.Confirm().Kind);
            m.Down();
            Assert.AreEqual(MenuRow.TimeAttack, m.Row);
            Assert.AreEqual(MenuActionKind.Locked, m.Confirm().Kind);
            Assert.IsNotNull(m.LockText());
        }

        [Test]
        public void EndlessHasNoDifficulty()
        {
            var m = new MenuModel(AllOpen(), 5, 7);
            while (m.Row != MenuRow.Endless) m.Down();
            Assert.IsFalse(m.Right());
            Assert.AreEqual(RunMode.Endless, m.Confirm().Config.Mode);
        }

        [Test]
        public void L4_AppearanceCyclesOnlyUnlocked()
        {
            var p = new Progress();
            p.Achieved["H06"] = "2026-12-15";
            var m = new MenuModel(p, 5, 7);
            while (m.Row != MenuRow.CardBack) m.Down();
            Assert.IsTrue(m.Right());
            Assert.AreEqual(CardBack.Gold, p.Back);
            Assert.IsFalse(m.Right());
            m.Left();
            Assert.AreEqual(CardBack.Red, p.Back);
            m.Down();
            Assert.IsFalse(m.Right(), "テーブルは緑だけ");
        }

        [Test]
        public void S4_VolumeElevenSteps()
        {
            var m = new MenuModel(new Progress(), 5, 7);
            while (m.Row != MenuRow.Bgm) m.Down();
            for (int i = 0; i < 20; i++) m.Right();
            Assert.AreEqual(10, m.Bgm);
            for (int i = 0; i < 20; i++) m.Left();
            Assert.AreEqual(0, m.Bgm);
            m.Down();
            m.Left();
            Assert.AreEqual(6, m.Se);
            Assert.AreEqual(0f, Volume.Gain(0));
            Assert.AreEqual(1f, Volume.Gain(10));
            Assert.Less(Volume.Gain(5), 0.5f);
            Assert.AreEqual(5, Volume.DefaultBgm);
            Assert.AreEqual(7, Volume.DefaultSe);
        }

        [Test]
        public void SelectionSurvivesReload()
        {
            var a = new MenuModel(AllOpen(), 5, 7);
            a.Right(); a.Right();
            while (a.Row != MenuRow.VsHuman) a.Down();
            a.Right();
            var b = new MenuModel(AllOpen(), 5, 7);
            b.CopySelection(a);
            Assert.AreEqual(MenuRow.VsHuman, b.Row);
            Assert.AreEqual(Difficulty.Hard, b.Difficulty);
            Assert.AreEqual(3, b.Players);
        }

        [Test]
        public void RankingAndAchievementsRowsOpenScreens()
        {
            var m = new MenuModel(new Progress(), 5, 7);
            while (m.Row != MenuRow.Ranking) m.Down();
            Assert.AreEqual(MenuActionKind.OpenRanking, m.Confirm().Kind);
            m.Down();
            Assert.AreEqual(MenuActionKind.OpenAchievements, m.Confirm().Kind);
        }

        [Test]
        public void R3_InitialsEntry()
        {
            var e = new InitialsEntry("ABC");
            Assert.AreEqual("ABC", e.Text);
            Assert.AreEqual(0, e.Position);
            e.Down();
            Assert.AreEqual("ZBC", e.Text, "A の前は Z（循環）");
            e.Up();
            e.Up();
            Assert.AreEqual("BBC", e.Text);
            e.Right(); e.Right(); e.Right();
            Assert.AreEqual(2, e.Position, "端で止まる");
            e.Up();
            Assert.AreEqual("BBD", e.Text);
            e.Left();
            Assert.AreEqual(1, e.Position);
            Assert.AreEqual("AAA", new InitialsEntry(null).Text);
            Assert.AreEqual("AAA", new InitialsEntry("a1").Text);
        }

        [Test]
        public void SC004_AnyInitialsWithinThirtyOperations()
        {
            // 押し続けは 1 操作と数える: 1 文字につき最大で押し続け 1 回＋微調整
            int worst = 0;
            for (char target = 'A'; target <= 'Z'; target++)
                worst = System.Math.Max(worst, InitialsEntry.Operations('A', target));
            Assert.LessOrEqual(worst * 3 + 2 + 1, 30);
        }

        [Test]
        public void KeyRepeatPulses()
        {
            var k = new KeyRepeat();
            Assert.AreEqual(1, k.Update(true, 0.016f));
            Assert.AreEqual(0, k.Update(true, 0.3f));
            int pulses = k.Update(true, 0.05f) + k.Update(true, 0.06f) + k.Update(true, 0.06f);
            Assert.GreaterOrEqual(pulses, 2);
            Assert.AreEqual(0, k.Update(false, 0.016f));
            Assert.AreEqual(1, k.Update(true, 0.016f));
        }
    }
}
