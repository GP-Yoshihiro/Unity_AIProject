namespace MemoryMatch.Rules
{
    public enum GameEventKind
    {
        Flipped, Matched, Missed, Hidden, TurnChanged, BoardComplete, MissedOut,
        // セッション（モード）から加わるもの
        TimePenalty, TimeBonus, StageClear, Finished,
    }

    /// <summary>判定の結果。表示と音はこれだけを見て演出する。</summary>
    public readonly struct GameEvent
    {
        public readonly GameEventKind Kind;
        public readonly int A;
        public readonly int B;
        public readonly int Seat;
        public readonly int Combo;
        public readonly int Gained;

        public GameEvent(GameEventKind kind, int a = -1, int b = -1, int seat = -1, int combo = 0, int gained = 0)
        {
            Kind = kind;
            A = a;
            B = b;
            Seat = seat;
            Combo = combo;
            Gained = gained;
        }

        public override string ToString() => $"{Kind}({A},{B},seat{Seat},x{Combo},+{Gained})";
    }
}
