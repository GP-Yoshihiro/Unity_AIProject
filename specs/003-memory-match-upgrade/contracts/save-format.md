# Contract: 保存ファイルの形式

- 場所: `Application.persistentDataPath/<saveFileName>`（既定 `memorymatch_progress.txt`、検証では `verify_progress.txt`）
- UTF-8、改行は `\n`。1行1項目、項目はタブ区切り。空行は無視
- 1行目は必ず `MMPROGRESS\t1`（形式の版）。一致しなければファイル全体を読まない

| 先頭 | 続く項目 | 例 |
|------|---------|----|
| `MMPROGRESS` | 版 | `MMPROGRESS	1` |
| `LOOK` | カード裏, テーブル | `LOOK	Blue	Green` |
| `INITIALS` | 最後のイニシャル | `INITIALS	KOY` |
| `ACH` | 実績 Id, 達成日 | `ACH	H01	2026-12-08` |
| `REC` | 区分キー, 順位, イニシャル, 値, ステージ, 日付 | `REC	TimeAttack-EASY	1	KOY	287	0	2026-12-08` |

## 読み込みの規則

- 知らない先頭、項目数の違い、数値でない値、知らない区分・実績 Id、イニシャルが A〜Z 3文字でない、同じ区分の順位の重複・11以上 → **ファイル全体を不正**とし、空の ProgressBook で起動する（壊れたファイルは `.bad` に改名して残す）
- 未解放の見た目が LOOK にあれば既定（Red / Green）に戻す（不正にはしない）
- REC は順位の順に並べ直してから取り込む

## 書き込みの規則

- ゲーム終了時（記録・実績の確定後）、見た目の変更時に書く
- `<file>.tmp` に全体を書いてから `<file>` を置き換える
- 書き込みに失敗してもゲームは続ける（失敗はコンソールに1行出す）
