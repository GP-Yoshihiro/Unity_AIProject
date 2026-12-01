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
    /// <summary>入力をルールへ渡し、結果を表示する。公開プロパティは CLI での状態取得に使う。</summary>
    public sealed class MemoryGame : MonoBehaviour
    {
        private const float CpuStepSeconds = 0.8f;
        private const float CpuShowMissSeconds = 1.5f;

        private const float FadeSeconds = 0.4f;
        private const float ReadySeconds = 1.2f;
        private const float BannerSeconds = 0.9f;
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
        private float _cpuTimer;

        private SoundPlayer _sound;
        private Overlay _overlay;
        private CardFlight _flight;
        private Celebration _celebration;
        private ResultView _resultView;

        private Action _atFadeMiddle; // 暗転の中間で行う画面の切り替え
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
        public int MissLimit => _logic?.Spec.MissLimit ?? 0;
        public string Difficulty => _menu.Mode == GameMode.Solo ? _menu.DifficultyName : "";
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

        private bool IsCpuTurn => _logic != null && !IsOver && _menu.IsCpu(_logic.CurrentPlayer);
        private bool IsOver => _logic.Phase == GamePhase.Cleared || _logic.Phase == GamePhase.GameOver;
        private int RevealedCount => _timeline.Completed("Reveal") + (_timeline.Current == "Reveal" ? 1 : 0);

        private void Awake()
        {
            Application.runInBackground = true;
            int seed = useFixedSeed ? fixedSeed : Guid.NewGuid().GetHashCode();
            _shuffler = new DeckShuffler(seed);
            _cpu = new CpuPlayer(seed);
            _menu = new MenuState(SoundPlayer.LoadVolume());
            BuildPresentation();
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

            foreach (var panel in statPanels) panel.Ticked += () => _sound.Play(SoundId.Tick);
            FitMenu();
        }

        /// <summary>メニューに BGM・SE の行が増えたぶん、枠を広げて文字を少し小さくする。</summary>
        private void FitMenu()
        {
            foreach (var rect in menuPanel.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == "MenuFrame") Resize(rect, -62f, 404f);
                else if (rect.name == "MenuBody") rect.sizeDelta = new Vector2(rect.sizeDelta.x, 398f);
                else if (rect.name == "MenuHelp") rect.GetComponent<Text>().text = "Up/Down: Mode / Volume   Left/Right: Difficulty / Players / Volume   Space: Start";
            }
            Resize(menuText.rectTransform, -62f, 394f);
            menuText.fontSize = 34;
        }

        private static void Resize(RectTransform rect, float y, float height)
        {
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
        }

        private void Update()
        {
            bool changed = HandleInput();
            if (_atFadeMiddle != null && _timeline.ProgressOf("Fade") >= 0.5f) changed |= FlushSwitch();
            if (IsCpuTurn && !_timeline.IsRunning) changed |= StepCpu();
            if (changed) Render();
            _timeline.Advance(Time.deltaTime);
            if (_atFadeMiddle != null && _timeline.ProgressOf("Fade") >= 0.5f && FlushSwitch()) Render();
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

            if (_logic == null)
            {
                if (key == GateKey.Space) BeginGame();
                else if (key == GateKey.Arrow) MoveMenu(dx, dy);
                else return false;
                return true;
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
            _menu.Move(dx, dy);
            if (_menu.Volume.Se != se || _menu.Volume.Bgm != bgm) _sound.ApplyVolume();
            _sound.Play(_menu.Volume.Se != se ? SoundId.VolumeCheck : SoundId.MenuMove);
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

        /// <summary>待ち演出をすべて最後の状態にする。</summary>
        private void SkipEffects()
        {
            FlushSwitch();
            _timeline.Skip();
            foreach (var card in cards) card.Finish();
        }

        /// <summary>演出をすべて止める（R・Esc 用）。BGM は続ける。</summary>
        private void StopEffects()
        {
            _timeline.Clear();
            effects.StopAll();
            foreach (var card in cards) card.ResetMotion();
            _flight.StopAll();
            _celebration.StopAll();
            _overlay.StopAll();
            _resultView.Hide();
            _sound.StopEffects();
            _sound.Duck(false);
            _result = null;
            _resultDone = false;
            _lastStep = "";
        }

        private void StartGame()
        {
            StopEffects();
            var deck = _shuffler.Next(_menu.Spec);
            if (_logic == null)
            {
                _logic = new MemoryLogic(deck, _menu.PlayerCount, _menu.Spec);
                LayOutBoard();
            }
            else _logic.Restart(deck);
            _cpu.Reset();
            _wasVisible = new bool[_logic.Spec.CardCount];
            _animateFlip = new bool[_logic.Spec.CardCount];
            _cpuTimer = 0f;
            _snapPanels = true;
            _dealtCount = 0;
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
            }
            else if (phaseBefore == GamePhase.PickSecond && _logic.Phase != GamePhase.PickSecond)
            {
                foreach (int i in FaceUpCards()) cards[i].Wiggle();
                _sound.Play(SoundId.Miss);
            }

            if (_logic.IsVersus && !IsOver && _logic.CurrentPlayer != player)
            {
                _bannerPlayer = _logic.CurrentPlayer;
                _timeline.Append(new TimelineStep("Banner", BannerSeconds));
            }
            if (!wasOver && IsOver) BeginResult();
        }

        private void BeginResult()
        {
            _result = _logic.IsVersus
                ? ResultScript.Versus(Players().Select(p => _logic.RankOf(p)).ToArray(), Players().Select(p => _menu.IsCpu(p)).ToArray())
                : ResultScript.Solo(_logic.Phase == GamePhase.Cleared, _logic.Matched, _logic.Spec.PairCount, _logic.Misses, _logic.Spec.MissLimit, _logic.Score);
            _resultDone = false;
            _revealSounded = 0;
            _timeline.Append(Enumerable.Range(0, _result.Count).Select(_ => new TimelineStep("Reveal", ResultView.RevealSeconds)).ToArray());
            _sound.Duck(true);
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
            string bannerLabel = _logic == null ? "" : NameOf(_bannerPlayer) + " のターン";
            _overlay.Banner(_timeline.ProgressOf("Banner"), step == "Banner", bannerLabel, PlayerColors[_bannerPlayer]);

            if (_logic == null) return;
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
            menuPanel.SetActive(inMenu);
            tableObjects.SetActive(!inMenu);
            if (inMenu)
            {
                menuText.text = DescribeMenu();
                resultPanel.SetActive(false);
                foreach (var panel in statPanels) panel.gameObject.SetActive(false);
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
            statPanels[0].Show("PAIRS", $"{_logic.Matched} / {_logic.Spec.PairCount}", "", SoloColor, false);
            statPanels[1].Show("MISS", $"{_logic.Misses} / {_logic.Spec.MissLimit}", "", SoloColor, false);
            statPanels[2].ShowNumber("SCORE", _logic.Score, "", SoloColor, false);
            statPanels[3].Show("COMBO", _logic.Combo.ToString(), "", SoloColor, false);
        }

        private IEnumerable<int> Players() => Enumerable.Range(0, _logic.PlayerCount);

        private string NameOf(int player) => (_menu.IsCpu(player) ? "CPU" : "P") + (player + 1);

        private string OwnerLabel(int index) => _logic.IsVersus && _logic.OwnerAt(index) >= 0 ? NameOf(_logic.OwnerAt(index)) : "";

        private Color OwnerColor(int index) => _logic.OwnerAt(index) < 0 ? Color.white : PlayerColors[_logic.OwnerAt(index)];

        private string DescribeMenu()
        {
            string Mark(bool on) => on ? "> " : "   ";
            string Row(GameMode mode, string label) => Mark(_menu.Row == Core.MenuRow.Mode && _menu.Mode == mode) + label;
            string Bar(int level) => "< " + new string('■', level) + new string('□', VolumeSettings.Max - level) + " >";
            string option = _menu.Mode == GameMode.Solo
                ? $"< {_menu.DifficultyName}  {_menu.Spec.CardCount} CARDS >"
                : $"< {_menu.PlayerCount} PLAYERS >  TRUMP {_menu.Spec.CardCount} CARDS";
            return $"{Row(GameMode.Solo, "SOLO")}\n{Row(GameMode.VsCpu, "VS CPU")}\n{Row(GameMode.VsHuman, "VS PLAYERS")}\n\n{option}\n\n"
                 + $"{Mark(_menu.Row == Core.MenuRow.Bgm)}BGM  {Bar(_menu.Volume.Bgm)}\n{Mark(_menu.Row == Core.MenuRow.Se)}SE    {Bar(_menu.Volume.Se)}";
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
