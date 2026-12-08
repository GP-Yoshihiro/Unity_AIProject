using System.Collections.Generic;
using System.Linq;

namespace MemoryMatch.Core
{
    /// <summary>ランキングの区分。モード×難易度（対戦は人数）。</summary>
    public sealed class RecordCategory
    {
        private static readonly string[] Difficulties = { "EASY", "NORMAL", "HARD" };

        public static readonly IReadOnlyList<RecordCategory> All = Build();

        private RecordCategory(GameMode mode, string option, string label)
        {
            Mode = mode;
            Option = option;
            Key = option == "" ? mode.ToString() : $"{mode}-{option}";
            Label = label;
        }

        public GameMode Mode { get; }

        /// <summary>難易度（EASY など）または人数（2〜4）。エンドレスは空。</summary>
        public string Option { get; }

        public string Key { get; }
        public string Label { get; }
        public bool LowerIsBetter => ModeRules.LowerIsBetter(Mode);
        public bool IsTime => Mode == GameMode.TimeAttack;

        public static RecordCategory Find(string key) => All.FirstOrDefault(c => c.Key == key);

        public static RecordCategory For(GameMode mode, string difficulty, int players)
        {
            string option = ModeRules.HasDifficulty(mode) ? difficulty : ModeRules.IsSolo(mode) ? "" : players.ToString();
            return All.FirstOrDefault(c => c.Mode == mode && c.Option == option);
        }

        public static RecordCategory For(PlayResult result) => For(result.Mode, result.Difficulty, result.PlayerCount);

        /// <summary>値の表示（タイムは「28.7」、ほかは数字）。</summary>
        public string Format(int value) => IsTime ? GameClock.Format(value) : value.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);

        private static RecordCategory[] Build()
        {
            var list = new List<RecordCategory>();
            foreach (var (mode, name) in new[] { (GameMode.Solo, "CLASSIC"), (GameMode.TimeAttack, "TIME ATTACK"), (GameMode.TimeLimit, "TIME LIMIT") })
            {
                list.AddRange(Difficulties.Select(d => new RecordCategory(mode, d, $"{name}  {d}")));
            }
            list.Add(new RecordCategory(GameMode.Endless, "", "ENDLESS"));
            foreach (var (mode, name) in new[] { (GameMode.VsCpu, "VS CPU"), (GameMode.VsHuman, "VS PLAYERS") })
            {
                for (int p = MenuState.MinPlayers; p <= MenuState.MaxPlayers; p++) list.Add(new RecordCategory(mode, p.ToString(), $"{name}  {p}P"));
            }
            return list.ToArray();
        }
    }
}
