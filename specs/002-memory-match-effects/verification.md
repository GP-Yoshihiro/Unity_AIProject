# Verification: 神経衰弱 演出強化

日付: 2026-12-01 ／ Unity 6000.6.4f1 ／ unity-cli・Bridge 0.19.1（unity-cli は本作業で `~/.unity/tools/unity-cli/win-x64/` に導入。GitHub Release の SHA256 と一致を確認）

## 変更前の基準（T002）

| 項目 | 結果 |
|------|------|
| コンパイル | エラー 0 |
| EditMode テスト | 77/77 合格（失敗0・スキップ0、runId 照合済み） |
| 001 の検証スクリプト（シード7） | verify_solo 20/20、verify_difficulty 18/18、verify_vs 11/11、verify_multi 7/7、verify_effects 12/12、verify_look 3/3 → **71/71 OK** |

- 001 の検証は `UseSeed 7` を先に行う前提（001 verification.md の再実行手順）。最初にシードなしで流した回は FR-07・M5 が NG になったため中断し、シード7で取り直した
- 001 の一部スクリプトは撮影名にタグを付けないため、実行のたびに `specs/001-memory-match/evidence/` を上書きする。回帰の実行後は `git restore` で戻している

## Phase 2: 待ち演出の仕組み（T003〜T009）

- UT-17（Timeline 11件）・UT-18（InputGate 8件）: 先にテストを置いてコンパイルエラー（Red）を確認 → 実装して **96/96 合格**
- MemoryGame に Timeline / InputGate を組み込み、CLI 用に `Blocking` `EffectStep` を追加。001 の `mm.ps1` の `Key` と `lib2.ps1` の `FastKey` を「`Blocking` が false になるまで待ってから押す」に変更（`WaitIdle`）
- チェックポイント: verify_solo 20/20 OK（見た目は 001 のまま）

## US1: カードの手応え（T010〜T014）

| # | 確認 | 結果 | 証跡 |
|---|------|------|------|
| F1 | 対CPU（52枚）で開始 → `EffectStep`=Deal、2.62秒で `Blocking`=false、52枚すべて裏 | OK | evidence/F1_deal.png（山から1枚ずつ並ぶ途中） |
| F6 | R の直後（`EffectStep`=Deal）に Space → 次の取得で `Blocking`=false、52枚とも裏、Phase=PickFirst（めくっていない） | OK | — |
| F2 | 1枚めくる → `EffectStep`=Flip、0.5秒以内（CLI 往復込み）に解除。ルールは即座に PickSecond | OK | evidence/F2_flip.png（幅が縮んだ途中、裏のまま） |
| F4 | 対CPU で成立 → 2枚が表のまま持ち主表示（P1）、得点枠が更新 | OK | evidence/F4_collect.png |
| F5 | ソロで成立 → 写しが SCORE 枠へ飛び縮む | OK | evidence/F5_collect_solo.png |

- 撮影は1回に0.5秒以上かかり、めくり（0.24秒）と写しの飛行（0.45秒）の途中を通常の速さでは撮れない。F2・F5 の撮影のときだけ `Time.timeScale` を 0.05〜0.1 に下げ、撮影後に1へ戻した（ルールの状態には触れていない）

## US2: 区切りと結果（T015〜T025）

- UT-19（CountUp 7件）・UT-20（ResultScript 7件）: Red（コンパイルエラー）を確認 → 実装して 110/110 合格
- 実証は `tools/verify_presentation.ps1`（シード7。001 の `mm.ps1`・`lib2.ps1` を読み込む）

| # | 確認 | 結果 | 証跡 |
|---|------|------|------|
| U1/U2 | ソロ開始: Fade→Deal→READY の順、2.3秒で操作可能 | OK | evidence/U1_fade.png, U2_ready.png |
| U3 | 対CPU 開始: Fade→Deal→Ready→Banner（5.0秒）。ミスで交代すると「CPU2 のターン」の帯 | OK | evidence/U3_banner_first.png, U3_banner.png |
| U4 | 成立後、得点枠の表示（`ShownScores`）が数え上がって `Scores` と一致 | OK | — |
| U5 | ソロのゲームオーバー/クリア: 1項目ずつ出て 4/4。盤面の下の帯に1行で収まる | OK | evidence/U5_solo_result.png |
| U6 | 対戦: 下位（2位）から発表し、1位を大きく最後に | OK | evidence/U6_versus_result_partial.png, U7_celebration_versus.png |
| U7 | ソロのクリア・対人の1位で祭り演出（紙吹雪、残ったカードが順に光る） | OK | evidence/U7_celebration_solo.png, U7_celebration_versus.png |
| U8 | ソロのゲームオーバー・CPU だけが1位（0 対 2230）では祭り演出なし、盤面を暗く | OK | evidence/U8_dim.png, U6_versus_result_cpu.png |
| U9 | 配る途中の R、祭り演出中の R は即座に止めて配り直し。Esc は暗転してメニュー | OK | — |
| Edge | めくり回転中の Space は飛ばすだけで2枚目をめくらない | OK | — |

- 不具合と修正: ソロのリザルトが帯の幅を超えて2行に折り返していた → 折り返しなし・文字26・区切りを短くして1行に（再実行で OK）
- 検証側の修正: 回転（0.24秒）は CLI の往復より短く、手順名を読めないことがあった → この確認の間だけ `Time.timeScale` を 0.2 にする。クリアの確認は「R 後の2番目の配置」でないと覚えた配置と合わなかった → R を押してから行う
- FR-018（メリハリ）: 配る・めくる・帯・数え上げは揺れ・閃光なし（コードで確認）。祭り演出は紙吹雪200枚・約3.2秒で、コンボ最大段階（粒150・ポップアップ1.6秒）より大きく長い。カードの光は1枚につき1回だけ

## US3: 音（T026〜T037）

- UT-21（Synth）・UT-22（JazzLoop）・UT-23（Volume）・UT-24（MenuRow）: Red を確認 → 実装して **161/161 合格**（001 の MenuTests は変更なしで合格）
- `MemoryGame.cs` は US2 の組み込み（T023）と US3 のメニュー・音の組み込み（T035, T036）を同じファイルで一度に行った（tasks.md の「並行しない」に従い、順に書いて一度に置いた）
- 音の合成時間: 250 ms（効果音20種＋BGM。起動時に1回）

| # | 確認 | 結果 | 証跡 |
|---|------|------|------|
| S4 | メニュー: 下3回で BGM 行、右で +1／SE 行で左で -1、モードは VsHuman のまま | OK | evidence/S4_menu_volume.png |
| S5 | Play を止めて再開しても音量が保たれる（PlayerPrefs） | OK | — |
| S3 | `BgmPlaying`=true | OK | — |
| S1 | 鳴った種類: 対人の Play で14種、残り2種（Lose・VolumeCheck）はソロのゲームオーバーとメニューの Play で発生 → 16種すべて | OK | — |
| S1 | SE=0 でゲームを遊んでも `SoundCounts` が増えない | OK | — |
| S6 | `*.wav` `*.ogg` `*.mp3` `*.aiff` `*.flac` は 0 件。`Packages/` の変更なし。シーンファイルの変更なし | OK | — |

- 不具合と修正: メニューに BGM・SE の行を足したら SE 行が枠からはみ出した → 実行時に枠を 404 に広げ、文字を 34 に（シーンは変えない）
- **BGM の変更（I-11）**: 実装途中に「もう少し明るめでクラシカルに。ブラックジャックで流れそうな大人な雰囲気」と指示があり、長調中心・104 BPM・ベル風の旋律・ピアノ風の分散和音・前半2拍／後半ウォーキングのベースに作り直した。UT-22 の期待値（BPM）を 96→104 に変更。合成時間が 456 ms に増えたため包絡線の計算を軽くして 250 ms に

## Polish（T038〜T042）

### 回帰（T038, SC-005）

| 項目 | 結果 |
|------|------|
| EditMode テスト | **161/161 合格**（001 の 77 件＋002 の 84 件） |
| 001 の検証スクリプト（シード7） | verify_solo 20/20、verify_difficulty 18/18、verify_vs 11/11、verify_multi 7/7、verify_effects 12/12、verify_look 3/3 → **71/71 OK**（変更前の基準と同じ） |

- 1回目の実行で verify_effects が 7 件 NG になった。原因は検証側: T008 で `mm.ps1` に足した `WaitIdle` と、verify_effects が自前で定義する同名の `WaitIdle`（コンボ演出の終わりを待つ）がぶつかり、待ち演出（Flip）を待たずにキーを送っていた。加えて verify_effects は2か所で Space を直接送っており、めくりの回転中に届くと「飛ばす」として使われた。`mm.ps1` 側を `WaitUnblocked` に改名し、その2か所の直前に `WaitUnblocked` を入れて再実行 → 12/12 OK。ゲーム側の変更はなし

### 時間と性能（T040, SC-001〜004）

| 項目 | 基準 | 結果 |
|------|------|------|
| めくりの回転 | 0.3秒以内 | 0.24秒（定数 `CardView.FlipSeconds`）。実測でも Flip の解除を確認 |
| 配る（52枚） | 3秒以内 | 2.6秒（定数）。実測: Fade 0.4＋Deal＋Ready＋Banner で 5.02秒 ＝ 0.4+2.6+1.2+0.9 と一致 |
| READY/GO | 1.5秒以内 | 1.2秒 |
| 手番の帯 | 1秒以内 | 0.9秒 |
| Space で飛ばす | 次のフレームで操作可能 | Space の直後の取得で `Blocking`=false（F6・U9） |
| 音の合成 | 0.5秒以内 | 250 ms |
| フレームレート | 60 fps を保つ | `tools/measure_perf.ps1`: ソロを全連続でクリア（6連続＝最大段階）した直後にリザルトを飛ばし、祭り演出を重ねて 2.5 秒間測定。3回の最小値 **44 / 335 / 375 fps**（平均 620 / 662 / 748）。待機時は 966〜1,067 以上 |

- 1回目の 44 fps は1サンプルだけで、2回目・3回目では再現しなかった（最初の祭り演出の1フレームだけ重い可能性）。測定は Eval の往復のため 2.5 秒で 8〜10 サンプルと粗い。Editor の Game View での値で、ビルドでは測っていない

### 人間に確かめてほしいこと（T041）

1. **BGM**: 明るめでクラシカルな、ブラックジャックで流れそうな大人の雰囲気になっているか（I-11）。音量の初期値（BGM 5、SE 7）が適当か
2. **効果音**: うるさくないか。特にコンボの成立音が段階ごとに上がっていく感じ、クリア時のファンファーレ
3. **メリハリ**: 普段（配る・めくる・帯）は控えめ、コンボ・クリア・勝利で派手、の差が十分か。紙吹雪の量や長さ
4. spec.md の Assumptions（AI が補った事項）の再確認: めくりの回転中（0.24秒）は操作を受け付けない／ソロのリザルト項目は PAIRS・MISS・SCORE／手番の帯はミスでの交代と最初の手番だけ

### 片付け（T042）

- Play 停止、押されたままのキーなし、シーンは保存済みで未変更（`isDirty`=false。部品はすべて実行時に作るためシーンファイルの差分なし）
- `ProjectSettings/ProjectAuditorSettings.asset` は Unity が改行コードだけを書き換えたもので、内容の変更はない（コミットしない）
