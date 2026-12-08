# Contract: 操作とCLIで読める状態

## キー操作

| 場面 | キー | 動作 |
|------|------|------|
| メニュー | ↑↓ | 行の移動（CLASSIC / TIME ATTACK / TIME LIMIT / ENDLESS / VS CPU / VS PLAYERS / RANKING / ACHIEVEMENTS / CARD BACK / TABLE / BGM / SE） |
| メニュー | ←→ | 1人用: 難易度（エンドレスはなし）／対戦: 人数／カード裏・テーブル: 解放済みの中で切り替え／BGM・SE: 音量 |
| メニュー | Space | モードの行: 開始（未解放なら鳴るだけ）／RANKING・ACHIEVEMENTS: その画面へ。そのほかの行では、002 と同じく選んでいるモードで開始 |
| ランキング | ←→ / Esc | 区分の切り替え（16区分を巡回）／メニューへ |
| 実績一覧 | ↑↓ / Esc | スクロール／メニューへ |
| イニシャル入力 | ←→ / ↑↓ / Space | 文字の位置／文字（A〜Z 循環）／確定 |
| イニシャル入力 | R / Esc | 今の文字で確定してから、やり直し／メニューへ |
| ゲーム | 001・002 と同じ | |

## CLI で読む名前（`Game` / `MemoryGame`）

001・002 の名前は**意味も形式も変えない**（クラシックの `Mode` は `Solo`、`MissLimit` は盤面の上限）。以下を加える。

| 名前 | 型 | 内容 |
|------|----|------|
| `Screen` | string | `Menu` / `Game` / `Initials` / `Ranking` / `Achievements` |
| `MenuLocked` | bool | メニューで選んでいるモード・難易度が未解放か |
| `Clock` | string | 時間を使うモードの表示値（例 `12.3`）。それ以外は空 |
| `ClockRunning` | bool | 時計が進んでいるか |
| `Stage` | int | 盤面の番号（エンドレスのステージ） |
| `MissesLeft` | int | エンドレスの残りミス。それ以外は -1 |
| `TotalPairs` | int | 全盤面の成立ペア合計 |
| `Best` | string | 現在の区分の1位の値（なければ空。タイムは `28.7` 形式） |
| `NewRecord` | bool | 終了したゲームで1位を更新したか |
| `Initials` | string | 入力中の3文字（入力中でなければ空） |
| `InitialsFor` | string | 入力中のプレイヤー名（`P1` など） |
| `RankingCategory` | string | ランキング画面の区分キー |
| `RankingLines` | string | その区分の行（`1 KOY 287 0 2026-12-08` を ` / ` で連結。空き順位は含めない） |
| `Achieved` | string | 達成済み Id（空白区切り。例 `H01 H05`） |
| `Unlocked` | string | 解放済みのもの（`Normal TimeAttack Blue ...`） |
| `ToastLog` | string | 起動後に出した通知（`ACH:H01 NEW:Normal NEW:TimeAttack RECORD` を空白区切り） |
| `CardBack` / `TableColor` | string | 選択中の見た目 |
| `SaveFile` | string | 保存先のフルパス |

## 検証用の設定（シリアライズ値。Edit Mode で設定し、シーンは保存しない）

| 名前 | 既定 | 用途 |
|------|------|------|
| `saveFileName` | `memorymatch_progress.txt` | 検証では `verify_progress.txt` |
| `unlockAll` | false | true なら全解放として扱う（保存しない）。001・002 の回帰用 |
