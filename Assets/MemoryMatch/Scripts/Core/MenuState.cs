using System;

namespace MemoryMatch.Core
{
    /// <summary>Solo はクラシック（001 の1人用）。</summary>
    public enum GameMode { Solo, TimeAttack, TimeLimit, Endless, VsCpu, VsHuman }

    public enum MenuRow { Mode, Ranking, Achievements, CardBack, Table, Bgm, Se }

    /// <summary>開始前のモード・難易度・人数・画面・見た目・音量の選択。</summary>
    public sealed class MenuState
    {
        public const int MinPlayers = 2;
        public const int MaxPlayers = 4;

        private const int LastModeLine = (int)GameMode.VsHuman;
        private const int LastLine = LastModeLine + (int)MenuRow.Se;

        private static readonly BoardSpec[] Difficulties = { BoardSpec.Easy, BoardSpec.Normal, BoardSpec.Hard };
        private static readonly string[] DifficultyNames = { "EASY", "NORMAL", "HARD" };

        private int _difficulty;
        private int _versusPlayers = MinPlayers;

        public MenuState(VolumeSettings volume = null, UnlockSet unlocks = null)
        {
            Volume = volume ?? new VolumeSettings();
            Unlocks = unlocks ?? Core.Unlocks.All;
        }

        /// <summary>選べるもの。省略時はすべて解放済み。</summary>
        public UnlockSet Unlocks { get; set; }

        public CardBack CardBack { get; set; }
        public TableColor Table { get; set; }

        /// <summary>選んでいるモードまたは難易度が未解放か（モードの行のみ）。</summary>
        public bool IsLocked => Row == MenuRow.Mode && (!Unlocks.IsModeOpen(Mode) || (HasDifficulty && !Unlocks.IsDifficultyOpen(_difficulty)));

        /// <summary>未解放の理由（例「クラシック NORMAL をクリアで解放」）。解放済みなら空。</summary>
        public string LockReason
        {
            get
            {
                if (!IsLocked) return "";
                var item = !Unlocks.IsModeOpen(Mode) ? Core.Unlocks.OfMode(Mode) : Core.Unlocks.OfDifficulty(_difficulty);
                return item == null ? "" : Core.Unlocks.ReasonFor(item.Value);
            }
        }

        public GameMode Mode { get; private set; }
        public MenuRow Row { get; private set; }
        public VolumeSettings Volume { get; }
        public bool IsSolo => ModeRules.IsSolo(Mode);
        public bool HasDifficulty => ModeRules.HasDifficulty(Mode);
        public int PlayerCount => IsSolo ? 1 : _versusPlayers;
        public int DifficultyIndex => _difficulty;

        /// <summary>選んでいる難易度の盤面。エンドレスは最初のステージ（EASY）、対戦はトランプ。</summary>
        public BoardSpec Spec => !IsSolo ? BoardSpec.Trump : HasDifficulty ? Difficulties[_difficulty] : BoardSpec.Easy;
        public string DifficultyName => HasDifficulty ? DifficultyNames[_difficulty] : "";

        public bool IsCpu(int player) => Mode == GameMode.VsCpu && player > 0;

        /// <summary>上下は [モード6行, ランキング, 実績, カード裏, テーブル, BGM, SE] の1本の並び。左右はその行の値を変える。</summary>
        public void Move(int dx, int dy)
        {
            int line = Math.Clamp(Line + dy, 0, LastLine);
            if (line <= LastModeLine)
            {
                Row = MenuRow.Mode;
                Mode = (GameMode)line;
            }
            else Row = (MenuRow)(line - LastModeLine);

            if (Row == MenuRow.CardBack) CardBack = Step(CardBack, dx, Unlocks.IsOpen);
            else if (Row == MenuRow.Table) Table = Step(Table, dx, Unlocks.IsOpen);
            else if (Row == MenuRow.Bgm) Volume.ChangeBgm(dx);
            else if (Row == MenuRow.Se) Volume.ChangeSe(dx);
            else if (Row != MenuRow.Mode) return;
            else if (HasDifficulty) _difficulty = Math.Clamp(_difficulty + dx, 0, Difficulties.Length - 1);
            else if (!IsSolo) _versusPlayers = Math.Clamp(_versusPlayers + dx, MinPlayers, MaxPlayers);
        }

        /// <summary>解放済みの中で次（前）の値へ。なければそのまま（端で止まる）。</summary>
        private static T Step<T>(T current, int dx, Func<T, bool> open) where T : Enum
        {
            if (dx == 0) return current;
            var values = (T[])Enum.GetValues(typeof(T));
            for (int i = Array.IndexOf(values, current) + Math.Sign(dx); i >= 0 && i < values.Length; i += Math.Sign(dx))
            {
                if (open(values[i])) return values[i];
            }
            return current;
        }

        private int Line => Row == MenuRow.Mode ? (int)Mode : LastModeLine + (int)Row;
    }
}
