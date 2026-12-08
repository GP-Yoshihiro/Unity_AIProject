using System;

namespace MemoryMatch.Core
{
    public enum SoundId { Cursor, Flip, TurnBack, Deal, Match, Miss, Turn, Ready, Go, Tick, Reveal, Win, Lose, MenuMove, MenuSelect, VolumeCheck, Typing, Unlock, Locked }

    public enum Wave { Sine, Triangle, Square, Noise }

    /// <summary>効果音の波形を実行時に作る。音声ファイルは使わない。</summary>
    public static class Synth
    {
        // コンボ段階ごとの成立音の基音（ド・レ・ミ・ソ・ド）
        private static readonly int[] MatchNotes = { 72, 74, 76, 79, 84 };

        public static float MatchBaseFrequency(int level) => Midi(MatchNotes[Math.Clamp(level, 1, EffectLevel.Max) - 1]);

        /// <summary>成立音で同時に鳴る音の数。段階3から和音が重なる。</summary>
        public static int MatchVoices(int level) => level >= 5 ? 5 : level >= 3 ? 4 : 1;

        public static float Midi(float note) => 440f * (float)Math.Pow(2.0, (note - 69f) / 12f);

        public static float[] Render(SoundId id, int level, int sampleRate)
        {
            var b = new Buffer(sampleRate);
            switch (id)
            {
                case SoundId.Cursor: b.Tone(0f, 0.04f, Midi(84), Wave.Sine, 0.12f); break;
                case SoundId.MenuMove: b.Tone(0f, 0.05f, Midi(79), Wave.Sine, 0.2f); break;
                case SoundId.MenuSelect:
                    b.Tone(0f, 0.08f, Midi(76), Wave.Sine, 0.3f);
                    b.Tone(0.07f, 0.14f, Midi(83), Wave.Sine, 0.3f);
                    break;
                case SoundId.VolumeCheck: b.Tone(0f, 0.14f, Midi(79), Wave.Triangle, 0.4f); break;
                case SoundId.Typing: b.Tone(0f, 0.04f, Midi(86), Wave.Triangle, 0.15f); break;
                case SoundId.Unlock:
                    b.Tone(0f, 0.1f, Midi(79), Wave.Triangle, 0.25f);
                    b.Tone(0.08f, 0.1f, Midi(84), Wave.Triangle, 0.25f);
                    b.Tone(0.16f, 0.3f, Midi(88), Wave.Sine, 0.25f);
                    break;
                case SoundId.Locked:
                    b.Tone(0f, 0.08f, Midi(55), Wave.Square, 0.1f);
                    b.Tone(0.07f, 0.1f, Midi(54), Wave.Square, 0.1f);
                    break;
                case SoundId.Flip:
                    b.Tone(0f, 0.05f, 0f, Wave.Noise, 0.12f);
                    b.Tone(0.01f, 0.05f, Midi(74), Wave.Triangle, 0.1f);
                    break;
                case SoundId.TurnBack:
                    b.Tone(0f, 0.05f, 0f, Wave.Noise, 0.1f);
                    b.Tone(0.01f, 0.05f, Midi(67), Wave.Triangle, 0.08f);
                    break;
                case SoundId.Deal: b.Tone(0f, 0.035f, 0f, Wave.Noise, 0.08f); break;
                case SoundId.Tick: b.Tone(0f, 0.02f, Midi(88), Wave.Sine, 0.06f); break;
                case SoundId.Match: RenderMatch(b, Math.Clamp(level, 1, EffectLevel.Max)); break;
                case SoundId.Miss:
                    b.Tone(0f, 0.12f, Midi(64), Wave.Square, 0.12f);
                    b.Tone(0.11f, 0.18f, Midi(59), Wave.Square, 0.12f);
                    break;
                case SoundId.Turn:
                    b.Tone(0f, 0.09f, Midi(74), Wave.Triangle, 0.25f);
                    b.Tone(0.08f, 0.14f, Midi(79), Wave.Triangle, 0.25f);
                    break;
                case SoundId.Ready: b.Tone(0f, 0.18f, Midi(72), Wave.Triangle, 0.3f); break;
                case SoundId.Go:
                    b.Tone(0f, 0.35f, Midi(79), Wave.Triangle, 0.3f);
                    b.Tone(0f, 0.35f, Midi(84), Wave.Sine, 0.3f);
                    break;
                case SoundId.Reveal:
                    b.Tone(0f, 0.16f, Midi(76), Wave.Triangle, 0.25f);
                    b.Tone(0f, 0.16f, Midi(88), Wave.Sine, 0.12f);
                    break;
                case SoundId.Win:
                    int[] run = { 72, 76, 79, 84 };
                    for (int i = 0; i < run.Length; i++) b.Tone(i * 0.11f, 0.14f, Midi(run[i]), Wave.Triangle, 0.35f);
                    foreach (int n in new[] { 72, 76, 79, 84, 88 }) b.Tone(0.44f, 1.1f, Midi(n), Wave.Sine, 0.22f);
                    break;
                case SoundId.Lose:
                    int[] fall = { 67, 64, 60 };
                    for (int i = 0; i < fall.Length; i++) b.Tone(i * 0.22f, 0.3f, Midi(fall[i]), Wave.Triangle, 0.25f);
                    break;
            }
            return b.Finish();
        }

        private static void RenderMatch(Buffer b, int level)
        {
            float root = MatchNotes[level - 1];
            float amp = 0.18f + 0.03f * level;
            b.Tone(0f, 0.09f, Midi(root), Wave.Triangle, amp);
            b.Tone(0.07f, 0.16f, Midi(root + 7), Wave.Triangle, amp);
            if (MatchVoices(level) == 1) return;
            float[] chord = { 0f, 4f, 7f, 12f, 16f };
            for (int i = 0; i < MatchVoices(level); i++) b.Tone(0.14f, 0.25f + 0.08f * level, Midi(root + chord[i]), Wave.Sine, 0.14f);
            if (level >= 5) for (int i = 0; i < 4; i++) b.Tone(0.2f + i * 0.06f, 0.08f, Midi(root + 24 + chord[i]), Wave.Sine, 0.08f);
        }

        /// <summary>音を重ねて書き込む。各音は立ち上がりと終わりを丸め、最後に±1へ収める。</summary>
        internal sealed class Buffer
        {
            private readonly int _rate;
            private readonly Random _noise = new Random(7);
            private float[] _data = new float[0];

            public Buffer(int rate) => _rate = rate;

            public void Tone(float start, float seconds, float frequency, Wave wave, float amp, float attack = 0.005f)
            {
                int from = (int)(start * _rate);
                int count = Math.Max(2, (int)(seconds * _rate));
                Grow(from + count);
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)_rate;
                    float rest = 1f - i / (float)(count - 1);
                    float env = Math.Min(1f, t / attack) * rest * (float)Math.Sqrt(rest);
                    _data[from + i] += amp * env * Oscillate(wave, frequency * t);
                }
            }

            private float Oscillate(Wave wave, float phase)
            {
                float p = phase - (float)Math.Floor(phase);
                switch (wave)
                {
                    case Wave.Sine: return (float)Math.Sin(2 * Math.PI * p);
                    case Wave.Triangle: return 1f - 4f * Math.Abs(p - 0.5f);
                    case Wave.Square: return p < 0.5f ? 0.6f : -0.6f;
                    default: return (float)(_noise.NextDouble() * 2 - 1);
                }
            }

            private void Grow(int length)
            {
                if (length > _data.Length) Array.Resize(ref _data, length);
            }

            public float[] Finish()
            {
                float peak = 0f;
                foreach (float x in _data) peak = Math.Max(peak, Math.Abs(x));
                if (peak > 0.95f) for (int i = 0; i < _data.Length; i++) _data[i] *= 0.95f / peak;
                return _data;
            }
        }
    }
}
