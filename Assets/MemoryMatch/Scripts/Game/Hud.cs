using System.Collections.Generic;
using System.Globalization;
using MemoryMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>画面上部の得点枠（001 V1/V2, E2, 002 U4, 003 FR-007, R2, N1）。</summary>
    public sealed class Hud
    {
        public const float Top = 44f;
        public const float Height = 150f;

        sealed class Frame
        {
            public RectTransform Root;
            public Image Border;
            public Image Fill;
            public Text Title;
            public Text Value;
            public Text Sub;
            public CountUp Count;
            public float BounceT = -1f;
            public Color Accent;
        }

        readonly RectTransform root;
        readonly List<Frame> frames = new List<Frame>();
        readonly List<Frame> seatFrames = new List<Frame>();
        Frame pairs, misses, score, combo, time, best, stage;
        Text timePop;
        float timePopT = -1f;
        RunSession session;

        public Hud(Transform parent)
        {
            root = Ui.Rect(parent, "Hud");
            root.anchorMin = new Vector2(0, 1);
            root.anchorMax = new Vector2(1, 1);
            root.pivot = new Vector2(0.5f, 1);
            root.anchoredPosition = new Vector2(0, -Top);
            root.sizeDelta = new Vector2(0, Height);
        }

        public bool Counting { get; private set; }

        public void Setup(RunSession s, string bestText)
        {
            session = s;
            foreach (Transform c in root) Object.Destroy(c.gameObject);
            frames.Clear();
            seatFrames.Clear();
            pairs = misses = score = combo = time = best = stage = null;

            var specs = new List<(string key, float width)>();
            var gold = Ui.Hex("#e8c44a");
            if (s.Config.IsVersus)
            {
                float w = s.Game.Seats.Length == 4 ? 330 : 370;
                for (int i = 0; i < s.Game.Seats.Length; i++)
                {
                    var f = NewFrame(s.Game.Seats[i].Name, w, CardArt.SeatColors[i], true, true);
                    seatFrames.Add(f);
                }
                best = NewFrame("BEST", 200, gold, false);
            }
            else
            {
                if (s.Config.Mode == RunMode.Endless) stage = NewFrame("STAGE", 170, gold, false);
                pairs = NewFrame(s.Config.Mode == RunMode.TimeLimit ? "成立ペア" : "成立", 190, gold, false);
                if (s.Config.Mode != RunMode.TimeLimit) misses = NewFrame(s.Config.Mode == RunMode.Endless ? "残りミス" : "ミス", 190, gold, false);
                score = NewFrame("SCORE", 320, gold, true, true);
                combo = NewFrame("COMBO", 180, gold, false);
                if (s.Config.IsTimed) time = NewFrame(s.Config.Mode == RunMode.TimeAttack ? "TIME" : "残り時間", 250, gold, true);
                best = NewFrame("BEST", 220, gold, false);
            }
            LayoutRow();
            best.Value.text = bestText ?? "---";
            best.Value.fontSize = 34;

            if (time != null)
            {
                timePop = Ui.Text(time.Root, "Pop", "", 34, Ui.Hex("#ffdf6e"));
                timePop.fontStyle = FontStyle.Bold;
                timePop.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(60, 0), new Vector2(120, 50));
                Ui.Outline(timePop, Color.black);
            }
            Refresh(true);
        }

        public void Refresh(bool snap = false)
        {
            if (session == null) return;
            var g = session.Game;
            if (session.Config.IsVersus)
            {
                for (int i = 0; i < seatFrames.Count; i++)
                {
                    var f = seatFrames[i];
                    var seat = g.Seats[i];
                    SetCount(f, seat.Score, snap);
                    f.Sub.text = $"ペア {seat.Pairs}   コンボ {seat.Combo}";
                    bool turn = i == g.Turn && !session.Finished;
                    f.Fill.color = turn ? f.Accent.WithAlpha(0.42f) : new Color(0, 0, 0, 0.5f);
                    f.Border.color = turn ? Color.white : f.Accent.WithAlpha(0.8f);
                    f.Title.text = (turn ? "▶ " : "") + seat.Name;
                }
                return;
            }

            var me = g.Seats[0];
            SetCount(score, me.Score, snap);
            combo.Value.text = me.Combo.ToString();
            if (session.Config.Mode == RunMode.TimeLimit) pairs.Value.text = me.Pairs.ToString();
            else pairs.Value.text = $"{g.MatchedPairs}/{g.Layout.Pairs}";
            if (misses != null)
            {
                misses.Value.text = session.Config.Mode == RunMode.Endless
                    ? session.MissesLeft.ToString()
                    : session.Config.Mode == RunMode.Classic ? $"{me.Misses}/{g.MissLimit}" : me.Misses.ToString();
            }
            if (stage != null) stage.Value.text = session.Stage.ToString();
            UpdateTime();
        }

        public void PopTime(string text)
        {
            if (timePop == null) return;
            timePop.text = text;
            timePopT = 0f;
        }

        /// <summary>取ったカードが飛んでいく先（席の枠。1人用はスコア枠）。</summary>
        public Vector2 TargetFor(int seat, RectTransform space)
        {
            var f = session.Config.IsVersus ? seatFrames[seat] : score;
            Vector3 world = f.Root.TransformPoint(Vector3.zero);
            return space.InverseTransformPoint(world);
        }

        public void BounceFor(int seat)
        {
            var f = session.Config.IsVersus ? seatFrames[seat] : score;
            f.BounceT = 0f;
        }

        public void Tick(float dt)
        {
            Counting = false;
            foreach (var f in frames)
            {
                if (f.Count != null)
                {
                    if (f.Count.Running) Counting = true;
                    f.Count.Advance(dt);
                    f.Value.text = f.Count.Value.ToString();
                }
                float s = 1f;
                if (f.BounceT >= 0)
                {
                    f.BounceT += dt;
                    float k = Mathf.Clamp01(f.BounceT / 0.25f);
                    s = 1f + 0.1f * Mathf.Sin(k * Mathf.PI);
                    if (k >= 1) f.BounceT = -1f;
                }
                f.Root.localScale = Vector3.one * s;
            }
            if (timePopT >= 0)
            {
                timePopT += dt;
                float k = Mathf.Clamp01(timePopT / 1.0f);
                timePop.color = timePop.color.WithAlpha(1f - k);
                timePop.rectTransform.anchoredPosition = new Vector2(60, 10 + 20 * k);
                if (k >= 1) timePopT = -1f;
            }
            UpdateTime();
        }

        public void StopEffects()
        {
            foreach (var f in frames)
            {
                f.BounceT = -1f;
                f.Root.localScale = Vector3.one;
            }
            timePopT = -1f;
            if (timePop != null) timePop.text = "";
            Refresh(true);
        }

        /// <summary>枠の矩形（検証用のレイアウト点検）。</summary>
        public IEnumerable<RectTransform> FrameRects()
        {
            foreach (var f in frames) yield return f.Root;
        }

        public string Describe()
        {
            var parts = new List<string>();
            foreach (var f in frames) parts.Add(f.Title.text + "=" + f.Value.text + (f.Sub != null && f.Sub.text.Length > 0 ? "(" + f.Sub.text + ")" : ""));
            return string.Join(" | ", parts);
        }

        void UpdateTime()
        {
            if (time == null || session == null) return;
            time.Value.text = (RunSession.ToTenths(session.DisplayTime) / 10.0).ToString("0.0", CultureInfo.InvariantCulture);
        }

        void SetCount(Frame f, int value, bool snap)
        {
            if (snap) f.Count.Snap(value);
            else if (f.Count.SetTarget(value)) f.BounceT = 0f;
            f.Value.text = f.Count.Value.ToString();
        }

        Frame NewFrame(string title, float width, Color accent, bool big, bool counted = false)
        {
            var f = new Frame { Accent = accent };
            f.Root = Ui.Rect(root, "Frame " + title).Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, Height));
            f.Fill = Ui.Image(f.Root, "Fill", Ui.Round, new Color(0, 0, 0, 0.5f));
            f.Fill.rectTransform.Stretch();
            f.Border = Ui.Image(f.Root, "Border", Ui.Ring, accent.WithAlpha(0.8f));
            f.Border.rectTransform.Stretch();
            f.Title = Ui.Text(f.Root, "Title", title, 26, accent);
            f.Title.fontStyle = FontStyle.Bold;
            f.Title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(width - 16, 36));
            f.Value = Ui.Text(f.Root, "Value", "0", big ? 62 : 46, Color.white);
            f.Value.fontStyle = FontStyle.Bold;
            f.Value.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -8), new Vector2(width - 16, 70));
            Ui.Outline(f.Value, new Color(0, 0, 0, 0.6f));
            f.Sub = Ui.Text(f.Root, "Sub", "", 24, new Color(1, 1, 1, 0.85f));
            f.Sub.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(width - 16, 32));
            if (counted) f.Count = new CountUp(0);
            frames.Add(f);
            return f;
        }

        void LayoutRow()
        {
            const float gap = 18f;
            float total = -gap;
            foreach (var f in frames) total += f.Root.sizeDelta.x + gap;
            float x = -total / 2f;
            foreach (var f in frames)
            {
                float w = f.Root.sizeDelta.x;
                f.Root.anchoredPosition = new Vector2(x + w / 2f, 0);
                x += w + gap;
            }
        }
    }
}
