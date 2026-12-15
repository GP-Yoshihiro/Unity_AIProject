using System.Collections.Generic;

namespace MemoryMatch.Rules
{
    /// <summary>ランキングに入れる候補 1 件（イニシャル入力 1 回分）。</summary>
    public sealed class RecordCandidate
    {
        public string Category;
        public int Seat;
        public string SeatName;
        public int Value;
        public int Stage;
        public int Misses;
        public int Rank;
        public bool NewRecord;
    }

    /// <summary>プレイ結果からランキングへの記録（003 R1〜R5）。</summary>
    public static class RecordBook
    {
        public static List<RecordCandidate> Candidates(Progress progress, PlayResult result)
        {
            var list = new List<RecordCandidate>();
            if (result.End == SessionEnd.None) return list;
            if (result.Config.Mode == RunMode.TimeAttack && !result.Cleared) return list;

            var category = Category.For(result.Config);
            var table = progress.Ranking(category);
            foreach (var seat in Seats(result))
            {
                int value = result.Config.Mode == RunMode.TimeAttack ? result.TimeTenths : result.Scores[seat];
                var rank = table.WouldRank(value);
                if (!rank.HasValue) continue;
                list.Add(new RecordCandidate
                {
                    Category = category.Key,
                    Seat = seat,
                    SeatName = result.Names[seat],
                    Value = value,
                    Stage = result.Config.Mode == RunMode.Endless ? result.Stage : 0,
                    Misses = result.Config.IsSolo ? result.Misses : 0,
                    Rank = rank.Value,
                    NewRecord = rank.Value == 1 && (table.Entries.Count == 0 || table.Better(value, table.Entries[0].Value)),
                });
            }
            return list;
        }

        /// <summary>イニシャルを付けて記録する。入った順位（入らなければ 0）。</summary>
        public static int Commit(Progress progress, RecordCandidate c, string initials, string today)
        {
            progress.LastInitials = initials;
            return progress.Ranking(c.Category).Insert(new RecordEntry(initials, c.Value, c.Stage, c.Misses, today));
        }

        public static int? Best(Progress progress, string categoryKey)
        {
            var entries = progress.Ranking(categoryKey).Entries;
            return entries.Count > 0 ? entries[0].Value : (int?)null;
        }

        static IEnumerable<int> Seats(PlayResult r)
        {
            switch (r.Config.Mode)
            {
                case RunMode.VsCpu:
                    for (int i = 0; i < r.Human.Length; i++) if (r.Human[i]) yield return i;
                    break;
                case RunMode.VsHuman:
                    for (int i = 0; i < r.Ranks.Length; i++) if (r.Ranks[i] == 1) yield return i;
                    break;
                default:
                    yield return 0;
                    break;
            }
        }
    }
}
