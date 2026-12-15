namespace MemoryMatch.Rules
{
    public static class Standings
    {
        /// <summary>スコアの高い順の順位。同点は同順位で、次の順位は人数分飛ぶ（1,1,3）。</summary>
        public static int[] Rank(int[] scores)
        {
            var ranks = new int[scores.Length];
            for (int i = 0; i < scores.Length; i++)
            {
                int higher = 0;
                foreach (var s in scores) if (s > scores[i]) higher++;
                ranks[i] = higher + 1;
            }
            return ranks;
        }
    }
}
