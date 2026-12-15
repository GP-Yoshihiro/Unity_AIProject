using System;

namespace MemoryMatch.Rules
{
    public enum MenuRow { Classic, TimeAttack, TimeLimit, Endless, VsCpu, VsHuman, Ranking, Achievements, CardBack, Table, Bgm, Se }

    public enum MenuActionKind { None, Start, OpenRanking, OpenAchievements, Locked }

    public readonly struct MenuAction
    {
        public readonly MenuActionKind Kind;
        public readonly RunConfig Config;

        public MenuAction(MenuActionKind kind, RunConfig config = default)
        {
            Kind = kind;
            Config = config;
        }
    }

    /// <summary>メニューの選択（001 B1/D1, 002 S4, 003 FR-001, L2, L4）。上下・左右は端で止まる。</summary>
    public sealed class MenuModel
    {
        public static readonly MenuRow[] Rows = (MenuRow[])Enum.GetValues(typeof(MenuRow));

        readonly Progress progress;
        int rowIndex;

        public MenuModel(Progress progress, int bgm, int se)
        {
            this.progress = progress;
            Bgm = bgm;
            Se = se;
        }

        public MenuRow Row => Rows[rowIndex];
        public Difficulty Difficulty { get; private set; } = Difficulty.Easy;
        public int Players { get; private set; } = 2;
        public int Bgm { get; private set; }
        public int Se { get; private set; }
        public Progress Progress => progress;

        public static RunMode? ModeOf(MenuRow row) => (int)row <= (int)MenuRow.VsHuman ? (RunMode)(int)row : (RunMode?)null;

        public bool Up() => MoveRow(-1);
        public bool Down() => MoveRow(1);
        public bool Left() => Step(-1);
        public bool Right() => Step(1);

        public void Select(MenuRow row) => rowIndex = Array.IndexOf(Rows, row);

        /// <summary>別のモデルの選択位置（行・難易度・人数）を引き継ぐ。</summary>
        public void CopySelection(MenuModel other)
        {
            rowIndex = other.rowIndex;
            Difficulty = other.Difficulty;
            Players = other.Players;
        }

        /// <summary>選んでいる位置が未解放なら、その解放条件。</summary>
        public string LockText()
        {
            var mode = ModeOf(Row);
            if (!mode.HasValue) return null;
            var modeItem = Unlocks.ModeItem(mode.Value);
            if (modeItem.HasValue && !Unlocks.IsOpen(progress, modeItem.Value)) return Unlocks.Condition(modeItem.Value);
            if (new RunConfig(mode.Value, Difficulty).UsesDifficulty)
            {
                var d = Unlocks.DifficultyItem(Difficulty);
                if (d.HasValue && !Unlocks.IsOpen(progress, d.Value)) return Unlocks.Condition(d.Value);
            }
            return null;
        }

        public bool IsModeLocked(MenuRow row)
        {
            var mode = ModeOf(row);
            return mode.HasValue && !Unlocks.ModeOpen(progress, mode.Value);
        }

        public MenuAction Confirm()
        {
            switch (Row)
            {
                case MenuRow.Ranking: return new MenuAction(MenuActionKind.OpenRanking);
                case MenuRow.Achievements: return new MenuAction(MenuActionKind.OpenAchievements);
            }
            var mode = ModeOf(Row);
            if (!mode.HasValue) return new MenuAction(MenuActionKind.None);
            if (LockText() != null) return new MenuAction(MenuActionKind.Locked);
            return new MenuAction(MenuActionKind.Start, new RunConfig(mode.Value, Difficulty, Players));
        }

        bool MoveRow(int delta)
        {
            int next = Math.Max(0, Math.Min(Rows.Length - 1, rowIndex + delta));
            if (next == rowIndex) return false;
            rowIndex = next;
            return true;
        }

        bool Step(int delta)
        {
            switch (Row)
            {
                case MenuRow.Classic:
                case MenuRow.TimeAttack:
                case MenuRow.TimeLimit:
                {
                    int d = Clamp((int)Difficulty + delta, 0, 2);
                    if (d == (int)Difficulty) return false;
                    Difficulty = (Difficulty)d;
                    return true;
                }
                case MenuRow.VsCpu:
                case MenuRow.VsHuman:
                {
                    int n = Clamp(Players + delta, 2, 4);
                    if (n == Players) return false;
                    Players = n;
                    return true;
                }
                case MenuRow.CardBack:
                {
                    var open = Unlocks.OpenBacks(progress);
                    int i = Clamp(open.IndexOf(progress.Back) + delta, 0, open.Count - 1);
                    if (open[i] == progress.Back) return false;
                    progress.Back = open[i];
                    return true;
                }
                case MenuRow.Table:
                {
                    var open = Unlocks.OpenTables(progress);
                    int i = Clamp(open.IndexOf(progress.Table) + delta, 0, open.Count - 1);
                    if (open[i] == progress.Table) return false;
                    progress.Table = open[i];
                    return true;
                }
                case MenuRow.Bgm:
                {
                    int v = Clamp(Bgm + delta, 0, Volume.Max);
                    if (v == Bgm) return false;
                    Bgm = v;
                    return true;
                }
                case MenuRow.Se:
                {
                    int v = Clamp(Se + delta, 0, Volume.Max);
                    if (v == Se) return false;
                    Se = v;
                    return true;
                }
                default:
                    return false;
            }
        }

        static int Clamp(int v, int lo, int hi) => Math.Max(lo, Math.Min(hi, v));
    }

    /// <summary>音量の 11 段階（002 S4, research R8）。</summary>
    public static class Volume
    {
        public const int Max = 10;
        public const int DefaultBgm = 5;
        public const int DefaultSe = 7;

        public static float Gain(int step)
        {
            float x = Math.Max(0, Math.Min(Max, step)) / (float)Max;
            return x * x;
        }
    }
}
