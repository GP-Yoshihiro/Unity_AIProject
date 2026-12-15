using System;
using System.Collections.Generic;

namespace MemoryMatch.Rules
{
    public sealed class Achievement
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Condition;
        internal readonly Func<PlayResult, bool> Test;

        internal Achievement(string id, string name, string condition, Func<PlayResult, bool> test)
        {
            Id = id;
            Name = name;
            Condition = condition;
            Test = test;
        }

        public string UnlocksText
        {
            get
            {
                var items = Unlocks.ItemsFor(Id);
                if (items.Count == 0) return "—";
                var labels = new List<string>();
                foreach (var i in items) labels.Add(Unlocks.Label(i));
                return string.Join("、", labels);
            }
        }
    }

    /// <summary>003 H01〜H12。初回だけ達成し、達成日は最初の日のまま（H3）。</summary>
    public static class Achievements
    {
        public const string InitialsId = "H12";

        public static readonly IReadOnlyList<Achievement> All = new List<Achievement>
        {
            new Achievement("H01", "はじめてのクリア", "クラシックをいずれかの難易度でクリア", r => Classic(r) && r.Cleared),
            new Achievement("H02", "中級者", "クラシック NORMAL をクリア", r => Classic(r) && r.Cleared && r.Config.Difficulty == Difficulty.Normal),
            new Achievement("H03", "上級者", "クラシック HARD をクリア", r => Classic(r) && r.Cleared && r.Config.Difficulty == Difficulty.Hard),
            new Achievement("H04", "完全記憶", "1人用のいずれかのモードでミス0のまま盤面を1つ全部そろえる", r => r.Config.IsSolo && r.PerfectBoard),
            new Achievement("H05", "5コンボ", "どのモードでも5連続成立", r => r.MaxCombo >= 5),
            new Achievement("H06", "10コンボ", "どのモードでも10連続成立", r => r.MaxCombo >= 10),
            new Achievement("H07", "早業", "タイムアタック EASY を30.0秒以内", r =>
                r.Config.Mode == RunMode.TimeAttack && r.Config.Difficulty == Difficulty.Easy && r.Cleared && r.TimeTenths <= 300),
            new Achievement("H08", "時間の支配者", "制限時間で1ゲームに15ペア以上", r => r.Config.Mode == RunMode.TimeLimit && r.TotalPairs >= 15),
            new Achievement("H09", "果てなき挑戦", "エンドレスでステージ5に到達", r => r.Config.Mode == RunMode.Endless && r.Stage >= 5),
            new Achievement("H10", "勝負師", "対CPUで1位（同率含む）", r => r.Config.Mode == RunMode.VsCpu && r.Ranks[0] == 1),
            new Achievement("H11", "卓の王者", "対CPU 4人で単独1位", r =>
                r.Config.Mode == RunMode.VsCpu && r.Config.Players == 4 && r.Ranks[0] == 1 && CountFirst(r) == 1),
            new Achievement(InitialsId, "名を刻む", "ランキングにイニシャルを登録", r => false),
        };

        public static Achievement Get(string id)
        {
            foreach (var a in All) if (a.Id == id) return a;
            return null;
        }

        /// <summary>結果から新たに達成した実績を記録し、その Id を返す。</summary>
        public static List<string> Evaluate(Progress progress, PlayResult result, string today)
        {
            var newly = new List<string>();
            if (result.End == SessionEnd.None) return newly;
            foreach (var a in All)
            {
                if (progress.Has(a.Id) || !a.Test(result)) continue;
                progress.Achieved[a.Id] = today;
                newly.Add(a.Id);
            }
            return newly;
        }

        public static bool AchieveInitials(Progress progress, string today)
        {
            if (progress.Has(InitialsId)) return false;
            progress.Achieved[InitialsId] = today;
            return true;
        }

        static bool Classic(PlayResult r) => r.Config.Mode == RunMode.Classic;

        static int CountFirst(PlayResult r)
        {
            int n = 0;
            foreach (var rank in r.Ranks) if (rank == 1) n++;
            return n;
        }
    }
}
