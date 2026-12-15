namespace MemoryMatch.Rules
{
    public enum RunMode { Classic, TimeAttack, TimeLimit, Endless, VsCpu, VsHuman }

    public enum SessionEnd { None, Cleared, GameOver, TimeUp, Completed }

    public readonly struct RunConfig
    {
        public readonly RunMode Mode;
        public readonly Difficulty Difficulty;
        public readonly int Players;

        public RunConfig(RunMode mode, Difficulty difficulty = Difficulty.Easy, int players = 2)
        {
            Mode = mode;
            Difficulty = difficulty;
            Players = players;
        }

        public bool IsVersus => Mode == RunMode.VsCpu || Mode == RunMode.VsHuman;
        public bool IsSolo => !IsVersus;
        public bool UsesDifficulty => Mode == RunMode.Classic || Mode == RunMode.TimeAttack || Mode == RunMode.TimeLimit;
        public bool IsTimed => Mode == RunMode.TimeAttack || Mode == RunMode.TimeLimit;

        public static int ClassicMissLimit(Difficulty d) => d switch
        {
            Difficulty.Easy => 5,
            Difficulty.Normal => 10,
            _ => 20,
        };

        public static string ModeLabel(RunMode m) => m switch
        {
            RunMode.Classic => "クラシック",
            RunMode.TimeAttack => "タイムアタック",
            RunMode.TimeLimit => "制限時間",
            RunMode.Endless => "エンドレス",
            RunMode.VsCpu => "対CPU",
            _ => "対人",
        };

        public static string DifficultyLabel(Difficulty d) => d.ToString().ToUpperInvariant();
    }
}
