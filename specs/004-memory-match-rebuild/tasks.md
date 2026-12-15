---
description: "Task list for 神経衰弱 作り直し"
---

# Tasks: 神経衰弱 作り直し（Memory Match Rebuild）

**Input**: `specs/004-memory-match-rebuild/`（plan.md, spec.md, research.md, data-model.md, contracts/）と `specs/inherited/`

**Tests**: TDD（001 interview の必須条件）。Rules 層は各タスクの前にテストを書き、unity-cli（`tools/run_tests.sh`）で失敗を確かめてから実装する。画面・音は unity-cli の実機操作で確かめる。

**Paths**: R = `Assets/MemoryMatch/Scripts/Rules/`、G = `Assets/MemoryMatch/Scripts/Game/`、E = `Assets/MemoryMatch/Scripts/Editor/`、T = `Assets/MemoryMatch/Tests/EditMode/`

## Phase 1: Setup

- [x] T001 Spec Kit・unity-cli・テストフレームワークの導入を確認し、`Packages/manifest.json` に com.unity.test-framework / com.unity.inputsystem / com.unity.ugui を明示する
- [x] T002 asmdef を作る: R/MemoryMatch.Rules.asmdef（noEngineReferences）、T/MemoryMatch.Tests.EditMode.asmdef
- [x] T003 テスト実行スクリプト `specs/004-memory-match-rebuild/tools/run_tests.sh` を作り、赤→緑を1回確かめる（T/LayoutTests.cs, R/Cards/Layout.cs）
- [x] T004 [P] G/MemoryMatch.Game.asmdef（Rules, Unity.InputSystem, UnityEngine.UI）と E/MemoryMatch.Editor.asmdef を作る

## Phase 2: Foundational（全ストーリーの前提）

- [x] T005 [P] テスト T/DealTests.cs → R/Cards/Face.cs, Card.cs, Dealer.cs, SeedSource.cs（絵柄 n ペア・トランプ 52 枚、Fisher–Yates、同じシードで開始と R 後の配置の順が再現: 001 FR-07）
- [x] T006 テスト T/MatchGameTests.cs（001-M1〜M6, A1〜A4, D2 を状態で確かめる）→ R/Play/MatchGame.cs, GameEvent.cs, Seat.cs（data-model の状態遷移どおり。カーソルは端で停止、ミスの 2 枚は次の Space で戻すだけ、ミス上限で表のまま終了）
- [x] T007 [P] テスト T/ComboTierTests.cs → R/Fx/ComboTier.cs, CountUp.cs, Timings.cs（段階 min(n,5)、すべての量が段階で厳密に増える）
- [x] T008 G/Boot.cs, Keys.cs, Ui.cs（Canvas・OS フォント・角丸テクスチャ）, Probe.cs と E/SceneBuilder.cs（`MemoryMatch/Build Scene` で Assets/MemoryMatch/Scenes/MemoryMatch.unity を作り Build Settings に登録）

**Checkpoint**: Rules の土台が緑。空のシーンが Play できる

## Phase 3: User Story 1 - 1人で遊べる（P1）🎯 MVP

**Goal**: クラシック EASY/NORMAL/HARD が遊べる（001-M1〜M6, A1〜A4, D1〜D3）

**Independent Test**: unity-cli で開始し、キー入力だけで M1〜M6 を再現し撮影する

- [x] T009 [US1] テスト T/RunSessionClassicTests.cs → R/Modes/RunMode.cs, RunConfig.cs, RunSession.cs, PlayResult.cs（クラシック: 難易度の Layout・ミス上限 5/10/20、R で同じ設定の初期状態）
- [x] T010 [P] [US1] G/TableArt.cs（縁のある緑のテーブル）, G/CardArt.cs（絵柄カード: 12 種を色と記号で区別、トランプ風の面と模様の背）
- [x] T011 [US1] G/CardView.cs（表裏・カーソル枠・成立の表示）, G/Hud.cs（1 人用の枠: 成立・ミス・スコア・コンボ: 001-V2）
- [x] T012 [US1] G/GameScreen.cs（入力→RunSession→表示、R で再開、終了表示、以後 R 以外を受け付けない）
- [x] T013 [US1] 仮のメニュー（クラシックと難易度の選択）を G/MenuScreen.cs に置き、unity-cli で M1〜M6・D1〜D3 を撮影（tools/verify_classic.sh）

## Phase 4: User Story 2 - 対戦できる（P1）

**Goal**: 対CPU・対人 2〜4 人、トランプ 52 枚（001-B1〜B8）

**Independent Test**: 対CPU 4 人を最後まで遊び、順位を確認する

- [x] T014 [P] [US2] テスト T/StandingsTests.cs → R/Play/Standings.cs（高い順、同点は同順位 1,1,3）
- [x] T015 [P] [US2] テスト T/CpuPlayerTests.cs → R/Play/CpuPlayer.cs（直近 4 枚のみ、成立で忘れる、覗かない: research R4）
- [x] T016 [US2] テスト T/VersusTests.cs（B2 取得と続行、B3 ミスで戻して交代、B6 全員に順番、B4 終了と順位、ミス上限なし、B7 R で 1 人目から）→ R/Modes/RunSession.cs に対戦を追加
- [x] T017 [US2] G/CardArt.cs にトランプの面（角の数字とスート、A〜10 は数字と同じ個数のマーク、J/Q/K の絵札）を追加
- [x] T018 [US2] G/Hud.cs に席ごとの得点枠（名前・点数（最大）・ペア・コンボ、手番の枠を強調、席の色 青・赤・橙・紫）と取ったカードの持ち主印（001-V1, V4）
- [x] T019 [US2] G/GameScreen.cs に CPU の自動手番（人間の入力を止める、間合い research R4）と順位表示
- [x] T020 [US2] unity-cli で B1〜B8 を確かめ撮影（tools/verify_versus.sh）

## Phase 5: User Story 3 - 見た目と演出（P2）

**Goal**: 001-E1〜E5, V1〜V4、002-F1〜F6, U1〜U9

**Independent Test**: 各演出の発生と Space による飛ばしを Probe と撮影で確かめる

- [x] T021 [P] [US3] テスト T/BlockingFxTests.cs → R/Fx/FxQueue.cs（待ち演出の順番、Space で現在の演出を最後まで飛ばし、その Space は他に使わない、R/Esc ですべて止める）
- [x] T022 [P] [US3] テスト T/ResultScriptTests.cs → R/Fx/ResultScript.cs（ソロ: 見出し→ペア→ミス→スコア。対戦: 下位から、同順位は同時、最後に 1 位。祭り演出の条件 U7/U8）
- [x] T023 [US3] G/FxLayer.cs（粒・加点表示・「n COMBO!」・揺れ・閃光 1 回・紙吹雪・カードが順に光る・盤面を暗く）
- [x] T024 [US3] G/CardView.cs にめくり／戻しの横回転、弾み、ミスの揺れ、配る飛行、取る写しの飛行と枠の弾み
- [x] T025 [US3] G/Fader.cs（暗転→明転）、READY/GO、手番の帯、G/Hud.cs のカウントアップ
- [x] T026 [US3] G/ResultPanel.cs（ソロ・対戦のリザルトを 1 行ずつ、Space で全部出す）
- [x] T027 [US3] unity-cli で E1〜E5, F1〜F6, U1〜U9 を確かめ撮影（tools/verify_effects.sh）

## Phase 6: User Story 5 - 新しいモード（P2）

**Goal**: 003-A1〜A4, T1〜T5, N1〜N4

**Independent Test**: 全解放でタイムアタック・制限時間・エンドレスを開始し、時間と盤面の進み方を確かめる

- [x] T028 [US5] テスト T/TimedModesTests.cs（GO から計測、ミス +5 秒、最後の成立で停止、残り 60 秒、成立 +3 秒、配り直しで停止、0 秒で即終了しめくり途中は数えない、ミスの 2 枚が表でも終了）→ R/Modes/RunSession.cs
- [x] T029 [US5] テスト T/EndlessTests.cs（ステージの枚数 12/16/24、残りミス 10、クリアで +3（上限 10）、0 でゲームオーバー、スコアとコンボを引き継ぐ）→ R/Modes/RunSession.cs
- [x] T030 [US5] G/Hud.cs に時間（0.1 秒単位）・「+5.0」「+3.0」・STAGE n・残りミス・BEST、G/GameScreen.cs に配り直しと STAGE CLEAR
- [x] T031 [US5] unity-cli で 003-A1〜A4, T1〜T5, N1〜N4 を確かめ撮影（tools/verify_upgrade.sh）

## Phase 7: User Story 6 - 記録・実績・解放（P2）

**Goal**: 003-R1〜R6, H1〜H3, L1〜L5

**Independent Test**: 一時の保存先で記録のない状態から始め、実績を順に達成して解放と再起動後の保持を確かめる

- [x] T032 [P] [US6] テスト T/RankingTableTests.cs → R/Records/Category.cs, RankingTable.cs（16 区分、上位 10 件、同値は先が上、タイムは短いほど上）
- [x] T033 [P] [US6] テスト T/AchievementsTests.cs → R/Records/Achievements.cs（H01〜H12、一度きり、達成日）
- [x] T034 [P] [US6] テスト T/UnlocksTests.cs → R/Records/Unlocks.cs（初期状態 L1、H 表の解放、条件の文言）
- [x] T035 [P] [US6] テスト T/ProgressCodecTests.cs → R/Records/Progress.cs, ProgressCodec.cs（contracts/save-format.md、壊れたら空）
- [x] T036 [P] [US6] テスト T/InitialsEntryTests.cs → R/Menu/InitialsEntry.cs, KeyRepeat.cs（循環、押し続け、初期値は前回）
- [x] T037 [US6] テスト T/RecordFlowTests.cs → R/Records/RecordBook.cs（PlayResult から記録対象: 対CPU は人間、対人は 1 位全員。NEW RECORD、BEST、途中でやめたゲームは何もしない）
- [x] T038 [US6] テスト T/MenuModelTests.cs → R/Menu/MenuModel.cs（12 行、鍵、決定できない、見た目は解放済みだけ、音量 0〜10）
- [x] T039 [US6] G/Store.cs（保存・読み込み・差し替え）、G/InitialsPanel.cs、G/Toasts.cs（実績解除と NEW: の通知）
- [x] T040 [US6] G/MenuScreen.cs を MenuModel で作り直す（鍵と解放条件、見た目の見本）、G/RankingScreen.cs、G/AchievementScreen.cs
- [x] T041 [US6] カード裏 4 種・テーブル 4 色を G/CardArt.cs, G/TableArt.cs に追加し、選択をすべての盤面に反映
- [x] T042 [US6] E/VerifyMenu.cs（contracts/game-interface.md の検証用メニュー）
- [x] T043 [US6] unity-cli で R1〜R6, H1〜H3, L1〜L5 を確かめ撮影（tools/verify_upgrade.sh）

## Phase 8: User Story 4 - 音（P3）

**Goal**: 002-S1〜S6

- [x] T044 [P] [US4] テスト T/SynthTests.cs → R/Audio/Synth.cs, SfxBank.cs, BgmScore.cs, Volume.cs（波形が [-1,1]、成立音の段階で基音と層が増える、BGM のループ長、音量の段階）
- [x] T045 [US4] G/AudioHub.cs（BGM ループ、リザルト中は小さく、SE、PlayerPrefs で保持、Probe に鳴った音を記録）と各画面からの呼び出し
- [x] T046 [US4] unity-cli で S1〜S6 を確かめる（tools/verify_effects.sh）

## Phase 9: Polish

- [x] T047 全 EditMode テストを通し、性能（60 fps、演出の秒数: 002 SC-001〜004）を測る
- [x] T048 旧ブランチのファイルと同一内容のファイルがないこと（spec SC-003）、外部の画像・音声がないこと（SC-004）を確かめる
- [x] T049 specs/004-memory-match-rebuild/verification.md に全シナリオの結果と証跡をまとめる

## Dependencies & Execution Order

- Phase 1 → Phase 2 → US1（MVP）→ US2 → US3 → US5 → US6 → US4 → Polish
- US5 は US1 の RunSession に依存。US6 の記録は US5 の PlayResult に依存。US4 は US3 の出来事の通知に依存
- [P] の Rules テストと実装（T005, T007, T014, T015, T021, T022, T032〜T036, T044）は互いに別ファイルで並行できる

## Implementation Strategy

1. MVP: Phase 1〜3 でクラシックが遊べる状態にして検証する
2. 対戦（US2）で元の必須条件をそろえる
3. 演出・モード・記録・音を順に足し、各段階で unity-cli の検証を通す
