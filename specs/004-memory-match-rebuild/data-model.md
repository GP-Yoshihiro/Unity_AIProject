# Data Model: 神経衰弱 作り直し

spec の Key Entities を Rules 層の型に対応させる。すべてエンジン非依存。

## カード

| 型 | フィールド | 規則 |
|----|-----------|------|
| `Face` | `PairKey`（ペア判定の鍵）, `Suit`（-1=絵柄カード / 0♠ 1♥ 2♦ 3♣）, `Rank`（トランプ 1〜13、絵柄カードは絵柄番号 0〜11） | 1人用: 同じ絵柄番号がペア。対戦: 同じ数字がペア（スートは問わない, 001-B8） |
| `Card` | `Face`, `State`（Down / Up / Matched）, `Owner`（-1 または席番号） | Matched は以後めくれない（001-M4） |
| `Layout` | `Cols`, `Rows`, `Count` | EASY 4×3、NORMAL 4×4、HARD 6×4、トランプ 13×4 |
| `Dealer` | — | `DealSymbols(pairs, rng)`, `DealTrump(rng)`。Fisher–Yates |
| `SeedSource` | `Random` | アプリ起動ごとに 1 つ。固定シード可（research R3） |

## 対局

`MatchGame` — 1 枚の盤面上の手番と判定。

| フィールド | 内容 |
|-----------|------|
| `Cards`, `Layout` | 盤面 |
| `Cursor`（x, y） | 左上から、端で停止 |
| `First`, `Second` | めくった位置（-1 は未選択） |
| `HidePending` | ミスの 2 枚を次の Space で戻す待ち |
| `Seats[]` | 席ごとの `Name`, `IsCpu`, `Score`, `Pairs`, `Combo`, `MaxCombo`, `Misses` |
| `Turn` | 手番の席（1 人用は常に 0） |
| `Phase` | Playing / BoardComplete / Ended |
| `MissLimit` | null なら上限なし |

状態遷移（Press）:

```text
Playing, HidePending → 2 枚を Down に戻す、Turn を次へ（対戦）、HidePending=false   [Space は戻すだけ]
Playing, カーソルが Down → Up にする
   First 未選択 → First=ここ
   First 選択済 → Second=ここ、判定:
      同じ PairKey → 2 枚 Matched・Owner=Turn、Combo+1、Score+=100×min(Combo,5)、Pairs+1
                     全部 Matched → Phase=BoardComplete（対戦・クラシックは Ended）
      違う         → Misses+1、Score=max(0,Score−10)、Combo=0
                     MissLimit に達した → Phase=Ended（2 枚は表のまま）
                     それ以外 → HidePending=true
Playing, カーソルが Up / Matched → 何もしない
Ended → 何もしない（R は外側で扱う）
```

出力は `GameEvent` の並び: `Flipped(i)`, `Matched(i, j, seat, combo, gained)`, `Missed(i, j, seat)`, `Hidden(i, j)`, `TurnChanged(seat)`, `BoardComplete`, `Ended`。

`Standings.Rank(scores)` — 高い順。同点は同順位（1,1,3 の方式）。

`CpuPlayer` — `Observe(index, face)`（直近 4 件の待ち行列）、`Forget(index)`（成立時）、`ChooseFirst`, `ChooseSecond`（research R4）。

## モードと進行

| 型 | 内容 |
|----|------|
| `RunMode` | Classic, TimeAttack, TimeLimit, Endless, VsCpu, VsHuman |
| `Difficulty` | Easy, Normal, Hard |
| `RunConfig` | Mode, Difficulty, Players（2〜4） |
| `RunSession` | `Game`（現在の MatchGame）、`ClockRunning`、`Elapsed`、`Penalty`、`Remaining`、`Stage`、`MissesLeft`、`TotalPairs`、`PerfectBoard`、`Finished`。`Tick(dt)`、`Press()`、`Move()`、`StartBoard()`（配り直し） |
| `PlayResult` | Mode, Difficulty, Players, Score（席ごと）, Ranks, Time, Misses, TotalPairs, MaxCombo, Stage, Cleared, PerfectBoard, HumanSeats |

モードごとの規則:

| モード | 盤面 | 終わり | 時間 |
|--------|------|--------|------|
| Classic | 難易度の Layout | 全成立=クリア / ミス上限（5/10/20）=ゲームオーバー | なし |
| TimeAttack | 難易度の Layout | 全成立 | Elapsed は GO から進む。ミスごと Penalty+5 |
| TimeLimit | 難易度の Layout、全成立で同じ Layout を配り直し | Remaining≤0 | Remaining=60、成立ごと +3。配り直しと READY/GO の間は停止 |
| Endless | Stage1=4×3, 2=4×4, 3以降=6×4 | MissesLeft=0 | なし。クリアで MissesLeft=min(10, +3) |
| VsCpu / VsHuman | トランプ 13×4 | 全 26 ペア取得 | なし |

## 記録

| 型 | フィールド |
|----|-----------|
| `Category` | `Key`（例 `classic-easy`, `ta-normal`, `tl-hard`, `endless`, `vscpu-3`, `vshuman-4`）、`Label`、`IsTime`（タイムは小さいほど上位） |
| `RecordEntry` | `Initials`（3 文字 A〜Z）、`Value`（スコア、またはタイムの 1/10 秒単位の整数）、`Stage`（エンドレスのみ）、`Misses`、`Date`（yyyy-MM-dd） |
| `RankingTable` | 区分ごと最大 10 件。`WouldEnter(value)`、`Insert(entry) → 順位`。同値は後から来た記録が下（003-R1） |
| `Achievement` | `Id`（H01〜H12）、`Name`、`Condition`、`Unlocks`（解放するもの）、`AchievedOn`（日付または空） |
| `UnlockItem` | Normal, Hard, TimeAttack, TimeLimit, Endless, BackBlue, BackGold, BackBlack, TableRed, TableBlue, TablePurple（初期: EASY・クラシック・対戦・赤・緑） |
| `Progress` | `Rankings`（区分→表）、`Achieved`（Id→日付）、`LastInitials`、`CardBack`、`Table` |

`Achievements.Evaluate(result, progress, today) → 新たに達成した Id の並び`（既に達成済みは返さない, 003-H3）。H12 はイニシャル登録の後に別に評価する。

## メニューと入力

| 型 | 内容 |
|----|------|
| `MenuModel` | 行: クラシック, タイムアタック, 制限時間, エンドレス, 対CPU, 対人, ランキング, 実績, カード裏, テーブル, BGM, SE。上下は端で停止。左右は行ごと（難易度 / 人数 2〜4 / 見た目は解放済みのみ循環なし / 音量 0〜10）。`Confirm()` → 開始する RunConfig、画面遷移、または「決定できない」 |
| `InitialsEntry` | 3 文字、位置 0〜2、上下で循環（research R10）、`Confirm()` |
| `KeyRepeat` | 押し続けの連続入力（0.35 秒後、0.06 秒ごと） |
| `Volume` | 0〜10、`Gain = (v/10)²` |

## 演出の数値

| 型 | 内容 |
|----|------|
| `ComboTier` | `Tier(n)=min(n,5)`、粒数・文字倍率・揺れ・閃光（research R6） |
| `CountUp` | 開始値・目標値・経過から表示値（0.4 秒、整数） |
| `Timings` | research R5 の時間の定数 |
