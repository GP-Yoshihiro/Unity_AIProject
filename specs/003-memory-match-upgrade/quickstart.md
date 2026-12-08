# Quickstart: バージョンアップの検証手順

## 前提

- Unity 6000.6.4f1 で `Assets/MemoryMatch/Scenes/MemoryMatch.unity` を開き、unity-cli bridge が接続済み
- 検証の前に `UseVerifySave`（`specs/001-memory-match/tools/mm.ps1`、research R10）で保存先を `verify_progress.txt` に替え、古いファイルを消す。プレイヤーの記録には触れない
- 001・002 の回帰では `unlockAll`=true、003 の解放の検証では false

## 1. 単体テスト（EditMode）

unity-cli でテストを実行する。001・002 の全テストと、003 で加えるテスト（GameClock / RunSession / ModeRules / Carry / RankingBook / InitialsInput / Achievements / Unlocks / SaveCodec / MenuUpgrade）が全件通ること。

## 2. 001・002 の回帰（SC-005）

`unlockAll`=true で `specs/001-memory-match/tools/verify_*.ps1` と `specs/002-memory-match-effects/tools/verify_presentation.ps1` を順に実行し、すべて OK になること。

## 3. 実証（AI プレイ、証跡は `evidence/` に保存）

名前は `contracts/game-interface.md`、保存の中身は `contracts/save-format.md` を参照。

| # | 操作 | 期待 |
|---|------|------|
| Q1 | 保存ファイルなしで起動し、メニューを上下に一周 | 選べるのは CLASSIC EASY・VS CPU・VS PLAYERS。TIME ATTACK などで `MenuLocked`=true、Space で開始しない（L1, L2） |
| Q2 | クラシック EASY をクリア | リザルト後に `Screen`=`Initials`。Space で確定 → `ToastLog` に `ACH:H01 NEW:Normal NEW:TimeAttack`、`Achieved` に H01・H12。`Unlocked` に Normal・TimeAttack |
| Q3 | Play を止めて再開 → ランキング画面で `Solo-EASY` | `RankingLines` に Q2 の記録。`Achieved` が保たれる（R6, SC-002） |
| Q4 | タイムアタック EASY をミス2回でクリア | 終了時の `Clock` ≈ 実時間（GO から）+10.0、差 0.1 秒以内（SC-003）。記録値はペナルティ込み |
| Q5 | 制限時間 EASY を開始し、6ペアそろえる | 成立ごとに `Clock` が +3.0。6ペア目の後 `EffectStep`=`StageClear`→`Deal`→`Ready` の間 `ClockRunning`=false、`Stage`=2。0 で `Phase`=GameOver、リザルトは TIME UP |
| Q6 | エンドレスでステージ3まで進め、ミスで終える | `Columns`×`Rows` が 4×3→4×4→6×4。`MissesLeft` がミスで1減り、クリアで+3（上限10）。0 で終了、記録に Stage |
| Q7 | 対CPU 2人を最後まで | 人間のスコアが `VsCpu-2` に入る。1位なら H10 |
| Q8 | 上位10件が埋まった区分で、10位と同じ値を出す | イニシャル入力が出ず、`RankingLines` は変わらない |
| Q9 | クラシックの途中で R、別のゲームの途中で Esc | `RankingLines`・`Achieved`・保存ファイルが変わらない（SC-006） |
| Q10 | 実績で解放したカード裏・テーブルをメニューで選んで遊ぶ | 見本と盤面が変わる。再起動後も `CardBack`・`TableColor` が保たれる |
| Q11 | 保存ファイルの中身を壊して起動 | メニューが出て遊べる。`Achieved` は空、`.bad` ファイルが残る（SC-007） |
| Q12 | イニシャル入力で任意の3文字を入れる | 30回以内のキーで確定できる（SC-004） |
| Q13 | 一番重い場面（エンドレス HARD 盤面でコンボ最大＋通知）で Stats を見る | 60 fps を保つ |

見た目（鍵の表示、ランキング・実績画面の読みやすさ、色の組み合わせ）は人間が目で確かめ、verification.md に記録する。
