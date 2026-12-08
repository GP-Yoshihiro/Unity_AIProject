using System.Linq;

namespace MemoryMatch.Core
{
    /// <summary>自然に終わった1ゲームの結果。記録と実績の判定の入力にする。</summary>
    public sealed class PlayResult
    {
        public GameMode Mode { get; set; }

        /// <summary>EASY / NORMAL / HARD。難易度のないモードは空。</summary>
        public string Difficulty { get; set; } = "";

        public int PlayerCount { get; set; } = 1;
        public int Score { get; set; }

        /// <summary>タイムアタックのタイム（十分の一秒、ペナルティ込み）。ほかは 0。</summary>
        public int Tenths { get; set; }

        public int Misses { get; set; }
        public int TotalPairs { get; set; }
        public int Stage { get; set; } = 1;
        public int MaxCombo { get; set; }
        public bool HadPerfectBoard { get; set; }
        public bool Cleared { get; set; }

        /// <summary>各プレイヤーの順位・CPU か・スコア。1人用は1人分。</summary>
        public int[] Ranks { get; set; } = { 1 };
        public bool[] IsCpu { get; set; } = { false };
        public int[] Scores { get; set; } = { 0 };

        public static PlayResult From(RunSession session, MemoryLogic logic, bool[] isCpu, int tenths)
        {
            var players = Enumerable.Range(0, logic.PlayerCount).ToArray();
            return new PlayResult
            {
                Mode = session.Mode,
                Difficulty = ModeRules.HasDifficulty(session.Mode) ? DifficultyName(session.Difficulty) : "",
                PlayerCount = logic.PlayerCount,
                Score = logic.ScoreOf(0),
                Tenths = tenths,
                Misses = session.TotalMisses,
                TotalPairs = session.TotalPairs,
                Stage = session.Stage,
                MaxCombo = session.MaxCombo,
                HadPerfectBoard = session.HadPerfectBoard,
                Cleared = session.Cleared,
                Ranks = players.Select(logic.RankOf).ToArray(),
                IsCpu = isCpu,
                Scores = players.Select(logic.ScoreOf).ToArray(),
            };
        }

        public static string DifficultyName(BoardSpec spec) =>
            spec == BoardSpec.Easy ? "EASY" : spec == BoardSpec.Normal ? "NORMAL" : spec == BoardSpec.Hard ? "HARD" : "";
    }
}
