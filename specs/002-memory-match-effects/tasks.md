# Tasks: 神経衰弱 演出強化（Memory Match Effects）

**Input**: `specs/002-memory-match-effects/` の spec.md, plan.md, research.md, data-model.md, contracts/game-interface.md, quickstart.md

**Tests**: 必須（plan.md の Constitution Check「テストファースト」）。Core の新しい振る舞いは、テストを書いて **Red を確認してから** 実装する。単体テストの番号は 001（UT-01〜16）の続きとする

## Format: `[ID] [P?] [Story] Description`

- **[P]**: 別ファイルで、未完了のタスクに依存しないため並行できる
- **[Story]**: US1（カードの手応え）/ US2（区切りと結果）/ US3（音）

## Path Conventions

- Core: `Assets/MemoryMatch/Scripts/Core/`（Unity 参照なし。asmdef `MemoryMatch.Core` は noEngineReferences）
- Unity 層: `Assets/MemoryMatch/Scripts/Unity/`
- テスト: `Assets/MemoryMatch/Tests/EditMode/`（asmdef `MemoryMatch.Tests.EditMode`）
- シーン: `Assets/MemoryMatch/Scenes/MemoryMatch.unity`
- 検証の証跡: `specs/002-memory-match-effects/evidence/`、結果: `specs/002-memory-match-effects/verification.md`

## 対応表

| FR | 受け入れ | 単体テスト | Task |
|----|---------|-----------|------|
| FR-011, FR-012 | F6, U9, Edge Cases | UT-17 TimelineTests, UT-18 InputGateTests | T003〜T008 |
| FR-001 | F1 | — | T011, T013 |
| FR-002 | F2, F3 | — | T010, T013 |
| FR-003 | F4, F5 | — | T012, T013 |
| FR-007 | U4 | UT-19 CountUpTests | T015, T018, T019 |
| FR-008, FR-009, FR-010 | U5〜U9 | UT-20 ResultScriptTests | T016, T021〜T023 |
| FR-004, FR-005, FR-006 | U1〜U3 | — | T020, T024 |
| FR-013 | S1, S2 | UT-21 SynthTests | T028, T031, T034 |
| FR-014 | S3 | UT-22 JazzLoopTests | T029, T032, T034 |
| FR-015 | S4, S5 | UT-23 VolumeTests, UT-24 MenuRowTests | T026, T027, T030, T033, T035 |
| FR-016 | S6 | SC-007 の検索 | T039 |
| FR-017 | SC-005 | 001 の UT-01〜16、verify_*.ps1 | T002, T009, T038 |
| FR-018 | 演出の方針 | AI プレイ＋人間の確認 | T025, T040 |

---

## Phase 1: Setup

**Purpose**: 作業前の状態を確かめ、001 の回帰の基準を取る

- [X] T001 unity-cli の接続確認（Unity の版 6000.6.4f1、`Assets/MemoryMatch/Scenes/MemoryMatch.unity` が開いている、コンパイルエラーなし）。ブランチが `20261201-memory-match-effects` であることを確かめる
- [X] T002 変更前の基準として、001 の EditMode テストを全件実行し、`specs/001-memory-match/tools/verify_*.ps1` を順に実行する。件数と OK/NG を `specs/002-memory-match-effects/verification.md` の「変更前の基準」に記録する（NG があれば作業を止めて報告する）

---

## Phase 2: Foundational（すべての Story の前提）

**Purpose**: 待ち演出の時間（Timeline）と入力の振り分け（InputGate）を作り、MemoryGame に組み込む。ここまでで見た目は 001 と変わらない

**⚠️ CRITICAL**: このフェーズが終わるまで US1〜US3 に着手しない

- [X] T003 [P] UT-17 を書く: `Assets/MemoryMatch/Tests/EditMode/TimelineTests.cs`。data-model.md の Timeline について、`Play` で先頭から始まる／`Advance` で進み、余った時間は次の手順へ繰り越す／`ProgressOf` は未開始0・終了1／`Skip()` で全手順が1になり `IsRunning`=false／`Clear()` で空になる／`Current` が手順名を返す。テストを実行して **Red（コンパイルエラーを含む）を確認**
- [X] T004 [P] UT-18 を書く: `Assets/MemoryMatch/Tests/EditMode/InputGateTests.cs`。data-model.md の表どおり「blocking=false はすべて Pass」「blocking=true は Arrow→Ignore、Space→Skip、Restart→Pass、Escape→Pass」の8通り。**Red を確認**
- [X] T005 [P] `Assets/MemoryMatch/Scripts/Core/Timeline.cs` を実装し UT-17 を Green にする
- [X] T006 [P] `Assets/MemoryMatch/Scripts/Core/InputGate.cs`（`GateKey` / `GateAction` / `Route`）を実装し UT-18 を Green にする
- [X] T007 `Assets/MemoryMatch/Scripts/Unity/MemoryGame.cs` に Timeline と InputGate を組み込む: 毎フレーム `Advance(Time.deltaTime)`／キーを `InputGate.Route` に通し、Skip なら `Skip()` してそのキーを消費（めくり・戻しに使わない）／R・Esc の前に `Clear()`／**`IsRunning` の間は CPU の待ち時間を数えない**／CLI 用に `Blocking`（bool）と `EffectStep`（string）を公開する（contracts/game-interface.md）
- [X] T008 `specs/001-memory-match/tools/lib2.ps1` の `FastKey` を「押す前に `Blocking` が false になるまで待つ（最大5秒、超えたら `Write-Host "BLOCKED"`）」に変える。`mm.ps1` に同様のキー送信があれば同じく直す
- [X] T009 001 の EditMode テスト全件と UT-17・UT-18 を実行し、すべて Green であることを確認する

**Checkpoint**: 待ち演出の仕組みができ、001 は変わらず動く

---

## Phase 3: User Story 1 - カードを扱っている手応えがある (Priority: P1) 🎯 MVP

**Goal**: 配る・横回転でめくる／戻す・取ったペアが枠へ飛ぶ（F1〜F6）

**Independent Test**: 各モードで開始し、配る→めくる→成立→ミスで戻す、を一通り行う。quickstart.md の Q1〜Q4

### Implementation for User Story 1

（US1 の新しい振る舞いは表示だけで、時間と飛ばす操作は Phase 2 の UT-17/18 が担う。見た目は AI プレイの撮影で確かめる）

- [X] T010 [US1] `Assets/MemoryMatch/Scripts/Unity/CardView.cs` に横回転を加える: `FlipTo(表示する面)` で幅を 1→0（0.12秒）に縮め、0 になった時点で面（ShowFront/ShowBack）を差し替え、0→1（0.12秒）に戻す。**差し替えまでは裏のまま絵柄を持たない**。既存の `Bounce` の弾みは回転の後半に重ねる。`Finish()` で即座に最終状態にし、`ResetMotion()` でも止める
- [X] T011 [US1] 新規 `Assets/MemoryMatch/Scripts/Unity/CardFlight.cs`: `Deal(cards, 進み具合)` で各カードを画面上部中央の山から定位置へ、左上から行優先で1枚ずつ（間隔 0.05秒）裏向きのまま動かす。進み具合1で全カードが定位置にある
- [X] T012 [US1] `CardFlight.cs` に `Collect(2枚の位置, 行き先の得点枠)` を加える: 2枚の写し（カード面の画像）を約0.45秒で枠へ飛ばして縮めて消し、着いたら `StatPanel.Bounce()` を呼ぶ（StatPanel に `Bounce()` を追加。0.3秒で 1.0→1.08→1.0 の拡縮）。待ち演出にしない。写しはめくりの回転が終わって表が描かれてから作り、着地したら消す
- [X] T013 [US1] `Assets/MemoryMatch/Scripts/Unity/MemoryGame.cs` で US1 の演出を起動する: 開始時に `Deal`（長さ = 枚数×0.05秒、上限2.6秒）を Timeline に積み、`CardFlight.Deal` に進み具合を渡す／`PressSpace` の後、表裏が変わったカードに `FlipTo` を呼び `Flip`(0.24秒) を積む（001 の `Bounce` 呼び出しは置き換え）／成立時、対戦は取った人の枠、ソロは SCORE の枠（`statPanels[2]`）へ `Collect`。Skip 時は CardView と CardFlight の `Finish()` を呼ぶ。CardFlight・写しの GameObject は実行時に作る
- [X] T014 [US1] AI プレイで US1 を実証する（quickstart.md Q1〜Q4。Q1 のうち Ready は US2 で再確認）。配る途中・回転の途中・枠へ飛ぶ途中を撮影し `evidence/F1_deal.png` `F2_flip.png` `F4_collect.png` `F5_collect_solo.png` に保存。開始直後の Space で `Blocking`=false かつ `Cards` が全部 `--` であること（F6）。結果を verification.md に記録

**Checkpoint**: US1 単独で、カードの動きがそろった状態で遊べる

---

## Phase 4: User Story 2 - 区切りと結果が盛り上がる (Priority: P1)

**Goal**: 画面切り替え・READY/GO・手番の帯・数え上げ・リザルトの順次表示・祭り演出（U1〜U9）

**Independent Test**: ソロでクリアとゲームオーバー、対CPU・対人で最後まで遊ぶ。quickstart.md の Q5〜Q9

### Tests for User Story 2 ⚠️

- [X] T015 [P] [US2] UT-19 を書く: `Assets/MemoryMatch/Tests/EditMode/CountUpTests.cs`。`SetTarget` 後 `Advance` で Target に近づき行き過ぎない／差の大きさによらず 0.5秒で追いつく／減少は数え下げで `Rising`=false、増加は true／`Snap()` で即座に一致。**Red を確認**
- [X] T016 [P] [US2] UT-20 を書く: `Assets/MemoryMatch/Tests/EditMode/ResultScriptTests.cs`。ソロの行は [見出し, PAIRS a/b, MISS a/b, SCORE n] の4つで見出しは CLEAR!/GAME OVER／対戦は順位の大きい（下位）まとまりから並び1位が最後／同順位は1まとまり／全員同点は1まとまり／`Celebrate` はソロのクリアで true・ゲームオーバーで false・1位に人間を含めば true・CPU だけが1位なら false（何項目目まで出したかは Timeline の `Completed("Reveal")` で数える。UT-17 で検証）。**Red を確認**

### Implementation for User Story 2

- [X] T017 [P] [US2] `Assets/MemoryMatch/Scripts/Core/CountUp.cs` を実装し UT-19 を Green にする
- [X] T018 [P] [US2] `Assets/MemoryMatch/Scripts/Core/ResultScript.cs` を実装し UT-20 を Green にする（入力は MemoryLogic の結果と「各プレイヤーが CPU か」。MemoryLogic は変更しない）
- [X] T019 [US2] `Assets/MemoryMatch/Scripts/Unity/StatPanel.cs` に数値表示を加える: `ShowNumber(title, int value, detail, color, active)` で CountUp を使って数え上げ（"#,0" 書式）、増えたときだけ `Bounce()`。`Snap()` を公開。ペア数・ミス数は従来どおり即座に表示。MemoryGame の SCORE と対戦のスコアをこれに切り替え、CLI 用に `ShownScores` を公開する
- [X] T020 [US2] 新規 `Assets/MemoryMatch/Scripts/Unity/Overlay.cs`: 全画面の暗転（`Fade`: 0.4秒、前半で暗くし中間でメニュー／ゲームを切り替え、後半で明るく）／中央の「READY」→「GO!」（`Ready`: 1.2秒）／画面を横切る帯（`Banner`: 0.9秒、名前と持ち主の色。例「P2 のターン」「CPU 2 のターン」）／`Dim()`（盤面を alpha 0.35 で暗くする）。いずれも進み具合を受け取って描くだけ。部品は実行時に作り、Canvas の最前面に置く
- [X] T021 [US2] 新規 `Assets/MemoryMatch/Scripts/Unity/ResultView.cs`: ソロは盤面の下の帯（001 と同じ位置）に4項目を左から右へ1つずつ、対戦は中央のパネルに下位のまとまりから1行ずつ出し、1位の行は文字を大きくする。1項目ごとに `Reveal`（0.6秒）。SCORE は出るときに数え上げる。CLI 用に `ResultRevealed`（例 `2/4`）。001 の `Result`（文字列）は変更しない
- [X] T022 [US2] 新規 `Assets/MemoryMatch/Scripts/Unity/Celebration.cs`: 紙吹雪（約200枚。起動時に作って使い回す。上から降り、約3秒で消える）と、盤面に残ったカードが左上から順に**1枚につき1回だけ**光る（CardView に `Glow()` を追加）。`StopAll()` で即座に止める。CLI 用に `Celebrating`
- [X] T023 [US2] `MemoryGame.cs` に US2 の演出を組み込む: メニュー→ゲームは `Fade → Deal → Ready (→ Banner: 対戦のみ、最初の手番)`、Esc は `Fade` を積んでメニューへ／対戦で `CurrentPlayer` が変わったら `Flip` の後に `Banner`／終了時に ResultScript を作って項目数ぶんの `Reveal` を積み、全部出たら `Celebrate` に応じて `Celebration.Play()` か `Overlay.Dim()`／Skip 時はリザルトを全部出す（祭り演出は続ける）／R・Esc では Overlay・ResultView・Celebration を `StopAll()`
- [X] T024 [US2] AI プレイで US2 を実証する（quickstart.md Q1・Q5〜Q9）。暗転・READY・帯・リザルト途中・祭り演出・控えめな終わりを撮影し `evidence/U1_fade.png` `U2_ready.png` `U3_banner.png` `U4_countup.png` `U5_solo_result.png` `U6_versus_result.png` `U7_celebration.png` `U8_dim.png` に保存。Q8 は CPU が1位になるまで固定シードを試す。結果を verification.md に記録
- [X] T025 [US2] メリハリの確認（FR-018）: 普段の演出（F1〜F3, U3, U4）に揺れ・閃光がないこと、祭り演出がコンボ最大段階より大きく長いこと、点滅を繰り返さないことをコードと撮影で確かめ、verification.md に記録

**Checkpoint**: US1 と US2 がそろい、見た目の演出は完成

---

## Phase 5: User Story 3 - 音が鳴る (Priority: P2)

**Goal**: 効果音16種・BGM・メニューでの音量調節と保存（S1〜S6）

**Independent Test**: メニューで音量を変え、ソロと対戦を一通り遊ぶ。quickstart.md の Q10〜Q12

### Tests for User Story 3 ⚠️

- [X] T026 [P] [US3] UT-23 を書く: `Assets/MemoryMatch/Tests/EditMode/VolumeTests.cs`。初期値「BGM 5、SE 7」／「0〜10」に丸める（-1→0、11→10）／`Gain(0)`=0、`Gain(10)`=1、`Gain(5)`=0.25。**Red を確認**
- [X] T027 [P] [US3] UT-24 を書く: `Assets/MemoryMatch/Tests/EditMode/MenuRowTests.cs`。上下は [Solo, VsCpu, VsHuman, Bgm, Se] を端で止まって動く／Bgm・Se 行では `Mode` が VsHuman のまま／Bgm・Se 行の左右は音量だけを変え、難易度・人数を変えない／Bgm 行から上で VsHuman の行に戻る。**001 の MenuTests（UT-09, UT-13, UT-14）は変更しない**。**Red を確認**
- [X] T028 [P] [US3] UT-21 を書く: `Assets/MemoryMatch/Tests/EditMode/SynthTests.cs`。`SoundId` の全16種で `Synth.Render` が空でなく2秒以内／全サンプルが -1〜1／先頭と末尾のサンプルの絶対値が小さい（クリック防止）／Match の基本周波数が段階1→5で単調に上がる（ゼロ交差の数などで測る）／段階3以上は段階2より厚い（倍音成分が多い、または RMS が大きい）。**Red を確認**
- [X] T029 [P] [US3] UT-22 を書く: `Assets/MemoryMatch/Tests/EditMode/JazzLoopTests.cs`。長さ = 16小節ぶん（104 BPM・4/4、I-11 で 96 から変更）×サンプリング周波数／全サンプルが -1〜1／先頭と末尾の振幅が小さい／同じ周波数で2回作ると同一（シード固定）。**Red を確認**

### Implementation for User Story 3

- [X] T030 [P] [US3] `Assets/MemoryMatch/Scripts/Core/VolumeSettings.cs` を実装し UT-23 を Green にする
- [X] T031 [P] [US3] `Assets/MemoryMatch/Scripts/Core/Synth.cs`（`SoundId`: Cursor, Flip, TurnBack, Deal, Match, Miss, Turn, Ready, Go, Tick, Reveal, Win, Lose, MenuMove, MenuSelect, VolumeCheck）を実装し UT-21 を Green にする。正弦・三角・矩形・ノイズと包絡線。Match は段階ごとに音階を上げ（ド・レ・ミ・ソ・高いド）、段階3以上で和音を重ねる。普段の音（Cursor, Flip, Deal, Tick）は短く小さく
- [X] T032 [P] [US3] `Assets/MemoryMatch/Scripts/Core/JazzLoop.cs` を実装し UT-22 を Green にする。I-11 により長調中心の16小節（104 BPM）、ベル風の旋律、ピアノ風の分散和音、前半2拍・後半ウォーキングのベース、軽いブラシ。最後の拍は減衰させる
- [X] T033 [US3] `Assets/MemoryMatch/Scripts/Core/MenuState.cs` に `Row`（Mode/Bgm/Se）と VolumeSettings を加え UT-24 を Green にする。001 の MenuTests が通ることも確認する
- [X] T034 [US3] 新規 `Assets/MemoryMatch/Scripts/Unity/SoundPlayer.cs`: 起動時に Synth の全種類（Match は段階1〜5）と JazzLoop を `AudioClip.Create` で作る（22,050 Hz。**生成時間を計測してログに出す**）／AudioListener がなければ Main Camera に付ける（なければ自分に）／BGM はループ再生、音量 0 なら停止、リザルト中は 40%／効果音は `PlayOneShot`、音量0なら鳴らさず数えない／`StopEffects()`／PlayerPrefs `MemoryMatch.BgmVolume` `MemoryMatch.SeVolume` の読み書き／CLI 用に `SoundCounts`（`Flip=3 Match=1 ...`）と `BgmPlaying`
- [X] T035 [US3] `MemoryGame.cs` のメニュー表示と入力に BGM・SE の行（`BGM  < ■■■■■□□□□□ >` のような11段階表示）を加え、音量変更をすぐ SoundPlayer に反映して保存する。SE を変えたら `VolumeCheck` を鳴らす。CLI 用に `MenuRow` `BgmVolume` `SeVolume`
- [X] T036 [US3] `MemoryGame.cs` と各演出部品から S1 の各出来事で SoundPlayer を呼ぶ: カーソル移動、めくる、戻す、配る（1枚ごと）、成立（段階つき）、ミス、手番交代、READY、GO、数え上げ（0.06秒おき）、順位・項目の発表、クリア／1位、ゲームオーバー、メニューの移動・決定。R・Esc では `StopEffects()`（BGM は続ける）
- [X] T037 [US3] AI プレイで US3 を実証する（quickstart.md Q10・Q11）。音量を変えて Esc→メニュー、Play 停止→再開で保たれること、SE=0 で `SoundCounts` が増えないこと、一通り遊んで S1 の全種類が1回以上あること、`BgmPlaying`=true を確かめ、verification.md に記録

**Checkpoint**: すべての Story がそろう

---

## Phase 6: Polish & Cross-Cutting Concerns

- [X] T038 回帰: 001 と 002 の EditMode テストを全件実行し、`specs/001-memory-match/tools/verify_*.ps1` を全件実行する。T002 の基準と比べて NG が増えていないことを verification.md に記録（SC-005）
- [X] T039 [P] プロジェクト内に `*.wav` `*.ogg` `*.mp3` `*.aiff` がないことを検索して記録する（SC-007）。パッケージ（`Packages/manifest.json`）が変わっていないことも確認する
- [X] T040 性能と時間の計測（SC-001〜004, quickstart.md Q13）: めくり0.3秒以内、配る3秒以内（52枚）、READY 1.5秒以内、帯1秒以内、Space で次のフレームに `Blocking`=false。コンボ5段階と祭り演出が重なる場面で 60 fps を保つこと。BGM の生成時間が0.5秒以内であること（超えたら小節数を減らす）。結果を verification.md に記録
- [X] T041 人間の確認事項を verification.md にまとめる: BGM が明るめでクラシカルな大人の雰囲気か（I-11）、効果音がうるさくないか、メリハリの度合い。spec.md の Assumptions（めくり回転の扱い、音量の初期値、ソロのリザルト項目）を再提示する
- [X] T042 シーンを保存し、Play を止め、入力を残していないことを確認する。spec.md の Status を更新する

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup（Phase 1）** → **Foundational（Phase 2）** → US1・US2・US3 → **Polish（Phase 6）**

### User Story Dependencies

- **US1（P1）**: Phase 2 のみに依存
- **US2（P1）**: Phase 2 に依存。T023 の開始の流れ（Fade→Deal→Ready）は US1 の `Deal`（T013）に続けて積むため、**T013 の後**に行う。CountUp・ResultScript・Overlay・ResultView・Celebration は US1 と並行して作れる
- **US3（P2）**: Phase 2 に依存。T036 は US1・US2 の演出の出来事に音を付けるため **T013・T023 の後**。Core（T026〜T033）と SoundPlayer（T034）は US1・US2 と並行して作れる

### Within Each User Story

- テストを書いて Red を確認 → 実装して Green → MemoryGame への組み込み → AI プレイで実証
- `MemoryGame.cs` を触るタスク（T007, T013, T019, T023, T035, T036）は同じファイルなので並行しない

### Parallel Opportunities

- Phase 2: T003 と T004、T005 と T006
- US2: T015 と T016、T017 と T018
- US3: T026〜T029、T030〜T032
- US1 の実装中に、US2・US3 の Core（テストと実装）を並行して進められる

---

## Parallel Example: User Story 3

```text
# テストを同時に書く:
T026 VolumeTests.cs / T027 MenuRowTests.cs / T028 SynthTests.cs / T029 JazzLoopTests.cs

# Red を確認したら、Core を同時に実装する:
T030 VolumeSettings.cs / T031 Synth.cs / T032 JazzLoop.cs
```

---

## Implementation Strategy

### MVP First（User Story 1 のみ）

1. Phase 1・2 を終える（001 が変わらず動くことを確認）
2. Phase 3（US1）を終える
3. **止めて確認**: 配る・めくる・取る動きを AI プレイで実証し、人間に見てもらう

### Incremental Delivery

1. Setup + Foundational → 見た目は 001 のまま、待ち演出の仕組みだけ入る
2. US1 → カードの動き（MVP）
3. US2 → 区切りとリザルト、祭り演出（見た目の演出が完成）
4. US3 → 音
5. 各段階で 001 の回帰を回し、壊れていないことを確かめてから次へ進む

---

## Notes

- 1回に1タスク。終わったら `[X]` を付ける
- テストは Red を見てから実装する。Red を見ずに Green にしない
- MemoryLogic・001 の既存テスト・001 の CLI の名前は変更しない
- 状態を書き換えて動いたことにしない。検証は CLI の読み取りと実キー入力だけで行う
- 区切りごとにシーンを保存し、入力と Play を残さない
