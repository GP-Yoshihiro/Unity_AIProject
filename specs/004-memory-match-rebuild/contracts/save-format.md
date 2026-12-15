# Contract: 保存ファイルの形式

ファイル: `Application.persistentDataPath/memorymatch-progress.txt`（UTF-8、改行 `\n`）。音量は含まない（PlayerPrefs `mm.bgm`, `mm.se`）。

```text
MMSAVE 1
initials <AAA>
back <red|blue|gold|black>
table <green|red|blue|purple>
ach <Hxx> <yyyy-MM-dd>                       # 達成した実績ごとに 1 行
rec <category> <AAA> <value> <stage> <misses> <yyyy-MM-dd>   # 区分ごと上位から順に
sum <行の内容から計算した 8 桁の 16 進数>
```

- 1 行目が `MMSAVE 1` でない、`sum` が合わない、行が解釈できない → 記録のない状態として扱う（003 FR-020）。壊れたファイルは上書きされるまで残る
- 解放状態は保存しない。達成済みの実績から毎回導く（003 の H 表）
- 選んでいる見た目が未解放なら既定（赤・緑）に戻す
