using System.Collections.Generic;

namespace MemoryMatch.Rules
{
    /// <summary>ランキングの区分（003 R1 の表）。</summary>
    public sealed class Category
    {
        public readonly string Key;
        public readonly string Label;
        public readonly bool IsTime;

        Category(string key, string label, bool isTime)
        {
            Key = key;
            Label = label;
            IsTime = isTime;
        }

        public static readonly IReadOnlyList<Category> All = Build();
        static Dictionary<string, Category> byKey;

        static List<Category> Build()
        {
            var list = new List<Category>();
            foreach (Difficulty d in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
                list.Add(new Category("classic-" + Lower(d), "クラシック " + RunConfig.DifficultyLabel(d), false));
            foreach (Difficulty d in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
                list.Add(new Category("ta-" + Lower(d), "タイムアタック " + RunConfig.DifficultyLabel(d), true));
            foreach (Difficulty d in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
                list.Add(new Category("tl-" + Lower(d), "制限時間 " + RunConfig.DifficultyLabel(d), false));
            list.Add(new Category("endless", "エンドレス", false));
            for (int n = 2; n <= 4; n++) list.Add(new Category("vscpu-" + n, "対CPU " + n + "人", false));
            for (int n = 2; n <= 4; n++) list.Add(new Category("vshuman-" + n, "対人 " + n + "人", false));
            return list;
        }

        static string Lower(Difficulty d) => d.ToString().ToLowerInvariant();

        public static Category Get(string key)
        {
            if (byKey == null)
            {
                byKey = new Dictionary<string, Category>();
                foreach (var c in All) byKey[c.Key] = c;
            }
            return byKey.TryGetValue(key, out var found) ? found : null;
        }

        public static Category For(RunConfig config) => Get(config.Mode switch
        {
            RunMode.Classic => "classic-" + Lower(config.Difficulty),
            RunMode.TimeAttack => "ta-" + Lower(config.Difficulty),
            RunMode.TimeLimit => "tl-" + Lower(config.Difficulty),
            RunMode.Endless => "endless",
            RunMode.VsCpu => "vscpu-" + config.Players,
            _ => "vshuman-" + config.Players,
        });

        public string Format(int value) => IsTime
            ? (value / 10.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " 秒"
            : value.ToString();
    }
}
