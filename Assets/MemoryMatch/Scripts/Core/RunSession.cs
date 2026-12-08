using System;

namespace MemoryMatch.Core
{
    /// <summary>1ゲーム分の盤面の続け方。盤面ごとの判定は MemoryLogic、盤面をまたぐ集計はここで行う。</summary>
    public sealed class RunSession
    {
        public RunSession(GameMode mode, BoardSpec difficulty, int playerCount = 1)
        {
            Mode = mode;
            Difficulty = difficulty;
            PlayerCount = playerCount;
            Stage = 1;
            MissesLeft = mode == GameMode.Endless ? ModeRules.EndlessMisses : -1;
        }

        public GameMode Mode { get; }
        public BoardSpec Difficulty { get; }
        public int PlayerCount { get; }

        /// <summary>今の盤面の番号（エンドレスのステージ）。</summary>
        public int Stage { get; private set; }

        public int TotalPairs { get; private set; }
        public int TotalMisses { get; private set; }

        /// <summary>エンドレスの通算の残りミス。ほかのモードは -1。</summary>
        public int MissesLeft { get; private set; }

        /// <summary>人間プレイヤーの最大連続数。</summary>
        public int MaxCombo { get; private set; }

        /// <summary>1人用でミス0のまま盤面を全部そろえたことがあるか。</summary>
        public bool HadPerfectBoard { get; private set; }

        public bool IsOver { get; private set; }
        public bool Cleared { get; private set; }
        public bool Continues => ModeRules.ContinuesAfterClear(Mode) && !IsOver;

        public BoardSpec NextSpec()
        {
            if (!ModeRules.IsSolo(Mode)) return BoardSpec.Trump;
            if (Mode != GameMode.Endless) return Difficulty;
            return Stage == 1 ? BoardSpec.Easy : Stage == 2 ? BoardSpec.Normal : BoardSpec.Hard;
        }

        /// <summary>次の盤面のミス上限。null は盤面の値、0 は上限なし。</summary>
        public int? MissLimitForBoard()
        {
            switch (Mode)
            {
                case GameMode.TimeAttack:
                case GameMode.TimeLimit: return 0;
                case GameMode.Endless: return MissesLeft;
                default: return null;
            }
        }

        /// <summary>成立。combo はその成立での連続数。最大連続数は人間の成立だけで数える。</summary>
        public void RecordMatch(int combo, bool human = true)
        {
            TotalPairs++;
            if (human) MaxCombo = Math.Max(MaxCombo, combo);
        }

        public void RecordMiss()
        {
            TotalMisses++;
            if (Mode == GameMode.Endless) MissesLeft = Math.Max(0, MissesLeft - 1);
        }

        public void OnBoardCleared(int boardMisses)
        {
            if (ModeRules.IsSolo(Mode) && boardMisses == 0) HadPerfectBoard = true;
            if (!ModeRules.ContinuesAfterClear(Mode))
            {
                IsOver = Cleared = true;
                return;
            }
            Stage++;
            if (Mode == GameMode.Endless) MissesLeft = Math.Min(ModeRules.EndlessMisses, MissesLeft + ModeRules.EndlessRecover);
        }

        /// <summary>盤面の途中で終わった（ゲームオーバー・時間切れ）。</summary>
        public void End() => IsOver = true;
    }
}
