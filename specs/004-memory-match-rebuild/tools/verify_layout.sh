#!/usr/bin/env bash
# カードの並びの点検: 解像度（縦横比）× 盤面ごとに、カードがテーブル内・画面内にあり、
# 互いにも得点枠とも重ならず、行ごとに並び、カーソルが選択中のカードに重なることを確かめる。
source "$(dirname "$0")/mm.sh"
echo "== verify_layout $(date)" >> "$MM_LOG"

# Game ビューの固定解像度を選ぶ（GameViewSizes をリフレクションで操作する。setres.cs.txt）
set_res() {
  local code
  code=$(sed "s/__W__/$1/; s/__H__/$2/" "$(dirname "${BASH_SOURCE[0]}")/setres.cs.txt")
  unity-cli editor eval --mode statements "$code" >/dev/null
  local i
  for i in $(seq 1 10); do
    sleep 0.5
    unity-cli editor eval 'UnityEngine.Screen.width + "x" + UnityEngine.Screen.height' | grep -q "\"$1x$2\"" && return 0
  done
  echo "resolution $1x$2 not applied" | tee -a "$MM_LOG"
}

restart_play
menu_item "Unlock All"; menu_item "Reveal Pairs On"

# 行・左右の位置: クラシック EASY/NORMAL/HARD, 対CPU 4 人, 対人 2 人
configs=("Classic 0 0 EASY" "Classic 0 1 NORMAL" "Classic 0 2 HARD" "VsCpu 4 2 CPU4" "VsHuman 5 0 HUMAN2")
for res in "1920 1080" "1280 720" "1440 1080" "1280 800" "2560 1080"; do
  set -- $res
  set_res "$1" "$2"
  for c in "${configs[@]}"; do
    read -r name row right label <<< "$c"
    keys UpArrow 12; keys LeftArrow 3; keys DownArrow "$row"; keys RightArrow "$right"
    key Space; sleep 0.9; wait_idle; sleep 0.3
    a=$(first_down); goto "$a"; sleep 0.2
    l=$(probe layout)
    [[ "$l" == "screen=$1x$2 "* ]] || l="(解像度が反映されていない) $l"
    check "LAYOUT-$1x$2-$label" "$l" bash -c "[[ '$l' == *' OK' ]]"
    shot "LAYOUT_${1}x${2}_${label}" >/dev/null
    key Escape; sleep 0.9
  done
done
set_res 1920 1080
echo "done"
