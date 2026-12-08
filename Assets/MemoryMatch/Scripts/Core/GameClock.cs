using System;
using System.Globalization;

namespace MemoryMatch.Core
{
    /// <summary>タイムアタックの経過時間と、制限時間の残り時間。表示・記録は十分の一秒単位で切り捨てる。</summary>
    public sealed class GameClock
    {
        public GameClock(ClockKind kind)
        {
            Kind = kind;
            Seconds = kind == ClockKind.Remaining ? ModeRules.TimeLimitStart : 0f;
        }

        public ClockKind Kind { get; }

        /// <summary>経過（ペナルティ込み）または残りの秒数。</summary>
        public float Seconds { get; private set; }

        public bool Running { get; set; }

        public int Tenths => (int)Math.Floor(Seconds * 10f + 1e-3f);
        public bool IsTimeUp => Kind == ClockKind.Remaining && Seconds <= 0f;

        public string Text => Format(Tenths);

        public void Advance(float dt)
        {
            if (!Running || Kind == ClockKind.None) return;
            Seconds = Kind == ClockKind.Elapsed ? Seconds + dt : Math.Max(0f, Seconds - dt);
        }

        public void AddPenalty() => Seconds += ModeRules.TimeAttackPenalty;
        public void AddBonus() => Seconds += ModeRules.TimeLimitBonus;

        /// <summary>十分の一秒を「28.7」の形にする。</summary>
        public static string Format(int tenths) =>
            (tenths / 10).ToString(CultureInfo.InvariantCulture) + "." + (tenths % 10).ToString(CultureInfo.InvariantCulture);
    }
}
