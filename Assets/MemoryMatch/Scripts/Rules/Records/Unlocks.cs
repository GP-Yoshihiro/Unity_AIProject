using System.Collections.Generic;

namespace MemoryMatch.Rules
{
    public enum UnlockItem { Normal, Hard, TimeAttack, TimeLimit, Endless, BackBlue, BackGold, BackBlack, TableRed, TableBlue, TablePurple }

    /// <summary>実績から解放されるもの（003 H 表の「解放するもの」、L1〜L4）。</summary>
    public static class Unlocks
    {
        static readonly Dictionary<UnlockItem, string> Source = new Dictionary<UnlockItem, string>
        {
            [UnlockItem.Normal] = "H01",
            [UnlockItem.TimeAttack] = "H01",
            [UnlockItem.Hard] = "H02",
            [UnlockItem.TimeLimit] = "H02",
            [UnlockItem.Endless] = "H03",
            [UnlockItem.BackBlue] = "H04",
            [UnlockItem.TableRed] = "H05",
            [UnlockItem.BackGold] = "H06",
            [UnlockItem.TableBlue] = "H07",
            [UnlockItem.TablePurple] = "H08",
            [UnlockItem.BackBlack] = "H09",
        };

        static readonly Dictionary<string, string> ConditionText = new Dictionary<string, string>
        {
            ["H01"] = "クラシックをクリアで解放",
            ["H02"] = "クラシック NORMAL をクリアで解放",
            ["H03"] = "クラシック HARD をクリアで解放",
            ["H04"] = "1人用でミス0のまま盤面をそろえると解放",
            ["H05"] = "5コンボで解放",
            ["H06"] = "10コンボで解放",
            ["H07"] = "タイムアタック EASY を30.0秒以内で解放",
            ["H08"] = "制限時間で1ゲーム15ペア以上で解放",
            ["H09"] = "エンドレスでステージ5に到達で解放",
        };

        public static bool IsOpen(Progress p, UnlockItem item) => p.Has(Source[item]);

        public static string Condition(UnlockItem item) => ConditionText[Source[item]];

        public static List<UnlockItem> ItemsFor(string achievementId)
        {
            var list = new List<UnlockItem>();
            foreach (UnlockItem item in System.Enum.GetValues(typeof(UnlockItem)))
                if (Source[item] == achievementId) list.Add(item);
            return list;
        }

        public static string Label(UnlockItem item) => item switch
        {
            UnlockItem.Normal => "NORMAL",
            UnlockItem.Hard => "HARD",
            UnlockItem.TimeAttack => "タイムアタック",
            UnlockItem.TimeLimit => "制限時間",
            UnlockItem.Endless => "エンドレス",
            UnlockItem.BackBlue => "カード裏「青」",
            UnlockItem.BackGold => "カード裏「金」",
            UnlockItem.BackBlack => "カード裏「黒」",
            UnlockItem.TableRed => "テーブル「赤」",
            UnlockItem.TableBlue => "テーブル「青」",
            _ => "テーブル「紫」",
        };

        public static UnlockItem? ModeItem(RunMode mode) => mode switch
        {
            RunMode.TimeAttack => UnlockItem.TimeAttack,
            RunMode.TimeLimit => UnlockItem.TimeLimit,
            RunMode.Endless => UnlockItem.Endless,
            _ => (UnlockItem?)null,
        };

        public static UnlockItem? DifficultyItem(Difficulty d) => d switch
        {
            Difficulty.Normal => UnlockItem.Normal,
            Difficulty.Hard => UnlockItem.Hard,
            _ => (UnlockItem?)null,
        };

        public static UnlockItem? BackItem(CardBack b) => b switch
        {
            CardBack.Blue => UnlockItem.BackBlue,
            CardBack.Gold => UnlockItem.BackGold,
            CardBack.Black => UnlockItem.BackBlack,
            _ => (UnlockItem?)null,
        };

        public static UnlockItem? TableItem(TableColor t) => t switch
        {
            TableColor.Red => UnlockItem.TableRed,
            TableColor.Blue => UnlockItem.TableBlue,
            TableColor.Purple => UnlockItem.TablePurple,
            _ => (UnlockItem?)null,
        };

        public static bool ModeOpen(Progress p, RunMode mode) => Open(p, ModeItem(mode));
        public static bool DifficultyOpen(Progress p, Difficulty d) => Open(p, DifficultyItem(d));
        public static bool BackOpen(Progress p, CardBack b) => Open(p, BackItem(b));
        public static bool TableOpen(Progress p, TableColor t) => Open(p, TableItem(t));

        public static List<CardBack> OpenBacks(Progress p)
        {
            var list = new List<CardBack>();
            foreach (CardBack b in System.Enum.GetValues(typeof(CardBack))) if (BackOpen(p, b)) list.Add(b);
            return list;
        }

        public static List<TableColor> OpenTables(Progress p)
        {
            var list = new List<TableColor>();
            foreach (TableColor t in System.Enum.GetValues(typeof(TableColor))) if (TableOpen(p, t)) list.Add(t);
            return list;
        }

        static bool Open(Progress p, UnlockItem? item) => !item.HasValue || IsOpen(p, item.Value);
    }
}
