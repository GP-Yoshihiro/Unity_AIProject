using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MemoryMatch.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MemoryMatch
{
    /// <summary>今の画面。Initials はリザルトに重ねるイニシャル入力。</summary>
    public enum MenuScreen { Menu, Game, Initials, Ranking, Achievements }

    /// <summary>入力をルールへ渡し、結果を表示する。公開プロパティは CLI での状態取得に使う。</summary>
    public sealed class MemoryGame : MonoBehaviour
    {
        private const float CpuStepSeconds = 0.8f;
        private const float CpuShowMissSeconds = 1.5f;

        private const float FadeSeconds = 0.4f;
        private const float ReadySeconds = 1.2f;
        private const float BannerSeconds = 0.9f;
        private const float StageClearSeconds = 0.8f;
        private static readonly Vector2 DeckPosition = new Vector2(0f, 330f);

        private const float CardAspect = 0.72f;
        private const float BoardCenterY = -42f;
        private static readonly Vector2 BoardSize = new Vector2(1200f, 516f);
        private static readonly Color SoloColor = new Color(0.32f, 0.24f, 0.1f);
        private static readonly Color[] PlayerColors =
        {
            new Color(0.15f, 0.38f, 0.78f), new Color(0.75f, 0.16f, 0.18f), new Color(0.8f, 0.48f, 0.08f), new Color(0.5f, 0.24f, 0.68f),
        };

        [SerializeField] private bool useFixedSeed;
        [SerializeField] private int fixedSeed = 1;
        [SerializeField] private CardView[] cards;
        [SerializeField] private RectTransform cursorFrame;
        [SerializeField] private ComboEffects effects;
        [SerializeField] private StatPanel[] statPanels;
        [SerializeField] private GameObject tableObjects;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultText;
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private Text menuText;

        [Header("検証用（シーンには保存しない）")]
        [SerializeField] private string saveFileName = "memorymatch_progress.txt";
        [SerializeField] private bool unlockAll;

        private readonly KeyEdge _left = new KeyEdge(Key.LeftArrow);
        private readonly KeyEdge _right = new KeyEdge(Key.RightArrow);
        private readonly KeyEdge _up = new KeyEdge(Key.UpArrow);
        private readonly KeyEdge _down = new KeyEdge(Key.DownArrow);
        private readonly KeyEdge _space = new KeyEdge(Key.Space);
        private readonly KeyEdge _restart = new KeyEdge(Key.R);
        private readonly KeyEdge _escape = new KeyEdge(Key.Escape);

        private readonly Timeline _timeline = new Timeline();
        private MenuState _menu;
        private bool[] _wasVisible = new bool[0];
        private bool[] _animateFlip = new bool[0];
        private DeckShuffler _shuffler;
        private CpuPlayer _cpu;
        private MemoryLogic _logic; // null の間はモード選択
        private RunSession _session;
        private GameClock _clock;
        private RecordStore _store;
        private ProgressBook _book;
        private MenuScreen _screen = MenuScreen.Menu;
        private float _cpuTimer;

        private SoundPlayer _sound;
        private Overlay _overlay;
        private CardFlight _flight;
        private Celebration _celebration;
        private ResultView _resultView;
        private HudClock _hud;
        private Toast _toast;
        private RecordScreens _screens;
        private Text _menuSide;
        private Image _previewBack;
        private Image _previewTable;

        private Action _atFadeMiddle; // 暗転の中間で行う画面の切り替え
        private Action _atStageEnd; // STAGE CLEAR の後に次の盤面を配る
        private PlayResult _played; // 自然に終わったゲームの結果。記録を確定するまで持つ
        private bool _newRecord;
        private readonly Queue<int> _initialsQueue = new Queue<int>();
        private InitialsInput _initials = new InitialsInput();
        private int _initialsPlayer;
        private int _rankingIndex;
        private int _achievementScroll;
        private readonly List<string> _toastLog = new List<string>();
        private bool _snapPanels;
        private int _bannerPlayer;
        private ResultScript _result;
        private bool _resultDone;
        private string _lastStep = "";
        private bool _goPlayed;
        private int _dealtCount;
        private int _revealSounded;

        public string Phase => _logic == null ? "Menu" : _logic.Phase.ToString();
        public string Mode => _menu.Mode.ToString();
        public int PlayerCount => _menu.PlayerCount;
        public int CurrentPlayer => _logic?.CurrentPlayer ?? 0;
        public int Matched => _logic?.Matched ?? 0;
        public int Misses => _logic?.Misses ?? 0;
        public int Score => _logic?.Score ?? 0;
        public int Combo => _logic?.Combo ?? 0;
        public int Cursor => _logic?.Cursor ?? 0;
        public int Columns => _logic?.Spec.Columns ?? 0;
        public int Rows => _logic?.Spec.Rows ?? 0;
        public int MissLimit => _logic?.MissLimit ?? 0;
        public string Difficulty => _menu.HasDifficulty ? _menu.DifficultyName : "";
        public string Combos => _logic == null ? "" : string.Join(" ", Players().Select(p => _logic.ComboOf(p)));
        public string Scores => _logic == null ? "" : string.Join(" ", Players().Select(p => _logic.ScoreOf(p)));
        public string Result => DescribeResult();

        /// <summary>各プレイヤーの取得ペア数。</summary>
        public string Pairs => _logic == null ? "" : string.Join(" ", Players().Select(p => _logic.PairsOf(p)));

        /// <summary>全カードの持ち主の番号。未取得は「-」。</summary>
        public string Owners => _logic == null ? "" : string.Join(" ", Enumerable.Range(0, _logic.Spec.CardCount).Select(i => _logic.OwnerAt(i) < 0 ? "-" : _logic.OwnerAt(i).ToString()));

        /// <summary>全カードの表裏。裏は「--」、表は絵柄の文字、成立済みは「*」付き。裏の絵柄は出さない。</summary>
        public string Cards => DescribeCards();

        /// <summary>待ち演出中か。この間は Space で飛ばす以外の操作（R・Esc を除く）を受け付けない。</summary>
        public bool Blocking => _timeline.IsRunning;
        public string EffectStep => _timeline.Current;
        public string MenuRow => _menu.Row.ToString();
        public int BgmVolume => _menu.Volume.Bgm;
        public int SeVolume => _menu.Volume.Se;
        public bool BgmPlaying => _sound != null && _sound.BgmPlaying;
        public string SoundCounts => _sound == null ? "" : _sound.Counts;
        public bool Celebrating => _celebration != null && _celebration.IsPlaying;

        /// <summary>得点枠に表示中のスコア（数え上げの途中の値）。終われば Scores と一致する。</summary>
        public string ShownScores => _logic == null ? "" : _logic.IsVersus
            ? string.Join(" ", Players().Select(p => statPanels[p].ShownValue))
            : statPanels[2].ShownValue.ToString();

        /// <summary>リザルトで出した項目の数 / 全数。</summary>
        public string ResultRevealed => _result == null ? "" : $"{RevealedCount}/{_result.Count}";

        public string Screen => _screen.ToString();
        public bool MenuLocked => _logic == null && _menu.IsLocked;
        public string Clock => _clock == null || _clock.Kind == ClockKind.None ? "" : _clock.Text;
        public bool ClockRunning => _clock != null && _clock.Running;
        public int Stage => _session?.Stage ?? 0;
        public int MissesLeft => _session?.MissesLeft ?? -1;
        public int TotalPairs => _session?.TotalPairs ?? 0;
        public int TotalMisses => _session?.TotalMisses ?? 0;
        public string Best => CurrentCategory == null ? "" : FormatBest(CurrentCategory);
        public bool NewRecord => _newRecord;
        public string Initials => _screen == MenuScreen.Initials ? _initials.Text : "";
        public string InitialsFor => _screen == MenuScreen.Initials ? NameOf(_initialsPlayer) : "";
        public string RankingCategory => RecordCategory.All[_rankingIndex].Key;
        public string RankingLines => string.Join(" / ", _book.Rankings.Of(RecordCategory.All[_rankingIndex]).Select((e, i) => $"{i + 1} {e.Initials} {e.Value} {e.Stage} {e.Date}"));
        public string Achieved => string.Join(" ", _book.Achieved.Keys.OrderBy(k => k, StringComparer.Ordinal));
        public string Unlocked => string.Join(" ", OpenSet.Items);
        public string ToastLog => string.Join(" ", _toastLog);
        public string CardBack => _book.CardBack.ToString();
        public string TableColor => _book.Table.ToString();
        public string SaveFile => _store.FilePath;
        public double LastSaveMilliseconds => _store.LastSaveMilliseconds;

        private UnlockSet OpenSet => unlockAll ? Unlocks.All : _book.Unlocked;

        private RecordCategory CurrentCategory => _session == null ? null : RecordCategory.For(_session.Mode, PlayResult.DifficultyName(_session.Difficulty), _session.PlayerCount);

        private bool IsCpuTurn => _logic != null && !IsOver && _menu.IsCpu(_logic.CurrentPlayer);
        private bool IsOver => _session != null && _session.IsOver;
        private int RevealedCount => _timeline.Completed("Reveal") + (_timeline.Current == "Reveal" ? 1 : 0);

        private void Awake()
        {
            Application.runInBackground = true;
            int seed = useFixedSeed ? fixedSeed : Guid.NewGuid().GetHashCode();
            _shuffler = new DeckShuffler(seed);
            _cpu = new CpuPlayer(seed);
            _store = new RecordStore(saveFileName);
            _book = _store.Load();
            _menu = new MenuState(SoundPlayer.LoadVolume(), OpenSet) { CardBack = _book.CardBack, Table = _book.Table };
            BuildPresentation();
            ApplyLook();
            Render();
        }

        /// <summary>演出の部品を実行時に作る（シーンには置かない）。</summary>
        private void BuildPresentation()
        {
            var canvas = (RectTransform)cursorFrame.GetComponentInParent<Canvas>().rootCanvas.transform;
            _sound = gameObject.AddComponent<SoundPlayer>();
            _sound.Build(_menu.Volume);

            var flightLayer = new GameObject("FlightLayer", typeof(RectTransform));
            flightLayer.transform.SetParent(canvas, false);
            _flight = gameObject.AddComponent<CardFlight>();
            _flight.Build(flightLayer.transform);

            var confetti = new GameObject("ConfettiLayer", typeof(RectTransform));
            confetti.transform.SetParent(canvas, false);
            var confettiRect = (RectTransform)confetti.transform;
            confettiRect.anchorMin = Vector2.zero;
            confettiRect.anchorMax = Vector2.one;
            confettiRect.offsetMin = confettiRect.offsetMax = Vector2.zero;
            _celebration = gameObject.AddComponent<Celebration>();
            _celebration.Build(confettiRect);

            _resultView = gameObject.AddComponent<ResultView>();
            _resultView.Build(resultPanel, resultText);

            _overlay = gameObject.AddComponent<Overlay>();
            _overlay.Build(canvas, resultPanel.transform);

            _hud = gameObject.AddComponent<HudClock>();
            _hud.Build(canvas);
            _screens = gameObject.AddComponent<RecordScreens>();
            _screens.Build(canvas);
            _toast = gameObject.AddComponent<Toast>();
            _toast.Build(canvas);
            _toast.Shown += () => _sound.Play(SoundId.Unlock);
            // 暗転は記録画面より手前に出す
            canvas.Find("Fade")?.SetAsLastSibling();

            foreach (var panel in statPanels) panel.Ticked += () => _sound.Play(SoundId.Tick);
            FitMenu();
        }

        /// <summary>メニューを2列にする。左はモード、右は画面・見た目・音量。見た目の見本を右列に置く。</summary>
        private void FitMenu()
        {
            foreach (var rect in menuPanel.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == "MenuFrame") Resize(rect, 0f, -58f, 1140f, 420f);
                else if (rect.name == "MenuBody") rect.sizeDelta = new Vector2(1134f, 414f);
                else if (rect.name == "MenuHelp") rect.GetComponent<Text>().text = "Up/Down: Select   Left/Right: Difficulty / Players / Look / Volume   Space: Start / Open";
            }
            Resize(menuText.rectTransform, -282f, -58f, 520f, 400f);
            menuText.fontSize = 28;
            menuText.alignment = TextAnchor.MiddleLeft;
            menuText.supportRichText = true;

            _menuSide = Instantiate(menuText, menuText.transform.parent);
            _menuSide.name = "MenuSide";
            Resize(_menuSide.rectTransform, 300f, -58f, 520f, 400f);

            _previewBack = UiBuilder.AddImage("PreviewBack", menuPanel.transform, ArtKind.CardBack, Color.white);
            UiBuilder.Put(_previewBack, 495f, 5f, 58f, 81f);
            _previewTable = UiBuilder.AddImage("PreviewTable", menuPanel.transform, ArtKind.Table, Color.white);
            UiBuilder.Put(_previewTable, 495f, -80f, 112f, 63f);
        }

        private static void Resize(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private void Update()
        {
            bool changed = HandleInput();
            if (_atFadeMiddle != null && _timeline.ProgressOf("Fade") >= 0.5f) changed |= FlushSwitch();
            if (_atStageEnd != null && _timeline.ProgressOf("StageClear") >= 1f) changed |= FlushStage();
            if (IsCpuTurn && !_timeline.IsRunning) changed |= StepCpu();
            if (changed) Render();
            _timeline.Advance(Time.deltaTime);
            if (_atFadeMiddle != null && _timeline.ProgressOf("Fade") >= 0.5f && FlushSwitch()) Render();
            if (AdvanceClock(Time.deltaTime)) Render();
            Present();
        }

        private bool HandleInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return false;

            bool left = _left.Poll(kb), right = _right.Poll(kb), up = _up.Poll(kb), down = _down.Poll(kb);
            bool space = _space.Poll(kb), restart = _restart.Poll(kb), escape = _escape.Poll(kb);
            int dx = right ? 1 : left ? -1 : 0;
            int dy = dx != 0 ? 0 : down ? 1 : up ? -1 : 0;

            GateKey key;
            if (escape) key = GateKey.Escape;
            else if (restart) key = GateKey.Restart;
            else if (space) key = GateKey.Space;
            else if (dx != 0 || dy != 0) key = GateKey.Arrow;
            else return false;

            switch (InputGate.Route(_timeline.IsRunning, key))
            {
                case GateAction.Ignore: return false;
                case GateAction.Skip:
                    SkipEffects();
                    return true;
            }
            if (key == GateKey.Escape || key == GateKey.Restart) FlushSwitch();

            if (_screen == MenuScreen.Ranking || _screen == MenuScreen.Achievements)
            {
                if (key == GateKey.Escape) OpenScreen(MenuScreen.Menu);
                else if (key == GateKey.Arrow) MoveRecordScreen(dx, dy);
                else return false;
                return true;
            }

            if (_logic == null)
            {
                if (key == GateKey.Space) SelectMenu();
                else if (key == GateKey.Arrow) MoveMenu(dx, dy);
                else return false;
                return true;
            }

            if (_screen == MenuScreen.Initials)
            {
                if (key == GateKey.Arrow)
                {
                    _initials.Move(dx, dy);
                    _sound.Play(SoundId.Typing);
                    return true;
                }
                // R・Esc は今の文字で確定してから従う
                ConfirmInitials(key != GateKey.Space);
                if (key == GateKey.Space) return true;
            }

            if (key == GateKey.Escape) BackToMenu();
            else if (key == GateKey.Restart) RestartGame();
            else if (IsCpuTurn) return false;
            else if (key == GateKey.Arrow)
            {
                int before = _logic.Cursor;
                _logic.MoveCursor(dx, dy);
                if (_logic.Cursor != before) _sound.Play(SoundId.Cursor);
            }
            else PressSpace();
            return true;
        }

        private void MoveMenu(int dx, int dy)
        {
            int se = _menu.Volume.Se, bgm = _menu.Volume.Bgm;
            var back = _menu.CardBack;
            var table = _menu.Table;
            _menu.Move(dx, dy);
            if (_menu.Volume.Se != se || _menu.Volume.Bgm != bgm) _sound.ApplyVolume();
            if (_menu.CardBack != back || _menu.Table != table)
            {
                _book.SetLook(_menu.CardBack, _menu.Table, OpenSet);
                ApplyLook();
                _store.Save(_book);
            }
            _sound.Play(_menu.Volume.Se != se ? SoundId.VolumeCheck : SoundId.MenuMove);
        }

        /// <summary>メニューの Space: ランキング・実績は画面を開き、ほかは選んでいるモードで開始（未解放なら鳴るだけ）。</summary>
        private void SelectMenu()
        {
            if (_menu.Row == Core.MenuRow.Ranking) OpenScreen(MenuScreen.Ranking);
            else if (_menu.Row == Core.MenuRow.Achievements) OpenScreen(MenuScreen.Achievements);
            else if (!_menu.Unlocks.IsModeOpen(_menu.Mode) || (_menu.HasDifficulty && !_menu.Unlocks.IsDifficultyOpen(_menu.DifficultyIndex))) _sound.Play(SoundId.Locked);
            else BeginGame();
        }

        /// <summary>暗転してランキング・実績・メニューの画面を切り替える。</summary>
        private void OpenScreen(MenuScreen screen)
        {
            _sound.Play(SoundId.MenuSelect);
            _timeline.Play(new TimelineStep("Fade", FadeSeconds));
            _atFadeMiddle = () =>
            {
                _screen = screen;
                _achievementScroll = 0;
            };
        }

        private void MoveRecordScreen(int dx, int dy)
        {
            int count = RecordCategory.All.Count;
            if (_screen == MenuScreen.Ranking && dx != 0) _rankingIndex = (_rankingIndex + dx + count) % count;
            else if (_screen == MenuScreen.Achievements && dy != 0) _achievementScroll = Mathf.Clamp(_achievementScroll + dy, 0, Achievements.All.Count - AchievementRows);
            else return;
            _sound.Play(SoundId.MenuMove);
        }

        /// <summary>メニューで決定: 暗転 → (中間で開始) → 配る → READY/GO →（対戦なら）最初の手番の帯。</summary>
        private void BeginGame()
        {
            _sound.Play(SoundId.MenuSelect);
            _timeline.Play(new TimelineStep("Fade", FadeSeconds));
            _atFadeMiddle = () =>
            {
                StartGame();
                _timeline.Append(OpeningSteps());
            };
        }

        private void BackToMenu()
        {
            StopEffects();
            _timeline.Play(new TimelineStep("Fade", FadeSeconds));
            _atFadeMiddle = () =>
            {
                StopEffects();
                _logic = null;
                _session = null;
                _clock = null;
                _screen = MenuScreen.Menu;
                _menu.Unlocks = OpenSet;
                foreach (var card in cards) card.ResetMotion();
            };
        }

        private void RestartGame()
        {
            StartGame();
            _timeline.Play(OpeningSteps());
        }

        private TimelineStep[] OpeningSteps()
        {
            var steps = new List<TimelineStep>
            {
                new TimelineStep("Deal", CardFlight.DealSeconds(_logic.Spec.CardCount)),
                new TimelineStep("Ready", ReadySeconds),
            };
            if (_logic.IsVersus)
            {
                _bannerPlayer = _logic.CurrentPlayer;
                steps.Add(new TimelineStep("Banner", BannerSeconds));
            }
            return steps.ToArray();
        }

        /// <summary>暗転の中間の切り替えを今すぐ行う。</summary>
        private bool FlushSwitch()
        {
            if (_atFadeMiddle == null) return false;
            var action = _atFadeMiddle;
            _atFadeMiddle = null;
            action();
            return true;
        }

        /// <summary>STAGE CLEAR の後の配り直しを今すぐ行う。</summary>
        private bool FlushStage()
        {
            if (_atStageEnd == null) return false;
            var action = _atStageEnd;
            _atStageEnd = null;
            action();
            return true;
        }

        /// <summary>待ち演出をすべて最後の状態にする。</summary>
        private void SkipEffects()
        {
            FlushSwitch();
            FlushStage();
            _timeline.Skip();
            foreach (var card in cards) card.Finish();
        }

        /// <summary>演出をすべて止める（R・Esc 用）。BGM は続ける。記録を確定していないゲームは記録しない。</summary>
        private void StopEffects()
        {
            _timeline.Clear();
            effects.StopAll();
            foreach (var card in cards) card.ResetMotion();
            _flight.StopAll();
            _celebration.StopAll();
            _overlay.StopAll();
            _resultView.Hide();
            _screens.HideAll();
            _toast.StopAll();
            _hud.Hide();
            _sound.StopEffects();
            _sound.Duck(false);
            _result = null;
            _resultDone = false;
            _lastStep = "";
            _atStageEnd = null;
            _played = null;
            _newRecord = false;
            _initialsQueue.Clear();
            if (_screen == MenuScreen.Initials) _screen = MenuScreen.Game;
        }

        private void StartGame()
        {
            StopEffects();
            _screen = MenuScreen.Game;
            _session = new RunSession(_menu.Mode, _menu.Spec, _menu.PlayerCount);
            _clock = new GameClock(ModeRules.ClockOf(_menu.Mode));
            NewBoard(false);
            _cpu.Reset();
        }

        /// <summary>RunSession の決める盤面を配る。carry なら得点と連続数を引き継ぐ。</summary>
        private void NewBoard(bool carry)
        {
            var spec = _session.NextSpec();
            int score = carry ? _logic.Score : 0, combo = carry ? _logic.Combo : 0;
            bool relayout = _logic == null || _logic.Spec != spec;
            _logic = new MemoryLogic(_shuffler.Next(spec), _session.PlayerCount, spec, _session.MissLimitForBoard());
            if (carry) _logic.Carry(score, combo);
            if (relayout) LayOutBoard();
            foreach (var card in cards) card.ResetMotion();
            _wasVisible = new bool[_logic.Spec.CardCount];
            _animateFlip = new bool[_logic.Spec.CardCount];
            _cpuTimer = 0f;
            _snapPanels = !carry;
            _dealtCount = 0;
        }

        /// <summary>時計を進める。止める手順（配る・READY など）の間と終了後は止める。時間切れなら終える。</summary>
        private bool AdvanceClock(float dt)
        {
            if (_clock == null || _session == null) return false;
            _clock.Running = _clock.Kind != ClockKind.None && !IsOver && _atStageEnd == null && _atFadeMiddle == null
                && !(_timeline.IsRunning && ModeRules.IsPaused(_timeline.Current));
            _clock.Advance(dt);
            if (!_clock.IsTimeUp || IsOver) return false;
            _logic.TimeUp();
            _session.End();
            BeginResult();
            return true;
        }

        private void PressSpace()
        {
            int player = _logic.CurrentPlayer;
            int matchedBefore = _logic.Matched;
            int scoreBefore = _logic.ScoreOf(player);
            var phaseBefore = _logic.Phase;
            bool wasOver = IsOver;
            int[] upBefore = FaceUpCards();
            _logic.PressSpace();
            _cpuTimer = 0f;

            bool turnedUp = false, turnedDown = false;
            for (int i = 0; i < _wasVisible.Length; i++)
            {
                bool visible = _logic.FaceAt(i) != CardFace.Down;
                if (visible != _wasVisible[i])
                {
                    _animateFlip[i] = true;
                    if (visible)
                    {
                        _cpu.Observe(i, _logic.VisibleKeyAt(i));
                        turnedUp = true;
                    }
                    else turnedDown = true;
                }
                _wasVisible[i] = visible;
            }
            if (turnedUp || turnedDown) _timeline.Append(new TimelineStep("Flip", CardView.FlipSeconds));
            if (turnedUp) _sound.Play(SoundId.Flip);
            if (turnedDown) _sound.Play(SoundId.TurnBack);

            if (_logic.Matched > matchedBefore)
            {
                int[] pair = upBefore.Append(_logic.Cursor).ToArray();
                var origins = pair.Select(i => ((RectTransform)cards[i].transform).anchoredPosition).ToArray();
                int combo = _logic.ComboOf(player);
                effects.PlayMatch(origins, combo, _logic.ScoreOf(player) - scoreBefore);
                _sound.Play(SoundId.Match, EffectLevel.For(combo).Level);
                var target = statPanels[_logic.IsVersus ? player : 2];
                foreach (int i in pair) _flight.Collect(cards[i], target.transform, target.Bounce);
                _session.RecordMatch(combo, !_menu.IsCpu(player));
                if (_clock.Kind == ClockKind.Remaining)
                {
                    _clock.AddBonus();
                    _hud.Pop("+" + GameClock.Format(ModeRules.TimeLimitBonus * 10), new Color(0.55f, 1f, 0.55f));
                }
            }
            else if (phaseBefore == GamePhase.PickSecond && _logic.Phase != GamePhase.PickSecond)
            {
                foreach (int i in FaceUpCards()) cards[i].Wiggle();
                _sound.Play(SoundId.Miss);
                _session.RecordMiss();
                if (_clock.Kind == ClockKind.Elapsed)
                {
                    _clock.AddPenalty();
                    _hud.Pop("+" + GameClock.Format(ModeRules.TimeAttackPenalty * 10), new Color(1f, 0.5f, 0.45f));
                }
            }

            if (_logic.Phase == GamePhase.Cleared && phaseBefore != GamePhase.Cleared)
            {
                _session.OnBoardCleared(_logic.Misses);
                if (_session.Continues) BeginStageClear();
            }
            else if (_logic.Phase == GamePhase.GameOver && phaseBefore != GamePhase.GameOver) _session.End();

            if (_logic.IsVersus && !IsOver && _logic.CurrentPlayer != player)
            {
                _bannerPlayer = _logic.CurrentPlayer;
                _timeline.Append(new TimelineStep("Banner", BannerSeconds));
            }
            if (!wasOver && IsOver) BeginResult();
        }

        /// <summary>盤面をそろえて続くモード: STAGE CLEAR → 次の盤面を配る → READY/GO。時計はこの間止める。</summary>
        private void BeginStageClear()
        {
            _timeline.Append(new TimelineStep("StageClear", StageClearSeconds));
            _sound.Play(SoundId.Reveal);
            _atStageEnd = () =>
            {
                NewBoard(true);
                _timeline.Append(new TimelineStep("Deal", CardFlight.DealSeconds(_logic.Spec.CardCount)), new TimelineStep("Ready", ReadySeconds));
            };
        }

        private void BeginResult()
        {
            _played = PlayResult.From(_session, _logic, Players().Select(p => _menu.IsCpu(p)).ToArray(), _clock.Kind == ClockKind.Elapsed ? _clock.Tenths : 0);
            var category = RecordCategory.For(_played);
            _newRecord = ResultPlayers(_played).Any(p => _book.Rankings.IsNewRecord(category, ProgressBook.ValueOf(_played, p)));
            _result = _logic.IsVersus
                ? ResultScript.Versus(Players().Select(p => _logic.RankOf(p)).ToArray(), Players().Select(p => _menu.IsCpu(p)).ToArray())
                : SoloResult();
            if (_newRecord && _logic.IsVersus) Notify("NEW RECORD!", "RECORD");
            _resultDone = false;
            _revealSounded = 0;
            _timeline.Append(Enumerable.Range(0, _result.Count).Select(_ => new TimelineStep("Reveal", ResultView.RevealSeconds)).ToArray());
            _sound.Duck(true);
        }

        /// <summary>1人用のリザルトの行。クラシックは 002 のまま。最後の行はスコア（数え上げに使う）。</summary>
        private ResultScript SoloResult()
        {
            bool cleared = _logic.Phase == GamePhase.Cleared;
            string record = _newRecord ? "  NEW RECORD!" : "";
            string score = "SCORE  " + _logic.Score.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
            switch (_session.Mode)
            {
                case GameMode.TimeAttack:
                    return ResultScript.Solo(new[] { "CLEAR!" + record, "TIME  " + _clock.Text, $"MISS  {_session.TotalMisses}", score }, _logic.Score, true);
                case GameMode.TimeLimit:
                    return ResultScript.Solo(new[] { "TIME UP" + record, $"PAIRS  {_session.TotalPairs}", score }, _logic.Score, _newRecord);
                case GameMode.Endless:
                    return ResultScript.Solo(new[] { "GAME OVER" + record, $"STAGE  {_session.Stage}", $"PAIRS  {_session.TotalPairs}", score }, _logic.Score, _newRecord);
                default:
                    var classic = ResultScript.Solo(cleared, _logic.Matched, _logic.Spec.PairCount, _logic.Misses, _logic.MissLimit, _logic.Score);
                    if (!_newRecord) return classic;
                    var lines = classic.Lines.ToArray();
                    lines[0] += record;
                    return ResultScript.Solo(lines, _logic.Score, classic.Celebrate);
            }
        }

        /// <summary>記録の対象になりうる人（1人用は本人、対CPU は P1、対人は全員）。</summary>
        private static IEnumerable<int> ResultPlayers(PlayResult r) =>
            r.Mode == GameMode.VsHuman ? Enumerable.Range(0, r.PlayerCount).Where(p => r.Ranks[p] == 1) : new[] { 0 };

        /// <summary>リザルトが出そろったら、上位に入った人のイニシャル入力へ。いなければすぐ記録を確定する。</summary>
        private void BeginRecords()
        {
            if (_played == null) return;
            _initialsQueue.Clear();
            foreach (int p in _book.Candidates(_played)) _initialsQueue.Enqueue(p);
            NextInitials();
        }

        private void NextInitials()
        {
            if (_initialsQueue.Count == 0)
            {
                _screen = MenuScreen.Game;
                _screens.HideInitials();
                FinishRecords();
                return;
            }
            _initialsPlayer = _initialsQueue.Dequeue();
            _initials = new InitialsInput(_book.LastInitials);
            _screen = MenuScreen.Initials;
        }

        /// <summary>今の文字で登録する。all なら残りの人も同じ文字で登録する（R・Esc で抜けるとき）。</summary>
        private void ConfirmInitials(bool all)
        {
            _book.Register(_played, _initialsPlayer, _initials.Text, Today);
            _sound.Play(SoundId.MenuSelect);
            if (all)
            {
                while (_initialsQueue.Count > 0) _book.Register(_played, _initialsQueue.Dequeue(), _initials.Text, Today);
            }
            NextInitials();
        }

        /// <summary>実績を判定し、新しく達成したものと解放したものを通知して保存する。</summary>
        private void FinishRecords()
        {
            if (_played == null) return;
            var before = OpenSet.Items.ToList();
            foreach (var a in _book.Commit(_played, Today)) Notify("実績解除: " + a.Name, "ACH:" + a.Id);
            foreach (var item in OpenSet.Items.Except(before)) Notify("NEW: " + Label(item), "NEW:" + item);
            if (_newRecord && !_logic.IsVersus) _toastLog.Add("RECORD");
            _played = null;
            _store.Save(_book);
        }

        private void Notify(string message, string log)
        {
            _toast.Enqueue(message);
            _toastLog.Add(log);
        }

        private static string Today => DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        private static string Label(Unlockable item)
        {
            switch (item)
            {
                case Unlockable.Normal: return "NORMAL";
                case Unlockable.Hard: return "HARD";
                case Unlockable.TimeAttack: return "TIME ATTACK";
                case Unlockable.TimeLimit: return "TIME LIMIT";
                case Unlockable.Endless: return "ENDLESS";
                case Unlockable.BackBlue: return "カード裏「青」";
                case Unlockable.BackGold: return "カード裏「金」";
                case Unlockable.BackBlack: return "カード裏「黒」";
                case Unlockable.TableRed: return "テーブル「赤」";
                case Unlockable.TableBlue: return "テーブル「青」";
                default: return "テーブル「紫」";
            }
        }

        private string FormatBest(RecordCategory category)
        {
            int? best = _book.Rankings.Best(category);
            return best == null ? "" : category.Format(best.Value);
        }

        /// <summary>選んでいる見た目をカード裏・テーブル・メニューの見本に当てる。</summary>
        private void ApplyLook()
        {
            TableArt.SetLook(_book.CardBack, _book.Table);
            foreach (var art in FindObjectsByType<ArtImage>(FindObjectsInactive.Include)) art.Refresh();
            ArtImage.Apply(_previewBack, ArtKind.CardBack);
            ArtImage.Apply(_previewTable, ArtKind.Table);
            if (_logic == null) foreach (var card in cards) card.ShowBack();
        }

        private int[] FaceUpCards() => Enumerable.Range(0, _logic.Spec.CardCount).Where(i => _logic.FaceAt(i) == CardFace.Up).ToArray();

        private bool StepCpu()
        {
            _cpuTimer += Time.deltaTime;
            bool showingMiss = _logic.Phase == GamePhase.ShowingMiss;
            if (_cpuTimer < (showingMiss ? CpuShowMissSeconds : CpuStepSeconds)) return false;

            if (!showingMiss)
            {
                int[] selectable = Enumerable.Range(0, _logic.Spec.CardCount).Where(i => _logic.FaceAt(i) == CardFace.Down).ToArray();
                int choice;
                if (_logic.Phase == GamePhase.PickFirst) choice = _cpu.ChooseFirst(selectable);
                else
                {
                    int first = Enumerable.Range(0, _logic.Spec.CardCount).First(i => _logic.FaceAt(i) == CardFace.Up);
                    choice = _cpu.ChooseSecond(selectable, _logic.VisibleKeyAt(first));
                }
                _logic.MoveCursor(choice % _logic.Spec.Columns - _logic.Cursor % _logic.Spec.Columns,
                                  choice / _logic.Spec.Columns - _logic.Cursor / _logic.Spec.Columns);
            }
            PressSpace();
            return true;
        }

        /// <summary>待ち演出の進み具合を毎フレーム描き、手順の切り替わりで音を鳴らす。</summary>
        private void Present()
        {
            string step = _timeline.Current;
            if (step != _lastStep)
            {
                if (step == "Ready") { _sound.Play(SoundId.Ready); _goPlayed = false; }
                if (step == "Banner") _sound.Play(SoundId.Turn);
                _lastStep = step;
            }

            _overlay.Fade(_timeline.ProgressOf("Fade"));
            float ready = _timeline.ProgressOf("Ready");
            _overlay.Ready(ready, step == "Ready");
            if (step == "Ready" && !_goPlayed && Overlay.IsGo(ready))
            {
                _goPlayed = true;
                _sound.Play(SoundId.Go);
            }
            if (step == "StageClear") _overlay.Banner(_timeline.ProgressOf("StageClear"), true, $"STAGE {_session.Stage - 1} CLEAR", new Color(0.72f, 0.52f, 0.12f));
            else
            {
                string bannerLabel = _logic == null ? "" : NameOf(_bannerPlayer) + " のターン";
                _overlay.Banner(_timeline.ProgressOf("Banner"), step == "Banner", bannerLabel, PlayerColors[_bannerPlayer]);
            }

            if (_logic == null) return;
            if (_screen == MenuScreen.Initials) _screens.ShowInitials(NameOf(_initialsPlayer), _initials.Text, _initials.Position);
            else _screens.HideInitials();
            RenderHud();
            float deal = _timeline.ProgressOf("Deal");
            int dealt = CardFlight.Deal(cards, _logic.Spec.CardCount, deal, DeckPosition);
            if (deal < 1f && dealt > _dealtCount) _sound.Play(SoundId.Deal);
            _dealtCount = dealt;
            cursorFrame.gameObject.SetActive(deal >= 1f);

            if (_result == null) return;
            int shown = RevealedCount;
            if (shown > _revealSounded)
            {
                _revealSounded = shown;
                _sound.Play(SoundId.Reveal);
            }
            _resultView.Show(_result, shown, _timeline.Current == "Reveal" ? _timeline.ProgressOf("Reveal") : 1f, NameOf, _logic.ScoreOf);
            if (!_resultDone && shown == _result.Count && !_timeline.IsRunning)
            {
                _resultDone = true;
                BeginRecords();
                if (_result.Celebrate)
                {
                    _celebration.Play(Enumerable.Range(0, _logic.Spec.CardCount).Where(i => _logic.FaceAt(i) != CardFace.Down).Select(i => cards[i]));
                    _sound.Play(SoundId.Win);
                }
                else
                {
                    _overlay.SetDim(true);
                    _sound.Play(SoundId.Lose);
                }
            }
        }

        private void Render()
        {
            bool inMenu = _logic == null;
            bool record = _screen == MenuScreen.Ranking || _screen == MenuScreen.Achievements;
            menuPanel.SetActive(inMenu && !record);
            tableObjects.SetActive(!inMenu);
            if (inMenu)
            {
                menuText.text = DescribeMenu();
                _menuSide.text = DescribeMenuSide();
                resultPanel.SetActive(false);
                foreach (var panel in statPanels) panel.gameObject.SetActive(false);
                _hud.Hide();
                if (_screen == MenuScreen.Ranking) _screens.ShowScreen("RANKING", DescribeRanking(), "Left/Right: Category   Esc: Back");
                else if (_screen == MenuScreen.Achievements) _screens.ShowScreen("ACHIEVEMENTS", DescribeAchievements(), "Up/Down: Scroll   Esc: Back");
                else _screens.HideAll();
                return;
            }

            for (int i = 0; i < _logic.Spec.CardCount; i++)
            {
                int index = i;
                bool faceUp = _logic.FaceAt(i) != CardFace.Down;
                Action draw = faceUp
                    ? () => cards[index].ShowFront(_logic.VisibleSymbolAt(index), _logic.Spec.IsTrump, _logic.FaceAt(index) == CardFace.Matched, OwnerLabel(index), OwnerColor(index))
                    : (Action)cards[index].ShowBack;
                cards[i].Present(faceUp, draw, _animateFlip[i]);
                _animateFlip[i] = false;
            }
            cursorFrame.anchoredPosition = cards[_logic.Cursor].Home;

            RenderPanels(_logic.IsVersus);
            if (_snapPanels)
            {
                foreach (var panel in statPanels) panel.Snap();
                _snapPanels = false;
            }
            if (_result == null) resultPanel.SetActive(false);
        }

        /// <summary>盤面の列・行に合わせてカードを並べ、使わないカードを隠す。</summary>
        private void LayOutBoard()
        {
            var spec = _logic.Spec;
            float cellHeight = Mathf.Min(174f, BoardSize.y / spec.Rows);
            float height = Mathf.Min(cellHeight * 0.93f, BoardSize.x / spec.Columns * 0.92f / CardAspect);
            var size = new Vector2(height * CardAspect, height);
            var cell = new Vector2(Mathf.Min(BoardSize.x / spec.Columns, size.x * 1.3f), cellHeight);
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].gameObject.SetActive(i < spec.CardCount);
                if (i >= spec.CardCount) continue;
                float x = (i % spec.Columns - (spec.Columns - 1) / 2f) * cell.x;
                float y = ((spec.Rows - 1) / 2f - i / spec.Columns) * cell.y + BoardCenterY;
                cards[i].Place(new Vector2(x, y), size);
            }
            cursorFrame.sizeDelta = size + Vector2.one * 14f;
        }

        /// <summary>対戦はプレイヤーごと、1人用は項目ごとに枠を出す。</summary>
        private void RenderPanels(bool versus)
        {
            int count = versus ? _logic.PlayerCount : statPanels.Length;
            float width = versus ? Mathf.Min(340f, 1196f / count - 10f) : 230f;
            for (int i = 0; i < statPanels.Length; i++)
            {
                statPanels[i].gameObject.SetActive(i < count);
                if (i < count) statPanels[i].Place(new Vector2((i - (count - 1) / 2f) * (width + 10f), 276f), new Vector2(width, 100f));
            }

            if (versus)
            {
                foreach (int p in Players())
                {
                    statPanels[p].ShowNumber(NameOf(p), _logic.ScoreOf(p), $"PAIRS  {_logic.PairsOf(p)}\nCOMBO {_logic.ComboOf(p)}", PlayerColors[p], p == _logic.CurrentPlayer && !IsOver);
                }
                return;
            }
            var mode = _session.Mode;
            if (mode == GameMode.TimeLimit || mode == GameMode.Endless) statPanels[0].Show("PAIRS", _session.TotalPairs.ToString(), "", SoloColor, false);
            else statPanels[0].Show("PAIRS", $"{_logic.Matched} / {_logic.Spec.PairCount}", "", SoloColor, false);
            if (mode == GameMode.Endless) statPanels[1].Show("MISS LEFT", $"{_session.MissesLeft} / {ModeRules.EndlessMisses}", "", SoloColor, false);
            else if (_logic.MissLimit == 0) statPanels[1].Show("MISS", _session.TotalMisses.ToString(), "", SoloColor, false);
            else statPanels[1].Show("MISS", $"{_logic.Misses} / {_logic.MissLimit}", "", SoloColor, false);
            statPanels[2].ShowNumber("SCORE", _logic.Score, "", SoloColor, false);
            statPanels[3].Show("COMBO", _logic.Combo.ToString(), "", SoloColor, false);
        }

        private IEnumerable<int> Players() => Enumerable.Range(0, _logic.PlayerCount);

        private string NameOf(int player) => (_menu.IsCpu(player) ? "CPU" : "P") + (player + 1);

        private string OwnerLabel(int index) => _logic.IsVersus && _logic.OwnerAt(index) >= 0 ? NameOf(_logic.OwnerAt(index)) : "";

        private Color OwnerColor(int index) => _logic.OwnerAt(index) < 0 ? Color.white : PlayerColors[_logic.OwnerAt(index)];

        private const int AchievementRows = 12;
        private const string LockMark = "<color=#9A8F78>[LOCK]</color> ";

        private static readonly (GameMode Mode, string Label)[] MenuModes =
        {
            (GameMode.Solo, "CLASSIC"), (GameMode.TimeAttack, "TIME ATTACK"), (GameMode.TimeLimit, "TIME LIMIT"),
            (GameMode.Endless, "ENDLESS"), (GameMode.VsCpu, "VS CPU"), (GameMode.VsHuman, "VS PLAYERS"),
        };

        private static string Mark(bool on) => on ? "> " : "   ";

        /// <summary>左列: モード6行と、選んでいるモードの選択肢・鍵の理由。</summary>
        private string DescribeMenu()
        {
            var open = _menu.Unlocks;
            string rows = string.Join("\n", MenuModes.Select(m =>
                Mark(_menu.Row == Core.MenuRow.Mode && _menu.Mode == m.Mode) + (open.IsModeOpen(m.Mode) ? "" : LockMark) + m.Label));
            string option;
            if (!_menu.IsSolo) option = $"< {_menu.PlayerCount} PLAYERS >  TRUMP {_menu.Spec.CardCount} CARDS";
            else if (!_menu.HasDifficulty) option = "12 → 16 → 24 CARDS";
            else option = $"< {(open.IsDifficultyOpen(_menu.DifficultyIndex) ? "" : LockMark)}{_menu.DifficultyName}  {_menu.Spec.CardCount} CARDS >";
            string reason = _menu.IsLocked ? $"<size=22><color=#FFB0A0>{_menu.LockReason}</color></size>" : " ";
            return $"{rows}\n\n{option}\n{reason}";
        }

        /// <summary>右列: ランキング・実績・見た目・音量。</summary>
        private string DescribeMenuSide()
        {
            string Bar(int level) => "< " + new string('■', level) + new string('□', VolumeSettings.Max - level) + " >";
            string Line(Core.MenuRow row, string text) => Mark(_menu.Row == row) + text;
            return string.Join("\n", new[]
            {
                Line(Core.MenuRow.Ranking, "RANKING"),
                Line(Core.MenuRow.Achievements, $"ACHIEVEMENTS  {_book.Achieved.Count}/{Achievements.All.Count}"),
                "",
                Line(Core.MenuRow.CardBack, $"CARD BACK  < {_menu.CardBack} >"),
                "",
                Line(Core.MenuRow.Table, $"TABLE  < {_menu.Table} >"),
                "",
                Line(Core.MenuRow.Bgm, $"BGM  {Bar(_menu.Volume.Bgm)}"),
                Line(Core.MenuRow.Se, $"SE    {Bar(_menu.Volume.Se)}"),
            });
        }

        private string DescribeRanking()
        {
            var category = RecordCategory.All[_rankingIndex];
            var list = _book.Rankings.Of(category);
            var lines = new List<string> { $"<size=32><color=#FFD84D>< {category.Label} ></color></size>   ({_rankingIndex + 1}/{RecordCategory.All.Count})", "" };
            for (int i = 0; i < RankingBook.Capacity; i++)
            {
                if (i >= list.Count) { lines.Add($"{i + 1,2}.   ---"); continue; }
                var e = list[i];
                string stage = category.Mode == GameMode.Endless ? $"   STAGE {e.Stage}" : "";
                lines.Add($"{i + 1,2}.   {e.Initials}    {category.Format(e.Value),8}{stage}    <size=20>{e.Date}</size>");
            }
            return string.Join("\n", lines);
        }

        private string DescribeAchievements()
        {
            return string.Join("\n", Achievements.All.Skip(_achievementScroll).Take(AchievementRows).Select(a =>
            {
                bool done = _book.Achieved.TryGetValue(a.Id, out string date);
                string head = done ? $"<color=#FFD84D>{a.Id}  {a.Name}</color>" : $"<color=#7F7F78>{a.Id}  {a.Name}</color>";
                string tail = done ? $"<size=20>{date}</size>" : "<size=20><color=#7F7F78>未達成</color></size>";
                return $"{head}   <size=22>{a.Condition}</size>   {tail}";
            }));
        }

        /// <summary>得点枠の左右に BEST・ステージと時間を出す。</summary>
        private void RenderHud()
        {
            var category = CurrentCategory;
            string best = category == null ? "" : FormatBest(category);
            string left = _session.Mode == GameMode.Endless ? $"STAGE\n<size=34>{_session.Stage}</size>" : best == "" ? "" : $"BEST\n<size=30>{best}</size>";
            string right = _clock.Kind == ClockKind.Elapsed ? $"TIME\n<size=34>{_clock.Text}</size>"
                : _clock.Kind == ClockKind.Remaining ? $"LEFT\n<size=34>{_clock.Text}</size>"
                : _session.Mode == GameMode.Endless && best != "" ? $"BEST\n<size=30>{best}</size>" : "";
            if (_logic.IsVersus) left = right = "";
            _hud.Show(left, right);
        }

        private string DescribeResult()
        {
            if (_logic == null || !IsOver) return "";
            if (_logic.Phase == GamePhase.GameOver) return "GAME OVER";
            if (!_logic.IsVersus) return "CLEAR!";
            return string.Join("\n", Players().OrderBy(p => _logic.RankOf(p)).Select(p => $"{_logic.RankOf(p)}. {NameOf(p)}   {_logic.ScoreOf(p)}"));
        }

        /// <summary>1人用は絵柄の文字（A〜）、トランプはスート（S/H/D/C）と数字。</summary>
        private string CardCode(int card) => _logic.Spec.IsTrump
            ? "SHDC"[card / 13].ToString() + (card % 13 + 1)
            : ((char)('A' + card)).ToString();

        private string DescribeCards()
        {
            if (_logic == null) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < _logic.Spec.CardCount; i++)
            {
                if (i > 0) sb.Append(' ');
                var face = _logic.FaceAt(i);
                if (face == CardFace.Down) sb.Append("--");
                else sb.Append(CardCode(_logic.VisibleSymbolAt(i))).Append(face == CardFace.Matched ? "*" : "");
            }
            return sb.ToString();
        }
    }
}
