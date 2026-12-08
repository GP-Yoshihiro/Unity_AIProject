# Data Model: 神経衰弱 バージョンアップ

001・002 の data-model に以下を加える。すべて Core（Unity 非依存）。

## GameMode（変更）

`Solo`（クラシック。名前は 001 のまま）/ `TimeAttack` / `TimeLimit` / `Endless` / `VsCpu` / `VsHuman`

## MenuRow（変更）

`Mode` / `Ranking` / `Achievements` / `CardBack` / `Table` / `Bgm` / `Se`。上下はモード6行に続けてこの順の1本の並び。

| 行 | 左右 | Space |
|----|------|-------|
| Mode（1人用4つ） | 難易度（解放済みだけでなく全3つを巡り、未解放なら鍵を表示。エンドレスは変化なし） | 解放済みなら開始、未解放なら Locked 音 |
| Mode（対戦2つ） | 人数 2〜4 | 開始 |
| Ranking / Achievements | なし | その画面を開く |
| CardBack / Table | 解放済みの中で切り替え（端で止まる） | なし |
| Bgm / Se | 002 のとおり | なし |

- `IsLocked`: 選んでいるモードまたは難易度が未解放か。`LockReason`: 解放条件の文
- エンドレスは難易度を持たない（盤面は RunSession が決める）

## ModeRules（新規）

| モード | 時計 | ミス上限 | 盤面クリア時 | 競う値 |
|--------|------|---------|-------------|--------|
| Solo | なし | Spec の値 | 終了（CLEAR） | スコア↑ |
| TimeAttack | 経過（+5秒/ミス） | 0（なし） | 終了（CLEAR） | タイム↓ |
| TimeLimit | 残り60秒（+3秒/成立） | 0（なし） | 同じ Spec で続行 | スコア↑ |
| Endless | なし | 残りミス（初期10） | 次ステージで続行（残りミス+3、上限10） | スコア↑ |
| VsCpu / VsHuman | なし | 0（Trump） | 終了（順位） | スコア↑ |

- 定数: `TimeAttackPenalty = 5`, `TimeLimitStart = 60`, `TimeLimitBonus = 3`, `EndlessMisses = 10`, `EndlessRecover = 3`
- `PausedSteps = { "Fade", "Deal", "Ready", "StageClear" }`

## GameClock（新規）

| フィールド | 型 | 説明 |
|-----------|----|------|
| Kind | None / Elapsed / Remaining | |
| Seconds | float | 経過（Elapsed）または残り（Remaining） |
| Running | bool | 進めるか |
| Tenths | int | floor(表示値×10)。Elapsed はペナルティ込み |

- `Advance(dt)`: Running のときだけ。Remaining は 0 で止まる
- `AddPenalty()`（+5）、`AddBonus()`（+3）
- `IsTimeUp`: Remaining かつ Seconds ≤ 0

## MemoryLogic（変更）

- コンストラクタに `int? missLimit = null`（null は Spec.MissLimit）。`MissLimit` プロパティを公開
- `Carry(int score, int combo)`: プレイヤー0の得点と連続数を設定（開始直後のみ）
- `TimeUp()`: 終了していなければ Phase を GameOver にする。表の2枚はそのまま

## RunSession（新規）

| フィールド | 型 | 説明 |
|-----------|----|------|
| Mode, Difficulty | | |
| Stage | int | 1〜。エンドレス以外は盤面の番号 |
| TotalPairs | int | 全盤面の成立ペア合計 |
| TotalMisses | int | 全盤面のミス合計 |
| MissesLeft | int | エンドレスの残りミス（0〜10） |
| MaxCombo | int | 人間プレイヤーの最大連続数 |
| HadPerfectBoard | bool | ミス0で盤面を全部そろえたことがあるか（1人用のみ） |
| IsOver | bool | |

- `NextSpec()`: Solo/TA/TL は難易度の Spec。Endless は Stage 1→Easy, 2→Normal, 3以上→Hard
- `MissLimitForBoard()`: ModeRules による（Endless は MissesLeft）
- `OnBoardCleared(boardMisses)`: Continues なら Stage+1、エンドレスは MissesLeft = min(10, 残り+3)
- 状態遷移: `Playing` →（盤面クリアで続行）`StageClear` → `Playing` … →（終了条件）`Over`

## PlayResult（新規）

Mode, Difficulty, PlayerCount, Category, Score, Tenths（TA のみ）, Misses, TotalPairs, Stage, MaxCombo, HadPerfectBoard, Cleared, HumanRanks（各人間の順位）, IsCpu[], Scores[]

## RecordCategory（新規）

Key（例 `Solo-EASY`）, Label（例 `CLASSIC  EASY`）, LowerIsBetter（TA のみ true）。全16件を順に持つ（ランキング画面の左右の順）。

## RecordEntry / RankingBook（新規）

- RecordEntry: Initials（A〜Z 3文字）, Value（int）, Stage（int, エンドレス以外 0）, Date（`yyyy-MM-dd`）
- RankingBook: 区分→最大10件の並び
  - `Qualifies(cat, value)`: 10件未満、または10位より厳密に良い
  - `Insert(cat, entry)` → 入った順位（1〜10）、入らなければ 0。同値は既存の後ろ
  - `Best(cat)`: 1位の値（なければ null）
  - `IsNewRecord(cat, value)`: 1位より厳密に良い、または記録なし

## InitialsInput（新規）

Letters[3]（初期値: 最後のイニシャル、なければ `AAA`）, Position（0〜2）。`Move(dx, dy)`: dx で位置（端で止まる）、dy で文字（A↔Z 循環。↑で次の文字）。`Text`。

## Achievement / Unlocks / Cosmetics（新規）

- Achievement: Id（H01〜H12）, Name, Condition（文）, Rewards（解放するもの）, `Test(PlayResult)`
- Unlockable: `Difficulty(Normal/Hard)`, `Mode(TimeAttack/TimeLimit/Endless)`, `CardBack(Blue/Gold/Black)`, `Table(Red/Blue/Purple)`
- Unlocks: 達成済み Id の集合 → 解放済みの集合。初期（何も達成なし）は Easy・Solo・VsCpu・VsHuman・CardBack.Red・Table.Green
- CardBack: Red / Blue / Gold / Black、TableColor: Green / Red / Blue / Purple

## ProgressBook（新規）

| フィールド | 型 |
|-----------|----|
| Rankings | RankingBook |
| Achieved | Id → 達成日 |
| CardBack, Table | 選択中の見た目 |
| LastInitials | string（なければ空） |

- `Commit(PlayResult, date)` → 新しく達成した実績と、それで新しく解放したものの一覧
- `Register(cat, initials, value, stage, date)` → 順位。H12 を判定して返す
- `Unlocked`（Unlocks から求める）、`Select(CardBack/Table)` は解放済みだけ受け付ける
