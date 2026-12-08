using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>ランキングの1件。</summary>
    public sealed class RecordEntry
    {
        public RecordEntry(string initials, int value, int stage, string date)
        {
            Initials = initials;
            Value = value;
            Stage = stage;
            Date = date;
        }

        /// <summary>A〜Z の3文字。</summary>
        public string Initials { get; }

        /// <summary>スコア、またはタイム（十分の一秒）。</summary>
        public int Value { get; }

        /// <summary>エンドレスの到達ステージ。ほかは 0。</summary>
        public int Stage { get; }

        /// <summary>yyyy-MM-dd。</summary>
        public string Date { get; }
    }

    /// <summary>区分ごとの上位10件。同じ値は先に入った記録を上位とする。</summary>
    public sealed class RankingBook
    {
        public const int Capacity = 10;

        private readonly Dictionary<string, List<RecordEntry>> _lists = new Dictionary<string, List<RecordEntry>>();

        public IReadOnlyList<RecordEntry> Of(RecordCategory category) => List(category);

        public bool Qualifies(RecordCategory category, int value)
        {
            var list = List(category);
            return list.Count < Capacity || Better(category, value, list[Capacity - 1].Value);
        }

        /// <summary>入った順位（1〜10）。入らなければ 0。</summary>
        public int Insert(RecordCategory category, RecordEntry entry)
        {
            if (!Qualifies(category, entry.Value)) return 0;
            var list = List(category);
            int index = list.FindIndex(e => Better(category, entry.Value, e.Value));
            if (index < 0) index = list.Count;
            list.Insert(index, entry);
            if (list.Count > Capacity) list.RemoveAt(Capacity);
            return index + 1;
        }

        /// <summary>保存データから、順位順に並んだ記録をそのまま取り込む。</summary>
        public void Load(RecordCategory category, IEnumerable<RecordEntry> ordered)
        {
            var list = List(category);
            list.Clear();
            list.AddRange(ordered);
        }

        public int? Best(RecordCategory category)
        {
            var list = List(category);
            return list.Count == 0 ? (int?)null : list[0].Value;
        }

        /// <summary>1位より厳密に良いか、まだ記録がない。</summary>
        public bool IsNewRecord(RecordCategory category, int value)
        {
            var list = List(category);
            return list.Count == 0 || Better(category, value, list[0].Value);
        }

        private static bool Better(RecordCategory category, int a, int b) => category.LowerIsBetter ? a < b : a > b;

        private List<RecordEntry> List(RecordCategory category)
        {
            if (!_lists.TryGetValue(category.Key, out var list)) _lists[category.Key] = list = new List<RecordEntry>();
            return list;
        }
    }
}
