using System.Collections.Generic;

namespace MemoryMatch.Rules
{
    public enum CardBack { Red, Blue, Gold, Black }

    public enum TableColor { Green, Red, Blue, Purple }

    /// <summary>アプリを終了しても残すもの（003 R6）。解放状態は達成済みの実績から導く。</summary>
    public sealed class Progress
    {
        public const string DefaultInitials = "AAA";

        public readonly Dictionary<string, RankingTable> Rankings = new Dictionary<string, RankingTable>();
        public readonly Dictionary<string, string> Achieved = new Dictionary<string, string>();
        public string LastInitials = DefaultInitials;
        public CardBack Back = CardBack.Red;
        public TableColor Table = TableColor.Green;

        public RankingTable Ranking(Category category)
        {
            if (!Rankings.TryGetValue(category.Key, out var table))
            {
                table = new RankingTable(category.IsTime);
                Rankings[category.Key] = table;
            }
            return table;
        }

        public RankingTable Ranking(string key) => Ranking(Category.Get(key));

        public bool Has(string achievementId) => Achieved.ContainsKey(achievementId);
    }
}
