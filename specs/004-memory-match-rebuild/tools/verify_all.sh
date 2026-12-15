#!/usr/bin/env bash
# 全コンテンツの通し確認: 記録のない状態から、解放の順に 16 区分すべてを最後まで遊び、
# 12 の実績、4 種のカード裏と 4 色のテーブル、ランキングと実績の画面まで確かめる。
source "$(dirname "$0")/mm.sh"
echo "== verify_all $(date)" >> "$MM_LOG"

# メニューの行へ: 行番号（0=クラシック…5=対人）と、左右の値（難易度 0〜2 / 人数 2〜4）
open_mode() {
  local row=$1 value=$2
  keys UpArrow 12; keys DownArrow "$row"
  if ((row >= 4)); then keys LeftArrow 3; keys RightArrow $((value - 2)); elif ((row != 3)); then keys LeftArrow 3; keys RightArrow "$value"; fi
  key Space; sleep 0.9; wait_idle
}

# 結果の発表を待ち、イニシャル入力があればすべて確定し、メニューへ戻る
finish() {
  local label=$1
  for i in $(seq 1 40); do [[ "$(probe game)" == *'phase=Play'* ]] || break; sleep 0.5; done
  sleep 3
  local r g
  r=$(probe result); g=$(probe game)
  check "PLAY-$label" "最後まで遊べてリザルトが出る ($(echo "$g" | grep -o 'end=[A-Za-z]*'))" bash -c "[[ '$g' != *'end=None'* && '$r' == *'result={'* ]]"
  shot "ALL_${label}" >/dev/null
  for i in 1 2 3 4; do [[ "$(probe result)" == *'initials={'* ]] && { key Space; sleep 0.6; } ; done
  key Escape; sleep 1
  check "MENU-$label" "メニューへ戻れる" bash -c "[[ '$(probe screen)' == Menu ]]"
}

clear_board() { for i in $(seq 1 40); do [[ "$(probe game)" == *'end=None'* && "$(probe game)" == *'awaiting=False'* ]] || break; match_one; done; }

restart_play
menu_item "Clear Temp Save"; menu_item "Reveal Pairs On"
unity-cli tool call clear_console >/dev/null

# クラシック EASY → NORMAL → HARD（H01〜H06, H12）
open_mode 0 0; clear_board; finish CLASSIC_EASY
open_mode 0 1; clear_board; finish CLASSIC_NORMAL
open_mode 0 2; clear_board; finish CLASSIC_HARD

# タイムアタック（EASY は 30 秒以内で H07）
open_mode 1 0; clear_board; finish TA_EASY
open_mode 1 1; clear_board; finish TA_NORMAL
open_mode 1 2; clear_board; finish TA_HARD

# 制限時間（EASY は 15 ペア以上で H08、NORMAL/HARD は何もせず時間切れまで）
open_mode 2 0
for i in $(seq 1 40); do
  [[ "$(probe game)" =~ pairs=([0-9]+) ]] && (( BASH_REMATCH[1] >= 15 )) && break
  [[ "$(probe game)" == *'end=None'* ]] || break
  if [[ "$(probe game)" == *'awaiting=True'* ]]; then wait_idle; else match_one; fi
done
for i in $(seq 1 200); do [[ "$(probe game)" == *'end=TimeUp'* ]] && break; sleep 0.5; done
finish TL_EASY
open_mode 2 1; for i in $(seq 1 160); do [[ "$(probe game)" == *'end=TimeUp'* ]] && break; sleep 0.5; done; finish TL_NORMAL
open_mode 2 2; for i in $(seq 1 160); do [[ "$(probe game)" == *'end=TimeUp'* ]] && break; sleep 0.5; done; finish TL_HARD

# エンドレス: ステージ 5 まで進み（H09）、ミスで終える
open_mode 3 0
for i in $(seq 1 80); do
  [[ "$(field stage)" -ge 5 ]] && break
  if [[ "$(probe game)" == *'awaiting=True'* ]]; then wait_idle; else match_one; fi
done
wait_idle
for i in $(seq 1 12); do [[ "$(probe game)" == *'end=None'* ]] || break; miss_one; [[ "$(probe game)" == *'end=None'* ]] && key Space; wait_idle; done
finish ENDLESS

# 対CPU 2〜4 人（人間が手番のたびにそろえる → H10、4 人で H11）、対人 2〜4 人（P1 が全部そろえる）
for n in 2 3 4; do
  open_mode 4 "$n"
  for i in $(seq 1 200); do
    [[ "$(probe game)" == *'end=None'* ]] || break
    if [[ "$(field turn)" == 0 ]]; then match_one; else sleep 0.5; fi
  done
  finish "VSCPU_$n"
done
for n in 2 3 4; do open_mode 5 "$n"; clear_board; finish "VSHUMAN_$n"; done

# 記録・実績・解放
sleep 6
p=$(probe progress)
check ALL-H "12 の実績をすべて達成" bash -c "[[ \$(echo '$p' | grep -o 'H[0-9][0-9]=20' | wc -l) == 12 ]]"
check ALL-L "カード裏 4 種・テーブル 4 色が解放" bash -c "[[ '$p' == *'backs=Red/Blue/Gold/Black tables=Green/Red/Blue/Purple'* ]]"
keys UpArrow 12; keys DownArrow 6; key Space; sleep 1
empty=""
for i in $(seq 1 16); do
  r=$(probe result); [[ "$r" == *'entries=[]'* ]] && empty="$empty $(echo "$r" | grep -o 'category=[^ ]*')"
  key RightArrow
done
check ALL-R "16 区分すべてにランキングの記録がある" bash -c "[[ -z '$empty' ]]"
shot ALL_ranking >/dev/null
key Escape; sleep 1; key DownArrow; key Space; sleep 1
shot ALL_achievements >/dev/null
key Escape; sleep 1

# 見た目: カード裏 4 種 × テーブル 4 色をすべて選べ、ゲーム中に反映される
keys DownArrow 1; keys LeftArrow 3
for b in 0 1 2 3; do
  keys UpArrow 12; keys DownArrow 8; keys LeftArrow 3; keys RightArrow "$b"
  key DownArrow; keys LeftArrow 3; keys RightArrow "$b"
  m=$(probe menu)
  check "LOOK-$b" "$(echo "$m" | grep -o 'back=[A-Za-z]* table=[A-Za-z]*') を選べる" bash -c "[[ '$m' != *'back=Red table=Green'* || $b == 0 ]]"
  keys UpArrow 12; key Space; sleep 0.9; wait_idle
  shot "ALL_look_$b" >/dev/null
  key Escape; sleep 1
done
keys UpArrow 12; keys DownArrow 8; keys LeftArrow 3; key DownArrow; keys LeftArrow 3

errs=$(unity-cli --output json tool call read_console --json '{"logTypes":["Error","Exception"],"count":20}' | grep -c 'MemoryMatch' || true)
check ALL-ERR "通しで遊んだ間、ゲームのエラーが 0 件" bash -c "[[ '$errs' == 0 ]]"
echo "done"
