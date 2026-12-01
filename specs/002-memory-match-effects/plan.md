# Implementation Plan: 神経衰弱 演出強化（Memory Match Effects）

**Branch**: `20261201-memory-match-effects` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/002-memory-match-effects/spec.md`

## Summary

001 のルールと CLI の状態には手を付けず、演出の「時間」「入力の振り分け」「数え上げ」「発表順」「音量」「波形」を純粋な C# として Core に置いて EditMode で TDD する。Unity 層はそれらの値を毎フレーム読んで描画・再生するだけにする。音はすべて実行時に合成し、外部アセットを足さない。

## Technical Context

**Language/Version**: C# / Unity 6000.6.4f1（Built-in）

**Primary Dependencies**: 既存のもののみ（Input System、uGUI、unity-cli bridge）。音は Unity 標準の AudioClip / AudioSource。パッケージ追加なし

**Storage**: 音量設定のみ PlayerPrefs（2キー）

**Testing**: Unity Test Framework（EditMode）＋ unity-cli による AI プレイ（001 の検証スクリプトを回帰に使う）

**Target Platform**: Unity Editor の Game View

**Project Type**: 単一シーンのゲーム（001 の拡張）

**Performance Goals**: 最も派手な場面でも 60 fps（SC-004）。BGM と効果音の合成は起動時に1回だけ

**Constraints**: 外部の画像・音声ファイルなし（FR-016, SC-007）。001 のルール・テスト・CLI の名前を変えない（FR-017）。点滅を繰り返さない

**Scale/Scope**: 1シーン、最大52枚、効果音16種、BGM 1曲（16小節ループ）

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

`.specify/memory/constitution.md` は未記入のテンプレートのため、001 と同じ作業条件を代わりの基準とする。

| 基準 | 設計での扱い | 判定 |
|------|-------------|------|
| テストファースト（Red を見てから Green）／1回1Task | 新しい振る舞いは Core に置き、先に EditMode テストを書く（Timeline, InputGate, CountUp, ResultScript, VolumeSettings, MenuState の行, Synth, JazzLoop） | ✅ |
| SPEC にないルールを足さない | MemoryLogic は変更しない。演出は表示と音だけ | ✅ |
| 変更は対象ファイルとシーンのみ。パッケージ・外部アセットを足さない | 部品は実行時にコードで作る（001 の UiBuilder / TableArt と同じ方針）。シーンの変更は最小限 | ✅ |
| 状態を書き換えて動いたことにしない／裏の絵柄を覗かない | 検証は CLI の読み取りと実キー入力のみ。CardView は回転の途中まで裏のまま（R3） | ✅ |
| 失敗を成功と報告しない | 001 の verify_*.ps1 を回帰として全件実行し、結果をそのまま verification.md に残す | ✅ |

違反なし。Phase 1 の設計後に再確認し、変化なし。

## Project Structure

### Documentation (this feature)

```text
specs/002-memory-match-effects/
├── interview.md         # インタビュー記録
├── spec.md
├── plan.md              # このファイル
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/
│   └── game-interface.md  # キー操作と CLI で読む名前
├── checklists/requirements.md
└── tasks.md             # /speckit-tasks で作成
```

### Source Code

```text
Assets/MemoryMatch/
├── Scripts/Core/                  # Unity 参照なし（asmdef で保証）
│   ├── Timeline.cs                # 新規: 待ち演出の手順と進み具合、Skip
│   ├── InputGate.cs               # 新規: 演出中の入力の振り分け
│   ├── CountUp.cs                 # 新規: スコアの数え上げ
│   ├── ResultScript.cs            # 新規: リザルトの発表順と祭り演出の判定
│   ├── VolumeSettings.cs          # 新規: BGM/SE 音量 0〜10
│   ├── Synth.cs                   # 新規: SoundId と効果音の波形
│   ├── JazzLoop.cs                # 新規: BGM の波形
│   └── MenuState.cs               # 変更: Row（Mode/Bgm/Se）を追加
├── Scripts/Unity/
│   ├── MemoryGame.cs              # 変更: InputGate・Timeline の組み込み、演出の起動、CLI 名の追加
│   ├── CardView.cs                # 変更: 横回転のめくり、配る位置、順に光る
│   ├── StatPanel.cs               # 変更: 数え上げと弾み
│   ├── CardFlight.cs              # 新規: 配る動き・取ったペアが枠へ飛ぶ動き
│   ├── Overlay.cs                 # 新規: 暗転、READY/GO、手番の帯、控えめな終わりの暗さ
│   ├── ResultView.cs              # 新規: リザルトの順次表示
│   ├── Celebration.cs             # 新規: 紙吹雪とカードが順に光る演出
│   └── SoundPlayer.cs             # 新規: 波形→AudioClip、BGM/SE の再生、AudioListener の用意、PlayerPrefs
└── Tests/EditMode/
    ├── TimelineTests.cs  InputGateTests.cs  CountUpTests.cs  ResultScriptTests.cs
    ├── VolumeTests.cs  MenuRowTests.cs  SynthTests.cs  JazzLoopTests.cs   # 新規
    └── （001 の既存テストは変更しない）
specs/001-memory-match/tools/lib2.ps1   # 変更: FastKey が Blocking=false を待つ
```

**Structure Decision**: 001 の構成（Core は純粋な C#、Unity 層は表示と入力）をそのまま延長する。演出部品は1つの役割ごとに1つの MonoBehaviour に分け、MemoryGame からはイベントを伝えるだけにして、001 の MemoryGame がこれ以上膨らまないようにする。

## 設計

### 流れ

- **MemoryGame.Update**: キー → `InputGate.Route(timeline.IsRunning, key)` → Skip なら `timeline.Skip()` と各部品の `Finish()`、Pass なら 001 の処理。`timeline.Advance(dt)` は毎フレーム。**CPU の待ち時間は `timeline.IsRunning` の間は数えない**
- **開始**: `Fade → Deal → Ready (→ Banner: 対戦のみ)` を Timeline に積む。Esc は `Fade` を積んでメニューへ
- **めくる／戻す**: 001 の `PressSpace` の後、表裏が変わったカードに `CardView.FlipTo` を呼び、`Flip`(0.24秒) を積む。既存の `Bounce` は回転の後半に統合する
- **成立**: 001 の `ComboEffects.PlayMatch` はそのまま。加えて `CardFlight.Collect(2枚の位置, 行き先の枠)` と `SoundPlayer.Match(段階)`。待ち演出にしない
- **手番交代**: `CurrentPlayer` が変わったら `Banner` を積む（名前と持ち主の色）
- **得点枠**: StatPanel は数値を受け取り CountUp で表示。増加時に枠を弾ませ、数え上げ中は `Tick` を 0.06 秒おきに鳴らす
- **終了**: `ResultScript` を作り、項目数ぶんの `Reveal` を積む。最後まで出たら `Celebrate` に応じて `Celebration.Play()` か `Overlay.Dim()`。BGM を小さくする（音量の 40%）
- **R / Esc**: `timeline.Clear()`、全部品の `StopAll()`、効果音を止める（BGM は続ける）→ 001 の処理

### 演出の強さ（メリハリ, FR-018）

| 場面 | 強さ |
|------|------|
| めくる・配る・戻す・手番の帯・数え上げ | 短く小さい。揺れ・閃光なし。音は小さめ |
| コンボ段階 1〜5 | 001 の E1 のまま。成立音が段階で高く・厚くなる |
| 祭り演出 | 紙吹雪 約200枚・約3秒、残ったカードが端から1回ずつ光る。コンボ最大段階より大きく長い。点滅は繰り返さない |

### CLI で読む名前

`contracts/game-interface.md` を参照（`Blocking` `EffectStep` `MenuRow` `BgmVolume` `SeVolume` `ShownScores` `ResultRevealed` `Celebrating` `SoundCounts` `BgmPlaying`）。001 の名前は変えない。

### リスクと対策

| リスク | 対策 |
|-------|------|
| 001 の検証スクリプトが演出に待たされて失敗する | `Blocking` を待つよう `FastKey` を直す（R11）。直したうえで全件を再実行 |
| BGM の生成で起動が遅れる | 22,050 Hz・約37秒（104 BPM・16小節）に抑える。生成時間を計測し、0.5秒を超えたら小節数を減らす |
| UI の粒（紙吹雪＋コンボ粒）で重くなる | 粒は起動時に作って使い回す（001 の ComboEffects と同じ）。Q13 で計測 |
| 音が耳障り | 包絡線で立ち上がりと終わりを丸める。最終判断は人間の試聴（verification.md） |

## Complexity Tracking

Constitution Check に違反がないため記入なし。
