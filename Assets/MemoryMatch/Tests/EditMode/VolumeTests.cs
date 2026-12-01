using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class VolumeTests
    {
        [Test]
        public void UT23_DefaultsAreBgmFiveAndSeSeven()
        {
            var v = new VolumeSettings();
            Assert.That(v.Bgm, Is.EqualTo(5));
            Assert.That(v.Se, Is.EqualTo(7));
        }

        [Test]
        public void UT23_LevelsStayBetweenZeroAndTen()
        {
            var v = new VolumeSettings(-1, 11);
            Assert.That(v.Bgm, Is.EqualTo(0));
            Assert.That(v.Se, Is.EqualTo(10));
            v.ChangeBgm(-1);
            v.ChangeSe(1);
            Assert.That(v.Bgm, Is.EqualTo(0));
            Assert.That(v.Se, Is.EqualTo(10));
            v.ChangeBgm(3);
            v.ChangeSe(-4);
            Assert.That(v.Bgm, Is.EqualTo(3));
            Assert.That(v.Se, Is.EqualTo(6));
        }

        [TestCase(0, 0f)]
        [TestCase(5, 0.25f)]
        [TestCase(10, 1f)]
        public void UT23_GainFollowsTheSquareOfTheLevel(int level, float gain)
        {
            Assert.That(VolumeSettings.Gain(level), Is.EqualTo(gain).Within(1e-6f));
        }
    }
}
