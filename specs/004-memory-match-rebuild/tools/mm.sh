#!/usr/bin/env bash
# unity-cli で神経衰弱を操作・観察する小さな道具（quickstart.md）。source して使う。
MM_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
MM_EVIDENCE="$MM_ROOT/specs/004-memory-match-rebuild/evidence"
mkdir -p "$MM_EVIDENCE"

# key <Key> [holdSeconds] : 押して離す（Input System のキー名: Space, UpArrow, R, Escape …）
key() {
  unity-cli tool call input_keyboard --json "{\"action\":\"press\",\"key\":\"$1\"}" >/dev/null
  sleep "${2:-0.06}"
  unity-cli tool call input_keyboard --json "{\"action\":\"release\",\"key\":\"$1\"}" >/dev/null
  sleep 0.06
}

# keys <Key> <n>
keys() { local i; for ((i = 0; i < $2; i++)); do key "$1"; done; }

# probe <field> : Probe の文字列フィールドを返す（screen, menu, game, fx, result, progress, fps）
probe() {
  unity-cli --output json tool call get_component_values --json '{"gameObjectName":"MemoryMatch","componentType":"Probe"}' |
    python -c "import json,sys; d=json.load(sys.stdin)['data']['properties']; print(d['$1']['value'])"
}

# shot <name> : Game ビューを evidence/<name>.png に保存
shot() {
  local p
  unity-cli tool call execute_menu_item --json '{"menuPath":"Window/General/Game"}' >/dev/null
  p=$(unity-cli --output json tool call capture_screenshot --json '{"captureMode":"game","width":1920,"height":1080}' |
    python -c "import json,sys; print(json.load(sys.stdin)['data']['path'])")
  cp "$p" "$MM_EVIDENCE/$1.png"
  echo "$MM_EVIDENCE/$1.png"
}

menu_item() { unity-cli tool call execute_menu_item --json "{\"menuPath\":\"MemoryMatch/Verify/$1\"}" >/dev/null; }

# wait_idle : 待ち演出（wait=...）が終わるまで待つ
wait_idle() {
  local i
  for ((i = 0; i < 60; i++)); do
    probe fx | grep -q 'wait= ' && return 0
    sleep 0.2
  done
}

# field <name> : probe game の "name=value" を取り出す
field() { probe game | grep -o " $1=[^ ]*" | head -1 | cut -d= -f2; }

# board : 盤面の並び（Reveal Pairs On なら裏の PairKey も）
board() { probe game | grep -o 'board=[^ ]*' | cut -d= -f2; }

# goto <index> : カーソルを矢印で index へ動かす
goto() {
  local target=$1 cols cur dx dy
  cols=$(field layout | cut -dx -f1)
  cur=$(field cursor)
  dx=$(( target % cols - cur % cols )); dy=$(( target / cols - cur / cols ))
  while ((dx > 0)); do key RightArrow; ((dx--)); done
  while ((dx < 0)); do key LeftArrow; ((dx++)); done
  while ((dy > 0)); do key DownArrow; ((dy--)); done
  while ((dy < 0)); do key UpArrow; ((dy++)); done
}

# pick <index> : そのカードへ動いて Space
pick() { goto "$1"; key Space; }

# pair_of <index> : 同じ PairKey の別の裏のカード（Reveal Pairs On が必要）
pair_of() {
  board | python -c "
import sys
cells=sys.stdin.read().strip().split(',')
k=lambda c: c[1:].split('@')[0]
i=$1
print(next(j for j,c in enumerate(cells) if j!=i and c[0]!='M' and k(c)==k(cells[i])))"
}

# other_than <index> : PairKey が違う裏のカード
other_than() {
  board | python -c "
import sys
cells=sys.stdin.read().strip().split(',')
k=lambda c: c[1:].split('@')[0]
i=$1
print(next(j for j,c in enumerate(cells) if j!=i and c[0]=='D' and k(c)!=k(cells[i])))"
}

# first_down : 最初の裏のカード
first_down() { board | python -c "
import sys
cells=sys.stdin.read().strip().split(',')
print(next(j for j,c in enumerate(cells) if c[0]=='D'))"; }

# check <ID> <説明> <条件コマンド…> : 結果を evidence/results.log に残す
MM_LOG="$MM_EVIDENCE/results.log"
check() {
  local id="$1" desc="$2"; shift 2
  if "$@"; then echo "PASS $id $desc" | tee -a "$MM_LOG"; else echo "FAIL $id $desc" | tee -a "$MM_LOG"; fi
}
has() { [[ "$1" == *"$2"* ]]; }

# restart_play : Play をやり直し、一時の保存先・裏の可視化・シードを設定する
restart_play() {
  unity-cli tool call stop_game >/dev/null 2>&1; sleep 1.5
  unity-cli tool call play_game >/dev/null; sleep 4
  until [[ "$(probe screen 2>/dev/null)" == "Menu" ]]; do sleep 0.5; done
  menu_item "Use Temp Save"; menu_item "Reveal Pairs On"
}

# start_mode <下へ移る行数> <右への回数> : メニューからモードを始め、操作できるまで待つ
start_mode() {
  keys DownArrow "$1"; keys RightArrow "$2"; key Space; sleep 0.8
  wait_idle
}

# match_one / miss_one : 答えを使って 1 組そろえる／ミスする
match_one() { local a b; a=$(first_down); b=$(pair_of "$a"); pick "$a"; pick "$b"; wait_idle; }
miss_one() { local a b; a=$(first_down); b=$(other_than "$a"); pick "$a"; pick "$b"; wait_idle; }

# realkey <Key> : 実キーボード（Input System の "Keyboard" デバイス）へ、通常の入力イベントとして押下→離しを積む
realkey() {
  local code="var kb = UnityEngine.InputSystem.InputSystem.GetDevice(\"Keyboard\") as UnityEngine.InputSystem.Keyboard; UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.$1)); return kb.name;"
  unity-cli editor eval --mode statements "$code" >/dev/null
  sleep 0.12
  unity-cli editor eval --mode statements "var kb = UnityEngine.InputSystem.InputSystem.GetDevice(\"Keyboard\") as UnityEngine.InputSystem.Keyboard; UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState()); return kb.name;" >/dev/null
  sleep 0.12
}
