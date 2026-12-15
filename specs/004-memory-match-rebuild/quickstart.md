# Quickstart: 検証の手順

## 前提

- Unity 6000.6.4f1、unity-cli 0.19.1（`unity-cli setup --launch-editor` で接続）
- シーン `Assets/MemoryMatch/Scenes/MemoryMatch.unity` を開く（`MemoryMatch/Build Scene` メニューで再生成できる）

## 1. ルールのテスト

```sh
specs/004-memory-match-rebuild/tools/run_tests.sh   # unity-cli で EditMode テストを実行して要約
```

全件成功すること（001〜003 のルールで判定できるシナリオ）。

## 2. 実機での確認

```sh
unity-cli tool call play_game
unity-cli tool call execute_menu_item --json '{"menuPath":"MemoryMatch/Verify/Use Temp Save"}'
unity-cli tool call input_keyboard --json '{"action":"press","key":"space"}'
unity-cli tool call get_component_values --json '{"gameObjectName":"MemoryMatch","componentType":"Probe"}'
unity-cli tool call capture_screenshot --json '{"captureMode":"game"}'
```

`specs/004-memory-match-rebuild/tools/` の bash スクリプト（mm.sh, verify_*.sh）が、シナリオごとにキー入力→状態の読み出し→撮影を行い、`evidence/` に画像を残す。結果は `verification.md` に記録する。

## 3. 期待する結果

- 001: M1〜M6, A1〜A4, B1〜B8, D1〜D3, E1〜E5, V1〜V4
- 002: F1〜F6, U1〜U9, S1〜S6（音は効果音名の記録で確認。試聴は人間）
- 003: A1〜A4, T1〜T5, N1〜N4, R1〜R6, H1〜H3, L1〜L5
