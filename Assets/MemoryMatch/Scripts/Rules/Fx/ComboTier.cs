using System;

namespace MemoryMatch.Rules
{
    /// <summary>コンボ演出の段階と量（001 E1, E2。research R6）。</summary>
    public static class ComboTier
    {
        public const int MaxTier = 5;

        public static int Tier(int combo) => Math.Max(1, Math.Min(combo, MaxTier));
        public static int Particles(int tier) => 6 * tier + 4;
        public static float TextScale(int tier) => 1f + 0.25f * tier;
        public static float Shake(int tier) => 4f * tier;
        public static float Flash(int tier) => 0.06f * tier;
        public static string Label(int combo) => combo >= 2 ? combo + " COMBO!" : "";
    }

    /// <summary>得点枠の数え上げ／数え下げ（002 U4）。</summary>
    public sealed class CountUp
    {
        public const float Duration = 0.4f;

        int from;
        float elapsed;

        public CountUp(int value)
        {
            from = Target = value;
            elapsed = Duration;
        }

        public int Target { get; private set; }
        public int Value => elapsed >= Duration ? Target : (int)Math.Round(from + (Target - from) * (elapsed / Duration));
        public bool Rising => elapsed < Duration && Target > from;
        public bool Running => elapsed < Duration;

        /// <summary>新しい目標を設定する。増えたら true（枠を弾ませる）。</summary>
        public bool SetTarget(int target)
        {
            if (target == Target) return false;
            from = Value;
            bool up = target > Target;
            Target = target;
            elapsed = 0f;
            return up;
        }

        public void Snap(int value)
        {
            from = Target = value;
            elapsed = Duration;
        }

        public void Advance(float dt) => elapsed = Math.Min(Duration, elapsed + dt);
    }
}
