using System;
using System.Collections.Generic;

namespace MemoryMatch.Rules
{
    /// <summary>1 回のプレイ。モードごとの盤面・終わり方・時間を MatchGame の上に重ねる（001・003）。</summary>
    public sealed class RunSession
    {
        public const double TimeLimitStart = 60.0;
        public const double TimeLimitBonus = 3.0;
        public const double TimeAttackPenalty = 5.0;
        public const int EndlessMisses = 10;
        public const int EndlessRecover = 3;

        public readonly RunConfig Config;
        readonly SeedSource rng;
        readonly Seat[] seats;

        public MatchGame Game { get; private set; }
        public bool ClockRunning;
        public double Elapsed { get; private set; }
        public double Penalty { get; private set; }
        public double Remaining { get; private set; } = TimeLimitStart;
        public int Stage { get; private set; } = 1;
        public int MissesLeft { get; private set; } = EndlessMisses;
        public bool AwaitingNextBoard { get; private set; }
        public SessionEnd End { get; private set; }
        public bool PerfectBoard { get; private set; }
        int missesAtBoardStart;

        public RunSession(RunConfig config, SeedSource rng)
        {
            Config = config;
            this.rng = rng;
            seats = CreateSeats(config);
            Game = DealBoard();
        }

        public bool Finished => End != SessionEnd.None;
        public SeedSource Random => rng;

        public double DisplayTime => Config.Mode switch
        {
            RunMode.TimeAttack => Elapsed + Penalty,
            RunMode.TimeLimit => Remaining,
            _ => 0.0,
        };

        public static int ToTenths(double seconds) => (int)Math.Floor(seconds * 10 + 1e-6);

        public Layout CurrentLayout()
        {
            if (Config.IsVersus) return new Layout(13, 4);
            if (Config.Mode == RunMode.Endless)
                return Stage == 1 ? new Layout(4, 3) : Stage == 2 ? new Layout(4, 4) : new Layout(6, 4);
            return Layout.ForDifficulty(Config.Difficulty);
        }

        public bool Move(int dx, int dy) => !Finished && !AwaitingNextBoard && Game.Move(dx, dy);

        public List<GameEvent> Press() => Handle(Game.Press());

        public List<GameEvent> PressAt(int index) => Handle(Game.PressAt(index));

        /// <summary>時間を進める。制限時間が 0 になったら true。</summary>
        public bool Tick(double dt)
        {
            if (!ClockRunning || Finished) return false;
            if (Config.Mode == RunMode.TimeAttack) Elapsed += dt;
            else if (Config.Mode == RunMode.TimeLimit)
            {
                Remaining -= dt;
                if (Remaining <= 0)
                {
                    Remaining = 0;
                    Game.Stop();
                    Finish(SessionEnd.TimeUp);
                    return true;
                }
            }
            return false;
        }

        /// <summary>制限時間・エンドレスで、そろえた盤面の次を配る。</summary>
        public void StartNextBoard()
        {
            if (!AwaitingNextBoard) return;
            AwaitingNextBoard = false;
            if (Config.Mode == RunMode.Endless) Stage++;
            Game = DealBoard();
        }

        public PlayResult Result()
        {
            var n = seats.Length;
            var r = new PlayResult
            {
                Config = Config,
                End = End,
                Names = new string[n],
                Scores = new int[n],
                Human = new bool[n],
                TimeTenths = Config.Mode == RunMode.TimeAttack ? ToTenths(DisplayTime) : 0,
                Misses = seats[0].Misses,
                TotalPairs = seats[0].Pairs,
                Stage = Stage,
                PerfectBoard = PerfectBoard,
            };
            for (int i = 0; i < n; i++)
            {
                r.Names[i] = seats[i].Name;
                r.Scores[i] = seats[i].Score;
                r.Human[i] = !seats[i].IsCpu;
                if (r.Human[i]) r.MaxCombo = Math.Max(r.MaxCombo, seats[i].MaxCombo);
            }
            r.Ranks = Standings.Rank(r.Scores);
            return r;
        }

        List<GameEvent> Handle(List<GameEvent> events)
        {
            if (Finished || events.Count == 0) return events;
            var added = new List<GameEvent>();
            foreach (var e in events)
            {
                switch (e.Kind)
                {
                    case GameEventKind.Matched when Config.Mode == RunMode.TimeLimit:
                        Remaining += TimeLimitBonus;
                        added.Add(new GameEvent(GameEventKind.TimeBonus, gained: (int)TimeLimitBonus));
                        break;
                    case GameEventKind.Missed when Config.Mode == RunMode.TimeAttack:
                        Penalty += TimeAttackPenalty;
                        added.Add(new GameEvent(GameEventKind.TimePenalty, gained: (int)TimeAttackPenalty));
                        break;
                    case GameEventKind.Missed when Config.Mode == RunMode.Endless:
                        MissesLeft--;
                        if (MissesLeft <= 0)
                        {
                            MissesLeft = 0;
                            Game.Stop();
                            added.Add(Finish(SessionEnd.GameOver));
                        }
                        break;
                    case GameEventKind.MissedOut:
                        added.Add(Finish(SessionEnd.GameOver));
                        break;
                    case GameEventKind.BoardComplete:
                        added.Add(BoardDone());
                        break;
                }
            }
            events.AddRange(added);
            return events;
        }

        GameEvent BoardDone()
        {
            if (Config.IsSolo && seats[0].Misses == missesAtBoardStart) PerfectBoard = true;
            switch (Config.Mode)
            {
                case RunMode.TimeLimit:
                case RunMode.Endless:
                    if (Config.Mode == RunMode.Endless) MissesLeft = Math.Min(EndlessMisses, MissesLeft + EndlessRecover);
                    AwaitingNextBoard = true;
                    ClockRunning = false;
                    return new GameEvent(GameEventKind.StageClear, Stage);
                case RunMode.VsCpu:
                case RunMode.VsHuman:
                    return Finish(SessionEnd.Completed);
                default:
                    return Finish(SessionEnd.Cleared);
            }
        }

        GameEvent Finish(SessionEnd end)
        {
            End = end;
            ClockRunning = false;
            return new GameEvent(GameEventKind.Finished, (int)end);
        }

        MatchGame DealBoard()
        {
            var layout = CurrentLayout();
            var cards = Config.IsVersus ? Dealer.DealTrump(rng) : Dealer.DealSymbols(layout.Pairs, rng);
            int? limit = Config.Mode == RunMode.Classic ? ClassicMissLimit(Config.Difficulty) : (int?)null;
            missesAtBoardStart = seats[0].Misses;
            return new MatchGame(cards, layout, seats, limit);
        }

        static int ClassicMissLimit(Difficulty d) => RunConfig.ClassicMissLimit(d);

        static Seat[] CreateSeats(RunConfig config)
        {
            if (config.IsSolo) return new[] { new Seat("P1", false) };
            var seats = new Seat[config.Players];
            for (int i = 0; i < seats.Length; i++)
            {
                bool cpu = config.Mode == RunMode.VsCpu && i > 0;
                seats[i] = new Seat(cpu ? "CPU " + i : "P" + (i + 1), cpu);
            }
            return seats;
        }
    }
}
