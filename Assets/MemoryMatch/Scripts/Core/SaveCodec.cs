using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace MemoryMatch.Core
{
    /// <summary>ProgressBook とテキストの変換（contracts/save-format.md）。1か所でも不正ならファイル全体を捨てる。</summary>
    public static class SaveCodec
    {
        public const string Header = "MMPROGRESS";
        public const string Version = "1";

        public static string Encode(ProgressBook book)
        {
            var sb = new StringBuilder();
            Line(sb, Header, Version);
            Line(sb, "LOOK", book.CardBack.ToString(), book.Table.ToString());
            if (book.LastInitials != "") Line(sb, "INITIALS", book.LastInitials);
            foreach (var pair in book.Achieved.OrderBy(p => p.Key, StringComparer.Ordinal)) Line(sb, "ACH", pair.Key, pair.Value);
            foreach (var category in RecordCategory.All)
            {
                var list = book.Rankings.Of(category);
                for (int i = 0; i < list.Count; i++)
                {
                    var e = list[i];
                    Line(sb, "REC", category.Key, (i + 1).ToString(CultureInfo.InvariantCulture), e.Initials,
                        e.Value.ToString(CultureInfo.InvariantCulture), e.Stage.ToString(CultureInfo.InvariantCulture), e.Date);
                }
            }
            return sb.ToString();
        }

        /// <summary>読めれば true。不正・空なら false で、book は空の本。</summary>
        public static bool TryDecode(string text, out ProgressBook book)
        {
            book = new ProgressBook();
            if (string.IsNullOrEmpty(text)) return false;
            try
            {
                var decoded = Decode(text);
                if (decoded == null) return false;
                book = decoded;
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static ProgressBook Decode(string text)
        {
            var lines = text.Replace("\r", "").Split('\n').Where(l => l.Length > 0).Select(l => l.Split('\t')).ToArray();
            if (lines.Length == 0 || lines[0].Length != 2 || lines[0][0] != Header || lines[0][1] != Version) return null;

            var book = new ProgressBook();
            CardBack back = CardBack.Red;
            TableColor table = TableColor.Green;
            var records = new Dictionary<RecordCategory, SortedDictionary<int, RecordEntry>>();
            foreach (var f in lines.Skip(1))
            {
                switch (f[0])
                {
                    case "LOOK":
                        Expect(f, 3);
                        back = ParseEnum<CardBack>(f[1]);
                        table = ParseEnum<TableColor>(f[2]);
                        break;
                    case "INITIALS":
                        Expect(f, 2);
                        if (!InitialsInput.IsValid(f[1])) return null;
                        book.SetLastInitials(f[1]);
                        break;
                    case "ACH":
                        Expect(f, 3);
                        if (!IsAchievementId(f[1]) || !IsDate(f[2]) || book.Achieved.ContainsKey(f[1])) return null;
                        book.MarkAchieved(f[1], f[2]);
                        break;
                    case "REC":
                        Expect(f, 7);
                        var category = RecordCategory.Find(f[1]);
                        int rank = ParseInt(f[2]);
                        if (category == null || rank < 1 || rank > RankingBook.Capacity || !InitialsInput.IsValid(f[3]) || !IsDate(f[6])) return null;
                        if (!records.TryGetValue(category, out var ranks)) records[category] = ranks = new SortedDictionary<int, RecordEntry>();
                        if (ranks.ContainsKey(rank)) return null;
                        ranks[rank] = new RecordEntry(f[3], ParseInt(f[4]), ParseInt(f[5]), f[6]);
                        break;
                    default:
                        return null;
                }
            }
            book.SetLook(back, table);
            foreach (var pair in records) book.Rankings.Load(pair.Key, pair.Value.Values);
            return book;
        }

        private static void Line(StringBuilder sb, params string[] fields) => sb.Append(string.Join("\t", fields)).Append('\n');

        private static void Expect(string[] fields, int count)
        {
            if (fields.Length != count) throw new FormatException();
        }

        private static int ParseInt(string s)
        {
            if (!int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int value)) throw new FormatException();
            return value;
        }

        private static T ParseEnum<T>(string s) where T : struct
        {
            if (!Enum.TryParse(s, false, out T value) || !Enum.IsDefined(typeof(T), value) || int.TryParse(s, out _)) throw new FormatException();
            return value;
        }

        private static bool IsAchievementId(string id) =>
            id.Length == 3 && id[0] == 'H' && int.TryParse(id.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n >= 1 && n <= 12;

        private static bool IsDate(string s) => DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }
}
