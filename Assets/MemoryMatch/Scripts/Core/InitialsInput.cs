using System;

namespace MemoryMatch.Core
{
    /// <summary>ランキングに残す3文字（A〜Z）の入力。←→で位置、↑↓で文字（循環）。</summary>
    public sealed class InitialsInput
    {
        public const int Length = 3;

        private readonly char[] _letters = { 'A', 'A', 'A' };

        public InitialsInput(string initial = "")
        {
            if (IsValid(initial)) initial.CopyTo(0, _letters, 0, Length);
        }

        public int Position { get; private set; }
        public string Text => new string(_letters);

        public void Move(int dx, int dy)
        {
            Position = Math.Clamp(Position + dx, 0, Length - 1);
            if (dy == 0) return;
            // 画面の↑（dy=-1）で次の文字
            int letter = (_letters[Position] - 'A' - Math.Sign(dy) + 26) % 26;
            _letters[Position] = (char)('A' + letter);
        }

        public static bool IsValid(string text)
        {
            if (text == null || text.Length != Length) return false;
            foreach (char c in text)
            {
                if (c < 'A' || c > 'Z') return false;
            }
            return true;
        }
    }
}
