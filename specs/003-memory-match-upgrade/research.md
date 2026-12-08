# Research: 神経衰弱 バージョンアップ

Technical Context に未確定事項（NEEDS CLARIFICATION）はない。設計上の選択を以下に記録する。

## R1. 盤面を続けるモードの作り方

- **Decision**: 盤面1つ分のルールは既存の `MemoryLogic` を使い続け、盤面の切り替えごとに新しい MemoryLogic を作る。その上に `RunSession` を置き、合計ペア・ステージ・残りミス・最大コンボ・ノーミス盤面を数え、次の盤面の BoardSpec を決める。MemoryLogic には次の3つだけを足す: コンストラクタの `missLimit` 差し替え（null なら Spec の値）、`Carry(score, combo)`、`TimeUp()`
- **Rationale**: 001 の判定（成立・ミス・コンボ得点）を一切書き換えずに新モードへ再利用できる。追加は既定値で 001 と同じ動きになり、既存テストは変わらない
- **Alternatives**: MemoryLogic に「盤面の配り直し」を持たせる（Spec が固定の配列サイズと結び付いており、エンドレスの枚数変化で大きく書き換わる）、モードごとに別のルールクラス（判定の重複）

## R2. ミス上限の表現

- **Decision**: MemoryLogic の既存の判定 `Misses == MissLimit` をそのまま使い、上限なしは 0（Misses は1以上で比べるので一致しない。対戦の Trump と同じ）。エンドレスは「盤面開始時の残りミス」を上限に渡す。盤面内の Misses がそれに達したら GameOver で、通算の残りミスが0になったのと同じになる
- **Rationale**: 判定の行を変えずに済む
- **Alternatives**: 残りミスを MemoryLogic に持たせる（001 の表示 `MISS n / limit` の意味が変わる）

## R3. 時間を止める区間

- **Decision**: `GameClock` は「実行中」の間だけ進む。止めるのは Timeline の手順が `Fade` `Deal` `Ready` `StageClear` のとき、ゲーム終了後、メニュー。`Flip` `Banner` `Reveal` の間は進める。タイムアタックの開始は `Ready` の終わり（GO の表示中）とする
- **Rationale**: spec の Edge Cases（待ち演出の間も進む。配り直しと READY/GO は止める）に一致し、Space で飛ばしても時間の扱いが変わらない
- **Alternatives**: 待ち演出の間はすべて止める（めくりの回転 0.24 秒ぶん実時間とずれ、SC-003 の照合が複雑になる）

## R4. 時間の単位と丸め

- **Decision**: 内部は秒の float で積算し、表示・記録・判定は 0.1 秒単位で切り捨てた整数（十分の一秒）にそろえる。タイムアタックの記録値 = floor((経過 + 5×ミス) × 10)。制限時間の終了は残りが 0 以下になった最初のフレーム
- **Rationale**: 表示と記録とランキングが同じ値になり、同値判定（先着が上位）が安定する。H07 の「30.0 秒以内」は記録値 ≤ 300
- **Alternatives**: ミリ秒で記録（表示とランキングの値がずれて見える）

## R5. 記録の区分と競う値

- **Decision**: 区分は文字列キー（`Solo-EASY` `TimeAttack-NORMAL` `TimeLimit-HARD` `Endless` `VsCpu-3` `VsHuman-2` など）で、`RecordCategory` が一覧（16）・表示名・向き（高いほど／短いほど上位）を持つ。値は整数（スコア、またはタイムの十分の一秒）。同値は先に入った記録を上位とし、11件目以降は捨てる
- **Rationale**: 保存形式・ランキング画面・判定が1つの表を共有できる
- **Alternatives**: モード×難易度の2次元配列（対戦の人数やエンドレスの「難易度なし」で穴が空く）

## R6. 保存の方式

- **Decision**: Core の `SaveCodec` が `ProgressBook` を行単位のテキスト（`contracts/save-format.md`）に変換し、Unity 層の `RecordStore` が `Application.persistentDataPath/<saveFileName>` に UTF-8 で書く。書くときは `.tmp` に書いてから置き換える。読めない・形式が違う行があればファイル全体を捨てて空の本で起動し、壊れたファイルは `.bad` に退避する
- **Rationale**: Core に Unity 依存を持ち込まず（JsonUtility を使わない）、EditMode で往復と破損を検証できる。人が開いて読める
- **Alternatives**: PlayerPrefs（ランキングのような一覧に向かず、検証で差し替えにくい）、JsonUtility（Core から使えない）、行ごとに捨てる寛容な読み込み（一部だけ欠けた記録で誤った解放が起きうる）

## R7. 解放状態の持ち方

- **Decision**: 解放状態は保存しない。達成済み実績の集合から `Unlocks` が毎回求める（H 表の「解放するもの」）。見た目の選択が未解放のものを指していたら既定（赤・緑）に戻す
- **Rationale**: 実績と解放の食い違いが原理的に起きない
- **Alternatives**: 解放フラグを別に保存（二重管理）

## R8. 実績の判定のタイミングと入力

- **Decision**: ゲームが自然に終わったとき（クリア・ゲームオーバー・時間切れ・対戦の終了）に `PlayResult` を1つ作り、`Achievements.Evaluate(result)` で H01〜H11 を判定する。H12 はイニシャルを1件でも登録したときに判定する。最大コンボは人間プレイヤーの値（1人用は自分、対CPU は P1、対人は全員）。H04 のノーミス盤面は「その盤面の Misses が 0 のまま Cleared」を RunSession が記録する
- **Rationale**: FR-019（途中でやめたゲームは判定しない）を1か所で守れる
- **Alternatives**: プレイ中に逐次判定して即通知（中断時の扱いが複雑。spec はリザルト後の通知）

## R9. 新しい画面の操作

- **Decision**: ランキング・実績は Timeline を使わない単純な画面（入るときと出るときだけ 002 の暗転）。イニシャル入力は ↑↓ で文字（Z の次は A に循環）、←→ で位置（端で止まる）、Space で確定。待ち演出ではないので InputGate の対象外
- **Rationale**: 002 の入力の約束（待ち演出中の Space は飛ばすだけ、R・Esc は常に有効）を崩さない
- **Alternatives**: 画面ごとに Timeline を作る（必要ない待ちが増える）

## R10. 既存の検証スクリプトとの両立

- **Decision**: `lib2.ps1` の `Menu($mode, $opt)` は旧番号（0=SOLO, 1=VS CPU, 2=VS PLAYERS）を新しい行（0, 4, 5）に読み替える。`mm.ps1` に `UseVerifySave`（保存先を `verify_progress.txt`、`unlockAll`=true にし、古いファイルを消す）を足し、既存の検証の開始前に呼ぶ
- **Rationale**: 001・002 の検証の中身を変えずに回帰に使える（SC-005）
- **Alternatives**: 既存スクリプトを個別に書き換える（差分が大きく、回帰の意味が薄れる）

## R11. カード裏とテーブルの色

- **Decision**: CardView の裏・TableArt のフェルトは既に実行時に描いているため、色（と裏の模様の濃淡）を引数で差し替えられるようにする。カード裏: 赤（既定）・青・金・黒。テーブル: 緑（既定）・赤・青・紫。メニューに見本（裏1枚＋小さなフェルト）を出す
- **Rationale**: 外部の画像を足さない（002 の方針）
- **Alternatives**: 画像アセットを追加（方針に反する）
