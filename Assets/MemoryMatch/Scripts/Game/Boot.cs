using MemoryMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>シーンに置く唯一のコンポーネント。カメラ・Canvas・各画面をコードで組み立て、画面を切り替える。</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class Boot : MonoBehaviour
    {
        [Tooltip("配置を固定シードで再現する（001 FR-07）")]
        public bool useFixedSeed;
        public int fixedSeed = 1234;

        /// <summary>検証用: Probe に裏のカードの PairKey も出す。</summary>
        public static bool RevealPairs;

        enum Screen { Menu, Game, Ranking, Achievements }

        public SeedSource Rng { get; private set; }
        public RectTransform Felt { get; private set; }
        public Progress Progress { get; private set; }
        public AudioHub Audio { get; private set; }

        TableArt table;
        MenuScreen menu;
        GameScreen game;
        RankingScreen ranking;
        AchievementScreen achievements;
        Fader fader;
        Toasts toasts;
        Probe probe;
        Screen screen;

        void Awake() => Build();

        /// <summary>
        /// Play 中にスクリプトの再読み込みが起きると、保存されないフィールドが空になる。
        /// そのときは組み立て直してメニューから再開する（固まったままにしない）。
        /// </summary>
        void Rebuild()
        {
            Debug.LogWarning("[MemoryMatch] Play 中の再読み込みを検出したため、メニューから組み立て直します");
            foreach (Transform child in transform) Destroy(child.gameObject);
            foreach (var a in GetComponents<AudioHub>()) Destroy(a);
            foreach (var s in GetComponents<AudioSource>()) Destroy(s);
            Build();
        }

        void Build()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
#if UNITY_EDITOR
            // Game ビューにフォーカスがなくてもキー入力を受ける（unity-cli の仮想キーボードで操作するため）
            UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode =
                UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
#endif
            Rng = useFixedSeed ? new SeedSource(fixedSeed) : new SeedSource();
            Progress = Store.Load();
            Audio = gameObject.AddComponent<AudioHub>();
            probe = GetComponent<Probe>() ?? gameObject.AddComponent<Probe>();

            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            // 1920×1080 の配置が、どの縦横比でも画面に収まる（はみ出さず、余りは広がる）
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var t = canvasGo.transform;
            table = new TableArt(t);
            Felt = table.Felt;
            menu = new MenuScreen(this, t);
            game = new GameScreen(this, t);
            ranking = new RankingScreen(this, t);
            achievements = new AchievementScreen(this, t);
            toasts = new Toasts(t, Audio);
            fader = new Fader(t);
            ApplyAppearance();
            menu.Show();
            screen = Screen.Menu;
        }

        void Update()
        {
            if (fader == null)
            {
                Rebuild();
                return;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool input = !fader.Busy;
            fader.Tick(dt);
            switch (screen)
            {
                case Screen.Menu: menu.Tick(dt, input); break;
                case Screen.Game: game.Tick(dt, input); break;
                case Screen.Ranking: ranking.Tick(dt, input); break;
                case Screen.Achievements: achievements.Tick(dt, input); break;
            }
            toasts.Tick(dt);
            UpdateProbe();
        }

        // ---- 画面遷移（暗転→明転, 002 U1） ----

        public void StartGame(RunConfig config) => fader.Run(() =>
        {
            menu.Hide();
            game.Begin(config);
            screen = Screen.Game;
        });

        public void ToMenu() => fader.Run(() =>
        {
            game.Leave();
            menu.Show();
            screen = Screen.Menu;
        });

        public void OpenRanking() => fader.Run(() =>
        {
            menu.Hide();
            ranking.Show();
            screen = Screen.Ranking;
        });

        public void OpenAchievements() => fader.Run(() =>
        {
            menu.Hide();
            achievements.Show();
            screen = Screen.Achievements;
        });

        public void BackToMenu() => fader.Run(() =>
        {
            ranking.Hide();
            achievements.Hide();
            menu.Show();
            screen = Screen.Menu;
        });

        public void ApplyAppearance() => table.SetColor(Progress.Table);

        public void Toast(string message) => toasts.Show(message);

        // ---- 検証用（contracts/game-interface.md）。Editor のメニューから呼ぶ ----

        public void ReloadProgress()
        {
            Progress = Store.Load();
            ApplyAppearance();
            menu.Rebind();
        }

        public void SetSeed(int seed) => Rng = new SeedSource(seed);

        void UpdateProbe()
        {
            probe.screen = screen.ToString();
            probe.menu = screen == Screen.Menu && menu.Model != null ? menu.Describe() : "";
            probe.game = screen == Screen.Game ? game.Describe(RevealPairs) : "";
            probe.fx = (screen == Screen.Game ? game.DescribeFx() : "") + $" fade={fader.Busy} toast={toasts.Current} toastsPending={toasts.Pending}" +
                       $" sfx={Audio.LastSfx} counts={Audio.Counts()} bgm={Audio.BgmStep} se={Audio.SeStep}";
            probe.result = screen == Screen.Game ? game.DescribeResult() : screen == Screen.Ranking ? ranking.Describe() : "";
            probe.progress = $"save={Store.Path} initials={Progress.LastInitials} achieved=[{achievements.Describe()}]" +
                             $" backs={string.Join("/", Unlocks.OpenBacks(Progress))} tables={string.Join("/", Unlocks.OpenTables(Progress))}";
            probe.history = Probe.History();
            probe.input = $"devices={Keys.Devices()} last={Keys.LastSource}";
            probe.layout = screen == Screen.Game ? game.AuditLayout() : "";
            probe.fps = 1f / Mathf.Max(1e-4f, Time.unscaledDeltaTime);
        }
    }
}
