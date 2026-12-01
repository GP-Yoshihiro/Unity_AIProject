# Contract: 操作とCLIで読める状態

## キー操作

| 場面 | キー | 動作 |
|------|------|------|
| メニュー | ↑↓ | 行の移動（SOLO / VS CPU / VS PLAYERS / BGM / SE） |
| メニュー | ←→ | モードの行: 難易度・人数（001 と同じ）／BGM・SE の行: 音量 0〜10 |
| メニュー | Space | 選んでいるモードで開始（どの行からでも） |
| ゲーム | ←→↑↓ / Space | 001 と同じ。ただし待ち演出中は無視 |
| 待ち演出中 | Space | 演出を最後まで飛ばす（めくり・戻しには使わない） |
| いつでも | R | 演出を止めてやり直し（001 と同じ） |
| いつでも | Esc | 演出を止めてメニューへ（暗転の切り替えつき） |

## CLI で読む名前（`Game` / `MemoryGame`）

001 の名前（`Phase` `Mode` `Cards` `Scores` `Result` など）は**意味も形式も変えない**。以下を加える。

| 名前 | 型 | 内容 |
|------|----|------|
| `Blocking` | bool | 待ち演出中か。検証は false になるのを待ってから次のキーを押す |
| `EffectStep` | string | 進行中の待ち演出の名前（`Fade` `Deal` `Ready` `Banner` `Flip` `Reveal`）。なければ空 |
| `MenuRow` | string | `Mode` / `Bgm` / `Se` |
| `BgmVolume` / `SeVolume` | int | 0〜10 |
| `ShownScores` | string | 得点枠に表示中の値（空白区切り）。数え上げが終われば `Scores` と一致 |
| `ResultRevealed` | string | リザルトで出した数 / 全数（例 `2/4`） |
| `Celebrating` | bool | 祭り演出中か |
| `SoundCounts` | string | 起動後に鳴らした回数（`Flip=3 Match=1 ...`）。音量0で鳴らさなかったものは数えない |
| `BgmPlaying` | bool | BGM を再生中か（音量0なら false） |
