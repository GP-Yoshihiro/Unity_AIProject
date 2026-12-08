using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MemoryMatch.Core
{
    /// <summary>同じ順位のプレイヤーのまとまり。</summary>
    public sealed class RankGroup
    {
        public RankGroup(int rank, int[] players)
        {
            Rank = rank;
            Players = players;
        }

        public int Rank { get; }
        public int[] Players { get; }
    }

    /// <summary>リザルトで発表する順番と、祭り演出をするかどうか。</summary>
    public sealed class ResultScript
    {
        private ResultScript(string[] lines, RankGroup[] groups, int score, bool celebrate)
        {
            Lines = lines;
            Groups = groups;
            Score = score;
            Celebrate = celebrate;
        }

        /// <summary>ソロの項目（見出し・ペア・ミス・スコア）。対戦では空。</summary>
        public IReadOnlyList<string> Lines { get; }

        /// <summary>対戦の順位のまとまり。下位から並び、1位が最後。ソロでは空。</summary>
        public IReadOnlyList<RankGroup> Groups { get; }

        public int Score { get; }
        public bool Celebrate { get; }
        public int Count => Lines.Count + Groups.Count;

        public static ResultScript Solo(bool cleared, int pairs, int pairCount, int misses, int missLimit, int score)
        {
            var lines = new[]
            {
                cleared ? "CLEAR!" : "GAME OVER",
                $"PAIRS  {pairs} / {pairCount}",
                $"MISS  {misses} / {missLimit}",
                "SCORE  " + score.ToString("#,0", CultureInfo.InvariantCulture),
            };
            return new ResultScript(lines, new RankGroup[0], score, cleared);
        }

        /// <summary>新モードの1人用。lines の先頭は見出し、最後はスコアの行（数え上げに使う）。</summary>
        public static ResultScript Solo(string[] lines, int score, bool celebrate) => new ResultScript(lines, new RankGroup[0], score, celebrate);

        public static ResultScript Versus(int[] ranks, bool[] isCpu)
        {
            var groups = Enumerable.Range(0, ranks.Length)
                .GroupBy(p => ranks[p])
                .OrderByDescending(g => g.Key)
                .Select(g => new RankGroup(g.Key, g.OrderBy(p => p).ToArray()))
                .ToArray();
            bool humanWins = groups.Last().Players.Any(p => !isCpu[p]);
            return new ResultScript(new string[0], groups, 0, humanWins);
        }
    }
}
