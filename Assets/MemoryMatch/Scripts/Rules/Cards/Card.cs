namespace MemoryMatch.Rules
{
    public enum CardState { Down, Up, Matched }

    public sealed class Card
    {
        public readonly Face Face;
        public CardState State = CardState.Down;
        public int Owner = -1;

        public Card(Face face)
        {
            Face = face;
        }
    }
}
