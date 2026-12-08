using System.Collections.Generic;
using System.Linq;

namespace MemoryMatch.Core
{
    /// <summary>選べるモード・難易度・見た目。達成済みの実績から毎回求める（保存しない）。</summary>
    public sealed class UnlockSet
    {
        private readonly HashSet<Unlockable> _open;

        internal UnlockSet(IEnumerable<Unlockable> open, bool all)
        {
            _open = new HashSet<Unlockable>(open);
            IsAll = all;
        }

        public bool IsAll { get; }

        public bool Has(Unlockable item) => IsAll || _open.Contains(item);

        public bool IsModeOpen(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.TimeAttack: return Has(Unlockable.TimeAttack);
                case GameMode.TimeLimit: return Has(Unlockable.TimeLimit);
                case GameMode.Endless: return Has(Unlockable.Endless);
                default: return true;
            }
        }

        /// <summary>0=EASY, 1=NORMAL, 2=HARD。1人用の全モードに共通。</summary>
        public bool IsDifficultyOpen(int index) => index == 0 || Has(index == 1 ? Unlockable.Normal : Unlockable.Hard);

        public bool IsOpen(CardBack back) => back == CardBack.Red || Has(Unlocks.Of(back));
        public bool IsOpen(TableColor table) => table == TableColor.Green || Has(Unlocks.Of(table));

        /// <summary>解放済みの一覧（表示・CLI 用）。</summary>
        public IEnumerable<Unlockable> Items => System.Enum.GetValues(typeof(Unlockable)).Cast<Unlockable>().Where(Has);
    }

    public static class Unlocks
    {
        public static readonly UnlockSet All = new UnlockSet(new Unlockable[0], true);

        public static UnlockSet From(IEnumerable<string> achievedIds) =>
            new UnlockSet(achievedIds.Select(Achievements.Find).Where(a => a != null).SelectMany(a => a.Rewards), false);

        /// <summary>解放条件の文（例「クラシック NORMAL をクリアで解放」）。</summary>
        public static string ReasonFor(Unlockable item)
        {
            var achievement = Achievements.All.FirstOrDefault(a => a.Rewards.Contains(item));
            return achievement == null ? "" : achievement.Condition + "で解放";
        }

        public static Unlockable Of(CardBack back) =>
            back == CardBack.Blue ? Unlockable.BackBlue : back == CardBack.Gold ? Unlockable.BackGold : Unlockable.BackBlack;

        public static Unlockable Of(TableColor table) =>
            table == TableColor.Red ? Unlockable.TableRed : table == TableColor.Blue ? Unlockable.TableBlue : Unlockable.TablePurple;

        public static Unlockable? OfMode(GameMode mode) =>
            mode == GameMode.TimeAttack ? Unlockable.TimeAttack : mode == GameMode.TimeLimit ? Unlockable.TimeLimit : mode == GameMode.Endless ? (Unlockable?)Unlockable.Endless : null;

        public static Unlockable? OfDifficulty(int index) => index == 1 ? Unlockable.Normal : index == 2 ? (Unlockable?)Unlockable.Hard : null;
    }
}
