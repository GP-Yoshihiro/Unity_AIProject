using System.Collections.Generic;
using System.Linq;

namespace MemoryMatch.Core
{
    /// <summary>ランキング・実績の達成日・見た目の選択・最後のイニシャル。アプリを終了しても残す。</summary>
    public sealed class ProgressBook
    {
        private readonly Dictionary<string, string> _achieved = new Dictionary<string, string>();
        private bool _registeredSinceCommit;

        public RankingBook Rankings { get; } = new RankingBook();

        /// <summary>実績 Id → 達成日（yyyy-MM-dd）。</summary>
        public IReadOnlyDictionary<string, string> Achieved => _achieved;

        public CardBack CardBack { get; private set; } = CardBack.Red;
        public TableColor Table { get; private set; } = TableColor.Green;

        /// <summary>最後に登録したイニシャル。なければ空。</summary>
        public string LastInitials { get; private set; } = "";

        /// <summary>ランキングに入る人（プレイヤー番号）。1人用は本人、対CPU は人間（P1）、対人は1位の全員。</summary>
        public int[] Candidates(PlayResult result)
        {
            var category = RecordCategory.For(result);
            IEnumerable<int> players;
            if (ModeRules.IsSolo(result.Mode) || result.Mode == GameMode.VsCpu) players = new[] { 0 };
            else players = Enumerable.Range(0, result.PlayerCount).Where(p => result.Ranks[p] == 1);
            return players.Where(p => Rankings.Qualifies(category, ValueOf(result, p))).ToArray();
        }

        /// <summary>ランキングに登録する。入った順位（入らなければ 0）。</summary>
        public int Register(PlayResult result, int player, string initials, string date)
        {
            var category = RecordCategory.For(result);
            int stage = result.Mode == GameMode.Endless ? result.Stage : 0;
            int rank = Rankings.Insert(category, new RecordEntry(initials, ValueOf(result, player), stage, date));
            LastInitials = initials;
            if (rank > 0) _registeredSinceCommit = true;
            return rank;
        }

        /// <summary>選べるもの（達成済みの実績から求める）。</summary>
        public UnlockSet Unlocked => Unlocks.From(_achieved.Keys);

        /// <summary>
        /// 自然に終わったゲームの実績を判定し、新しく達成したものを返す（達成日は最初の日のまま）。
        /// 前回の Commit から登録があれば H12 も判定する。
        /// </summary>
        public IReadOnlyList<Achievement> Commit(PlayResult result, string date)
        {
            var met = Achievements.Evaluate(result).ToList();
            if (_registeredSinceCommit) met.Add(Achievements.Find(Achievements.RegisterId));
            _registeredSinceCommit = false;
            var fresh = met.Where(a => !_achieved.ContainsKey(a.Id)).ToList();
            foreach (var a in fresh) _achieved[a.Id] = date;
            return fresh;
        }

        public static int ValueOf(PlayResult result, int player) =>
            result.Mode == GameMode.TimeAttack ? result.Tenths : result.Scores[player];

        /// <summary>保存データの取り込み用。</summary>
        public void MarkAchieved(string id, string date)
        {
            if (!_achieved.ContainsKey(id)) _achieved[id] = date;
        }

        /// <summary>見た目を選ぶ。未解放のもの（open で判定、省略時は実績から）は既定（赤・緑）にする。</summary>
        public void SetLook(CardBack back, TableColor table, UnlockSet open = null)
        {
            open = open ?? Unlocked;
            CardBack = open.IsOpen(back) ? back : CardBack.Red;
            Table = open.IsOpen(table) ? table : TableColor.Green;
        }

        public void SetLastInitials(string initials) => LastInitials = initials;
    }
}
