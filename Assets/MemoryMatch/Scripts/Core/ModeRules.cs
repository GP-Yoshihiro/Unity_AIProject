using System;

namespace MemoryMatch.Core
{
    public enum ClockKind { None, Elapsed, Remaining }

    /// <summary>モードごとの時計・盤面の続け方・競う値。</summary>
    public static class ModeRules
    {
        public const int TimeAttackPenalty = 5;
        public const int TimeLimitStart = 60;
        public const int TimeLimitBonus = 3;
        public const int EndlessMisses = 10;
        public const int EndlessRecover = 3;

        /// <summary>この待ち演出の間は時計を止める（配る・READY/GO・盤面の切り替え・暗転）。</summary>
        public static readonly string[] PausedSteps = { "Fade", "Deal", "Ready", "StageClear" };

        public static bool IsSolo(GameMode mode) => mode != GameMode.VsCpu && mode != GameMode.VsHuman;

        public static bool HasDifficulty(GameMode mode) => IsSolo(mode) && mode != GameMode.Endless;

        public static ClockKind ClockOf(GameMode mode) =>
            mode == GameMode.TimeAttack ? ClockKind.Elapsed : mode == GameMode.TimeLimit ? ClockKind.Remaining : ClockKind.None;

        /// <summary>盤面をそろえた後、新しい盤面で続けるか。</summary>
        public static bool ContinuesAfterClear(GameMode mode) => mode == GameMode.TimeLimit || mode == GameMode.Endless;

        /// <summary>競う値が小さいほど上位か（タイムアタックのタイム）。</summary>
        public static bool LowerIsBetter(GameMode mode) => mode == GameMode.TimeAttack;

        public static bool IsPaused(string step) => Array.IndexOf(PausedSteps, step) >= 0;
    }
}
