using System.Collections.Generic;

namespace MemoryMatch.Rules
{
    public sealed class RecordEntry
    {
        public readonly string Initials;
        public readonly int Value;
        public readonly int Stage;
        public readonly int Misses;
        public readonly string Date;

        public RecordEntry(string initials, int value, int stage, int misses, string date)
        {
            Initials = initials;
            Value = value;
            Stage = stage;
            Misses = misses;
            Date = date;
        }
    }

    /// <summary>1 区分の上位 10 件。同じ値は先に出した記録が上（003 R1）。</summary>
    public sealed class RankingTable
    {
        public const int Size = 10;

        public readonly bool LowerIsBetter;
        readonly List<RecordEntry> entries = new List<RecordEntry>();

        public RankingTable(bool lowerIsBetter)
        {
            LowerIsBetter = lowerIsBetter;
        }

        public IReadOnlyList<RecordEntry> Entries => entries;

        /// <summary>この値が入る順位（1 始まり）。入らなければ null。</summary>
        public int? WouldRank(int value)
        {
            int position = 0;
            while (position < entries.Count && !Better(value, entries[position].Value)) position++;
            return position < Size ? position + 1 : (int?)null;
        }

        /// <summary>記録を入れて順位を返す。入らなければ 0。</summary>
        public int Insert(RecordEntry entry)
        {
            var rank = WouldRank(entry.Value);
            if (!rank.HasValue) return 0;
            entries.Insert(rank.Value - 1, entry);
            if (entries.Count > Size) entries.RemoveAt(Size);
            return rank.Value;
        }

        public bool Better(int a, int b) => LowerIsBetter ? a < b : a > b;
    }
}
