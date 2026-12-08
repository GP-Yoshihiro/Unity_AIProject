# Implementation Plan: 神経衰弱 バージョンアップ（モード追加と記録・進行要素）

**Branch**: `20261208-memory-match-upgrade` | **Date**: 2026-12-08 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/003-memory-match-upgrade/spec.md`

## Summary

001・002 と同じく、ルールと判定はすべて Unity に依存しない Core（純粋な C#）に置いて EditMode で TDD する。新モードは「盤面1つ分のルール（既存の MemoryLogic）」を何枚も続ける `RunSession` と、時間を数える `GameClock` で作る。記録・実績・解放は `ProgressBook`（ランキング・実績・見た目の選択・最後のイニシャル）にまとめ、テキスト形式で1ファイルに保存する。Unity 層は画面（ランキング・実績・イニシャル入力・通知）の描画と、保存ファイルの読み書きだけを担う。

## Technical Context

**Language/Version**: C# / Unity 6000.6.4f1（Built-in）

**Primary Dependencies**: 既存のもののみ（Input System、uGUI、unity-cli bridge）。パッケージ追加なし

**Storage**: 記録・実績・見た目・最後のイニシャルは `Application.persistentDataPath` のテキストファイル1つ（research R6）。音量は 002 のとおり PlayerPrefs のまま

**Testing**: Unity Test Framework（EditMode）＋ unity-cli による AI プレイ（001・002 の検証スクリプトを回帰に使う）

**Target Platform**: Unity Editor の Game View

**Project Type**: 単一シーンのゲーム（001・002 の拡張）

**Performance Goals**: 60 fps を保つ（002 SC-004 を維持）。保存はゲーム終了時・設定変更時だけで、1回 10 ms 未満の小さな書き込み

**Constraints**: 001・002 のルール・テスト・CLI の名前を変えない。外部の画像・音声ファイルを足さない。検証は保存先を差し替え、プレイヤーの記録を汚さない

**Scale/Scope**: 新モード3、記録区分16×10件、実績12、カード裏4、テーブル4色、新画面3（ランキング・実績・イニシャル入力）

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

`.specify/memory/constitution.md` は未記入のテンプレートのため、001・002 と同じ作業条件を代わりの基準とする。

| 基準 | 設計での扱い | 判定 |
|------|-------------|------|
| テストファースト（Red を見てから Green）／1回1Task | 新しい振る舞いは Core に置き、先に EditMode テストを書く（GameClock, RunSession, ModeRules, RankingBook, InitialsInput, Achievements, Unlocks, SaveCodec, MenuState の新しい行と鍵） | ✅ |
| SPEC にないルールを足さない | MemoryLogic への追加は「ミス上限の差し替え」「得点・連続数の引き継ぎ」「時間切れで終える」の3つだけで、どれも spec の FR-004〜FR-006 に対応する。既定値のままなら 001 と同じ動き | ✅ |
| 変更は対象ファイルとシーンのみ。パッケージ・外部アセットを足さない | 画面と見た目はコードで作る（002 と同じ方針）。保存は標準の System.IO のみ | ✅ |
| 状態を書き換えて動いたことにしない／裏の絵柄を覗かない | 検証は CLI の読み取りと実キー入力。保存先の差し替えと全解放は検証用の設定項目（シリアライズ値）で行い、ゲームの状態は書き換えない | ✅ |
| 失敗を成功と報告しない | 001・002 の verify_*.ps1 を回帰として全件実行し、結果をそのまま verification.md に残す | ✅ |

違反なし。Phase 1 の設計後に再確認し、変化なし。

## Project Structure

### Documentation (this feature)

```text
specs/003-memory-match-upgrade/
├── interview.md         # インタビュー記録
├── spec.md
├── plan.md              # このファイル
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/
│   ├── game-interface.md  # キー操作と CLI で読む名前
│   └── save-format.md     # 保存ファイルの形式
├── checklists/requirements.md
└── tasks.md             # /speckit-tasks で作成
```

### Source Code

```text
Assets/MemoryMatch/
├── Scripts/Core/                  # Unity 参照なし（asmdef で保証）
│   ├── MemoryLogic.cs             # 変更: missLimit の差し替え、Carry(score, combo)、TimeUp()
│   ├── MenuState.cs               # 変更: GameMode に TimeAttack/TimeLimit/Endless、行に Ranking/Achievements/CardBack/Table、鍵
│   ├── ModeRules.cs               # 新規: モードごとの時間・ミス上限・盤面の続け方・競う値
│   ├── GameClock.cs               # 新規: 経過（タイムアタック）／残り（制限時間）、加算・回復、止める
│   ├── RunSession.cs              # 新規: 盤面を続ける。合計ペア・ステージ・残りミス・最大コンボ・ノーミス盤面
│   ├── PlayResult.cs              # 新規: 1ゲームの結果（記録と実績の判定の入力）
│   ├── RankingBook.cs             # 新規: 区分ごと上位10件、同値は先着、Best、Qualifies、Insert
│   ├── RecordCategory.cs          # 新規: 区分の一覧（16）、競う値の向き、表示名
│   ├── InitialsInput.cs           # 新規: 3文字 A〜Z の入力
│   ├── Achievements.cs            # 新規: H01〜H12 の条件と解放するもの
│   ├── Unlocks.cs                 # 新規: 達成済み実績から選べるものを求める
│   ├── Cosmetics.cs               # 新規: CardBack / TableColor
│   ├── ProgressBook.cs            # 新規: ランキング・達成日・見た目の選択・最後のイニシャル
│   └── SaveCodec.cs               # 新規: ProgressBook ⇔ テキスト。壊れていれば空の本
├── Scripts/Unity/
│   ├── MemoryGame.cs              # 変更: RunSession・GameClock の組み込み、記録・実績の呼び出し、CLI 名の追加
│   ├── RecordStore.cs             # 新規: ファイルの読み書き（一時ファイル→置き換え）
│   ├── RecordScreens.cs           # 新規: ランキング画面・実績一覧・イニシャル入力の表示
│   ├── Toast.cs                   # 新規: 実績解除・NEW・NEW RECORD の通知（順に出す）
│   ├── HudClock.cs                # 新規: 時間・ステージ・BEST の表示と「+5.0」「+3.0」
│   ├── CardView.cs                # 変更: 裏の色・模様を差し替え可能に
│   ├── TableArt.cs                # 変更: テーブル色を差し替え可能に
│   └── SoundPlayer.cs / Synth.cs  # 変更: SoundId に Unlock・Locked・Typing を追加
└── Tests/EditMode/
    ├── GameClockTests.cs  RunSessionTests.cs  ModeRulesTests.cs  CarryTests.cs
    ├── RankingBookTests.cs  InitialsInputTests.cs  AchievementsTests.cs  UnlocksTests.cs
    ├── SaveCodecTests.cs  MenuUpgradeTests.cs                           # 新規
    └── （001・002 の既存テストは変更しない）
specs/001-memory-match/tools/lib2.ps1, mm.ps1   # 変更: Menu の行番号を新しい並びに合わせる、検証用の保存先と全解放を設定する
```

**Structure Decision**: 001・002 の構成（Core は純粋な C#、Unity 層は表示と入力）をそのまま延長する。MemoryGame は既に 600 行を超えるため、新しい画面・通知・時間表示は別の MonoBehaviour に分け、MemoryGame からは状態を渡すだけにする。記録・実績・解放の判定は `ProgressBook.Commit(PlayResult)` 1か所に集め、MemoryGame はゲーム終了時に1回呼ぶだけにする。

## 設計

### 画面の状態

`Screen`: `Menu` → (`Game` ⇄ `Initials`) / `Ranking` / `Achievements`。`Initials` はリザルトの上に重ねる入力状態で、終われば `Game`（終了後の R 待ち）に戻る。

### 盤面を続けるモード（制限時間・エンドレス）

- `RunSession` が次の盤面の `BoardSpec` と、引き継ぐ得点・連続数・残りミスを決める。MemoryGame は盤面が `Cleared` になったとき `session.OnBoardCleared()` を呼び、`Continues` なら「StageClear」→「Deal」→「Ready」を Timeline に積んで次の `MemoryLogic` を作る（エンドレスで枚数が変わるときは LayOutBoard し直す）
- 新しい MemoryLogic には `Carry(score, combo)` で得点と連続数を渡し、ミス上限はエンドレスの残りミス（制限時間・タイムアタックは 0＝上限なし）を渡す
- 終了は `session.IsOver`（エンドレスのミス上限、制限時間の時間切れ、タイムアタック・クラシックの全ペア）で判定し、そのときだけリザルトへ進む

### 時間

- `GameClock` は `Advance(dt)` を MemoryGame の Update から呼ぶ。Timeline の手順が `Fade` `Deal` `Ready` `StageClear` の間と、終了後は止める（research R3）
- 制限時間で残りが 0 になったら `logic.TimeUp()`（GameOver 扱い、結果見出しは TIME UP）

### 記録・実績・解放の流れ（ゲーム終了時に1回）

1. `PlayResult` を作る（モード・区分・スコア・タイム・ミス・合計ペア・最大コンボ・ステージ・順位・ノーミス盤面の有無）
2. リザルト（002 の ResultScript に時間・ステージの行を加える）を発表
3. 発表が終わったら `book.Candidates(result)`（上位10件に入る人の一覧）を求め、1人ずつ `Initials` 入力 → `book.Insert`
4. `book.Commit(result)` が新しく達成した実績と解放したものを返す → Toast に順に積む → 保存
5. R・Esc で中断したゲームでは 1〜4 を行わない。イニシャル入力中の R・Esc は現在の文字で確定してから従う

### 検証のための設定（シリアライズ値、CLI で設定）

- `saveFileName`（既定 `memorymatch_progress.txt`）: 検証では `verify_progress.txt` に替え、開始前に削除する
- `unlockAll`（既定 false）: 001・002 の回帰を今の並びで動かすために全解放として扱う。保存には書かない

### CLI で読む名前

`contracts/game-interface.md` を参照。001・002 の名前は意味も形式も変えない（`Mode` のクラシックは従来どおり `Solo`）。

### リスクと対策

| リスク | 対策 |
|-------|------|
| メニューの並びが変わり、001・002 の検証スクリプトの `Menu` がずれる | `lib2.ps1` の `Menu` を「旧モード番号→新しい行」の対応で直す。NORMAL・HARD は `unlockAll` で選べるようにする |
| 検証がプレイヤーの記録を上書きする | `saveFileName` を検証用に差し替え、終わったら削除する |
| 保存中にエディタを止めてファイルが壊れる | 一時ファイルに書いてから置き換える。読めなければ空の本で起動（FR-020） |
| 時間の扱い（Timeline と時計）のずれ | 止める手順を ModeRules に表で持ち、GameClock を EditMode で時間を与えて検証。実時間との差は quickstart の Q5 で測る |
| MemoryGame がさらに膨らむ | 画面・通知・時間表示は別部品。セッションと記録の判定は Core |

## Complexity Tracking

Constitution Check に違反がないため記入なし。
