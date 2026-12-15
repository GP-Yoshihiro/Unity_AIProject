using System.Collections.Generic;
using MemoryMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>ランキング画面（003 R4）。左右で区分、Esc でメニュー。</summary>
    public sealed class RankingScreen
    {
        readonly Boot app;
        readonly RectTransform root;
        readonly Text category;
        readonly List<Text[]> rows = new List<Text[]>();
        int index;

        public RankingScreen(Boot app, Transform parent)
        {
            this.app = app;
            root = Ui.Rect(parent, "Ranking").Stretch();
            var panel = Ui.Image(root, "Panel", Ui.Round, new Color(0, 0, 0, 0.55f));
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1300, 920));
            Ui.Image(panel.transform, "Border", Ui.Ring, Ui.Hex("#e8c44a")).rectTransform.Stretch();
            var title = Ui.Text(panel.transform, "Title", "ランキング", 64, Ui.Hex("#ffe27a"));
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(1200, 80));
            category = Ui.Text(panel.transform, "Category", "", 44, Color.white);
            category.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -140), new Vector2(1200, 60));
            string[] heads = { "順位", "名前", "記録", "日付" };
            float[] xs = { -470, -230, 80, 400 };
            for (int c = 0; c < 4; c++)
                Ui.Text(panel.transform, "Head", heads[c], 30, Ui.Hex("#e8c44a")).rectTransform
                    .Place(new Vector2(0.5f, 1f), new Vector2(xs[c], -210), new Vector2(300, 44));
            for (int r = 0; r < RankingTable.Size; r++)
            {
                var cells = new Text[4];
                for (int c = 0; c < 4; c++)
                {
                    cells[c] = Ui.Text(panel.transform, "Cell", "", 36, Color.white);
                    cells[c].rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(xs[c], -265 - r * 58), new Vector2(340, 54));
                }
                rows.Add(cells);
            }
            Ui.Text(panel.transform, "Help", "←→ 区分   Esc メニューへ", 28, new Color(1, 1, 1, 0.75f)).rectTransform
                .Place(new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1200, 40));
            root.gameObject.SetActive(false);
        }

        public void Show()
        {
            root.gameObject.SetActive(true);
            Refresh();
        }

        public void Hide() => root.gameObject.SetActive(false);

        public void Tick(float dt, bool input)
        {
            if (!input) return;
            if (Keys.Esc)
            {
                app.Audio.Play(Sfx.MenuSelect);
                app.BackToMenu();
                return;
            }
            int d = (Keys.Right ? 1 : 0) - (Keys.Left ? 1 : 0);
            if (d == 0) return;
            index = (index + d + Category.All.Count) % Category.All.Count;
            app.Audio.Play(Sfx.MenuMove);
            Refresh();
        }

        void Refresh()
        {
            var cat = Category.All[index];
            category.text = "◀  " + cat.Label + "  ▶";
            var entries = app.Progress.Ranking(cat).Entries;
            for (int r = 0; r < rows.Count; r++)
            {
                var cells = rows[r];
                cells[0].text = (r + 1) + "位";
                if (r < entries.Count)
                {
                    var e = entries[r];
                    cells[1].text = e.Initials;
                    cells[2].text = cat.Format(e.Value) + (cat.Key == "endless" ? "  (STAGE " + e.Stage + ")" : "");
                    cells[3].text = e.Date;
                }
                else
                {
                    cells[1].text = "---";
                    cells[2].text = "---";
                    cells[3].text = "---";
                }
            }
        }

        public string Describe()
        {
            var cat = Category.All[index];
            var parts = new List<string>();
            foreach (var e in app.Progress.Ranking(cat).Entries) parts.Add($"{e.Initials}:{e.Value}:{e.Stage}:{e.Date}");
            return $"category={cat.Key} entries=[{string.Join(",", parts)}]";
        }
    }

    /// <summary>実績一覧（003 H2）。未達成は暗く、条件は見える。</summary>
    public sealed class AchievementScreen
    {
        readonly Boot app;
        readonly RectTransform root;
        readonly List<(Image bar, Text name, Text cond, Text date)> rows = new List<(Image, Text, Text, Text)>();
        int selected;

        public AchievementScreen(Boot app, Transform parent)
        {
            this.app = app;
            root = Ui.Rect(parent, "Achievements").Stretch();
            var panel = Ui.Image(root, "Panel", Ui.Round, new Color(0, 0, 0, 0.55f));
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1700, 960));
            Ui.Image(panel.transform, "Border", Ui.Ring, Ui.Hex("#e8c44a")).rectTransform.Stretch();
            var title = Ui.Text(panel.transform, "Title", "実績", 60, Ui.Hex("#ffe27a"));
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -55), new Vector2(1200, 80));
            for (int i = 0; i < Achievements.All.Count; i++)
            {
                float y = -130 - i * 64;
                var bar = Ui.Image(panel.transform, "Bar", Ui.Round, new Color(1, 1, 1, 0));
                bar.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(1640, 58));
                var name = Ui.Text(panel.transform, "Name", "", 32, Color.white, TextAnchor.MiddleLeft);
                name.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-560, y), new Vector2(480, 58));
                var cond = Ui.Text(panel.transform, "Cond", "", 26, Color.white, TextAnchor.MiddleLeft);
                cond.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(160, y), new Vector2(940, 58));
                var date = Ui.Text(panel.transform, "Date", "", 28, Color.white, TextAnchor.MiddleRight);
                date.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(700, y), new Vector2(200, 58));
                rows.Add((bar, name, cond, date));
            }
            Ui.Text(panel.transform, "Help", "↑↓ 選択   Esc メニューへ", 28, new Color(1, 1, 1, 0.75f)).rectTransform
                .Place(new Vector2(0.5f, 0f), new Vector2(0, 34), new Vector2(1200, 40));
            root.gameObject.SetActive(false);
        }

        public void Show()
        {
            root.gameObject.SetActive(true);
            Refresh();
        }

        public void Hide() => root.gameObject.SetActive(false);

        public void Tick(float dt, bool input)
        {
            if (!input) return;
            if (Keys.Esc)
            {
                app.Audio.Play(Sfx.MenuSelect);
                app.BackToMenu();
                return;
            }
            int d = (Keys.Down ? 1 : 0) - (Keys.Up ? 1 : 0);
            if (d == 0) return;
            int next = Mathf.Clamp(selected + d, 0, rows.Count - 1);
            if (next == selected) return;
            selected = next;
            app.Audio.Play(Sfx.MenuMove);
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var a = Achievements.All[i];
                bool done = app.Progress.Achieved.TryGetValue(a.Id, out var date);
                var (bar, name, cond, dateText) = rows[i];
                float alpha = done ? 1f : 0.45f;
                name.text = (done ? "★ " : "☆ ") + a.Name;
                name.color = (done ? Ui.Hex("#ffe27a") : Color.white).WithAlpha(alpha);
                cond.text = a.Condition + (a.UnlocksText != "—" ? "  →  " + a.UnlocksText : "");
                cond.color = Color.white.WithAlpha(done ? 0.95f : 0.6f);
                dateText.text = done ? date : "未達成";
                dateText.color = Color.white.WithAlpha(alpha);
                bar.color = new Color(1, 1, 1, i == selected ? 0.12f : 0f);
            }
        }

        public string Describe()
        {
            var parts = new List<string>();
            foreach (var a in Achievements.All) parts.Add(a.Id + (app.Progress.Achieved.TryGetValue(a.Id, out var d) ? "=" + d : "=-"));
            return string.Join(",", parts);
        }
    }
}
