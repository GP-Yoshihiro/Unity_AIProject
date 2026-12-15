# 残り作業: 神経衰弱 作り直し

更新: 2026-12-15（ブランチ `20261215-memory-match-rebuild`）

## 1. 全コンテンツの通し確認（未実行）

`tools/verify_all.sh` を書いたが、まだ実行していない。

- 記録のない状態から始め、解放の順に 16 区分（クラシック／タイムアタック／制限時間 × EASY・NORMAL・HARD、エンドレス、対CPU・対人 × 2〜4 人）をすべて最後まで遊ぶ
- 確かめる内容: 12 の実績がすべて達成されること、カード裏 4 種・テーブル 4 色をすべて選べてゲーム中に反映されること、16 区分すべてにランキングの記録が入ること、ゲームのエラーが 0 件であること
- 実行: Editor を開いた状態で `specs/004-memory-match-rebuild/tools/verify_all.sh`（制限時間の時間切れを 3 回待つので 30〜40 分かかる）
- 失敗したら、アプリとスクリプトのどちらの誤りかを切り分けてから直す（これまでの FAIL の多くはスクリプト側だった）

## 2. 実キーボードでの操作（人間の確認が必要）

- 自動操作の環境からは、OS のキー入力（SendKeys・keybd_event）が Unity に届かなかった。マウスの移動も Input System に届いていない。このため、本物のキーを押す確認はできていない
- 代わりに確かめたこと:
  - Editor を再起動した通常の状態では、Input System に実キーボード（`Keyboard`）がある
  - その実キーボードのデバイスに、通常の入力イベントとしてキーを積むと、ゲームが反応する（`tools/mm.sh` の `realkey`）
  - 念のため、旧 Input Manager（Active Input Handling = Both）からも読むようにした（Keys.cs）
- **お願い**: Play して、Game ビューをクリックしてから、矢印・Space・R・Esc でメニュー操作と 1 ゲームを試してください

## 3. 注意（作業環境）

- unity-cli ブリッジ自身の EditMode テスト（`UnityCliBridge.Tests.InputSystemHandlerTests`）を流すと、Editor の Input System から実キーボードとマウスが削除される。テストは `tools/run_tests.sh`（`MemoryMatch.Tests` だけを実行）で流すこと
- キーが効かなくなったら Editor を再起動すると戻る（Play 中に `probe input` で `devices=Keyboard/Mouse/...` を確認できる）
- Game ビューの解像度は `PlayModeWindow.SetCustomRenderingResolution` では切り替わらないことがあった。`tools/setres.cs.txt`（GameViewSizes をリフレクションで操作）を使う

## 4. 見た目の点検の範囲

- ゲーム画面のカードの並びは、5 つの解像度（1920×1080, 1280×720, 1440×1080, 1280×800, 2560×1080）× 5 つの盤面（4×3, 4×4, 6×4, 13×4 の対CPU 4 人, 13×4 の対人 2 人）で自動点検し、すべて OK（`tools/verify_layout.sh`）
- メニュー・ランキング・実績の画面は 1920×1080 でしか見ていない。Canvas は「Expand」に変えたので、1920×1080 の配置はどの縦横比でも画面に収まるはず。ただし、他の解像度の撮影による確認は未実施

## 5. 人間のレビュー

- BGM と効果音の試聴（曲調・音量のバランス）
- 見た目の好み（カード・テーブル・演出の派手さ）
- `specs/004-memory-match-rebuild/spec.md` と `specs/inherited/` の全文レビュー

## 6. その他

- `evidence/` の PNG は合計 30MB 以上ある。容量が気になる場合は Git LFS にするか、代表的な画像だけ残す
