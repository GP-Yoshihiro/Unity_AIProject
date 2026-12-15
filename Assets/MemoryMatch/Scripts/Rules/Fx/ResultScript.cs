using System.Collections.Generic;
using System.Globalization;

namespace MemoryMatch.Rules
{
    public sealed class ResultStep
    {
        public string Text;
        public int CountTo = -1;
        public int[] Seats = new int[0];
        public int Rank;
        public bool Big;
        public bool Heading;
    }

    /// <summary>リザルトの発表順（002 U5〜U8, 003 A3/T4/N4）。</summary>
    public sealed class ResultScript
    {
        public readonly List<ResultStep> Steps = new List<ResultStep>();
        public bool Celebrate;

        public static ResultScript For(PlayResult r) => r.Config.IsVersus ? Versus(r) : Solo(r);

        static ResultScript Solo(PlayResult r)
        {
            var s = new ResultScript { Celebrate = r.Cleared };
            s.Steps.Add(new ResultStep { Text = Heading(r.End), Heading = true, Big = true });
            switch (r.Config.Mode)
            {
                case RunMode.TimeAttack:
                    s.Line("タイム " + (r.TimeTenths / 10.0).ToString("0.0", CultureInfo.InvariantCulture) + " 秒");
                    s.Line("ミス " + r.Misses);
                    break;
                case RunMode.TimeLimit:
                    s.Line("成立ペア " + r.TotalPairs);
                    break;
                case RunMode.Endless:
                    s.Line("到達ステージ " + r.Stage);
                    break;
                default:
                    s.Line("ペア " + r.TotalPairs);
                    s.Line("ミス " + r.Misses);
                    break;
            }
            s.Steps.Add(new ResultStep { Text = "スコア", CountTo = r.SoloScore });
            return s;
        }

        static ResultScript Versus(PlayResult r)
        {
            var s = new ResultScript();
            s.Steps.Add(new ResultStep { Text = "RESULT", Heading = true });
            var ranks = new SortedSet<int>(r.Ranks);
            var order = new List<int>(ranks);
            order.Reverse();
            foreach (var rank in order)
            {
                var seats = new List<int>();
                for (int i = 0; i < r.Ranks.Length; i++) if (r.Ranks[i] == rank) seats.Add(i);
                s.Steps.Add(new ResultStep { Text = rank + "位", Rank = rank, Seats = seats.ToArray(), Big = rank == 1 });
            }
            for (int i = 0; i < r.Ranks.Length; i++)
                if (r.Ranks[i] == 1 && r.Human[i]) s.Celebrate = true;
            return s;
        }

        void Line(string text) => Steps.Add(new ResultStep { Text = text });

        static string Heading(SessionEnd end) => end switch
        {
            SessionEnd.Cleared => "CLEAR!",
            SessionEnd.TimeUp => "TIME UP",
            _ => "GAME OVER",
        };
    }
}
