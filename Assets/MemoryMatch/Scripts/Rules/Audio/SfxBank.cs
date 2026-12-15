using System;

namespace MemoryMatch.Rules
{
    /// <summary>002 S1 の出来事ごとの効果音と、003 の通知音。</summary>
    public enum Sfx
    {
        Cursor, Flip, Hide, Deal, Match, Miss, Turn, Ready, Go, Tick, Reveal, Fanfare, GameOver,
        MenuMove, MenuSelect, Locked, VolumeCheck, Achievement,
    }

    public static class SfxBank
    {
        /// <summary>成立音の基音。段階 1 で C5、以後 2 半音ずつ上がる（002 S2）。</summary>
        public static double MatchFrequency(int tier) => Synth.Midi(72 + 2 * (ComboTier.Tier(tier) - 1));

        /// <summary>成立音に重ねる和音の層の数。</summary>
        public static int MatchLayers(int tier) => ComboTier.Tier(tier);

        static readonly int[] MatchChord = { 0, 4, 7, 12, 16 };

        public static float[] Render(Sfx id, int tier, int rate)
        {
            float[] b;
            switch (id)
            {
                case Sfx.Cursor:
                    b = Synth.Buffer(0.05, rate);
                    Synth.Add(b, rate, 0, 0.05, 880, Wave.Sine, 0.3f, decay: 40);
                    break;
                case Sfx.MenuMove:
                    b = Synth.Buffer(0.06, rate);
                    Synth.Add(b, rate, 0, 0.06, 660, Wave.Triangle, 0.35f, decay: 30);
                    break;
                case Sfx.MenuSelect:
                    b = Synth.Buffer(0.2, rate);
                    Synth.Add(b, rate, 0, 0.08, 660, Wave.Triangle, 0.4f, decay: 20);
                    Synth.Add(b, rate, 0.07, 0.13, 990, Wave.Triangle, 0.4f, decay: 15);
                    break;
                case Sfx.Locked:
                    b = Synth.Buffer(0.22, rate);
                    Synth.Add(b, rate, 0, 0.1, 150, Wave.Square, 0.35f, decay: 8);
                    Synth.Add(b, rate, 0.11, 0.11, 140, Wave.Square, 0.35f, decay: 8);
                    break;
                case Sfx.VolumeCheck:
                    b = Synth.Buffer(0.12, rate);
                    Synth.Add(b, rate, 0, 0.12, 1046.5, Wave.Sine, 0.45f, decay: 18);
                    break;
                case Sfx.Flip:
                    b = Synth.Buffer(0.08, rate);
                    Synth.Add(b, rate, 0, 0.04, 3000, Wave.Noise, 0.25f, decay: 60);
                    Synth.Add(b, rate, 0, 0.08, 1200, Wave.Sine, 0.25f, decay: 30, freqEnd: 800);
                    break;
                case Sfx.Hide:
                    b = Synth.Buffer(0.09, rate);
                    Synth.Add(b, rate, 0, 0.05, 2000, Wave.Noise, 0.2f, decay: 50);
                    Synth.Add(b, rate, 0, 0.09, 700, Wave.Sine, 0.25f, decay: 25, freqEnd: 480);
                    break;
                case Sfx.Deal:
                    b = Synth.Buffer(0.04, rate);
                    Synth.Add(b, rate, 0, 0.03, 5000, Wave.Noise, 0.12f, decay: 90);
                    Synth.Add(b, rate, 0, 0.04, 1600, Wave.Sine, 0.08f, decay: 70);
                    break;
                case Sfx.Match:
                {
                    int t = ComboTier.Tier(tier);
                    double f = MatchFrequency(t);
                    b = Synth.Buffer(0.4 + 0.06 * t, rate);
                    for (int i = 0; i < MatchLayers(t); i++)
                        Synth.Add(b, rate, i * 0.035, 0.3 + 0.06 * t, f * Math.Pow(2, MatchChord[i] / 12.0), Wave.Triangle, 0.32f, decay: 7);
                    Synth.Add(b, rate, 0, 0.12, f * 2, Wave.Sine, 0.15f, decay: 25);
                    break;
                }
                case Sfx.Miss:
                    b = Synth.Buffer(0.32, rate);
                    Synth.Add(b, rate, 0, 0.14, 247, Wave.Square, 0.25f, decay: 10);
                    Synth.Add(b, rate, 0.15, 0.17, 208, Wave.Square, 0.25f, decay: 10);
                    break;
                case Sfx.Turn:
                    b = Synth.Buffer(0.3, rate);
                    Synth.Add(b, rate, 0, 0.18, 784, Wave.Triangle, 0.35f, decay: 12);
                    Synth.Add(b, rate, 0.1, 0.2, 988, Wave.Triangle, 0.35f, decay: 12);
                    break;
                case Sfx.Ready:
                    b = Synth.Buffer(0.22, rate);
                    Synth.Add(b, rate, 0, 0.22, 523.25, Wave.Sine, 0.45f, decay: 8);
                    break;
                case Sfx.Go:
                    b = Synth.Buffer(0.4, rate);
                    Synth.Add(b, rate, 0, 0.4, 1046.5, Wave.Sine, 0.4f, decay: 6);
                    Synth.Add(b, rate, 0, 0.4, 784, Wave.Triangle, 0.3f, decay: 6);
                    break;
                case Sfx.Tick:
                    b = Synth.Buffer(0.025, rate);
                    Synth.Add(b, rate, 0, 0.025, 1500, Wave.Sine, 0.12f, decay: 80);
                    break;
                case Sfx.Reveal:
                    b = Synth.Buffer(0.3, rate);
                    Synth.Add(b, rate, 0, 0.3, 440, Wave.Triangle, 0.35f, decay: 8);
                    Synth.Add(b, rate, 0, 0.3, 659.25, Wave.Triangle, 0.25f, decay: 8);
                    break;
                case Sfx.Fanfare:
                {
                    b = Synth.Buffer(1.5, rate);
                    int[] notes = { 72, 76, 79, 84 };
                    for (int i = 0; i < notes.Length; i++)
                        Synth.Add(b, rate, i * 0.11, 0.3, Synth.Midi(notes[i]), Wave.Triangle, 0.35f, decay: 6);
                    foreach (var n in new[] { 72, 76, 79, 84 })
                        Synth.Add(b, rate, 0.45, 1.05, Synth.Midi(n), Wave.Piano, 0.25f, decay: 2.5);
                    break;
                }
                case Sfx.GameOver:
                {
                    b = Synth.Buffer(1.0, rate);
                    int[] notes = { 67, 63, 60 };
                    for (int i = 0; i < notes.Length; i++)
                        Synth.Add(b, rate, i * 0.25, 0.45, Synth.Midi(notes[i]), Wave.Triangle, 0.35f, decay: 4);
                    break;
                }
                default: // Achievement
                    b = Synth.Buffer(0.6, rate);
                    Synth.Add(b, rate, 0, 0.5, 1318.5, Wave.Sine, 0.3f, decay: 6);
                    Synth.Add(b, rate, 0.08, 0.5, 1760, Wave.Sine, 0.3f, decay: 6);
                    break;
            }
            return Synth.Limit(b);
        }
    }
}
