# Implementation Plan: 神経衰弱 作り直し（Memory Match Rebuild）

**Branch**: `20261215-memory-match-rebuild` | **Date**: 2026-12-15 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/004-memory-match-rebuild/spec.md`（振る舞いの正本は `specs/inherited/` の 001 v1.4・002 v0.2・003）

## Summary

神経衰弱を `main` から新たに作る。旧ソースは見ない。ルール・モード・記録・解放・音の合成をエンジンに依存しない純粋な C# の層（Rules）にまとめて EditMode テストで先に固め、その上に Unity の表示層（Game）を置く。画面は uGUI をコードで組み立て、カードの面・背・テーブルは実行時に描く。音は実行時に波形を合成する。検証は unity-cli でキー入力・画面撮影・状態の読み出しを行う。

## Technical Context

**Language/Version**: C# 9（Unity 6000.6.4f1）

**Primary Dependencies**: uGUI（com.unity.ugui）、Input System（com.unity.inputsystem。unity-cli のキー入力がこの経路で届くため）、Unity Test Framework（EditMode）

**Storage**: 記録・実績・解放・見た目・イニシャルは `Application.persistentDataPath` のテキストファイル（独自の行形式）。音量は PlayerPrefs（003 Edge Case: 保存データとは別に保つ）

**Testing**: Unity Test Framework の EditMode テスト（Rules 層）。画面と音は unity-cli による実機操作の記録（verification.md）

**Target Platform**: Unity Editor の Play Mode（Windows）。実行ファイルのビルドは範囲外（001 Assumptions）

**Project Type**: 単一の Unity ゲーム

**Performance Goals**: 60 fps（002 SC-004）、めくり 0.3 秒以内、配り 3 秒以内（52 枚）、READY/GO 1.5 秒以内、手番の帯 1 秒以内（002 SC-001〜002）

**Constraints**: 外部の画像・音声・フォントのアセットを追加しない（文字は OS のフォントを実行時に読む）。旧ソースを参照しない

**Scale/Scope**: 画面 6 種（メニュー・ゲーム・リザルト重ね・イニシャル入力・ランキング・実績）、モード 6、記録区分 16、実績 12

## Constitution Check

`.specify/memory/constitution.md` は雛形のまま（原則が未記入）で、評価できるゲートはない。代わりに元の interview（001 追加条件）で人間が指定した開発条件をゲートとする。

| ゲート | 計画での扱い | 判定 |
|--------|-------------|------|
| Spec Kit による SDD | specify → plan → tasks → implement の順。仕様は引き継ぎ | PASS |
| TDD | Rules 層はテストを先に書き、失敗を確かめてから実装する | PASS |
| unity-cli による実装とテスト | テスト実行・Play・キー入力・撮影を unity-cli で行う | PASS |
| 旧ソースの閲覧禁止 | 旧ブランチは spec.md と interview.md のみ複写。`git show` などでコードを開かない | PASS |

設計後の再評価: data-model と contracts は spec の語だけから導いており、上記ゲートに違反しない。

## Project Structure

### Documentation (this feature)

```text
specs/004-memory-match-rebuild/
├── spec.md
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/
│   ├── game-interface.md   # 操作キーと検証用の窓口
│   └── save-format.md      # 保存ファイルの形式
├── checklists/requirements.md
├── tasks.md             # /speckit-tasks
└── verification.md      # 実装後の検証記録
```

### Source Code (repository root)

```text
Assets/MemoryMatch/
├── Scenes/MemoryMatch.unity          # Boot だけを置いた空のシーン
├── Scripts/Rules/                    # MemoryMatch.Rules.asmdef（noEngineReferences）
│   ├── Cards/      Face, Card, Layout, Dealer, SeedSource
│   ├── Play/       MatchGame, GameEvent, Seat, Standings, CpuPlayer
│   ├── Modes/      RunMode, RunConfig, RunSession, PlayResult
│   ├── Records/    Category, RankingTable, Achievements, Unlocks, Progress, ProgressCodec
│   ├── Menu/       MenuModel, InitialsEntry, KeyRepeat
│   ├── Fx/         ComboTier, CountUp, Timings
│   └── Audio/      Volume, Synth, SfxBank, BgmScore
├── Scripts/Game/                     # MemoryMatch.Game.asmdef（Rules, uGUI, Input System）
│   ├── Boot, Keys, Ui (部品生成・フォント・手続き的な画像), Fader, AudioHub, Store
│   ├── CardArt, CardView, TableArt, Hud, FxLayer, Toasts
│   ├── MenuScreen, GameScreen, ResultPanel, InitialsPanel, RankingScreen, AchievementScreen
│   └── Probe                       # 検証用に状態を文字列で公開
├── Scripts/Editor/                   # MemoryMatch.Editor.asmdef: シーン生成と検証用メニュー
└── Tests/EditMode/                   # MemoryMatch.Tests.EditMode.asmdef
```

**Structure Decision**: Rules 層を Unity から切り離した asmdef にし、spec の判定はすべてここでテストする（spec FR-005）。Game 層は Rules の結果を描き、鳴らし、入力を渡すだけにする。

## Complexity Tracking

| 増える複雑さ | 必要な理由 | より単純な案を退けた理由 |
|-------------|-----------|------------------------|
| 3 つの asmdef（Rules / Game / Editor）＋テスト | ルールをエンジンなしでテストし、検証用メニューを本体から分ける | 1 つにまとめると EditMode テストが MonoBehaviour に依存する |
| 画面をコードで組み立てる | 外部アセットを使わず、シーンの YAML 差分を最小にする | シーンに手で UI を置くと unity-cli での組み立てが長く、差分も読みにくい |
