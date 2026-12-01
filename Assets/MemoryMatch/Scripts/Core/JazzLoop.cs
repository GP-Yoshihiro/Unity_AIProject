using System;

namespace MemoryMatch.Core
{
    /// <summary>
    /// ブラックジャックのテーブルで流れそうな、明るめでクラシカルな大人の BGM を1ループぶん作る。
    /// 長調中心の16小節。上の音域の旋律、ピアノ風の分散和音、前半は2拍のベース・後半はウォーキング、軽いブラシ。
    /// </summary>
    public static class JazzLoop
    {
        public const int Bars = 16;
        public const int Bpm = 104;

        private const float Swing = 0.62f;
        private const float FadeBeats = 0.5f;

        private static readonly int[] Minor7 = { 0, 3, 7, 10 };
        private static readonly int[] Dominant7 = { 0, 4, 7, 10 };
        private static readonly int[] Major7 = { 0, 4, 7, 11 };
        private static readonly int[] Minor6 = { 0, 3, 7, 9 };

        // 各小節の根音（MIDI）と種類: Cmaj7 Am7 Dm7 G7 | Em7 A7 Dm7 G7 | Cmaj7 C7 Fmaj7 Fm6 | Em7 A7 Dm7 G7
        private static readonly (int Root, int[] Kind)[] Chords =
        {
            (48, Major7), (57, Minor7), (50, Minor7), (55, Dominant7),
            (52, Minor7), (57, Dominant7), (50, Minor7), (55, Dominant7),
            (48, Major7), (48, Dominant7), (53, Major7), (53, Minor6),
            (52, Minor7), (57, Dominant7), (50, Minor7), (55, Dominant7),
        };

        // 旋律（小節ごとに 拍・長さ・MIDI）。最後の G7 から先頭の E へ戻る
        private static readonly (float Beat, float Length, int Note)[][] Melody =
        {
            new[] { (0f, 1.5f, 76), (1.5f, 0.5f, 79), (2f, 2f, 83) },
            new[] { (0f, 1f, 81), (1f, 1f, 79), (2f, 2f, 76) },
            new[] { (0f, 1.5f, 77), (1.5f, 0.5f, 76), (2f, 1f, 74), (3f, 1f, 77) },
            new[] { (0f, 2f, 79), (2f, 1f, 77), (3f, 1f, 74) },
            new[] { (0f, 1.5f, 79), (1.5f, 0.5f, 76), (2f, 2f, 74) },
            new[] { (0f, 1f, 73), (1f, 1f, 76), (2f, 2f, 79) },
            new[] { (0f, 1.5f, 81), (1.5f, 0.5f, 79), (2f, 1f, 77), (3f, 1f, 76) },
            new[] { (0f, 3f, 74), (3f, 1f, 71) },
            new[] { (0f, 1.5f, 72), (1.5f, 0.5f, 76), (2f, 2f, 79) },
            new[] { (0f, 1f, 82), (1f, 1f, 79), (2f, 2f, 76) },
            new[] { (0f, 1.5f, 81), (1.5f, 0.5f, 79), (2f, 2f, 76) },
            new[] { (0f, 1f, 80), (1f, 1f, 77), (2f, 2f, 74) },
            new[] { (0f, 2f, 79), (2f, 2f, 76) },
            new[] { (0f, 2f, 73), (2f, 2f, 76) },
            new[] { (0f, 1f, 77), (1f, 1f, 81), (2f, 2f, 84) },
            new[] { (0f, 2f, 83), (2f, 1f, 79), (3f, 1f, 77) },
        };

        public static float[] Render(int sampleRate)
        {
            float beat = 60f / Bpm;
            int length = (int)Math.Round(Bars * 4 * beat * sampleRate);
            var b = new Synth.Buffer(sampleRate);
            b.Tone(0f, Bars * 4 * beat, 0f, Wave.Sine, 0f); // 長さを確保する

            for (int bar = 0; bar < Bars; bar++)
            {
                var (root, kind) = Chords[bar];
                int next = Chords[(bar + 1) % Bars].Root;
                float t0 = bar * 4 * beat;

                // ベース: 前半は2拍（根音・5度）で落ち着かせ、後半はウォーキングで少し動かす
                if (bar < Bars / 2)
                {
                    b.Tone(t0, beat * 1.8f, Synth.Midi(root - 12), Wave.Triangle, 0.3f, 0.01f);
                    b.Tone(t0 + 2 * beat, beat * 1.8f, Synth.Midi(root - 5), Wave.Triangle, 0.26f, 0.01f);
                }
                else
                {
                    int[] walk = { root, root + kind[1], root + 7, next + (next > root ? -1 : 1) };
                    for (int i = 0; i < 4; i++) b.Tone(t0 + i * beat, beat * 0.9f, Synth.Midi(walk[i] - 12), Wave.Triangle, 0.26f, 0.01f);
                }

                // ピアノ風の分散和音: 中音域で上がって下りる8分（軽いスウィング）
                int[] voicing = Voicing(root, kind);
                int[] order = { 0, 1, 2, 3, 4, 3, 2, 1 };
                for (int i = 0; i < order.Length; i++)
                {
                    float at = (i / 2) + (i % 2 == 0 ? 0f : Swing);
                    Piano(b, t0 + at * beat, beat * 0.9f, voicing[order[i]], i == 0 ? 0.07f : 0.05f);
                }

                // 旋律: 柔らかいベルのような音色で上の音域に
                foreach (var (at, len, note) in Melody[bar]) Bell(b, t0 + at * beat, len * beat, note);

                // ブラシ: 2拍目と4拍目だけ軽く
                for (int i = 1; i < 4; i += 2) b.Tone(t0 + i * beat, 0.05f, 0f, Wave.Noise, 0.02f, 0.002f);
            }

            var data = b.Finish();
            Array.Resize(ref data, length);
            FadeEnds(data, (int)(FadeBeats * beat * sampleRate), (int)(0.01f * sampleRate));
            return data;
        }

        /// <summary>根音・3度・5度・7度・オクターブ上の根音を、中音域（G3〜）に並べる。</summary>
        private static int[] Voicing(int root, int[] kind)
        {
            int baseNote = root;
            while (baseNote < 55) baseNote += 12;
            return new[] { baseNote, baseNote + kind[1], baseNote + kind[2], baseNote + kind[3], baseNote + 12 };
        }

        /// <summary>ピアノ風: 基音にオクターブ上を少し重ね、すぐ減衰する。</summary>
        private static void Piano(Synth.Buffer b, float start, float seconds, int note, float amp)
        {
            b.Tone(start, seconds, Synth.Midi(note), Wave.Sine, amp, 0.004f);
            b.Tone(start, seconds * 0.6f, Synth.Midi(note + 12), Wave.Sine, amp * 0.3f, 0.004f);
        }

        /// <summary>旋律の音色: 基音と、5度上の倍音をうっすら重ねたベルのような音。</summary>
        private static void Bell(Synth.Buffer b, float start, float seconds, int note)
        {
            b.Tone(start, seconds, Synth.Midi(note), Wave.Sine, 0.12f, 0.01f);
            b.Tone(start, seconds * 0.5f, Synth.Midi(note + 19), Wave.Sine, 0.025f, 0.005f);
        }

        /// <summary>ループの継ぎ目でクリック音が出ないよう、末尾を減衰させ、先頭を短く立ち上げる。</summary>
        private static void FadeEnds(float[] data, int fadeOut, int fadeIn)
        {
            for (int i = 0; i < fadeIn && i < data.Length; i++) data[i] *= i / (float)fadeIn;
            for (int i = 0; i < fadeOut && i < data.Length; i++) data[data.Length - 1 - i] *= i / (float)fadeOut;
        }
    }
}
