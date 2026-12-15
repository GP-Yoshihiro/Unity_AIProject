# Feature Specification: 神経衰弱 作り直し（Memory Match Rebuild）

**Feature Branch**: `20261215-memory-match-rebuild`

**Created**: 2026-12-15

**Status**: Draft（v0.1）。振る舞いの正本は `specs/inherited/` の3つの spec（下表）で、本書はその引き継ぎ方と作り直しの条件だけを定める

**Input**: User description: 「神経衰弱を新規ブランチで一から作り直してください。specを前回のものを引き継いで行ってください。また完成しているソースコードの閲覧を禁止します。」

## 引き継ぐ仕様

| 正本 | 版 | 内容 | シナリオ ID（本書での呼び方） |
|------|----|------|------------------------------|
| `specs/inherited/001-memory-match/spec.md` | v1.4 | 1人用の基本ルール、コンボ、対戦（対CPU・対人）、難易度、トランプ、コンボ演出、カードテーブルの見た目 | 001-M1〜M6, 001-A1〜A4, 001-B1〜B8, 001-D1〜D3, 001-E1〜E5, 001-V1〜V4 |
| `specs/inherited/002-memory-match-effects/spec.md` | v0.2 | 配る・めくる・取る動き、画面切り替え、READY/GO、手番交代の帯、カウントアップ、リザルト、祭り演出、効果音・BGM・音量設定 | 002-F1〜F6, 002-U1〜U9, 002-S1〜S6 |
| `specs/inherited/003-memory-match-upgrade/spec.md` | — | タイムアタック・制限時間・エンドレス、ランキング、実績、アンロック、見た目の選択、保存 | 003-A1〜A4, 003-T1〜T5, 003-N1〜N4, 003-R1〜R6, 003-H1〜H3, 003-L1〜L5 |

- 各 spec の Acceptance Scenarios・Edge Cases・Functional Requirements・Success Criteria・Assumptions と、各 interview.md の決定（AI が補った事項を含む）を、そのまま本機能の要求とする
- 後の spec が前の spec を書き換えている箇所は後の spec に従う（例: 002 I-11 の BGM の曲調、003 のメニュー構成、001 I-11 の対戦の勝敗）
- 001 の 1人用のタイムアタックとコンボの ID 衝突（A1〜A4）は、本書のように「001-」「003-」を前に付けて区別する

## User Scenarios & Testing *(mandatory)*

作り直しで遊べる状態に戻す順に優先度を付ける。各ストーリーの受け入れ条件は引き継ぐ spec のシナリオそのもの。

### User Story 1 - 1人で遊べる（基本ルール） (Priority: P1)

プレイヤーとして、カードをめくってペアをそろえ、クリア／ゲームオーバーとやり直しができる。

**Why this priority**: すべてのモードの土台。これだけで遊べる最小のゲームになる。

**Independent Test**: クラシック EASY を開始し、001-M1〜M6 を実際のキー入力だけで再現する。

**Acceptance Scenarios**: 001-M1〜M6、001-A1〜A4、001-D1〜D3 をすべて満たす

---

### User Story 2 - 対戦できる (Priority: P1)

プレイヤーとして、CPU や友だちとトランプでペアを取り合える。

**Why this priority**: 元の必須条件（ペアで取得、二人以上で対戦・CPU 戦）。

**Independent Test**: 対CPU（2〜4人）と対人（2〜4人）を最後まで遊び、順位を確認する。

**Acceptance Scenarios**: 001-B1〜B8 をすべて満たす

---

### User Story 3 - カードテーブルらしい見た目と演出 (Priority: P2)

プレイヤーとして、トランプらしいカード、見やすい得点枠、配る・めくる・取る動き、コンボ演出、リザルトと祭り演出を楽しめる。

**Why this priority**: ルールが動いた後の手応え。ルールの結果は変えない。

**Independent Test**: 各モードを一通り遊び、演出の発生と Space による飛ばしを確認する。

**Acceptance Scenarios**: 001-E1〜E5、001-V1〜V4、002-F1〜F6、002-U1〜U9 をすべて満たす

---

### User Story 4 - 音が鳴る (Priority: P3)

プレイヤーとして、実行時に合成された効果音と BGM を聞き、音量を調節できる。

**Independent Test**: メニューで音量を変え、各出来事で音が鳴ること、音量 0 では鳴らないことを確認する。

**Acceptance Scenarios**: 002-S1〜S6 をすべて満たす

---

### User Story 5 - 新しいモードで遊べる (Priority: P2)

プレイヤーとして、タイムアタック・制限時間・エンドレスで遊べる。

**Independent Test**: 全解放状態で3モードを開始し、時間・配り直し・ステージ進行・終了を確認する。

**Acceptance Scenarios**: 003-A1〜A4、003-T1〜T5、003-N1〜N4 をすべて満たす

---

### User Story 6 - 記録・実績・解放が残る (Priority: P2)

プレイヤーとして、ランキングに名前を残し、実績を集め、解放したモードと見た目を選べ、再起動しても残る。

**Independent Test**: 記録のない状態から起動し、003-SC-001・SC-002 の手順を行う。

**Acceptance Scenarios**: 003-R1〜R6、003-H1〜H3、003-L1〜L5 をすべて満たす

### Edge Cases

- 引き継ぐ3つの spec の Edge Cases をすべて含む
- 引き継ぐ spec の間で食い違う記述があれば、後の spec を優先し、食い違いを本書の Assumptions に記録する
- 引き継ぐ spec に書かれていない細部（演出の秒数・色・文言の細かな見た目など）は、本書の作り直しで新たに決めてよい。旧実装と同じ見た目である必要はない

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: 001 v1.4 の FR-01〜FR-16 を満たすこと
- **FR-002**: 002 v0.2 の FR-001〜FR-018 を満たすこと（FR-017 の「001 の EditMode テスト」は、本作り直しで新たに書くテストと読み替える）
- **FR-003**: 003 の FR-001〜FR-021 を満たすこと
- **FR-004**: 旧ブランチ（`20261124-memory-match-sdd`・`20261201-memory-match-effects`・`20261208-memory-match-upgrade`）のソースコード（ゲーム本体・テスト・検証スクリプト）を閲覧・複写せずに作ること。参照してよいのは引き継ぐ spec.md と interview.md だけとする
- **FR-005**: ルールの判定・得点・手番・順位・時間・記録・実績・解放の判定は、画面や音から切り離してテストで確かめられること（テストを先に書く）
- **FR-006**: 外部の画像・音声・フォントのアセットを追加せずに作ること（001 の範囲外「外部アセット」、002-S6 を継承）

### Key Entities

引き継ぐ spec の Key Entities（カード、プレイヤー、ゲーム、音量設定、待ち演出、リザルト、モード、記録区分、記録、実績、解放状態、見た目の選択、プレイ結果）をそのまま用いる。

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 引き継ぐ3つの spec のシナリオ（計 78 件: 001 が30、002 が21、003 が27）について、ルールで判定できるものはすべて自動テストで通り、画面や音に関わるものは実際のキー入力で再現した記録（画面の画像または状態の出力）がある
- **SC-002**: 引き継ぐ spec の測定可能な成果（001 SC-001〜004、002 SC-001〜007、003 SC-001〜007）をすべて満たす
- **SC-003**: 作り直しのブランチに、旧ブランチのソースファイルと同一の内容のファイルが1つもない
- **SC-004**: プロジェクトに外部の画像・音声ファイルが1つもない

## Assumptions

- 作り直しは `main`（Memory Match のコードがない状態）から分岐して行う。旧ブランチの spec.md・interview.md だけを `specs/inherited/` に複写した。旧ブランチの plan.md・tasks.md・data-model.md・contracts・research.md・verification.md・tools は、実装に由来する内容を含むため引き継がず、本機能で作り直す
- 仕様の変更・追加はしない。引き継ぐ spec の「人間の確認が未実施」の項目（002 の試聴・見た目、003 の全文レビュー）は、本作り直しでも人間の確認対象として残る
- 検証は従来どおり Spec Kit（SDD/TDD）と unity-cli（Unity Editor の操作・キー入力・画面撮影）で行う
- 保存データの形式は旧実装と互換である必要はない（旧データを読めなければ 003 FR-020 のとおり記録のない状態で始まる）
