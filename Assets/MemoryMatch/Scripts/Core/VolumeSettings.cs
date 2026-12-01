using System;

namespace MemoryMatch.Core
{
    /// <summary>BGM と効果音の音量（0〜10の11段階）。</summary>
    public sealed class VolumeSettings
    {
        public const int Max = 10;
        public const int DefaultBgm = 5;
        public const int DefaultSe = 7;

        public VolumeSettings(int bgm = DefaultBgm, int se = DefaultSe)
        {
            Bgm = Clamp(bgm);
            Se = Clamp(se);
        }

        public int Bgm { get; private set; }
        public int Se { get; private set; }

        public void ChangeBgm(int dx) => Bgm = Clamp(Bgm + dx);
        public void ChangeSe(int dx) => Se = Clamp(Se + dx);

        /// <summary>耳の感じ方に寄せた倍率。0 は完全に無音。</summary>
        public static float Gain(int level)
        {
            float k = Clamp(level) / (float)Max;
            return k * k;
        }

        private static int Clamp(int level) => Math.Clamp(level, 0, Max);
    }
}
