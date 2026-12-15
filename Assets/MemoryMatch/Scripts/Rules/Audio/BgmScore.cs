using System;

namespace MemoryMatch.Rules
{
    /// <summary>
    /// BGM: ヘ長調・4/4・テンポ 96・16 小節のループ（002 S3, I-11, research R7）。
    /// 上品な旋律、ピアノ風の分散和音、二分音符中心のベース。
    /// </summary>
    public static class BgmScore
    {
        public const int Bars = 16;
        public const double Bpm = 96;
        public static double Beat => 60.0 / Bpm;

        // 和音（ルートの MIDI 番号と種類）。F Dm Gm C7 / F Am Bb C7 / Dm Gm C F / Bb C7 F C7
        static readonly int[] Roots = { 53, 50, 55, 48, 53, 57, 58, 48, 50, 55, 48, 53, 58, 48, 53, 48 };
        static readonly int[][] Shapes =
        {
            Major, Minor, Minor, Dom7, Major, Minor, Major, Dom7, Minor, Minor, Major, Major, Major, Dom7, Major, Dom7,
        };
        static int[] Major => new[] { 0, 4, 7 };
        static int[] Minor => new[] { 0, 3, 7 };
        static int[] Dom7 => new[] { 0, 4, 10 };

        // 旋律: 小節ごとに (拍の位置, 長さ[拍], 和音の構成音の番号, オクターブ上げ)
        static readonly double[][] Rhythms =
        {
            new double[] { 0, 1.5, 1.5, 0.5, 2, 2 },
            new double[] { 0, 1, 1, 1, 2, 2 },
            new double[] { 0, 2, 2, 1, 3, 1 },
            new double[] { 0, 3, 3, 1 },
        };
        static readonly int[] Contour = { 2, 1, 0, 1, 2, 2, 1, 0, 1, 2, 1, 0, 2, 1, 1, 0 };

        public static int LengthSamples(int rate) => (int)Math.Round(Bars * 4 * Beat * rate);

        public static float[] Render(int rate)
        {
            var buf = new float[LengthSamples(rate)];
            double bar = 4 * Beat;
            for (int m = 0; m < Bars; m++)
            {
                double t0 = m * bar;
                int root = Roots[m];
                var shape = Shapes[m];

                // ベース: 二分音符でルートと 5 度
                Synth.Add(buf, rate, t0, 2 * Beat - 0.02, Synth.Midi(root - 12), Wave.Sine, 0.34f, attack: 0.01, decay: 1.2);
                Synth.Add(buf, rate, t0 + 2 * Beat, 2 * Beat - 0.02, Synth.Midi(root - 12 + 7), Wave.Sine, 0.3f, attack: 0.01, decay: 1.2);

                // ピアノの分散和音（アルベルティ・バス風: 低 高 中 高）
                int[] order = { 0, 2, 1, 2 };
                for (int e = 0; e < 8; e++)
                {
                    int note = root + 12 + shape[order[e % 4]];
                    Synth.Add(buf, rate, t0 + e * Beat / 2, Beat / 2 - 0.01, Synth.Midi(note), Wave.Piano, 0.11f, attack: 0.004, decay: 4);
                }

                // 旋律: 和音の構成音から、小節ごとの形で
                var r = Rhythms[m % Rhythms.Length];
                int idx = Contour[m];
                for (int k = 0; k + 1 < r.Length; k += 2)
                {
                    double at = r[k], len = r[k + 1];
                    int tone = shape[(idx + k / 2) % 3];
                    int note = root + 24 + tone;
                    while (note > 84) note -= 12;
                    while (note < 69) note += 12;
                    Synth.Add(buf, rate, t0 + at * Beat, len * Beat - 0.03, Synth.Midi(note), Wave.Piano, 0.16f, attack: 0.01, decay: 1.6);
                }
            }
            return Synth.Limit(buf, 0.8f);
        }
    }
}
