# 検証記録: 神経衰弱 作り直し

日付: 2026-12-15 ／ Unity 6000.6.4f1 ／ unity-cli 0.19.1（ブリッジ 0.19.1）

検証は「状態」と「画面」の 2 種類の根拠で行った（001 SC-004）。

- **状態**: Rules 層の EditMode テスト（`tools/run_tests.sh`）と、Play 中の `Probe`（contracts/game-interface.md）の読み出し
- **画面**: unity-cli のキー入力（Input System の仮想キーボード）で操作し、Game ビューを撮影した `evidence/*.png`
- 実機での確認は `tools/verify_classic.sh`・`verify_versus.sh`・`verify_effects.sh`・`verify_upgrade.sh`。結果の全行は `evidence/results.log`

## 1. EditMode テスト（TDD）

各タスクでは、先にテストを書いて失敗（コンパイルエラーまたは NotImplementedException）を unity-cli で確かめてから実装した。

| テスト | 件数 | 主に確かめること |
|--------|------|-----------------|
| LayoutTests / DealTests | 8 | 難易度の枚数、絵柄とトランプの配り方、ペアの判定、シード固定での再現（001 FR-07） |
| MatchGameTests | 16 | 001 M1〜M5, A1〜A3, B2/B3/B6 |
| RunSessionTests | 17 | 001 D1〜D3, M6, B1/B4/B8、003 A1〜A3, T1〜T4, N1〜N3, 完全記憶の盤面ごとの判定 |
| StandingsAndCpuTests | 7 | 同点は同順位、CPU は直近 4 枚だけを使い覗かない（001 B4, B5） |
| RecordsTests | 15 | 003 R1〜R6, H1〜H3, L1〜L3, FR-020 |
| MenuAndInputTests | 11 | 003 FR-001, L2, L4, R3, SC-004、002 S4 |
| ComboTierTests / FxAndAudioTests | 17 | 001 E1/E2、002 F6, U4〜U8, FR-011/012, S1〜S3 |
| **合計** | **91 件すべて成功** | |

## 2. 実機での確認（キー入力のみ）

### 001（v1.4）

| ID | 結果 | 根拠 |
|----|------|------|
| M1〜M6 | PASS | results.log の M1〜M6、`M1_initial` `M2_flip` `M3_match` `M3_miss` `M5_clear` `M5_gameover` `M6_restart` |
| A1〜A4 | PASS | 6 連続で 100/200/300/400/500/500 = 2000、ミスで 0、COMBO 枠、R で 0（`E1_combo5`） |
| B1〜B8 | PASS | 対CPU 4 人・対人 3 人を最後まで、または交代まで（`B1_menu_vscpu` `V1_versus4` `V1_versus3` `V3_trump_flip` `U6_result_partial`） |
| D1〜D3 | PASS | EASY 4×3/5、NORMAL 4×4/10、HARD 6×4/20（`D1_NORMAL` `D1_HARD`）。NORMAL/HARD のクリアとゲームオーバーは RunSessionTests |
| E1〜E5 | PASS | 段階 1 で 10 粒・段階 5 で 34 粒（Probe の履歴）、「n COMBO!」、CPU/P2 の成立、R/Esc で演出が止まる、ミスの揺れ（`E5_miss_shake`） |
| V1〜V4 | PASS（画面） | 席ごとの枠（名前・点数・ペア・コンボ、手番の枠を強調）、トランプの面と背、縁のあるテーブル、持ち主の色の印 |

### 002（v0.2）

| ID | 結果 | 根拠 |
|----|------|------|
| F1〜F3, F6 | PASS | 配る・めくる・戻すの待ち演出、Space で飛ばし、その Space ではめくらない（`F1_deal`） |
| F4, F5 | PASS（画面） | 成立したペアの写しが得点枠へ飛び、枠が弾む（`F5_collect_solo`）。動きの見え方は人間の確認対象 |
| U1〜U9 | PASS | 暗転、READY/GO（`U2_ready`）、手番の帯（`U3_band`）、カウントアップ、リザルトの順、下位から発表、祭り演出（`U7_celebration_versus`）、控えめな終わり、Space で全行 |
| S1〜S6 | PASS | 18 種の効果音がすべて鳴った（results.log の sounds 行）、音量 11 段階と保持、音声ファイル 0 件。**BGM の聞こえ方は人間の試聴が必要** |
| SC-001〜003 | PASS | めくり 0.24 秒、配る 52 枚で 2.29 秒、READY/GO 1.2 秒、帯 0.8 秒（定数と待ち演出の長さ）。Space 1 回で操作可能 |
| SC-004 | PASS | 段階 5 のコンボと祭り演出が重なる間、Probe の fps を 14 回測って 59〜60 |

### 003

| ID | 結果 | 根拠 |
|----|------|------|
| A1〜A4 | PASS | GO の時点で 0.0、ミスで +5、最後の成立で停止、リザルト（`A2_penalty` `A3_result`） |
| T1〜T5 | PASS | 60.0 から、成立で +3.0、ミスで時間は減らない、配り直しの間は 49.7 のまま止まり GO で 49.7 から再開、0 秒で終了（`T3_redeal` `T4_result`） |
| N1〜N4 | PASS | 12→16→24 枚、残りミス 10・回復で上限 10、ゲームオーバーで到達ステージ（`N2_stage_clear` `N1_stage3`） |
| R1〜R6 | PASS | イニシャル入力、NEW RECORD!、ランキング画面と区分の切り替え（`R4_ranking` `R4_ranking_ta`）、Play をやり直しても保存内容が一致 |
| H1〜H3 | PASS | 実績解除の通知が順に出る（`H1_toast` `H1_toast_unlock`）、一覧（`H2_achievements`）、一度きり（RecordsTests） |
| L1〜L5 | PASS | 初期状態、鍵と解放条件（`L2_locked`）、NEW: の通知、見た目の切り替え（`L4_menu_look` `L4_game_look`） |
| FR-019 / FR-020 | PASS | 途中でやめたゲームで保存内容が変わらない、壊れた保存データでも記録のない状態で遊べる |

## 3. 作り直しの条件（spec 004）

| ID | 結果 | 根拠 |
|----|------|------|
| FR-004 / SC-003 | PASS | 旧ブランチ（20261208-memory-match-upgrade）の全ファイルの blob ハッシュと、新しいソース・テスト・ツールのハッシュを突き合わせ、一致 0 件。旧ブランチからは spec.md と interview.md だけを `specs/inherited/` に複写した |
| FR-006 / SC-004 | PASS | Assets に画像・音声・フォントのファイルなし（文字は OS フォント、画像と音は実行時に生成） |

## 3b. 追加の確認（2026-12-15、入力とカードの並び）

| 項目 | 結果 | 根拠 |
|------|------|------|
| 実キーボードのデバイスからの入力 | PASS | Editor 再起動後の Input System の `Keyboard`（実デバイス）に通常の入力イベントを積み、メニューのカーソルが動いた（Probe の `last=DownArrow(inputsystem)`）。OS からの実キー入力は自動化環境から Unity に届かず、未確認（REMAINING.md） |
| 旧 Input Manager からの入力 | 実装のみ | Active Input Handling = Both のため `Input.GetKey/GetKeyDown` も読むようにした。自動での再現手段がなく未確認 |
| カードの並び | PASS | 5 解像度（16:9, 16:9 小, 4:3, 16:10, 21:9）× 5 盤面の 25 通りで、カードがフェルト内・画面内にあり、互いにも得点枠とも重ならず、左上から行ごとに並び、カーソルが選択中のカードに重なる（`tools/verify_layout.sh`、`evidence/LAYOUT_*.png`） |
| 全コンテンツの通し | 未実行 | `tools/verify_all.sh`（REMAINING.md） |

## 4. 検証中に見つけて直したこと

- unity-cli ブリッジ自身のテストを流した Editor では、Input System の実キーボードが削除されていた。また、Input System にキーボードがない環境でも動くよう、旧 Input Manager からも読むようにした（Keys.cs）
- Canvas の拡大縮小を「幅と高さの中間」から「Expand」に変え、4:3 など横の狭い画面でも 52 枚の盤面と得点枠がはみ出さないようにした

- unity-cli の仮想キーボードは入力の更新の外で状態が変わるため `wasPressedThisFrame` が立たない → フレームごとに押下状態を比べる方式にした（Keys.cs）
- Editor が背面にあると Play の更新が止まる → `Application.runInBackground = true`
- Play 中にスクリプトの再読み込みが起きると Boot のフィールドが空になり、毎フレーム例外で止まる → 検出してメニューから組み立て直す（Boot.Rebuild）
- 13 列の盤面がテーブルの縁からはみ出す → 盤面の幅を狭めた
- 対戦のイニシャル入力が順位表を隠す → 入力中は結果パネルを上へ小さく寄せる
- 「+500」と「5 COMBO!」が重なる → 文字の大きさに応じて間隔を空けた
- 検証スクリプト側の誤り（期待値・メニュー位置・時間の測り方）は、アプリではなくスクリプトを直した

## 5. 人間の確認が必要なもの

- BGM と効果音の聞こえ方（002 の試聴は旧版でも未実施）
- 見た目の好み（カード・テーブル・演出の派手さ）
- spec 004 と引き継いだ spec の全文レビュー
