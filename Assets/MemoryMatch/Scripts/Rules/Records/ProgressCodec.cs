using System;
using System.Collections.Generic;
using System.Text;

namespace MemoryMatch.Rules
{
    /// <summary>保存ファイルの読み書き（contracts/save-format.md）。読めないものは null。</summary>
    public static class ProgressCodec
    {
        const string Header = "MMSAVE 1";

        public static string Encode(Progress p)
        {
            var body = new StringBuilder();
            body.Append(Header).Append('\n');
            body.Append("initials ").Append(p.LastInitials).Append('\n');
            body.Append("back ").Append(p.Back.ToString().ToLowerInvariant()).Append('\n');
            body.Append("table ").Append(p.Table.ToString().ToLowerInvariant()).Append('\n');
            foreach (var a in Achievements.All)
                if (p.Achieved.TryGetValue(a.Id, out var date)) body.Append("ach ").Append(a.Id).Append(' ').Append(date).Append('\n');
            foreach (var c in Category.All)
            {
                if (!p.Rankings.TryGetValue(c.Key, out var table)) continue;
                foreach (var e in table.Entries)
                    body.Append($"rec {c.Key} {e.Initials} {e.Value} {e.Stage} {e.Misses} {e.Date}\n");
            }
            var text = body.ToString();
            return text + "sum " + Checksum(text).ToString("x8") + "\n";
        }

        public static Progress Decode(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            text = text.Replace("\r\n", "\n");
            int sumAt = text.LastIndexOf("sum ", StringComparison.Ordinal);
            if (sumAt <= 0 || text[sumAt - 1] != '\n') return null;
            var body = text.Substring(0, sumAt);
            var sumText = text.Substring(sumAt + 4).Trim();
            if (sumText != Checksum(body).ToString("x8")) return null;

            var lines = body.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0 || lines[0] != Header) return null;

            var p = new Progress();
            for (int i = 1; i < lines.Length; i++)
            {
                var f = lines[i].Split(' ');
                switch (f[0])
                {
                    case "initials" when f.Length == 2 && IsInitials(f[1]):
                        p.LastInitials = f[1];
                        break;
                    case "back" when f.Length == 2 && TryEnum(f[1], out CardBack back):
                        p.Back = back;
                        break;
                    case "table" when f.Length == 2 && TryEnum(f[1], out TableColor table):
                        p.Table = table;
                        break;
                    case "ach" when f.Length == 3 && Achievements.Get(f[1]) != null && IsDate(f[2]):
                        p.Achieved[f[1]] = f[2];
                        break;
                    case "rec" when f.Length == 7 && Category.Get(f[1]) != null && IsInitials(f[2]) && IsDate(f[6])
                                    && int.TryParse(f[3], out var value) && int.TryParse(f[4], out var stage) && int.TryParse(f[5], out var misses):
                        if (p.Ranking(f[1]).Insert(new RecordEntry(f[2], value, stage, misses, f[6])) == 0) return null;
                        break;
                    default:
                        return null;
                }
            }
            if (!Unlocks.BackOpen(p, p.Back)) p.Back = CardBack.Red;
            if (!Unlocks.TableOpen(p, p.Table)) p.Table = TableColor.Green;
            return p;
        }

        public static bool IsInitials(string s)
        {
            if (s == null || s.Length != 3) return false;
            foreach (var ch in s) if (ch < 'A' || ch > 'Z') return false;
            return true;
        }

        static bool IsDate(string s) =>
            s.Length == 10 && DateTime.TryParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out _);

        static bool TryEnum<T>(string s, out T value) where T : struct =>
            Enum.TryParse(s, true, out value) && Enum.IsDefined(typeof(T), value) && s == value.ToString().ToLowerInvariant();

        static uint Checksum(string s)
        {
            uint h = 2166136261;
            foreach (var b in Encoding.UTF8.GetBytes(s))
            {
                h ^= b;
                h *= 16777619;
            }
            return h;
        }
    }
}
