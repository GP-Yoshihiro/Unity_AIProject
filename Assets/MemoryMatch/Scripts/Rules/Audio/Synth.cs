using System;

namespace MemoryMatch.Rules
{
    public enum Wave { Sine, Triangle, Square, Noise, Piano }

    /// <summary>実行時の波形合成（002 S6）。すべて決定的で、外部ファイルを使わない。</summary>
    public static class Synth
    {
        public static float[] Buffer(double seconds, int rate) => new float[Math.Max(1, (int)Math.Round(seconds * rate))];

        public static double Midi(double note) => 440.0 * Math.Pow(2.0, (note - 69.0) / 12.0);

        /// <summary>音を 1 つ足す。attack で立ち上がり、残りは指数的に減衰し、終わりで 0 に戻る。</summary>
        public static void Add(float[] buf, int rate, double start, double dur, double freq, Wave wave, float amp,
            double attack = 0.005, double decay = 6.0, double freqEnd = 0)
        {
            int s0 = (int)(start * rate);
            int n = (int)(dur * rate);
            if (freqEnd <= 0) freqEnd = freq;
            double phase = 0;
            uint noise = (uint)(freq * 1000) | 1u;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                if (s0 + i < 0) continue;
                double t = i / (double)rate;
                double k = i / (double)n;
                double f = freq + (freqEnd - freq) * k;
                phase += f / rate;
                double env = t < attack ? t / attack : Math.Exp(-decay * (t - attack));
                double tail = Math.Min(1.0, (n - i) / (rate * 0.01));
                double v;
                switch (wave)
                {
                    case Wave.Triangle: v = 4.0 * Math.Abs(phase - Math.Floor(phase + 0.5)) - 1.0; break;
                    case Wave.Square: v = (phase - Math.Floor(phase)) < 0.5 ? 0.6 : -0.6; break;
                    case Wave.Noise:
                        noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                        v = noise / (double)uint.MaxValue * 2.0 - 1.0;
                        break;
                    case Wave.Piano:
                        double p = 2 * Math.PI * phase;
                        v = 0.7 * Math.Sin(p) + 0.2 * Math.Sin(2 * p) * Math.Exp(-3 * t) + 0.1 * Math.Sin(3 * p) * Math.Exp(-6 * t);
                        break;
                    default: v = Math.Sin(2 * Math.PI * phase); break;
                }
                buf[s0 + i] += (float)(v * env * tail * amp);
            }
        }

        /// <summary>最大振幅を peak 以下に収める。</summary>
        public static float[] Limit(float[] buf, float peak = 0.9f)
        {
            float max = 0f;
            foreach (var x in buf) max = Math.Max(max, Math.Abs(x));
            if (max > peak)
                for (int i = 0; i < buf.Length; i++) buf[i] *= peak / max;
            return buf;
        }
    }
}
