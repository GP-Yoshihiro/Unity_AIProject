using System;
using System.Collections.Generic;
using System.Text;
using MemoryMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>
    /// ゲーム画面。入力を RunSession に渡し、返ってきた出来事を表示と音にする。
    /// 待ち演出の間は通常の操作を止め、Space で飛ばす。R と Esc は常に有効（002 FR-011, FR-012）。
    /// </summary>
    public sealed class GameScreen
    {
        public const float DealInterval = 0.04f;
        public const float ReadyTime = 0.6f;
        public const float GoTime = 0.6f;
        public const float BandTime = 0.8f;
        public const float CpuStep = 0.6f;
        public const float CpuHide = 1.5f;
        public const float ResultLine = 0.45f;
        static readonly Vector2 BoardCenter = new Vector2(0, -84);
        static readonly Vector2 DeckPos = new Vector2(0, 470);

        enum Phase { Play, Result, Initials, Done }

        readonly Boot app;
        readonly RectTransform root, board, cards;
        readonly Image cursor;
        readonly Hud hud;
        readonly FxLayer fx;
        readonly ResultPanel result;
        readonly InitialsPanel initials;
        readonly WaitQueue waits = new WaitQueue();
        readonly List<CardView> views = new List<CardView>();
        readonly List<(float at, int index)> glows = new List<(float, int)>();
        CpuPlayer[] cpus;
        RunConfig config;
        RunSession session;
        Phase phase;
        float cpuTimer, tickSoundT, glowClock, cursorPulse;
        int dealSounded;
        bool firstBoard;
        ResultScript script;
        PlayResult played;
        List<RecordCandidate> candidates;
        int candidate;
        bool registered;

        public GameScreen(Boot app, Transform parent)
        {
            this.app = app;
            root = Ui.Rect(parent, "Game").Stretch();
            board = Ui.Rect(root, "Board").Stretch();
            cards = Ui.Rect(board, "Cards").Place(new Vector2(0.5f, 0.5f), BoardCenter, Vector2.zero);
            cursor = Ui.Image(cards, "Cursor", Ui.RingThick, Ui.Hex("#7fe3ff"));
            hud = new Hud(root);
            fx = new FxLayer(root, board);
            result = new ResultPanel(root);
            initials = new InitialsPanel(root);
            root.gameObject.SetActive(false);
        }

        public RunSession Session => session;
        public bool Active => root.gameObject.activeSelf;

        public void Begin(RunConfig cfg)
        {
            config = cfg;
            root.gameObject.SetActive(true);
            NewSession();
        }

        /// <summary>Esc でメニューへ戻る前に呼ぶ。入力中のイニシャルは今の文字で確定する（003 R3）。</summary>
        public void Leave()
        {
            CommitPendingInitials();
            StopAll();
            ClearBoard();
            session = null;
            root.gameObject.SetActive(false);
        }

        public void Restart()
        {
            CommitPendingInitials();
            NewSession();
        }

        public void Tick(float dt, bool input)
        {
            if (session == null) return;
            if (input && Keys.R)
            {
                Restart();
                return;
            }
            if (input && Keys.Esc)
            {
                app.ToMenu();
                return;
            }

            if (input) HandleInput();
            waits.Update(dt);

            if (phase == Phase.Play && !session.Finished && session.Tick(dt)) TimeUp();
            if (phase == Phase.Play) DriveCpu(dt);

            foreach (var v in views) v.Tick(dt);
            fx.Tick(dt);
            hud.Tick(dt);
            bool counting = result.Tick(dt) | hud.Counting;
            TickSounds(dt, counting);
            TickGlows(dt);
            UpdateCursor(dt);
        }

        // ---- 入力 ----

        void HandleInput()
        {
            if (initials.Active)
            {
                HandleInitials();
                return;
            }
            if (Keys.Space && waits.Busy)
            {
                Probe.Log("skip:" + waits.Current);
                waits.Skip(); // 飛ばした Space は他の操作に使わない
                return;
            }
            if (waits.Busy || phase != Phase.Play || session.Finished || session.AwaitingNextBoard) return;
            if (session.Game.Current.IsCpu) return; // CPU の手番中、人間の矢印・Space は効かない

            int dx = (Keys.Right ? 1 : 0) - (Keys.Left ? 1 : 0);
            int dy = (Keys.Down ? 1 : 0) - (Keys.Up ? 1 : 0);
            if ((dx != 0 || dy != 0) && session.Move(dx, dy)) app.Audio.Play(Sfx.Cursor);
            if (Keys.Space) Process(session.Press());
        }

        void HandleInitials()
        {
            var e = initials.Entry;
            bool changed = false;
            for (int i = Keys.RepeatUp; i > 0; i--) { e.Up(); changed = true; }
            for (int i = Keys.RepeatDown; i > 0; i--) { e.Down(); changed = true; }
            if (Keys.Left) changed |= e.Left();
            if (Keys.Right) changed |= e.Right();
            if (changed)
            {
                initials.Refresh();
                app.Audio.Play(Sfx.Cursor);
            }
            if (Keys.Space)
            {
                app.Audio.Play(Sfx.MenuSelect);
                CommitInitials(e.Text);
            }
        }

        // ---- 盤面 ----

        void NewSession()
        {
            StopAll();
            session = new RunSession(config, app.Rng);
            cpus = new CpuPlayer[session.Game.Seats.Length];
            for (int i = 0; i < cpus.Length; i++) if (session.Game.Seats[i].IsCpu) cpus[i] = new CpuPlayer();
            var cat = Category.For(config);
            var best = RecordBook.Best(app.Progress, cat.Key);
            hud.Setup(session, best.HasValue ? cat.Format(best.Value) : null);
            phase = Phase.Play;
            played = null;
            firstBoard = true;
            BuildBoard();
        }

        void BuildBoard()
        {
            ClearBoard();
            var layout = session.Game.Layout;
            float w = Mathf.Min(1640f / layout.Cols * 0.9f, 816f / layout.Rows * 0.9f / 1.4f);
            var size = new Vector2(w, w * 1.4f);
            float stepX = w / 0.9f, stepY = size.y / 0.9f;
            for (int i = 0; i < session.Game.Cards.Length; i++)
            {
                int x = i % layout.Cols, y = i / layout.Cols;
                var slot = new Vector2((x - (layout.Cols - 1) / 2f) * stepX, ((layout.Rows - 1) / 2f - y) * stepY);
                var view = new CardView(cards, slot, size, session.Game.Cards[i].Face, app.Progress.Back);
                view.FlyFrom(DeckPos - BoardCenter, i * DealInterval);
                views.Add(view);
            }
            cursor.rectTransform.SetAsLastSibling();
            cursor.rectTransform.sizeDelta = size + new Vector2(18, 18);
            cursor.enabled = false;
            dealSounded = 0;

            // 配る → READY → GO!（002 F1, U2）。GO の瞬間から時間を数える（003 A1）
            float dealTime = (views.Count - 1) * DealInterval + CardView.FlightTime;
            Wait("deal", dealTime, () =>
            {
                foreach (var v in views) v.Snap();
                fx.Big("READY", ReadyTime);
                app.Audio.Play(Sfx.Ready);
            });
            Wait("ready", ReadyTime, () =>
            {
                fx.Big("GO!", GoTime);
                app.Audio.Play(Sfx.Go);
                session.ClockRunning = config.IsTimed;
                if (config.IsTimed) Probe.Log($"clock:start:{session.DisplayTime:0.0}");
            });
            Wait("go", GoTime, () =>
            {
                fx.HideBig();
                if (config.IsVersus && firstBoard) TurnBand(session.Game.Turn);
                firstBoard = false;
                cursor.enabled = true;
            });
        }

        void ClearBoard()
        {
            foreach (var v in views) UnityEngine.Object.Destroy(v.Root.gameObject);
            views.Clear();
            glows.Clear();
        }

        // ---- 出来事を表示と音へ ----

        void Process(List<GameEvent> events)
        {
            if (events.Count == 0) return;
            var after = new List<Action>();
            bool turning = false;
            foreach (var e in events)
            {
                switch (e.Kind)
                {
                    case GameEventKind.Flipped:
                        views[e.A].Flip(true);
                        turning = true;
                        app.Audio.Play(Sfx.Flip);
                        foreach (var c in cpus) c?.Observe(e.A, session.Game.Cards[e.A].Face);
                        break;
                    case GameEventKind.Matched:
                        foreach (var c in cpus) { c?.Forget(e.A); c?.Forget(e.B); }
                        after.Add(() => Matched(e));
                        break;
                    case GameEventKind.Missed:
                        after.Add(() =>
                        {
                            views[e.A].Shake();
                            views[e.B].Shake();
                            app.Audio.Play(Sfx.Miss);
                        });
                        break;
                    case GameEventKind.Hidden:
                        views[e.A].Flip(false);
                        views[e.B].Flip(false);
                        turning = true;
                        app.Audio.Play(Sfx.Hide);
                        break;
                    case GameEventKind.TurnChanged:
                        after.Add(() => TurnBand(e.Seat));
                        break;
                    case GameEventKind.TimePenalty:
                    case GameEventKind.TimeBonus:
                        hud.PopTime("+" + e.Gained + ".0");
                        Probe.Log($"time:{e.Kind}:+{e.Gained}");
                        break;
                    case GameEventKind.StageClear:
                        after.Add(StageClear);
                        break;
                    case GameEventKind.Finished:
                        after.Add(BeginResult);
                        break;
                }
            }
            hud.Refresh();
            cpuTimer = 0f;
            if (turning)
                Wait("flip", CardView.FlipTime, () =>
                {
                    foreach (var v in views) v.Snap();
                    foreach (var a in after) a();
                });
            else foreach (var a in after) a();
        }

        void Matched(GameEvent e)
        {
            var seat = session.Game.Seats[e.Seat];
            bool versus = config.IsVersus;
            views[e.A].SetOwner(versus ? e.Seat : -1, seat.Name);
            views[e.B].SetOwner(versus ? e.Seat : -1, seat.Name);
            var center = (views[e.A].Slot + views[e.B].Slot) / 2f + BoardCenter;
            fx.Combo(center, e.Combo, e.Gained);
            Probe.Log($"combo:{e.Combo}:tier{ComboTier.Tier(e.Combo)}:particles{fx.ActiveParticles}");
            app.Audio.Play(Sfx.Match, ComboTier.Tier(e.Combo));
            var target = hud.TargetFor(e.Seat, fx.Root);
            int seatIndex = e.Seat;
            fx.FlyCopy(session.Game.Cards[e.A].Face, views[e.A].Size, views[e.A].Slot + BoardCenter, target, 0f, null);
            fx.FlyCopy(session.Game.Cards[e.B].Face, views[e.B].Size, views[e.B].Slot + BoardCenter, target, 0.06f, () => hud.BounceFor(seatIndex));
        }

        void TurnBand(int seat)
        {
            var s = session.Game.Seats[seat];
            fx.Band(s.Name + " のターン", CardArt.SeatColors[seat % 4], BandTime);
            app.Audio.Play(Sfx.Turn);
            Wait("turn", BandTime, fx.EndBand);
        }

        void StageClear()
        {
            fx.Big(config.Mode == RunMode.Endless ? "STAGE CLEAR" : "BOARD CLEAR", 1.0f);
            app.Audio.Play(Sfx.Reveal);
            Wait("stage-clear", 1.0f, () =>
            {
                fx.HideBig();
                session.StartNextBoard();
                hud.Refresh();
                BuildBoard();
            });
        }

        void TimeUp()
        {
            waits.Clear();
            fx.EndBand();
            foreach (var v in views) v.Snap();
            hud.Refresh();
            BeginResult();
        }

        // ---- CPU（001 B5）。待ち時間は演出が終わってから数える ----

        void DriveCpu(float dt)
        {
            if (waits.Busy || session.Finished || session.AwaitingNextBoard || !session.Game.Current.IsCpu)
            {
                cpuTimer = 0f;
                return;
            }
            var g = session.Game;
            cpuTimer += dt;
            if (cpuTimer < (g.HidePending ? CpuHide : CpuStep)) return;
            cpuTimer = 0f;
            if (g.HidePending)
            {
                Process(session.Press());
                return;
            }
            var cpu = cpus[g.Turn];
            int pick = g.First < 0 ? cpu.ChooseFirst(g, session.Random) : cpu.ChooseSecond(g, session.Random);
            Process(session.PressAt(pick));
        }

        // ---- リザルトと記録（002 U5〜U9, 003 R2〜R5, H1） ----

        void BeginResult()
        {
            if (phase != Phase.Play) return;
            phase = Phase.Result;
            cursor.enabled = false;
            played = session.Result();
            script = ResultScript.For(played);
            candidates = RecordBook.Candidates(app.Progress, played);
            candidate = 0;
            registered = false;
            bool newRecord = candidates.Exists(c => c.NewRecord);
            app.Audio.Duck(true);
            Wait("result", 0.5f, () =>
            {
                result.Build(script, played, newRecord);
                Reveal(0);
            });
        }

        void Reveal(int index)
        {
            result.Reveal(index, script);
            var step = script.Steps[index];
            bool decisive = config.IsVersus ? index == script.Steps.Count - 1 : index == 0;
            if (decisive)
            {
                if (script.Celebrate) Celebrate();
                else
                {
                    Probe.Log("dim");
                    fx.Dim(true);
                    app.Audio.Play(config.IsVersus ? Sfx.Reveal : Sfx.GameOver);
                }
            }
            else app.Audio.Play(Sfx.Reveal);

            if (index + 1 < script.Steps.Count) Wait("result", ResultLine, () => Reveal(index + 1));
            else Wait("result", ResultLine, AfterReveal);
        }

        void Celebrate()
        {
            Probe.Log("celebrate");
            fx.Confetti(3.0f);
            fx.Flash(0.3f);
            app.Audio.Play(Sfx.Fanfare);
            glowClock = 0f;
            glows.Clear();
            for (int i = 0; i < views.Count; i++) glows.Add((i * 0.05f, i));
        }

        void AfterReveal()
        {
            result.ShowNewRecord();
            NextCandidate();
        }

        void NextCandidate()
        {
            if (candidate < candidates.Count)
            {
                phase = Phase.Initials;
                var c = candidates[candidate];
                string who = config.IsVersus ? c.SeatName + "  " : "";
                result.Compact(true);
                initials.Open($"{who}ランキング {c.Rank} 位！ イニシャルを入力", app.Progress.LastInitials);
                return;
            }
            FinishRecords();
        }

        void CommitInitials(string text)
        {
            var c = candidates[candidate];
            RecordBook.Commit(app.Progress, c, text, Store.Today());
            registered = true;
            candidate++;
            initials.Close();
            result.Compact(false);
            Store.Save(app.Progress);
            NextCandidate();
        }

        void CommitPendingInitials()
        {
            while (initials.Active) CommitInitials(initials.Entry.Text);
        }

        void FinishRecords()
        {
            phase = Phase.Done;
            var today = Store.Today();
            var ids = Achievements.Evaluate(app.Progress, played, today);
            if (registered && Achievements.AchieveInitials(app.Progress, today)) ids.Add(Achievements.InitialsId);
            Store.Save(app.Progress);
            foreach (var id in ids)
            {
                app.Toast("実績解除: " + Achievements.Get(id).Name);
                foreach (var item in Unlocks.ItemsFor(id)) app.Toast("NEW: " + Unlocks.Label(item));
            }
        }

        // ---- 細部 ----

        void StopAll()
        {
            waits.Clear();
            fx.Clear();
            hud.StopEffects();
            result.Clear();
            initials.Close();
            glows.Clear();
            app.Audio.StopSfx();
            app.Audio.Duck(false);
            foreach (var v in views) v.StopEffects();
        }

        void TickSounds(float dt, bool counting)
        {
            if (waits.Current == "deal")
            {
                int dealt = Mathf.Min(views.Count, Mathf.FloorToInt(waits.Elapsed / DealInterval) + 1);
                if (dealt > dealSounded)
                {
                    dealSounded = dealt;
                    app.Audio.Play(Sfx.Deal);
                }
            }
            tickSoundT -= dt;
            if (counting && tickSoundT <= 0)
            {
                tickSoundT = 0.07f;
                app.Audio.Play(Sfx.Tick);
            }
        }

        void TickGlows(float dt)
        {
            if (glows.Count == 0) return;
            glowClock += dt;
            for (int i = glows.Count - 1; i >= 0; i--)
            {
                if (glows[i].at > glowClock) continue;
                if (glows[i].index < views.Count) views[glows[i].index].Glow();
                glows.RemoveAt(i);
            }
        }

        void UpdateCursor(float dt)
        {
            if (!cursor.enabled || views.Count == 0) return;
            cursorPulse += dt;
            int i = session.Game.Cursor;
            if (i < views.Count) cursor.rectTransform.anchoredPosition = views[i].Root.anchoredPosition;
            bool cpu = session.Game.Current.IsCpu;
            var c = cpu ? new Color(0.8f, 0.8f, 0.8f) : Ui.Hex("#7fe3ff");
            cursor.color = c.WithAlpha(0.8f + 0.2f * Mathf.Sin(cursorPulse * 6f));
        }

        void Wait(string name, float duration, Action done)
        {
            Probe.Log("wait:" + name);
            waits.Add(name, duration, done);
        }

        // ---- 検証用（contracts/game-interface.md） ----

        public string Describe(bool reveal)
        {
            if (session == null) return "";
            var g = session.Game;
            var sb = new StringBuilder();
            sb.Append($"mode={config.Mode} diff={config.Difficulty} players={g.Seats.Length} phase={phase} end={session.End}");
            sb.Append($" layout={g.Layout.Cols}x{g.Layout.Rows} cursor={g.Cursor} turn={g.Turn} hide={g.HidePending}");
            sb.Append($" stage={session.Stage} missesLeft={session.MissesLeft} time={session.DisplayTime:0.0} clock={session.ClockRunning}");
            sb.Append(" awaiting=").Append(session.AwaitingNextBoard);
            sb.Append(" seats=");
            for (int i = 0; i < g.Seats.Length; i++)
            {
                var s = g.Seats[i];
                sb.Append($"[{s.Name}{(s.IsCpu ? "(CPU)" : "")} score={s.Score} pairs={s.Pairs} combo={s.Combo} max={s.MaxCombo} miss={s.Misses}]");
            }
            sb.Append(" board=");
            for (int i = 0; i < g.Cards.Length; i++)
            {
                var c = g.Cards[i];
                char st = c.State == CardState.Down ? 'D' : c.State == CardState.Up ? 'U' : 'M';
                string key = c.State == CardState.Down && !reveal ? "?" : c.Face.PairKey.ToString();
                sb.Append(st).Append(key);
                if (c.Owner >= 0) sb.Append('@').Append(c.Owner);
                sb.Append(i + 1 < g.Cards.Length ? "," : "");
            }
            sb.Append(" hud={").Append(hud.Describe()).Append('}');
            return sb.ToString();
        }

        /// <summary>
        /// カードの並びの点検（検証用）。すべてのカードがテーブルのフェルト内・画面内にあり、互いにも得点枠とも重ならず、
        /// 左上から行ごとに並び、カーソルが選択中のカードに重なっていれば OK。
        /// </summary>
        public string AuditLayout()
        {
            if (session == null || views.Count == 0 || waits.Current == "deal") return "";
            var cam = root.GetComponentInParent<Canvas>().worldCamera;
            var issues = new List<string>();
            var felt = ScreenRect(app.Felt, cam);
            var screenRect = new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height);
            var rects = new List<Rect>();
            foreach (var v in views) rects.Add(ScreenRect(v.Root, cam));
            var hudRects = new List<Rect>();
            foreach (var f in hud.FrameRects()) hudRects.Add(ScreenRect(f, cam));
            int cols = session.Game.Layout.Cols;
            float minW = float.MaxValue;
            for (int i = 0; i < rects.Count; i++)
            {
                var r = rects[i];
                minW = Mathf.Min(minW, r.width);
                if (!Inside(felt, r)) issues.Add($"card{i}:outside-felt");
                if (!Inside(screenRect, r)) issues.Add($"card{i}:off-screen");
                for (int j = i + 1; j < rects.Count; j++)
                    if (Overlap(r, rects[j])) issues.Add($"card{i}x{j}:overlap");
                foreach (var h in hudRects)
                    if (Overlap(r, h)) issues.Add($"card{i}:hud-overlap");
                if (i % cols > 0 && !(r.center.x > rects[i - 1].center.x)) issues.Add($"card{i}:col-order");
                if (i >= cols && !(r.center.y < rects[i - cols].center.y)) issues.Add($"card{i}:row-order");
            }
            for (int a = 0; a < hudRects.Count; a++)
            {
                if (!Inside(screenRect, hudRects[a])) issues.Add($"hud{a}:off-screen");
                for (int b = a + 1; b < hudRects.Count; b++)
                    if (Overlap(hudRects[a], hudRects[b])) issues.Add($"hud{a}x{b}:overlap");
            }
            if (cursor.enabled)
            {
                var c = ScreenRect(cursor.rectTransform, cam).center;
                if (Vector2.Distance(c, rects[session.Game.Cursor].center) > 2f) issues.Add("cursor-misplaced");
            }
            string head = $"screen={UnityEngine.Screen.width}x{UnityEngine.Screen.height} grid={cols}x{session.Game.Layout.Rows} cards={rects.Count} minCardPx={minW:0}";
            return issues.Count == 0 ? head + " OK" : head + " NG " + string.Join(",", issues.GetRange(0, Mathf.Min(10, issues.Count)));
        }

        static Rect ScreenRect(RectTransform rt, Camera cam)
        {
            var w = new Vector3[4];
            rt.GetWorldCorners(w);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, w[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, w[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        static bool Inside(Rect outer, Rect inner) =>
            inner.xMin >= outer.xMin - 0.5f && inner.xMax <= outer.xMax + 0.5f && inner.yMin >= outer.yMin - 0.5f && inner.yMax <= outer.yMax + 0.5f;

        static bool Overlap(Rect a, Rect b) =>
            Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 1f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 1f;

        public string DescribeFx() => $"wait={waits.Current} particles={fx.ActiveParticles}";

        public string DescribeResult() =>
            (result.Visible ? "result={" + result.Describe() + "}" : "") +
            (initials.Active ? " initials={" + initials.Describe() + "}" : "") +
            (played != null ? $" celebrate={script.Celebrate} candidates={candidates.Count}" : "");
    }
}
