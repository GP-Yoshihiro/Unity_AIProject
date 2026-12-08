using System;
using System.Linq;
using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class SynthTests
    {
        private const int Rate = 22050;

        private static float Rms(float[] s) => (float)Math.Sqrt(s.Sum(x => (double)x * x) / s.Length);

        [Test]
        public void UT21_ThereAreSixteenSounds()
        {
            Assert.That(Enum.GetValues(typeof(SoundId)).Length, Is.EqualTo(19)); // 003: Typing・Unlock・Locked を追加
        }

        [Test]
        public void UT21_EverySoundIsShortAndWithinRange([Values] SoundId id)
        {
            var s = Synth.Render(id, 1, Rate);
            Assert.That(s.Length, Is.GreaterThan(0).And.LessThanOrEqualTo(Rate * 2));
            Assert.That(s.Max(x => Math.Abs(x)), Is.LessThanOrEqualTo(1f));
            Assert.That(Rms(s), Is.GreaterThan(0.001f), "無音ではない");
        }

        [Test]
        public void UT21_EverySoundStartsAndEndsQuietly([Values] SoundId id)
        {
            var s = Synth.Render(id, 5, Rate);
            Assert.That(Math.Abs(s[0]), Is.LessThan(0.02f));
            Assert.That(Math.Abs(s[s.Length - 1]), Is.LessThan(0.02f));
        }

        [Test]
        public void UT21_MatchPitchRisesWithEachLevel()
        {
            for (int level = 1; level < EffectLevel.Max; level++)
            {
                Assert.That(Synth.MatchBaseFrequency(level + 1), Is.GreaterThan(Synth.MatchBaseFrequency(level)));
            }
        }

        [Test]
        public void UT21_MatchGetsThickerFromLevelThree()
        {
            Assert.That(Synth.MatchVoices(1), Is.EqualTo(Synth.MatchVoices(2)));
            Assert.That(Synth.MatchVoices(3), Is.GreaterThan(Synth.MatchVoices(2)));
            Assert.That(Synth.MatchVoices(5), Is.GreaterThanOrEqualTo(Synth.MatchVoices(4)));
            float e2 = Synth.Render(SoundId.Match, 2, Rate).Sum(x => x * x);
            float e3 = Synth.Render(SoundId.Match, 3, Rate).Sum(x => x * x);
            Assert.That(e3, Is.GreaterThan(e2));
        }

        [Test]
        public void UT21_EverydaySoundsAreQuieterThanTheWinFanfare()
        {
            float win = Rms(Synth.Render(SoundId.Win, 1, Rate)) * Synth.Render(SoundId.Win, 1, Rate).Length;
            foreach (var id in new[] { SoundId.Cursor, SoundId.Flip, SoundId.Deal, SoundId.Tick })
            {
                var s = Synth.Render(id, 1, Rate);
                Assert.That(Rms(s) * s.Length, Is.LessThan(win / 4f), id.ToString());
            }
        }
    }
}
