# Data Model: 神経衰弱 演出強化

すべて Core（`MemoryMatch.Core`、Unity 参照なし）に置き、EditMode でテストする。表示側（Unity 層）は値を読んで描くだけにする。

## Timeline（待ち演出の並び）

| 項目 | 内容 |
|------|------|
| Steps | 名前と長さ（秒）の並び。例: `Fade`(0.4) → `Deal`(枚数×0.05、上限2.6) → `Ready`(1.2) → `Banner`(0.9) |
| Current | 今の手順の名前。終わっていれば空 |
| ProgressOf(name) | その手順の進み具合 0〜1（未開始は0、終了は1） |
| IsRunning | 手順が残っているか（= 待ち演出中） |

- `Play(steps)`: 置き換えて先頭から始める
- `Append(steps)`: 進行中の手順の後ろに足す（何も進んでいなければすぐ始める）。めくりの後の手番の帯、リザルトの発表に使う
- `Advance(dt)`: 時間を進める。余った時間は次の手順へ繰り越す
- `Skip()`: すべての手順を進み具合1にして終える
- `Clear()`: 何もせずに空にする（R／Esc 用）
- `Completed(name)`: その名前の手順がいくつ終わったか（リザルトの何項目目まで出したかに使う）
- 予定にない手順の `ProgressOf` は1（終わったものとして最終状態を描く）

## InputGate（入力の振り分け）

入力 `GateKey`（Arrow, Space, Restart, Escape）と `blocking` から `GateAction` を返す。

| blocking | Arrow | Space | Restart | Escape |
|----------|-------|-------|---------|--------|
| false | Pass | Pass | Pass | Pass |
| true | Ignore | Skip | Pass | Pass |

## CountUp（数え上げ）

| 項目 | 内容 |
|------|------|
| Shown | 表示中の値（整数） |
| Target | 目標値 |
| Rising | 直近の変化が増加か（枠を弾ませる判定） |

- `SetTarget(v)`: 目標を変える。差の大きさによらず 0.5 秒で追いつく速さにする
- `Advance(dt)`: Shown を Target へ近づける。行き過ぎない。減るときは数え下げる
- `Snap()`: 即座に Target にする（R／開始時）

## ResultScript（リザルトの発表順）

- ソロ: 行 = [見出し（CLEAR! / GAME OVER）, PAIRS a/b, MISS a/b, SCORE n]
- 対戦: まとまり = 順位ごとのプレイヤー集合。順位の**大きい（下位）方から**並べ、1位のまとまりが最後。全員同点なら1まとまり
- `Celebrate`: ソロのクリア、または1位のまとまりに人間（CPU 以外）が含まれる
- 何項目目まで出したかは ResultScript では持たず、Timeline の `Reveal` 手順（項目数ぶん）の進み具合で決まる。Space の Skip で全項目が出る

## VolumeSettings（音量）

| 項目 | 範囲 | 初期値 |
|------|------|--------|
| Bgm | 0〜10 | 5 |
| Se | 0〜10 | 7 |

- `Change(row, dx)`: 範囲内に丸める
- `Gain(level)` = (level/10)²（0 なら完全に無音）

## MenuState（拡張）

- `Row`: Mode / Bgm / Se。上下は [Solo, VsCpu, VsHuman, Bgm, Se] の1本の並びを端で止まりながら動く
- Mode の行にいる間だけ `Mode` が変わる。Bgm／Se 行の左右は VolumeSettings を変える（Mode・難易度・人数は変えない）
- 001 の既存の振る舞い（Mode の上下と端、左右での難易度・人数）は変えない

## SoundId と Synth

`SoundId`: Cursor, Flip, TurnBack, Deal, Match, Miss, Turn, Ready, Go, Tick, Reveal, Win, Lose, MenuMove, MenuSelect, VolumeCheck

- `Synth.Render(id, level, sampleRate)`: float[]（-1〜1、長さ2秒以内）。Match は level（1〜5）が上がるほど基本の音程が高く（ド・レ・ミ・ソ・高いド）、3以上で和音が重なる
- `Synth.MatchBaseFrequency(level)` / `Synth.MatchVoices(level)`: 成立音の基音と同時に鳴る音の数（テスト用に公開）
- `JazzLoop.Render(sampleRate)`: 16小節のループ（-1〜1）。先頭と末尾の振幅は小さい（継ぎ目のクリック防止）

## 状態の流れ（待ち演出）

```text
Menu ─Space→ [Fade → Deal → Ready → Banner*] → 操作可能
操作可能 ─Space(めくる/戻す)→ [Flip] → 操作可能
ミスで手番交代 → [Flip(戻す) → Banner*] → 操作可能
終了 → [Reveal(項目ごと)] → (Celebrate なら祭り演出) → R のみ有効
Esc → [Fade] → Menu          * Banner は対戦のみ
どこでも: Space → Skip（全手順を終える）, R/Esc → Clear してから既存の動作
```
