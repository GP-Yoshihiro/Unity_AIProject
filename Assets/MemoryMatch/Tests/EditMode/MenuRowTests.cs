using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class MenuRowTests
    {
        private static MenuState AtRow(int downs)
        {
            var m = new MenuState();
            for (int i = 0; i < downs; i++) m.Move(0, 1);
            return m;
        }

        [Test]
        public void UT24_VolumeRowsFollowTheModesAndStopAtTheEnd()
        {
            var m = new MenuState();
            Assert.That(m.Row, Is.EqualTo(MenuRow.Mode));
            m = AtRow(10);
            Assert.That(m.Row, Is.EqualTo(MenuRow.Bgm));
            m.Move(0, 1);
            Assert.That(m.Row, Is.EqualTo(MenuRow.Se));
            m.Move(0, 1);
            Assert.That(m.Row, Is.EqualTo(MenuRow.Se));
        }

        [Test]
        public void UT24_ModeStaysVsHumanOnTheVolumeRows()
        {
            var m = AtRow(11);
            Assert.That(m.Mode, Is.EqualTo(GameMode.VsHuman));
            Assert.That(m.Spec, Is.SameAs(BoardSpec.Trump));
        }

        [Test]
        public void UT24_LeftRightOnVolumeRowsOnlyChangesVolume()
        {
            var m = AtRow(4);
            m.Move(1, 0); // VS CPU 3人
            for (int i = 0; i < 6; i++) m.Move(0, 1); // BGM（003: 間にランキングなどの行が入った）
            m.Move(1, 0);
            m.Move(1, 0);
            Assert.That(m.Volume.Bgm, Is.EqualTo(VolumeSettings.DefaultBgm + 2));
            Assert.That(m.Volume.Se, Is.EqualTo(VolumeSettings.DefaultSe));
            m.Move(0, 1); // SE
            m.Move(-1, 0);
            Assert.That(m.Volume.Se, Is.EqualTo(VolumeSettings.DefaultSe - 1));
            for (int i = 0; i < 6; i++) m.Move(0, -1);
            Assert.That(m.Mode, Is.EqualTo(GameMode.VsHuman));
            Assert.That(m.PlayerCount, Is.EqualTo(3));
        }

        [Test]
        public void UT24_SoloDifficultyIsKeptAcrossVolumeRows()
        {
            var m = new MenuState();
            m.Move(1, 0); // NORMAL
            for (int i = 0; i < 11; i++) m.Move(0, 1);
            m.Move(1, 0);
            for (int i = 0; i < 11; i++) m.Move(0, -1);
            Assert.That(m.Mode, Is.EqualTo(GameMode.Solo));
            Assert.That(m.Spec, Is.SameAs(BoardSpec.Normal));
        }

        [Test]
        public void UT24_UpFromBgmReturnsToTheVsHumanRow()
        {
            var m = AtRow(6); // 003: VS PLAYERS の下はランキングの行
            m.Move(0, -1);
            Assert.That(m.Row, Is.EqualTo(MenuRow.Mode));
            Assert.That(m.Mode, Is.EqualTo(GameMode.VsHuman));
        }

        [Test]
        public void UT24_StartsWithSavedVolumes()
        {
            var m = new MenuState(new VolumeSettings(2, 9));
            Assert.That(m.Volume.Bgm, Is.EqualTo(2));
            Assert.That(m.Volume.Se, Is.EqualTo(9));
        }
    }
}
