using System;
using System.Collections.Generic;
using MemoryMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>暗転→明転の画面切り替え（002 U1）。</summary>
    public sealed class Fader
    {
        public const float Half = 0.2f;

        readonly Image black;
        float t = -1f;
        Action middle;

        public Fader(Transform parent)
        {
            black = Ui.Image(parent, "Fader", null, new Color(0, 0, 0, 0));
            black.rectTransform.Stretch();
        }

        public bool Busy => t >= 0;

        public void Run(Action atBlack)
        {
            Probe.Log("fade");
            middle = atBlack;
            t = 0f;
        }

        public void Tick(float dt)
        {
            if (t < 0) return;
            float before = t;
            t += dt;
            if (before < Half && t >= Half)
            {
                var m = middle;
                middle = null;
                m?.Invoke();
            }
            float a = t < Half ? t / Half : 1f - (t - Half) / Half;
            black.color = new Color(0, 0, 0, Mathf.Clamp01(a));
            if (t >= Half * 2)
            {
                t = -1f;
                black.color = new Color(0, 0, 0, 0);
            }
        }
    }

    /// <summary>画面上部の通知（003 H1, L3）。待ち演出ではなく操作を妨げない。複数なら順に出す。</summary>
    public sealed class Toasts
    {
        const float Life = 2.6f;

        readonly RectTransform box;
        readonly Text text;
        readonly Queue<string> queue = new Queue<string>();
        readonly AudioHub audio;
        float t = -1f;

        public Toasts(Transform parent, AudioHub audio)
        {
            this.audio = audio;
            box = Ui.Rect(parent, "Toast").Place(new Vector2(0.5f, 1f), new Vector2(0, 80), new Vector2(900, 84));
            Ui.Image(box, "Fill", Ui.Round, new Color(0.08f, 0.06f, 0.02f, 0.92f)).rectTransform.Stretch();
            Ui.Image(box, "Border", Ui.Ring, Ui.Hex("#e8c44a")).rectTransform.Stretch();
            text = Ui.Text(box, "Text", "", 36, Ui.Hex("#ffe9a6"));
            text.fontStyle = FontStyle.Bold;
            text.rectTransform.Stretch();
            box.gameObject.SetActive(false);
        }

        public string Current => t >= 0 ? text.text : "";
        public int Pending => queue.Count;

        public void Show(string message) => queue.Enqueue(message);

        public void Tick(float dt)
        {
            if (t < 0)
            {
                if (queue.Count == 0) return;
                text.text = queue.Dequeue();
                Probe.Log("toast:" + text.text.Replace(' ', '_'));
                t = 0f;
                box.gameObject.SetActive(true);
                box.SetAsLastSibling();
                audio.Play(text.text.StartsWith("NEW") ? Sfx.MenuSelect : Sfx.Achievement);
            }
            t += dt;
            float y = t < 0.25f ? Mathf.Lerp(80, -70, t / 0.25f) : t > Life - 0.3f ? Mathf.Lerp(-70, 80, (t - (Life - 0.3f)) / 0.3f) : -70;
            box.anchoredPosition = new Vector2(0, y);
            if (t >= Life)
            {
                t = -1f;
                box.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>リザルトのパネル（002 U5, U6, U9, 003 A3/T4/N4, R2）。</summary>
    public sealed class ResultPanel
    {
        readonly RectTransform root;
        readonly List<Text> lines = new List<Text>();
        Text newRecord;
        CountUp scoreCount;
        Text scoreText;

        public ResultPanel(Transform parent)
        {
            root = Ui.Rect(parent, "Result").Place(new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(900, 640));
            root.gameObject.SetActive(false);
        }

        public bool Visible => root.gameObject.activeSelf;

        public string Describe()
        {
            if (!Visible) return "";
            var parts = new List<string>();
            foreach (var l in lines) if (l.gameObject.activeSelf) parts.Add(l.text);
            if (newRecord != null && newRecord.gameObject.activeSelf) parts.Add(newRecord.text);
            return string.Join(" / ", parts);
        }

        public void Build(ResultScript script, PlayResult result, bool newRecordFlag)
        {
            Clear();
            Compact(false);
            root.gameObject.SetActive(true);
            Ui.Image(root, "Fill", Ui.Round, new Color(0.05f, 0.04f, 0.03f, 0.88f)).rectTransform.Stretch();
            Ui.Image(root, "Border", Ui.RingThick, Ui.Hex("#e8c44a")).rectTransform.Stretch();
            int n = script.Steps.Count;
            float rowH = Mathf.Min(110f, 560f / n);
            for (int i = 0; i < n; i++)
            {
                var s = script.Steps[i];
                string text = s.Text;
                Color color = Color.white;
                int size = s.Heading ? 84 : 46;
                if (result.Config.IsVersus && !s.Heading)
                {
                    var names = new List<string>();
                    foreach (var seat in s.Seats) names.Add(result.Names[seat] + "  " + result.Scores[seat]);
                    text = s.Text + "   " + string.Join("   /   ", names);
                    color = s.Seats.Length == 1 ? CardArt.SeatColors[s.Seats[0] % 4] : Color.white;
                    size = s.Big ? 66 : 44;
                }
                if (s.Heading) color = s.Text == "CLEAR!" ? Ui.Hex("#ffe27a") : s.Text == "RESULT" ? Ui.Hex("#ffe27a") : Ui.Hex("#ff8a80");
                var t = Ui.Text(root, "Line" + i, text, size, color);
                t.fontStyle = FontStyle.Bold;
                t.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -50 - rowH * (i + 0.5f)), new Vector2(860, rowH));
                Ui.Outline(t, new Color(0, 0, 0, 0.7f));
                t.gameObject.SetActive(false);
                lines.Add(t);
                if (s.CountTo >= 0)
                {
                    scoreText = t;
                    scoreCount = new CountUp(0);
                }
            }
            if (newRecordFlag)
            {
                newRecord = Ui.Text(root, "NewRecord", "NEW RECORD!", 54, Ui.Hex("#ff6ec7"));
                newRecord.fontStyle = FontStyle.Bold;
                newRecord.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(860, 70));
                Ui.Outline(newRecord, Color.black);
                newRecord.gameObject.SetActive(false);
            }
        }

        public int LineCount => lines.Count;

        /// <summary>イニシャル入力の間は上へ小さく寄せ、順位が隠れないようにする。</summary>
        public void Compact(bool on)
        {
            root.anchoredPosition = on ? new Vector2(0, 120) : new Vector2(0, -60);
            root.localScale = Vector3.one * (on ? 0.68f : 1f);
        }

        public void Reveal(int index, ResultScript script)
        {
            if (index >= lines.Count) return;
            lines[index].gameObject.SetActive(true);
            var s = script.Steps[index];
            if (s.CountTo >= 0) scoreCount.SetTarget(s.CountTo);
        }

        public void RevealAll(ResultScript script)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                lines[i].gameObject.SetActive(true);
                if (script.Steps[i].CountTo >= 0) scoreCount.Snap(script.Steps[i].CountTo);
            }
            if (newRecord != null) newRecord.gameObject.SetActive(true);
        }

        public void ShowNewRecord()
        {
            if (newRecord != null) newRecord.gameObject.SetActive(true);
        }

        public bool Tick(float dt)
        {
            if (scoreCount == null) return false;
            bool running = scoreCount.Running;
            scoreCount.Advance(dt * 0.4f);
            scoreText.text = "スコア  " + scoreCount.Value;
            return running;
        }

        public void Clear()
        {
            foreach (Transform c in root) UnityEngine.Object.Destroy(c.gameObject);
            lines.Clear();
            newRecord = null;
            scoreCount = null;
            scoreText = null;
            root.gameObject.SetActive(false);
        }
    }

    /// <summary>イニシャル入力（003 R3）。</summary>
    public sealed class InitialsPanel
    {
        readonly RectTransform root;
        readonly Text title;
        readonly Text[] letters = new Text[3];
        readonly Image[] marks = new Image[3];
        InitialsEntry entry;

        public InitialsPanel(Transform parent)
        {
            root = Ui.Rect(parent, "Initials").Place(new Vector2(0.5f, 0.5f), new Vector2(0, -320), new Vector2(760, 330));
            Ui.Image(root, "Fill", Ui.Round, new Color(0.04f, 0.04f, 0.08f, 0.95f)).rectTransform.Stretch();
            Ui.Image(root, "Border", Ui.RingThick, Ui.Hex("#ff6ec7")).rectTransform.Stretch();
            title = Ui.Text(root, "Title", "", 40, Color.white);
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -42), new Vector2(720, 60));
            for (int i = 0; i < 3; i++)
            {
                var box = Ui.Image(root, "Box" + i, Ui.Round, new Color(1, 1, 1, 0.08f));
                box.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 150, 0), new Vector2(110, 130));
                marks[i] = Ui.Image(box.transform, "Mark", Ui.RingThick, Ui.Hex("#ffe27a"));
                marks[i].rectTransform.Stretch(-6);
                letters[i] = Ui.Text(box.transform, "Letter", "A", 100, Color.white);
                letters[i].fontStyle = FontStyle.Bold;
                letters[i].rectTransform.Stretch();
            }
            var help = Ui.Text(root, "Help", "↑↓ 文字   ←→ 位置   Space 決定", 28, new Color(1, 1, 1, 0.75f));
            help.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 32), new Vector2(720, 40));
            root.gameObject.SetActive(false);
        }

        public bool Active => root.gameObject.activeSelf;
        public InitialsEntry Entry => entry;

        public void Open(string heading, string initial)
        {
            entry = new InitialsEntry(initial);
            title.text = heading;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            Refresh();
        }

        public void Close() => root.gameObject.SetActive(false);

        public void Refresh()
        {
            var s = entry.Text;
            for (int i = 0; i < 3; i++)
            {
                letters[i].text = s[i].ToString();
                marks[i].enabled = i == entry.Position;
            }
        }

        public string Describe() => Active ? $"{title.text} [{entry.Text}] pos={entry.Position}" : "";
    }
}
