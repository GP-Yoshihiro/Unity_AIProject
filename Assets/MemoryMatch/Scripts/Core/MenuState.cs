using System;

namespace MemoryMatch.Core
{
    public enum GameMode { Solo, VsCpu, VsHuman }

    public enum MenuRow { Mode, Bgm, Se }

    /// <summary>開始前のモード・難易度・人数・音量の選択。</summary>
    public sealed class MenuState
    {
        public const int MinPlayers = 2;
        public const int MaxPlayers = 4;

        private const int LastModeLine = (int)GameMode.VsHuman;
        private const int LastLine = LastModeLine + 2;

        private static readonly BoardSpec[] Difficulties = { BoardSpec.Easy, BoardSpec.Normal, BoardSpec.Hard };
        private static readonly string[] DifficultyNames = { "EASY", "NORMAL", "HARD" };

        private int _difficulty;
        private int _versusPlayers = MinPlayers;

        public MenuState(VolumeSettings volume = null)
        {
            Volume = volume ?? new VolumeSettings();
        }

        public GameMode Mode { get; private set; }
        public MenuRow Row { get; private set; }
        public VolumeSettings Volume { get; }
        public int PlayerCount => Mode == GameMode.Solo ? 1 : _versusPlayers;

        public BoardSpec Spec => Mode == GameMode.Solo ? Difficulties[_difficulty] : BoardSpec.Trump;
        public string DifficultyName => DifficultyNames[_difficulty];

        public bool IsCpu(int player) => Mode == GameMode.VsCpu && player > 0;

        /// <summary>上下は [モード3行, BGM, SE] の1本の並び。左右はその行の値を変える。</summary>
        public void Move(int dx, int dy)
        {
            int line = Math.Clamp(Line + dy, 0, LastLine);
            if (line <= LastModeLine)
            {
                Row = MenuRow.Mode;
                Mode = (GameMode)line;
            }
            else Row = line == LastModeLine + 1 ? MenuRow.Bgm : MenuRow.Se;

            if (Row == MenuRow.Bgm) Volume.ChangeBgm(dx);
            else if (Row == MenuRow.Se) Volume.ChangeSe(dx);
            else if (Mode == GameMode.Solo) _difficulty = Math.Clamp(_difficulty + dx, 0, Difficulties.Length - 1);
            else _versusPlayers = Math.Clamp(_versusPlayers + dx, MinPlayers, MaxPlayers);
        }

        private int Line => Row == MenuRow.Mode ? (int)Mode : LastModeLine + (int)Row;
    }
}
