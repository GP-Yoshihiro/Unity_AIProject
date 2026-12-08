using System;
using System.Collections.Generic;
using System.Linq;

namespace MemoryMatch.Core
{
    /// <summary>実績で解放されるもの。</summary>
    public enum Unlockable { Normal, Hard, TimeAttack, TimeLimit, Endless, BackBlue, BackGold, BackBlack, TableRed, TableBlue, TablePurple }

    public sealed class Achievement
    {
        public Achievement(string id, string name, string condition, Unlockable[] rewards, Func<PlayResult, bool> test)
        {
            Id = id;
            Name = name;
            Condition = condition;
            Rewards = rewards;
            _test = test;
        }

        private readonly Func<PlayResult, bool> _test;

        public string Id { get; }
        public string Name { get; }
        public string Condition { get; }
        public IReadOnlyList<Unlockable> Rewards { get; }

        public bool Test(PlayResult result) => _test(result);
    }

    /// <summary>実績 H01〜H12（spec.md の H 表）。H12 はイニシャルの登録で判定する。</summary>
    public static class Achievements
    {
        public const string RegisterId = "H12";

        public static readonly IReadOnlyList<Achievement> All = new[]
        {
            new Achievement("H01", "はじめてのクリア", "クラシックをクリア", new[] { Unlockable.Normal, Unlockable.TimeAttack },
                r => r.Mode == GameMode.Solo && r.Cleared),
            new Achievement("H02", "中級者", "クラシック NORMAL をクリア", new[] { Unlockable.Hard, Unlockable.TimeLimit },
                r => r.Mode == GameMode.Solo && r.Cleared && r.Difficulty == "NORMAL"),
            new Achievement("H03", "上級者", "クラシック HARD をクリア", new[] { Unlockable.Endless },
                r => r.Mode == GameMode.Solo && r.Cleared && r.Difficulty == "HARD"),
            new Achievement("H04", "完全記憶", "1人用でミス0のまま盤面を全部そろえる", new[] { Unlockable.BackBlue },
                r => ModeRules.IsSolo(r.Mode) && r.HadPerfectBoard),
            new Achievement("H05", "5コンボ", "5連続で成立させる", new[] { Unlockable.TableRed },
                r => r.MaxCombo >= 5),
            new Achievement("H06", "10コンボ", "10連続で成立させる", new[] { Unlockable.BackGold },
                r => r.MaxCombo >= 10),
            new Achievement("H07", "早業", "タイムアタック EASY を30.0秒以内にクリア", new[] { Unlockable.TableBlue },
                r => r.Mode == GameMode.TimeAttack && r.Difficulty == "EASY" && r.Cleared && r.Tenths <= 300),
            new Achievement("H08", "時間の支配者", "制限時間で1ゲームに15ペア以上", new[] { Unlockable.TablePurple },
                r => r.Mode == GameMode.TimeLimit && r.TotalPairs >= 15),
            new Achievement("H09", "果てなき挑戦", "エンドレスでステージ5に到達", new[] { Unlockable.BackBlack },
                r => r.Mode == GameMode.Endless && r.Stage >= 5),
            new Achievement("H10", "勝負師", "対CPUで1位になる", new Unlockable[0],
                r => r.Mode == GameMode.VsCpu && r.Ranks[0] == 1),
            new Achievement("H11", "卓の王者", "対CPU 4人で単独1位になる", new Unlockable[0],
                r => r.Mode == GameMode.VsCpu && r.PlayerCount == 4 && r.Ranks[0] == 1 && r.Ranks.Count(x => x == 1) == 1),
            new Achievement(RegisterId, "名を刻む", "ランキングにイニシャルを登録する", new Unlockable[0],
                r => false),
        };

        public static Achievement Find(string id) => All.FirstOrDefault(a => a.Id == id);

        /// <summary>結果から満たした実績（H12 を除く）。</summary>
        public static IEnumerable<Achievement> Evaluate(PlayResult result) => All.Where(a => a.Test(result));
    }
}
