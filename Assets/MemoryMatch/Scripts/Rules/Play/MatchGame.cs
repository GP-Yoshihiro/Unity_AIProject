using System;
using System.Collections.Generic;

namespace MemoryMatch.Rules
{
    public enum GamePhase { Playing, BoardComplete, MissedOut, Stopped }

    /// <summary>1 枚の盤面の上でのめくり・判定・得点・手番（001 M1〜M5, A1〜A3, B2〜B6）。</summary>
    public sealed class MatchGame
    {
        public const int MatchPoints = 100;
        public const int MaxMultiplier = 5;
        public const int MissPenalty = 10;

        public readonly Card[] Cards;
        public readonly Layout Layout;
        public readonly Seat[] Seats;
        public readonly int? MissLimit;

        public int Cursor { get; private set; }
        public int First { get; private set; } = -1;
        public int Second { get; private set; } = -1;
        public bool HidePending { get; private set; }
        public int Turn { get; private set; }
        public GamePhase Phase { get; private set; } = GamePhase.Playing;

        static readonly List<GameEvent> None = new List<GameEvent>();

        public MatchGame(Card[] cards, Layout layout, Seat[] seats, int? missLimit)
        {
            if (cards.Length != layout.Count) throw new ArgumentException("cards and layout differ");
            Cards = cards;
            Layout = layout;
            Seats = seats;
            MissLimit = missLimit;
        }

        public bool IsVersus => Seats.Length > 1;
        public Seat Current => Seats[Turn];
        public int CursorX => Cursor % Layout.Cols;
        public int CursorY => Cursor / Layout.Cols;
        public int MatchedPairs => CountMatched() / 2;

        public bool Move(int dx, int dy)
        {
            if (Phase != GamePhase.Playing) return false;
            int x = Math.Max(0, Math.Min(Layout.Cols - 1, CursorX + dx));
            int y = Math.Max(0, Math.Min(Layout.Rows - 1, CursorY + dy));
            int next = y * Layout.Cols + x;
            if (next == Cursor) return false;
            Cursor = next;
            return true;
        }

        public List<GameEvent> PressAt(int index)
        {
            if (Phase != GamePhase.Playing) return None;
            Cursor = index;
            return Press();
        }

        public List<GameEvent> Press()
        {
            if (Phase != GamePhase.Playing) return None;
            if (HidePending) return HideMiss();

            var card = Cards[Cursor];
            if (card.State != CardState.Down) return None;

            card.State = CardState.Up;
            var events = new List<GameEvent> { new GameEvent(GameEventKind.Flipped, Cursor, seat: Turn) };
            if (First < 0)
            {
                First = Cursor;
                return events;
            }

            Second = Cursor;
            if (Cards[First].Face.Pairs(Cards[Second].Face)) Match(events);
            else Miss(events);
            return events;
        }

        /// <summary>時間切れなど、外側の理由でその場で終える。めくり途中のカードは数えない。</summary>
        public void Stop()
        {
            if (Phase == GamePhase.Playing) Phase = GamePhase.Stopped;
        }

        void Match(List<GameEvent> events)
        {
            var seat = Current;
            Cards[First].State = CardState.Matched;
            Cards[Second].State = CardState.Matched;
            Cards[First].Owner = Turn;
            Cards[Second].Owner = Turn;
            seat.Combo++;
            seat.MaxCombo = Math.Max(seat.MaxCombo, seat.Combo);
            int gained = MatchPoints * Math.Min(seat.Combo, MaxMultiplier);
            seat.Score += gained;
            seat.Pairs++;
            events.Add(new GameEvent(GameEventKind.Matched, First, Second, Turn, seat.Combo, gained));
            First = Second = -1;

            if (CountMatched() == Cards.Length)
            {
                Phase = GamePhase.BoardComplete;
                events.Add(new GameEvent(GameEventKind.BoardComplete, seat: Turn));
            }
        }

        void Miss(List<GameEvent> events)
        {
            var seat = Current;
            seat.Misses++;
            seat.Score = Math.Max(0, seat.Score - MissPenalty);
            seat.Combo = 0;
            events.Add(new GameEvent(GameEventKind.Missed, First, Second, Turn));

            if (MissLimit.HasValue && seat.Misses >= MissLimit.Value)
            {
                Phase = GamePhase.MissedOut;
                events.Add(new GameEvent(GameEventKind.MissedOut, First, Second, Turn));
                return;
            }
            HidePending = true;
        }

        List<GameEvent> HideMiss()
        {
            var events = new List<GameEvent>();
            Cards[First].State = CardState.Down;
            Cards[Second].State = CardState.Down;
            events.Add(new GameEvent(GameEventKind.Hidden, First, Second, Turn));
            First = Second = -1;
            HidePending = false;
            if (IsVersus)
            {
                Turn = (Turn + 1) % Seats.Length;
                events.Add(new GameEvent(GameEventKind.TurnChanged, seat: Turn));
            }
            return events;
        }

        int CountMatched()
        {
            int n = 0;
            foreach (var c in Cards) if (c.State == CardState.Matched) n++;
            return n;
        }
    }
}
