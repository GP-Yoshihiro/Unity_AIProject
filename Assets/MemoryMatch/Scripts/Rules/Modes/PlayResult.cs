namespace MemoryMatch.Rules
{
    /// <summary>終わったゲームの結果。記録・実績はこれだけから決める（003 方針）。</summary>
    public sealed class PlayResult
    {
        public RunConfig Config;
        public SessionEnd End;
        public string[] Names;
        public int[] Scores;
        public int[] Ranks;
        public bool[] Human;
        public int TimeTenths;
        public int Misses;
        public int TotalPairs;
        public int MaxCombo;
        public int Stage;
        public bool PerfectBoard;

        public bool Cleared => End == SessionEnd.Cleared;
        public int SoloScore => Scores[0];
    }
}
