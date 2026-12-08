# Tasks: 神経衰弱 バージョンアップ（モード追加と記録・進行要素）

**Input**: `specs/003-memory-match-upgrade/` の spec.md, plan.md, research.md, data-model.md, contracts/game-interface.md, contracts/save-format.md, quickstart.md

**Tests**: 必須（plan.md の Constitution Check「テストファースト」）。Core の新しい振る舞いは、テストを書いて **Red を確認してから** 実装する。単体テストの番号は 002（UT-17〜24）の続き（UT-25〜）とする

## Format: `[ID] [P?] [Story] Description`

- **[P]**: 別ファイルで、未完了のタスクに依存しないため並行できる
- **[Story]**: US1（タイムアタック）/ US2（制限時間）/ US3（エンドレス）/ US4（ランキング）/ US5（実績）/ US6（解放）

## Path Conventions

- Core: `Assets/MemoryMatch/Scripts/Core/`（Unity 参照なし。asmdef `MemoryMatch.Core` は noEngineReferences）
- Unity 層: `Assets/MemoryMatch/Scripts/Unity/`
- テスト: `Assets/MemoryMatch/Tests/EditMode/`（asmdef `MemoryMatch.Tests.EditMode`）
- シーン: `Assets/MemoryMatch/Scenes/MemoryMatch.unity`
- 検証スクリプト: `specs/001-memory-match/tools/`（共通）、`specs/003-memory-match-upgrade/tools/`（新規）
- 検証の証跡: `specs/003-memory-match-upgrade/evidence/`、結果: `specs/003-memory-match-upgrade/verification.md`

## 対応表

| FR | 受け入れ | 単体テスト | Task |
|----|---------|-----------|------|
| FR-001 | B1, D1, L2 | UT-25 MenuUpgradeTests | T004, T009, T013 |
| FR-002, FR-003 | 001 の M1〜M6・A・D | 001・002 の UT、verify_*.ps1 | T005, T008, T012, T014, T016 |
| FR-004, FR-007 | A1〜A4 | UT-28 GameClockTests | T017〜T022 |
| FR-005, FR-008 | T1〜T5 | UT-27 RunSessionTests, UT-28 | T006, T010, T036〜T040 |
| FR-006, FR-008 | N1〜N4 | UT-27 | T006, T010, T054〜T056 |
| FR-009, FR-020 | R6, Edge Cases | UT-31 SaveCodecTests | T025, T029, T030, T035 |
| FR-010〜FR-013 | R1〜R5 | UT-29 RankingBookTests, UT-30 InitialsInputTests | T023〜T035 |
| FR-014, FR-015 | H1〜H3 | UT-32 AchievementsTests | T041〜T047 |
| FR-016〜FR-018 | L1〜L5 | UT-33 UnlocksTests, UT-25 | T048〜T053 |
| FR-019 | Edge Cases, SC-006 | UT-34 ProgressBookTests | T026, T031, T035 |
| FR-021 | 方針 | AI プレイ＋人間の確認 | T034, T061 |

---

## Phase 1: Setup

**Purpose**: 作業前の状態を確かめ、001・002 の回帰の基準を取る

- [X] T001 unity-cli の接続確認（Unity の版 6000.6.4f1、`Assets/MemoryMatch/Scenes/MemoryMatch.unity` が開いている、コンパイルエラーなし）。ブランチが `20261208-memory-match-upgrade` であることを確かめる
- [ ] T002 変更前の基準として、001・002 の EditMode テストを全件実行し、`specs/001-memory-match/tools/verify_*.ps1` と `specs/002-memory-match-effects/tools/verify_presentation.ps1` を順に実行する。件数と OK/NG を `specs/003-memory-match-upgrade/verification.md` の「変更前の基準」に記録する（NG があれば作業を止めて報告する） （一部: 001 の4本のみ。人間の指示で打ち切り。verification.md）
- [X] T003 `specs/003-memory-match-upgrade/tools/` と `specs/003-memory-match-upgrade/evidence/` を作る

---

## Phase 2: Foundational（すべての Story の前提）

**Purpose**: メニューの新しい並び、モードの規則、盤面を続ける仕組み（RunSession）、MemoryLogic の3つの追加、検証用の設定を入れる。ここまででクラシック・対戦は 001・002 と同じに遊べ、新モードはクラシックと同じ動き（時計・続行なし）で始まる

**⚠️ CRITICAL**: このフェーズが終わるまで US1〜US6 に着手しない

- [X] T004 [P] UT-25 を書く: `Assets/MemoryMatch/Tests/EditMode/MenuUpgradeTests.cs`。上下は [Solo, TimeAttack, TimeLimit, Endless, VsCpu, VsHuman, Ranking, Achievements, CardBack, Table, Bgm, Se] を端で止まって動く／1人用4モードの左右は難易度（Endless では変化なし、`Spec` は使わない）／対戦の左右は人数2〜4／Ranking・Achievements・CardBack・Table・Bgm・Se 行では `Mode` が VsHuman のまま。**001 の MenuTests と 002 の MenuRowTests は、旧番号を新しい行に読み替える必要が出たら、その理由を verification.md に書いてから最小限だけ直す**。**Red を確認**
- [X] T005 [P] UT-26 を書く: `Assets/MemoryMatch/Tests/EditMode/CarryTests.cs`。`new MemoryLogic(deck, 1, spec, missLimit: 0)` はミスが何回でも GameOver にならない／`missLimit: 3` は3回目で GameOver／`missLimit` 省略は Spec の値（001 と同じ）／`Carry(500, 4)` の後の成立で +500（min(5,5)×100）、`Combo`=5／`TimeUp()` で Phase=GameOver、表の2枚は Up のまま、終了後の `TimeUp()` は何もしない。**Red を確認**
- [X] T006 [P] UT-27 を書く（盤面の続け方の部分）: `Assets/MemoryMatch/Tests/EditMode/RunSessionTests.cs`。data-model.md の ModeRules 表どおり、Solo/TimeAttack は1盤面のクリアで `IsOver`／TimeLimit はクリアで `Continues`・`Stage`+1・同じ Spec／Endless は `NextSpec()` が Stage 1→Easy, 2→Normal, 3以上→Hard、`MissLimitForBoard()` が `MissesLeft`、`OnBoardCleared` で `MissesLeft = min(10, 残り+3)`／`TotalPairs` `TotalMisses` `MaxCombo` の積算／ミス0でクリアした盤面で `HadPerfectBoard`=true。**Red を確認**
- [X] T007 [P] `Assets/MemoryMatch/Scripts/Core/ModeRules.cs` を作る: 定数 `TimeAttackPenalty = 5`, `TimeLimitStart = 60`, `TimeLimitBonus = 3`, `EndlessMisses = 10`, `EndlessRecover = 3`、`PausedSteps = { "Fade", "Deal", "Ready", "StageClear" }`、モードごとの時計の種類・盤面クリア時の続行・競う値の向き（data-model.md の表）
- [X] T008 [P] `Assets/MemoryMatch/Scripts/Core/MemoryLogic.cs` に `int? missLimit = null`（null は Spec.MissLimit、0 は上限なし）、公開 `MissLimit`、`Carry(int score, int combo)`、`TimeUp()` を加え UT-26 を Green にする。001・002 のテストが全件通ることも確認する
- [X] T009 `Assets/MemoryMatch/Scripts/Core/MenuState.cs` の `GameMode` に TimeAttack・TimeLimit・Endless（Solo の次、VsCpu の前）、`MenuRow` に Ranking・Achievements・CardBack・Table（Mode の次、Bgm の前）を加え UT-25 を Green にする（鍵はまだ付けない）
- [X] T010 `Assets/MemoryMatch/Scripts/Core/RunSession.cs` を実装し UT-27 を Green にする
- [X] T011 [P] `Assets/MemoryMatch/Scripts/Core/PlayResult.cs` を作る（Mode, Difficulty, PlayerCount, Category, Score, Tenths, Misses, TotalPairs, Stage, MaxCombo, HadPerfectBoard, Cleared, HumanRanks, IsCpu[], Scores[]）。`RunSession` と MemoryLogic から作る `PlayResult.From(...)` を加える
- [X] T012 `Assets/MemoryMatch/Scripts/Unity/MemoryGame.cs` に RunSession を組み込む: 開始時に Session を作り、`NextSpec()` と `MissLimitForBoard()` で MemoryLogic を作る／盤面が Cleared で `Continues` なら `StageClear`（0.8秒）→`Deal`→`Ready` を積み、中間で新しい MemoryLogic に `Carry` する（枚数が変われば `LayOutBoard`）／`IsOver` のときだけ `BeginResult`。R は同じモード・難易度で新しい Session。CLI 用に `Stage` `MissesLeft` `TotalPairs`（contracts/game-interface.md）
- [X] T013 `MemoryGame.cs` のメニュー表示（`DescribeMenu`）を新しい行に合わせる（CLASSIC / TIME ATTACK / TIME LIMIT / ENDLESS / VS CPU / VS PLAYERS / RANKING / ACHIEVEMENTS / CARD BACK / TABLE / BGM / SE）。`FitMenu` の枠と文字の大きさを、12行が重ならず収まるよう調整する。Ranking・Achievements での Space はこの時点では何もしない
- [X] T014 `MemoryGame.cs` に検証用のシリアライズ値 `saveFileName`（既定 `memorymatch_progress.txt`）と `unlockAll`（既定 false）を加える（contracts/game-interface.md）。`specs/001-memory-match/tools/lib2.ps1` の `Menu($mode, $opt)` を旧番号（0=SOLO, 1=VS CPU, 2=VS PLAYERS）→新しい行（0, 4, 5）に読み替える。`specs/001-memory-match/tools/mm.ps1` に `UseVerifySave`（保存先を `verify_progress.txt`、`unlockAll`=true、古いファイルを削除。シーンは保存しない）を加え、既存の verify スクリプトの開始前に呼ぶ
- [X] T015 [P] 1人用のリザルト（`Assets/MemoryMatch/Scripts/Core/ResultScript.cs`）に、時間・ステージ・合計ペアの行を足せるオーバーロードを加える（既存の `Solo(...)` の結果は変えない。002 の UT-20 が通ること）
- [ ] T016 回帰: 001・002 の EditMode テストと verify_*.ps1 を全件実行し、T002 と比べて NG が増えていないことを verification.md に記録する （一部: EditMode 全件と 001 の verify_*.ps1 全件。002 は未完了）

**Checkpoint**: クラシック・対戦は従来どおり。新モードを選ぶとクラシックと同じ盤面で始まる

---

## Phase 3: User Story 1 - タイムアタックで速さを競う (Priority: P1) 🎯 MVP

**Goal**: 全ペアまでのタイム（ミス1回 +5秒）を 0.1 秒単位で表示し、リザルトに出す

**Independent Test**: 各難易度で開始し、ミスを混ぜて全ペアをそろえ、表示タイムが実時間＋ミス×5秒と 0.1 秒以内で一致することを確かめる（quickstart.md Q4）

### Tests for User Story 1

- [X] T017 [P] [US1] UT-28 を書く: `Assets/MemoryMatch/Tests/EditMode/GameClockTests.cs`。Elapsed: `Running`=false の間は進まない／`Advance(1.25)` で `Tenths`=12（切り捨て）／`AddPenalty()` で +50／Remaining: 60 から減る、0 未満にならない、`IsTimeUp`／`AddBonus()` で +30（上限なし）。**Red を確認**

### Implementation for User Story 1

- [X] T018 [US1] `Assets/MemoryMatch/Scripts/Core/GameClock.cs` を実装し UT-28 を Green にする（research R4: 表示・記録は floor(値×10) の整数）
- [X] T019 [US1] `MemoryGame.cs` に GameClock を組み込む: TimeAttack で作成、毎フレーム「Timeline の手順が `ModeRules.PausedSteps` でなく、終了していない」ときだけ `Running`。ミスで `AddPenalty()`。最後の成立で止める。CLI 用に `Clock` `ClockRunning`
- [X] T020 [P] [US1] 新規 `Assets/MemoryMatch/Scripts/Unity/HudClock.cs`: 画面上部（得点枠と重ならない位置）に時間を 0.1 秒単位で表示し、加算・回復の量（「+5.0」「+3.0」）を横に約0.8秒出す。002 の控えめな演出の強さに合わせる
- [X] T021 [US1] タイムアタックのリザルトに「TIME（ペナルティ込み）」「MISS」「SCORE」を出す（T015 のオーバーロードを使う）。ミス上限の表示は「MISS n」にする（上限なし）
- [X] T022 [US1] AI プレイで US1 を実証する（quickstart.md Q4）: `specs/003-memory-match-upgrade/tools/verify_timeattack.ps1` を作り、`unlockAll`=true で EASY を固定シードでミス2回を混ぜてクリアし、GO からの実時間と `Clock` の差、ペナルティ、`Phase`=Cleared を確かめる。途中とリザルトを撮影して `evidence/A1_timeattack.png` `A3_result.png` に保存し、verification.md に記録 （verify_upgrade.ps1 に統合して実施）

**Checkpoint**: タイムアタックが単独で遊べる（記録はまだ残らない）

---

## Phase 4: User Story 4 - ランキングに名前を残す (Priority: P1)

**Goal**: 16区分の上位10件をイニシャル付きで保存し、ランキング画面で見られる。再起動後も残る

**Independent Test**: 各区分で上位に入る記録を出してイニシャルを入れ、Play を止めて再開してもランキング画面に残っていることを確かめる（quickstart.md Q2・Q3・Q7・Q8・Q9・Q11・Q12）

### Tests for User Story 4

- [X] T023 [P] [US4] UT-29 を書く: `Assets/MemoryMatch/Tests/EditMode/RankingBookTests.cs`。`RecordCategory` が16区分（Solo/TimeAttack/TimeLimit ×EASY/NORMAL/HARD、Endless、VsCpu/VsHuman ×2/3/4）を持ち、TimeAttack だけ `LowerIsBetter`／`Insert` は高い（短い）順に並べ、同値は既存の後ろ／11件目以降は捨て、入らなければ 0 を返す／10件埋まった状態で10位と同値は `Qualifies`=false／`Best` は空なら null／`IsNewRecord` は1位より厳密に良いか、記録なし。**Red を確認**
- [X] T024 [P] [US4] UT-30 を書く: `Assets/MemoryMatch/Tests/EditMode/InitialsInputTests.cs`。初期値は渡したイニシャル、空なら `AAA`／←→ で位置0〜2（端で止まる）／↑ で次の文字、Z の次は A、↓ で前、A の前は Z／`Text` は3文字の A〜Z。**Red を確認**
- [X] T025 [P] [US4] UT-31 を書く: `Assets/MemoryMatch/Tests/EditMode/SaveCodecTests.cs`。contracts/save-format.md どおり、ProgressBook を書いて読み戻すと全区分の順位・イニシャル・値・ステージ・日付、実績と達成日、見た目、最後のイニシャルが一致する／1行目が `MMPROGRESS\t1` でない、知らない先頭、項目数の違い、数値でない値、知らない区分・実績 Id、A〜Z 3文字でないイニシャル、順位の重複・11以上 → いずれも「不正」として空の本を返す／空文字・null も空の本。**Red を確認**
- [X] T026 [P] [US4] UT-34 を書く（記録の部分）: `Assets/MemoryMatch/Tests/EditMode/ProgressBookTests.cs`。`Candidates(PlayResult)` が、1人用は本人、対CPU は人間（P1）、対人は1位の全員（同率なら番号順）で、上位10件に入る人だけを返す／`Register` が順位を返し `LastInitials` を更新する。**Red を確認**

### Implementation for User Story 4

- [X] T027 [P] [US4] `Assets/MemoryMatch/Scripts/Core/RecordCategory.cs` と `Assets/MemoryMatch/Scripts/Core/RankingBook.cs`（RecordEntry: Initials「A〜Z 3文字」, Value, Stage「エンドレス以外 0」, Date「yyyy-MM-dd」）を実装し UT-29 を Green にする
- [X] T028 [P] [US4] `Assets/MemoryMatch/Scripts/Core/InitialsInput.cs` を実装し UT-30 を Green にする
- [X] T029 [US4] `Assets/MemoryMatch/Scripts/Core/ProgressBook.cs`（Rankings, Achieved, CardBack, Table, LastInitials。この時点では実績・見た目は保持のみ）と `Assets/MemoryMatch/Scripts/Core/SaveCodec.cs` を実装し UT-31・UT-34（記録の部分）を Green にする。`Cosmetics.cs`（CardBack: Red/Blue/Gold/Black、TableColor: Green/Red/Blue/Purple）もここで作る
- [X] T030 [US4] 新規 `Assets/MemoryMatch/Scripts/Unity/RecordStore.cs`: `Application.persistentDataPath/<saveFileName>` を UTF-8 で読み書き。書くときは `.tmp` に書いてから置き換える。読めない・不正なら `.bad` に改名して空の本を返す。書き込み失敗はコンソールに1行出してゲームを続ける。CLI 用に `SaveFile`
- [X] T031 [US4] 新規 `Assets/MemoryMatch/Scripts/Unity/RecordScreens.cs` のイニシャル入力: リザルトの上に3文字と選択中の位置、対象のプレイヤー名（`InitialsFor`）を出す。`MemoryGame.cs` はリザルト発表の終了後に `Candidates` を求め、1人ずつ `Screen`=`Initials` にして矢印・Space を渡し、確定で `Register` → 保存。入力中の R・Esc は今の文字で確定してから従う。R・Esc で中断したゲームでは何もしない（FR-019）。CLI 用に `Screen` `Initials` `InitialsFor`
- [X] T032 [US4] `MemoryGame.cs` と `HudClock.cs`: ゲーム中に現在の区分の `BEST` を画面上部に出し、終了時に1位を上回れば「NEW RECORD!」をリザルトに出す。CLI 用に `Best` `NewRecord`
- [X] T033 [US4] `RecordScreens.cs` のランキング画面: メニューの RANKING で Space → 暗転 → 区分名、1〜10位の順位・イニシャル・値（タイムは `28.7`、エンドレスは `STAGE n` も）・日付。空き順位は「---」。←→ で16区分を巡回、Esc で暗転してメニューへ。CLI 用に `RankingCategory` `RankingLines`
- [X] T034 [US4] SoundId に `Typing`（イニシャルの文字変更）を加え（`Assets/MemoryMatch/Scripts/Core/Synth.cs`、002 の UT-21 の全種類の検査に含まれること）、入力・確定・ランキング画面の移動で鳴らす
- [ ] T035 [US4] AI プレイで US4 を実証する（quickstart.md Q2・Q3・Q7・Q8・Q9・Q11・Q12）: `specs/003-memory-match-upgrade/tools/verify_ranking.ps1` を作り、`UseVerifySave` のうえで、クラシック EASY のクリア→イニシャル入力→Play 停止・再開→ランキング画面で一致／対CPU 2人の人間スコアが `VsCpu-2` に入る／10件埋めて10位と同値で入らない／途中の R・Esc で保存ファイルが変わらない／保存ファイルを壊して起動しても遊べ `.bad` が残る／任意の3文字が30キー以内。イニシャル入力とランキング画面を撮影して `evidence/R3_initials.png` `R4_ranking.png`、verification.md に記録 （verify_upgrade.ps1 に統合。10件埋め・途中の R・30キーは未実施）

**Checkpoint**: MVP（タイムアタック＋ランキング）が完成

---

## Phase 5: User Story 2 - 制限時間で数を競う (Priority: P2)

**Goal**: 60秒で始まり成立で+3秒、盤面をそろえると配り直し、0秒で終了する

**Independent Test**: quickstart.md Q5

- [X] T036 [P] [US2] UT-28 に追記: Remaining で `Running`=false（配り直し中）の間は減らない。**Red を確認**（GameClock が既に満たすなら Green のまま理由を verification.md に書く）
- [X] T037 [US2] `MemoryGame.cs`: TimeLimit で GameClock(Remaining, 60) を作り、成立で `AddBonus()`、`IsTimeUp` になったフレームで `logic.TimeUp()` → リザルト。ミスの2枚が表のままでも即座に終了する
- [X] T038 [US2] 盤面の配り直しで Timeline の `StageClear`→`Deal`→`Ready` の間は時計を止め（T019 の仕組み）、コンボを引き継ぐ。CPU 用の処理は通らないこと（1人用）
- [X] T039 [US2] 制限時間のリザルト: 見出し「TIME UP」、「PAIRS（全盤面の合計）」「SCORE」。記録は `TimeLimit-<難易度>` のスコア
- [X] T040 [US2] AI プレイで US2 を実証する（quickstart.md Q5）: `specs/003-memory-match-upgrade/tools/verify_timelimit.ps1` を作り、成立ごとの +3.0、配り直し中の `ClockRunning`=false と `Stage`=2、残り0での `Phase`=GameOver と TIME UP、残り時間 = 60＋成立数×3−経過（0.1 秒以内, SC-003）を確かめる。配り直しの画面を撮影して `evidence/T3_redeal.png`、verification.md に記録 （verify_upgrade.ps1 に統合して実施）

---

## Phase 6: User Story 5 - 実績を集める (Priority: P2)

**Goal**: H01〜H12 を判定し、初回だけ通知し、一覧で見られる

**Independent Test**: 条件を1つずつ満たして通知と一覧を確かめる（quickstart.md Q2・Q7）

- [X] T041 [P] [US5] UT-32 を書く: `Assets/MemoryMatch/Tests/EditMode/AchievementsTests.cs`。spec.md の H 表どおり、各実績の条件を満たす PlayResult で true、境界の1つ手前で false（H07: Tenths 300 は true・301 は false、H08: 15ペアは true・14は false、H09: Stage 5 は true・4 は false、H11: 4人で単独1位は true・同率1位は false、H05/H06: MaxCombo 5/10）。H04 は 1人用で `HadPerfectBoard` のときだけ／対戦の最大コンボは人間プレイヤーの値。**Red を確認**
- [X] T042 [P] [US5] UT-34 に追記: `Commit(result, date)` は新しく達成した実績だけを返し、達成日は最初の日のまま（H3）／`Register` の初回で H12 を返す。**Red を確認**
- [X] T043 [US5] `Assets/MemoryMatch/Scripts/Core/Achievements.cs`（Id, Name, Condition, Rewards, Test）を実装し UT-32 を Green にする
- [X] T044 [US5] `ProgressBook.Commit` と H12 の判定を実装し UT-34 を Green にする
- [X] T045 [US5] 新規 `Assets/MemoryMatch/Scripts/Unity/Toast.cs`: 画面上部に「実績解除: <名前>」を順に出す（1件約1.6秒、待ち演出にしない、R・Esc で消える）。SoundId `Unlock` を加えて鳴らす。`MemoryGame.cs` はイニシャル入力の後（なければリザルトの後）に `Commit` → Toast → 保存。CLI 用に `ToastLog` `Achieved`
- [X] T046 [US5] `RecordScreens.cs` の実績一覧: メニューの ACHIEVEMENTS で開き、12件の名前・条件・達成日。未達成は暗く、条件は見える。↑↓ でスクロール（収まるなら不要）、Esc でメニューへ
- [ ] T047 [US5] AI プレイで US5 を実証する（quickstart.md Q2・Q7）: `specs/003-memory-match-upgrade/tools/verify_achievements.ps1` を作り、H01・H12（クラシック EASY クリア＋登録）、H04（ノーミス）、H10（対CPU 1位まで固定シードを試す）を達成し、`ToastLog` と `Achieved`、同じ条件の2回目で通知が出ないことを確かめる。通知と一覧を撮影して `evidence/H1_toast.png` `H2_list.png`、verification.md に記録 （verify_upgrade.ps1 で H01・H05・H12 を確認。H04・H10 は未実施）

---

## Phase 7: User Story 6 - 解放して選べるものが増える (Priority: P2)

**Goal**: 未解放は鍵と条件を見せ、実績で解放する。カード裏とテーブル色を選べる

**Independent Test**: 記録なしで起動し、H01〜H09 を順に達成して解放を確かめる（quickstart.md Q1・Q10、SC-001）

- [X] T048 [P] [US6] UT-33 を書く: `Assets/MemoryMatch/Tests/EditMode/UnlocksTests.cs`。達成なしでは Easy・Solo・VsCpu・VsHuman・Red・Green だけ／H01→Normal・TimeAttack、H02→Hard・TimeLimit、H03→Endless、H04→Blue、H05→Table Red、H06→Gold、H07→Table Blue、H08→Purple、H09→Black／難易度の解放は1人用の全モード共通／`unlockAll` 相当の指定で全解放。**Red を確認**
- [X] T049 [P] [US6] UT-25 に追記: MenuState に解放状態を渡すと、未解放のモード・難易度で `IsLocked`=true と `LockReason`（例「クラシック NORMAL をクリアで解放」）／CardBack・Table 行の左右は解放済みの中だけを巡る（端で止まる）。UT-34 に追記: 未解放の見た目は選べず、保存データの未解放の LOOK は既定に戻る。**Red を確認**
- [X] T050 [US6] `Assets/MemoryMatch/Scripts/Core/Unlocks.cs` を実装し、`MenuState.cs` と `ProgressBook.cs` に鍵と見た目の選択を加えて UT-33・UT-25・UT-34 を Green にする
- [X] T051 [US6] `MemoryGame.cs`: メニューで未解放の行に鍵の印と条件を出し、Space では開始せず SoundId `Locked` を鳴らす（Synth に追加）。実績で解放したら Toast に「NEW: <解放したもの>」も積む。`unlockAll` が true なら全解放として扱い、保存には書かない。CLI 用に `MenuLocked` `Unlocked`
- [X] T052 [US6] `Assets/MemoryMatch/Scripts/Unity/CardView.cs` の裏と `Assets/MemoryMatch/Scripts/Unity/TableArt.cs` のフェルトの色を差し替え可能にし（research R11: 外部画像なし）、メニューに見本（裏1枚＋小さなフェルト）を出す。選択はすべての盤面に反映し、変更時に保存する。CLI 用に `CardBack` `TableColor`
- [ ] T053 [US6] AI プレイで US6 を実証する（quickstart.md Q1・Q10）: `specs/003-memory-match-upgrade/tools/verify_unlocks.ps1` を作り、`unlockAll`=false・記録なしで起動して鍵を確認（`MenuLocked`）、H01・H02 を達成して Normal・TimeAttack・Hard・TimeLimit が選べるようになること、H04 で青い裏を選び、再起動後も保たれることを確かめる。鍵の表示と色違いの盤面を撮影して `evidence/L2_locked.png` `L4_look.png`、verification.md に記録 （verify_upgrade.ps1 で鍵・解放・見た目を確認。再起動後の見た目は未実施）

---

## Phase 8: User Story 3 - エンドレスでどこまで進めるか挑む (Priority: P3)

**Goal**: ステージごとに枚数が増え、通算の残りミスで終わる

**Independent Test**: quickstart.md Q6

- [X] T054 [US3] `MemoryGame.cs`: Endless のステージの切り替えで「STAGE n」を画面上部に出し（`HudClock.cs`）、`StageClear` で「STAGE CLEAR」を出す。枚数が変わるときは `LayOutBoard` し直す。残りミスを `MISS LEFT n / 10` として得点枠に出す
- [X] T055 [US3] エンドレスのリザルト: 「GAME OVER」「STAGE n」「PAIRS（合計）」「SCORE」。記録は `Endless` のスコアと Stage
- [X] T056 [US3] AI プレイで US3 を実証する（quickstart.md Q6）: `specs/003-memory-match-upgrade/tools/verify_endless.ps1` を作り、ステージ1→3 で `Columns`×`Rows` が 4×3→4×4→6×4、`MissesLeft` がミスで1減りクリアで+3（上限10）、0 で終了し、ランキングの `Endless` にステージが残ることを確かめる。ステージ3の盤面を撮影して `evidence/N1_stage3.png`、verification.md に記録 （verify_upgrade.ps1 に統合して実施）

---

## Phase 9: Polish & Cross-Cutting Concerns

- [ ] T057 （一部: 001 は 71/71 OK、002 の verify_presentation は未完了）回帰: 001・002・003 の EditMode テストを全件実行し、`unlockAll`=true で 001・002 の verify スクリプトを全件実行する。T002 の基準と比べて NG が増えていないことを verification.md に記録（SC-005）
- [ ] T058 性能の計測（quickstart.md Q13）: エンドレス HARD 盤面でコンボ最大段階と通知が重なる場面で 60 fps を保つこと、保存1回が 10 ms 未満であることを計測して verification.md に記録
- [ ] T059 [P] SC-001 の通し確認: 記録なしから H01〜H09 を満たし、3モード・NORMAL・HARD・カード裏3種・テーブル3色がすべて選べることを `UseVerifySave` のうえで確かめる（AI プレイ、時間がかかる実績は固定シードを使う）。結果を verification.md に記録
- [X] T060 [P] プロジェクトに画像・音声ファイルが増えていないこと、`Packages/manifest.json` が変わっていないこと、`verify_progress.txt` が残っていないこと（検証後に削除）を確認する
- [ ] T061 人間の確認事項を verification.md にまとめる: 鍵の表示・ランキングと実績の画面の読みやすさ・色の組み合わせ。spec.md の Assumptions（ペナルティ5秒、エンドレスの残りミス10・回復3、実績 H01〜H12、対戦の記録の範囲、記録の消去なし）を再提示する
- [ ] T062 シーンを保存し、Play を止め、入力を残していないことを確認する。spec.md の Status を更新する

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: すぐに始められる
- **Foundational (Phase 2)**: Setup の後。すべての Story をブロックする
- **US1 (Phase 3)**: Foundational の後
- **US4 (Phase 4)**: Foundational の後。区分 `TimeAttack-*` の値は US1 の GameClock を使う（US1 の後が望ましい）
- **US2 (Phase 5)**: US1 の後（GameClock と HudClock を使う）
- **US5 (Phase 6)**: US4 の後（ProgressBook とイニシャル入力の後に通知する）
- **US6 (Phase 7)**: US5 の後（解放は実績から求める）
- **US3 (Phase 8)**: Foundational の後（RunSession は Phase 2 で完成）。記録は US4 の後
- **Polish (Phase 9)**: すべての Story の後

### Within Each User Story

- テストを書いて Red を確認 → Core を実装して Green → Unity 層に組み込む → AI プレイで実証
- `MemoryGame.cs` を変えるタスクは同じファイルのため並行しない

### Parallel Opportunities

- Phase 2: T004〜T008 と T011・T015 は別ファイルで並行できる
- Phase 4: T023〜T026（テスト）、T027・T028（実装）は並行できる
- US3（Phase 8）は Foundational の後、US1・US2 と並行して進められる（MemoryGame.cs の編集は順番に）

---

## Parallel Example: User Story 4

```text
# テストを同時に書く:
T023 RankingBookTests.cs
T024 InitialsInputTests.cs
T025 SaveCodecTests.cs
T026 ProgressBookTests.cs

# Red を確認した後、独立した Core を同時に実装:
T027 RecordCategory.cs / RankingBook.cs
T028 InitialsInput.cs
```

---

## Implementation Strategy

### MVP First（US1＋US4）

1. Phase 1・2 を終え、001・002 の回帰が通ることを確かめる
2. Phase 3（タイムアタック）→ Phase 4（ランキング）
3. **止めて確認**: タイムアタックとクラシックの記録が再起動後も残る

### Incremental Delivery

1. MVP → US2（制限時間）→ US5（実績）→ US6（解放）→ US3（エンドレス）
2. 各 Story の最後の AI プレイで証跡を残し、verification.md に追記する

---

## Notes

- 1回1Task。Task を終えるたびにチェックを付ける
- 001・002 のテストは原則として変えない。変える必要が出たら理由を verification.md に書く（T004）
- 検証は必ず `UseVerifySave` を呼んでから行い、プレイヤーの保存ファイルに触れない
- 状態を書き換えて動いたことにしない。検証は CLI の読み取りと実キー入力のみ
