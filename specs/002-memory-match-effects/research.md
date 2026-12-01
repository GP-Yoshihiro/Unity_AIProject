# Research: 神経衰弱 演出強化

Technical Context に未確定事項（NEEDS CLARIFICATION）はない。設計上の選択を以下に記録する。

## R1. 待ち演出の管理

- **Decision**: Core に純粋な C# の `Timeline`（名前つきの手順を順に進める。`Advance(dt)`、`Skip()`、`IsRunning`、`ProgressOf(step)`）を置く。表示側は毎フレーム進み具合（0〜1）を読んで描くだけにする
- **Rationale**: 「飛ばすと即座に最後の状態になる」（SC-003）を、表示ではなく時間の側で保証できる。EditMode で時間を与えて検証できる
- **Alternatives**: コルーチン（飛ばす処理が各所に散り、テストできない）、Animator／Timeline パッケージ（外部依存とアセットが増える）

## R2. 演出中の入力の振り分け

- **Decision**: Core に `InputGate.Route(blocking, key)` を置き、「Esc／R → そのまま」「待ち演出中の Space → 飛ばす（消費）」「待ち演出中のその他 → 無視」「それ以外 → そのまま」を返す。MemoryGame はこの結果に従う
- **Rationale**: Edge Cases（飛ばした Space で二重に操作しない、R/Esc は常に有効）を表で網羅してテストできる
- **Alternatives**: MemoryGame の if 文に直接書く（既存の分岐と混ざり、検証できない）

## R3. めくりの回転とルール状態の関係

- **Decision**: ルール（MemoryLogic）は 001 のとおり Space で即座に状態を変える。CardView は「表示中の面」と「目標の面」を分け、幅を 1→0 に縮めた時点で面を差し替え、0→1 に戻す（合計 0.24 秒）。回転中は待ち演出として入力を止める
- **Rationale**: ルールと CLI の `Cards` は変わらず（FR-017）、見た目だけが遅れる。001 の「裏の間は絵柄を持たない」も保てる（差し替えまでは裏のまま）
- **Alternatives**: ルール側に「めくり中」の状態を足す（001 のテストとルールを変えてしまう）

## R4. ソロのリザルトの置き場所

- **Decision**: 001 と同じく盤面の下の帯に出し、「CLEAR! / GAME OVER → PAIRS → MISS → SCORE」を左から右へ1項目ずつ出す
- **Rationale**: 001 の C-2「ゲームオーバー時の最後の2枚が見える」を壊さない
- **Alternatives**: 中央に大きなパネル（最後の2枚を隠す）

## R5. 対戦のリザルトの発表順

- **Decision**: Core の `ResultScript` が順位の低い組から順に「同順位のまとまり」を並べる。1位のまとまりは最後で、文字を大きくする。祭り演出をするかどうか（ソロのクリア、または1位に人間が含まれる）も同じクラスで決める
- **Rationale**: 同点・全員同点（Edge Cases）をテストで押さえられる

## R6. 効果音の合成

- **Decision**: Core に `Synth`（効果音の種類 `SoundId` とコンボ段階から波形 float[] を作る）。正弦波・三角波・矩形波・ノイズと包絡線（立ち上がり・減衰）の組み合わせ。成立音は段階ごとに半音を上げ、段階3以上で和音を重ねる。Unity 層の `SoundPlayer` が起動時に全種類を一度だけ `AudioClip.Create` で作り、`PlayOneShot` で鳴らす
- **Rationale**: 外部ファイルなし（FR-016）。波形が Core にあるので、長さ・振幅の上限（音割れなし）・段階ごとの音程上昇を EditMode で検証できる
- **Alternatives**: `OnAudioFilterRead` で毎回合成（音声スレッドで扱いが難しく、テストしにくい）

## R7. BGM の合成

- **Decision**（I-11 で改訂）: Core の `JazzLoop` が 16小節（104 BPM・軽いスウィング、約 37 秒）を一括で波形にする。長調中心の進行（Cmaj7–Am7–Dm7–G7 ほか）、上の音域のベル風の旋律、ピアノ風の分散和音（8分で上がって下りる）、前半は2拍・後半はウォーキングの三角波ベース、2・4拍の軽いブラシ。サンプリングは 22,050 Hz、乱数はシード固定。ループの継ぎ目でクリック音が出ないよう、最後の拍は減衰させてから先頭へ戻す
- **Rationale**: 「明るめでクラシカルな、ブラックジャックで流れそうな大人の曲調」（I-11。当初の I-9「カジノ風の落ち着いた曲」を置き換え）に合い、メモリ（約 0.8M サンプル）と生成時間（起動時に1回）が小さい
- **Alternatives**: 短い2小節のループ（単調になる）、実行中に逐次合成（R6 と同じ理由）

## R8. 音量と保存

- **Decision**: Core に `VolumeSettings`（BGM・SE とも 0〜10。初期値は BGM 5、SE 7、範囲外は丸める）。実際の音量は (段階/10)² で耳の感じ方に寄せる。保存は Unity 層で PlayerPrefs（`MemoryMatch.BgmVolume` `MemoryMatch.SeVolume`）
- **Rationale**: 再起動後も保つ（S5）。PlayerPrefs は Unity 標準でパッケージ追加が不要

## R9. メニューの行

- **Decision**: `MenuState` に `Row`（Mode／Bgm／Se）を加える。上下はモード3行の下に BGM・SE の2行が続く1本の並びとして動き、モードの行にいる間だけ `Mode` が変わる。BGM・SE の行での左右は音量を変える。Space はどの行でも、選んでいるモードで開始する
- **Rationale**: 001 の MenuTests（下端で VsHuman に止まる等）は、Mode が VsHuman のまま保たれるので変更なしで通る

## R10. AudioListener

- **Decision**: シーンに AudioListener がないため、`SoundPlayer` が起動時に Main Camera へ付ける（なければ自分に付ける）
- **Rationale**: 001 と同じく「実行時にコードで組み立てる」方針に合わせ、シーンの差分を小さくする

## R11. 001 の検証手順との両立

- **Decision**: MemoryGame に CLI で読める `Blocking`（待ち演出中か）を加え、001 の `tools/lib2.ps1` の `FastKey` を「`Blocking` が false になるまで待ってから押す」ように直す。開始直後は Space で飛ばしてから検証する
- **Rationale**: 001 の検証（`verify_*.ps1`）をそのまま回帰テストとして使い続けられる（SC-005）
