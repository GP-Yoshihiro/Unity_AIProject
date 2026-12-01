# Quickstart: 演出強化の検証手順

## 前提

- Unity 6000.6.4f1 で `Assets/MemoryMatch/Scenes/MemoryMatch.unity` を開き、unity-cli bridge が接続済み
- 001 の検証スクリプト（`specs/001-memory-match/tools/`）が `Blocking` を待つよう更新済み（research R11）

## 1. 単体テスト（EditMode）

unity-cli でテストを実行する。001 の全テストと、002 で加えるテスト（Timeline / InputGate / CountUp / ResultScript / VolumeSettings / MenuState の行 / Synth / JazzLoop）が全件通ること。

## 2. 001 の回帰

`specs/001-memory-match/tools/verify_*.ps1` を順に実行し、すべて OK になること（SC-005）。

## 3. 演出の実証（AI プレイ、証跡は `evidence/` に保存）

| # | 操作 | 期待（`contracts/game-interface.md` の名前で確認） |
|---|------|------|
| Q1 | メニューで Space | `EffectStep` が `Fade`→`Deal`→`Ready` と進み、3〜4秒で `Blocking`=false。配る途中・READY の画面を撮る |
| Q2 | 開始直後に Space | 次のフレームで `Blocking`=false、`Cards` は全部 `--`（めくれていない） |
| Q3 | 1枚めくる | `EffectStep`=`Flip` の間に撮ると幅が縮んだカード。0.3秒以内に `Blocking`=false |
| Q4 | 成立させる | `ShownScores` が数え上がって `Scores` と一致。写しが得点枠に飛ぶ画面を撮る |
| Q5 | 対CPUでミスする | 戻した後 `EffectStep`=`Banner`（「CPU 2 のターン」の帯）。帯が消えてから CPU が動く |
| Q6 | ソロでクリア／ゲームオーバー | `ResultRevealed` が 1/4→4/4 と増える。クリアは `Celebrating`=true、ゲームオーバーは false |
| Q7 | 対人戦を最後まで | 下位から順に発表され、1位が最後。`Celebrating`=true |
| Q8 | 対CPUで CPU だけが1位 | `Celebrating`=false |
| Q9 | 演出中に R / Esc | 即座に止まり、001 と同じやり直し／メニュー |
| Q10 | メニューで BGM・SE を変える → Esc でメニューに戻る → Play を止めて再開 | `BgmVolume`・`SeVolume` が保たれる。SE を0にして一通り遊ぶと `SoundCounts` が増えない |
| Q11 | 一通り遊ぶ | `SoundCounts` に S1 の全種類が1回以上ある。`BgmPlaying`=true |
| Q12 | プロジェクトを検索 | `*.wav` `*.ogg` `*.mp3` が1つもない（SC-007） |
| Q13 | コンボ5段階＋祭り演出が重なる場面で Profiler／Stats を見る | 60 fps を保つ（SC-004） |

音の聞こえ方（明るめでクラシカルな大人の雰囲気か、うるさくないか）は人間が耳で確かめ、verification.md に記録する。
