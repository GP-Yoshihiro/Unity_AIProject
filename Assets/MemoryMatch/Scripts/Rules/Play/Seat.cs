namespace MemoryMatch.Rules
{
    /// <summary>プレイヤー 1 人分の席。1人用は席 1 つ。</summary>
    public sealed class Seat
    {
        public readonly string Name;
        public readonly bool IsCpu;
        public int Score;
        public int Pairs;
        public int Combo;
        public int MaxCombo;
        public int Misses;

        public Seat(string name, bool isCpu)
        {
            Name = name;
            IsCpu = isCpu;
        }
    }
}
