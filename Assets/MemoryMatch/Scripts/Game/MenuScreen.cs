using System.Collections.Generic;
using MemoryMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>メニュー（001 B1/D1, 002 S4, 003 FR-001, L2, L4）。</summary>
    public sealed class MenuScreen
    {
        sealed class Row
        {
            public MenuRow Id;
            public Image Bar;
            public Text Label, Value;
            public RectTransform Lock;
        }

        readonly Boot app;
        readonly RectTransform root;
        readonly List<Row> rows = new List<Row>();
        readonly Text help;
        readonly RectTransform backSample;
        readonly Image tableSample;
        MenuModel model;
        float pulse;

        public MenuScreen(Boot app, Transform parent)
        {
            this.app = app;
            root = Ui.Rect(parent, "Menu").Stretch();
            var title = Ui.Text(root, "Title", "神経衰弱", 104, Ui.Hex("#ffe27a"));
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-240, -120), new Vector2(900, 130));
            Ui.Outline(title, new Color(0.25f, 0.1f, 0, 0.9f), 4);
            Ui.Text(root, "Sub", "MEMORY MATCH", 38, Ui.Hex("#f3e6c0")).rectTransform
                .Place(new Vector2(0.5f, 1f), new Vector2(-240, -205), new Vector2(900, 50));

            var panel = Ui.Image(root, "Panel", Ui.Round, new Color(0, 0, 0, 0.45f));
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-240, -70), new Vector2(980, 700));
            Ui.Image(panel.transform, "Border", Ui.Ring, Ui.Hex("#e8c44a").WithAlpha(0.6f)).rectTransform.Stretch();
            for (int i = 0; i < MenuModel.Rows.Length; i++)
            {
                var r = new Row { Id = MenuModel.Rows[i] };
                float y = 315 - i * 55 - (i >= 6 ? 12 : 0) - (i >= 8 ? 12 : 0);
                r.Bar = Ui.Image(panel.transform, "Bar", Ui.Round, Ui.Hex("#e8c44a").WithAlpha(0f));
                r.Bar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(940, 50));
                r.Label = Ui.Text(panel.transform, "Label", RowLabel(r.Id), 34, Color.white, TextAnchor.MiddleLeft);
                r.Label.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-190, y), new Vector2(480, 50));
                r.Value = Ui.Text(panel.transform, "Value", "", 32, Ui.Hex("#f3e6c0"), TextAnchor.MiddleCenter);
                r.Value.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(240, y), new Vector2(440, 50));
                r.Lock = LockIcon(panel.transform, new Vector2(-460, y));
                rows.Add(r);
            }

            help = Ui.Text(root, "Help", "", 30, Color.white);
            help.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(-240, 70), new Vector2(1100, 44));

            var preview = Ui.Image(root, "Preview", Ui.Round, new Color(0, 0, 0, 0.45f));
            preview.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(620, -70), new Vector2(420, 700));
            Ui.Image(preview.transform, "Border", Ui.Ring, Ui.Hex("#e8c44a").WithAlpha(0.6f)).rectTransform.Stretch();
            Ui.Text(preview.transform, "Caption", "見本", 32, Ui.Hex("#ffe27a")).rectTransform
                .Place(new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(380, 50));
            tableSample = Ui.Image(preview.transform, "TableSample", Ui.Round, Color.white);
            tableSample.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(360, 520));
            Ui.Image(tableSample.transform, "Rail", Ui.RingThick, Ui.Hex("#5a3518")).rectTransform.Stretch(-4);
            backSample = Ui.Rect(tableSample.transform, "Back").Place(new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(170, 238));
        }

        public MenuModel Model => model;

        public void Show()
        {
            root.gameObject.SetActive(true);
            if (model == null) model = new MenuModel(app.Progress, app.Audio.BgmStep, app.Audio.SeStep);
            Refresh();
        }

        /// <summary>保存データを読み直したとき（検証用）に呼ぶ。選択位置は保つ。</summary>
        public void Rebind()
        {
            var old = model;
            model = new MenuModel(app.Progress, app.Audio.BgmStep, app.Audio.SeStep);
            if (old != null) model.CopySelection(old);
            if (root.gameObject.activeSelf) Refresh();
        }

        public void Hide() => root.gameObject.SetActive(false);

        public void Tick(float dt, bool input)
        {
            pulse += dt;
            if (input) HandleInput();
            for (int i = 0; i < rows.Count; i++)
            {
                bool sel = rows[i].Id == model.Row;
                rows[i].Bar.color = Ui.Hex("#e8c44a").WithAlpha(sel ? 0.25f + 0.08f * Mathf.Sin(pulse * 4f) : 0f);
            }
        }

        void HandleInput()
        {
            bool moved = false, changed = false;
            if (Keys.Up) moved |= model.Up();
            if (Keys.Down) moved |= model.Down();
            for (int i = Keys.RepeatLeft; i > 0; i--) changed |= model.Left();
            for (int i = Keys.RepeatRight; i > 0; i--) changed |= model.Right();
            if (moved) app.Audio.Play(Sfx.MenuMove);
            if (changed) OnChanged();
            if (moved || changed) Refresh();

            if (!Keys.Space) return;
            var action = model.Confirm();
            switch (action.Kind)
            {
                case MenuActionKind.Start:
                    app.Audio.Play(Sfx.MenuSelect);
                    app.StartGame(action.Config);
                    break;
                case MenuActionKind.OpenRanking:
                    app.Audio.Play(Sfx.MenuSelect);
                    app.OpenRanking();
                    break;
                case MenuActionKind.OpenAchievements:
                    app.Audio.Play(Sfx.MenuSelect);
                    app.OpenAchievements();
                    break;
                case MenuActionKind.Locked:
                    app.Audio.Play(Sfx.Locked);
                    break;
            }
        }

        void OnChanged()
        {
            switch (model.Row)
            {
                case MenuRow.Bgm:
                    app.Audio.SetVolumes(model.Bgm, model.Se);
                    break;
                case MenuRow.Se:
                    app.Audio.SetVolumes(model.Bgm, model.Se);
                    app.Audio.Play(Sfx.VolumeCheck);
                    break;
                case MenuRow.CardBack:
                case MenuRow.Table:
                    app.ApplyAppearance();
                    Store.Save(app.Progress);
                    app.Audio.Play(Sfx.MenuMove);
                    break;
                default:
                    app.Audio.Play(Sfx.MenuMove);
                    break;
            }
        }

        public void Refresh()
        {
            foreach (var r in rows)
            {
                bool sel = r.Id == model.Row;
                bool modeLocked = model.IsModeLocked(r.Id);
                r.Label.color = modeLocked ? new Color(1, 1, 1, 0.4f) : Color.white;
                r.Value.text = ValueText(r.Id, sel);
                bool diffLocked = sel && !modeLocked && model.LockText() != null;
                r.Lock.gameObject.SetActive(modeLocked || diffLocked);
            }
            var lockText = model.LockText();
            help.text = lockText != null ? "鍵: " + lockText : HelpText(model.Row);
            help.color = lockText != null ? Ui.Hex("#ff9d8a") : Color.white;

            foreach (Transform c in backSample) Object.Destroy(c.gameObject);
            CardArt.BuildBack(backSample, backSample.sizeDelta, app.Progress.Back);
            tableSample.color = CardArt.TableFelt(app.Progress.Table);
        }

        public string Describe()
        {
            var lockText = model.LockText();
            return $"row={model.Row} difficulty={model.Difficulty} players={model.Players} bgm={model.Bgm} se={model.Se} " +
                   $"back={app.Progress.Back} table={app.Progress.Table} value={ValueText(model.Row, true)} lock={(lockText ?? "-")}";
        }

        string ValueText(MenuRow row, bool selected)
        {
            string L = selected ? "◀  " : "", R = selected ? "  ▶" : "";
            switch (row)
            {
                case MenuRow.Classic:
                case MenuRow.TimeAttack:
                case MenuRow.TimeLimit:
                    return L + RunConfig.DifficultyLabel(model.Difficulty) + R;
                case MenuRow.Endless:
                    return "";
                case MenuRow.VsCpu:
                    return L + model.Players + "人（CPU " + (model.Players - 1) + "）" + R;
                case MenuRow.VsHuman:
                    return L + model.Players + "人" + R;
                case MenuRow.Ranking:
                case MenuRow.Achievements:
                    return "▶";
                case MenuRow.CardBack:
                    return L + CardArt.BackName(app.Progress.Back) + R;
                case MenuRow.Table:
                    return L + CardArt.TableName(app.Progress.Table) + R;
                case MenuRow.Bgm:
                    return L + Bar(model.Bgm) + R;
                default:
                    return L + Bar(model.Se) + R;
            }
        }

        static string Bar(int v) => new string('■', v) + new string('□', Volume.Max - v) + " " + v;

        static string RowLabel(MenuRow r) => r switch
        {
            MenuRow.Ranking => "ランキング",
            MenuRow.Achievements => "実績",
            MenuRow.CardBack => "カード裏",
            MenuRow.Table => "テーブル",
            MenuRow.Bgm => "BGM",
            MenuRow.Se => "SE",
            _ => RunConfig.ModeLabel(MenuModel.ModeOf(r).Value),
        };

        static string HelpText(MenuRow r) => r switch
        {
            MenuRow.Classic or MenuRow.TimeAttack or MenuRow.TimeLimit => "↑↓ 選択   ←→ 難易度   Space 決定",
            MenuRow.VsCpu or MenuRow.VsHuman => "↑↓ 選択   ←→ 人数   Space 決定",
            MenuRow.Endless => "↑↓ 選択   Space 決定",
            MenuRow.Ranking or MenuRow.Achievements => "↑↓ 選択   Space 開く",
            MenuRow.CardBack or MenuRow.Table => "↑↓ 選択   ←→ 解放済みから選ぶ",
            _ => "↑↓ 選択   ←→ 音量",
        };

        static RectTransform LockIcon(Transform parent, Vector2 pos)
        {
            var rt = Ui.Rect(parent, "Lock").Place(new Vector2(0.5f, 0.5f), pos, new Vector2(30, 36));
            var shackle = Ui.Image(rt, "Shackle", Ui.Ring, Ui.Hex("#e8c44a"));
            shackle.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(20, 22));
            var body = Ui.Image(rt, "Body", Ui.RoundSmall, Ui.Hex("#e8c44a"));
            body.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 11), new Vector2(28, 22));
            Ui.Image(body.transform, "Hole", Ui.Circle, Ui.Hex("#5a3518")).rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7, 7));
            rt.gameObject.SetActive(false);
            return rt;
        }
    }
}
