# Verification: 神経衰弱 バージョンアップ

日付: 2026-12-08 ／ Unity 6000.6.4f1 ／ unity-cli 0.19.1（この PC に新規導入。公式リリースの SHA256 と一致を確認）

## 変更前の基準（T002）

| 項目 | 結果 |
|------|------|
| コンパイル | エラー 0 |
| EditMode テスト | 161/161 合格 |
| 001 の検証スクリプト（シード7） | verify_solo 20/20、verify_difficulty 18/18、verify_vs 11/11、verify_multi 7/7 → **56/56 OK** |
| 未実行 | verify_effects・verify_look（001）、verify_presentation（002）。1本あたり約10分かかるため、人間の指示（「テストは最小限で」）により打ち切り |

- この PC では Play 開始直後に押したキーを取りこぼし、最初の実行で verify_solo が NG になった。`mm.ps1` の `StartPlay` を「メニューが読めるまで待つ」に直して取り直した（検証側の修正。ゲームは変えていない）
- 001 の撮影は実行のたびに `specs/001-memory-match/evidence/` を上書きするため、実行後に `git restore` で戻した

## 方針の変更

- 人間の指示により、テストは最小限（Core の EditMode テストと、要所だけの AI プレイ）にして実装を優先する

## 実装（T004〜T056）

- Core の EditMode テスト（UT-25〜UT-34 と 001・002 の既存分）を先に置き、コンパイルエラー（Red）を確認してから実装した → **277/277 合格**
- 001・002 のテストの変更は次の3件だけ（いずれも仕様変更によるもので、確かめている振る舞いは同じ）
  - `MenuTests`・`MenuRowTests`: メニューに TIME ATTACK など3行と、RANKING など4行が入ったため、下キーを押す回数を新しい並びに合わせた
  - `SynthTests`: 効果音が16種から19種（Typing・Unlock・Locked）になったため、種類数の期待値を変えた
- 検証用に `mm.ps1` へ `UseVerifySave`（保存先 `verify_progress.txt`、`unlockAll`）を追加。`lib2.ps1` の `Menu` を新しい行番号に読み替えた

## AI プレイによる実証（`tools/verify_upgrade.ps1`、シード7）

**25/25 OK**（NG 0）。証跡は `evidence/`。

| 確認 | 結果 |
|------|------|
| L1/L2 記録なしの鍵（TIME ATTACK・NORMAL が鍵、Space で始まらない） | OK（`L2_locked.png`） |
| R3 クラシック EASY のクリア後にイニシャル入力（初期値 AAA、↑↓・←→） | OK（`R3_initials.png`） |
| H1/L3 H01・H12 達成、NORMAL・TIME ATTACK の解放と通知 | OK（`H1_toast.png`） |
| A1〜A4 タイムアタック（ミス5回で +25 秒、時計 78.8 / 実時間+ペナルティ 79.3、終了で停止、タイムで記録） | OK（`A3_result.png`）。差 0.5 秒は CLI の往復の遅れ |
| R6 Play を止めて再開しても実績・解放・ランキングが残る | OK |
| T1〜T4 制限時間（60 秒から、配り直し中は停止、ステージ2、0 秒で終了） | OK（`T3_redeal.png`） |
| N1〜N4 エンドレス（4×3→4×4→6×4、残りミスがミスで減りクリアで+3、0 で終了、ステージ付きで記録） | OK（`N1_stage3.png`, `R4_ranking.png`） |
| L4 カード裏・テーブルの切り替え | OK（`L4_look.png`） |
| FR-020 壊れた保存データでも起動、記録なし、`.bad` が残る | OK |

## 回帰（003 適用後）

| 項目 | 結果 |
|------|------|
| EditMode | 278/278（UT-28 に「止めている間は残り時間が減らない」を追加。既存の GameClock で最初から満たしていたため Green のまま） |
| 001 の検証（シード7、`UseVerifySave` 全解放） | verify_solo 20/20、verify_difficulty 18/18、verify_vs 11/11、verify_multi 7/7、verify_effects 12/12、verify_look 3/3 → **71/71 OK** |
| 002 の verify_presentation | 未完了（人間の指示で切りのいいところで終了） |
| T060 | 画像・音声ファイルの追加なし（003 の撮影を除く）、`Packages/manifest.json`・シーンの変更なし、`verify_progress.txt` は削除済み |

- 001 の verify_effects・verify_look と 002 の verify_presentation は、メニューを `Menu` を使わず下キーの回数で直接動かしていたため、新しい行番号（VS CPU=4、VS PLAYERS=5、BGM=10、SE=11）に直した。直す前は verify_effects の E3 が「未確認」、verify_look が NG 2 になっていた
- 途中で止めた検証の PowerShell がしばらく動き続け、次の検証と同時にキーを送ったとみられる回があった（verify_look が NG）。他の実行がないことを確かめてから取り直した値を上に記す

## 補足の実証（`tools/verify_abort.ps1`）

**6/6 OK**。途中の R・リザルト発表中の R・途中の Esc では、実績・ランキング・保存ファイルのいずれも変わらない（SC-006, FR-019）。イニシャル入力中の R は、今の文字（CAA）で確定・保存してからやり直す（R3）。

## 未実施・人間の確認事項

- 未実施: 002 の verify_presentation の再実行、H04（ノーミス）・H06〜H11 の実プレイ確認、上位10件が埋まった区分、性能計測（SC-004 相当）、SC-001 の通し確認
- 見た目（鍵の表示、ランキング・実績画面の読みやすさ、カード裏とテーブルの色の組み合わせ）は人間の目で確認してほしい
- spec.md の Assumptions（ペナルティ5秒、エンドレスの残りミス10・回復3、実績 H01〜H12 の内容、対戦の記録の範囲、記録の消去なし）を再提示する
