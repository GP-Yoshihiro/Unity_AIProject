using System;

namespace MemoryMatch.Rules
{
    /// <summary>3 文字のイニシャル入力（003 R3）。上下で A〜Z を循環、左右で位置。</summary>
    public sealed class InitialsEntry
    {
        readonly char[] chars;

        public InitialsEntry(string initial)
        {
            chars = (ProgressCodec.IsInitials(initial) ? initial : Progress.DefaultInitials).ToCharArray();
        }

        public string Text => new string(chars);
        public int Position { get; private set; }

        public void Up() => Shift(1);
        public void Down() => Shift(-1);

        public bool Left() => MoveTo(Position - 1);
        public bool Right() => MoveTo(Position + 1);

        /// <summary>from から to へ合わせる操作数。押し続け（research R10）を 1 操作と数える。</summary>
        public static int Operations(char from, char to)
        {
            int d = Math.Abs(to - from);
            d = Math.Min(d, 26 - d);
            return d <= 2 ? d : 3;
        }

        void Shift(int delta) => chars[Position] = (char)('A' + ((chars[Position] - 'A' + delta + 26) % 26));

        bool MoveTo(int p)
        {
            p = Math.Max(0, Math.Min(2, p));
            if (p == Position) return false;
            Position = p;
            return true;
        }
    }

    /// <summary>押し続けの連続入力。押した瞬間に 1 回、0.35 秒後から 0.06 秒ごと。</summary>
    public sealed class KeyRepeat
    {
        public const float Delay = 0.35f;
        public const float Interval = 0.06f;

        bool held;
        float time;
        float nextAt;

        public int Update(bool down, float dt)
        {
            if (!down)
            {
                held = false;
                return 0;
            }
            if (!held)
            {
                held = true;
                time = 0f;
                nextAt = Delay;
                return 1;
            }
            time += dt;
            int pulses = 0;
            while (time >= nextAt)
            {
                pulses++;
                nextAt += Interval;
            }
            return pulses;
        }
    }
}
