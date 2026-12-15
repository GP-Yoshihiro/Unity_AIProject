#!/usr/bin/env bash
# 001 B1〜B8, E3, V1, V3, V4 と 002 U3, U6, U7, F4 を、キー入力だけで確かめる。
source "$(dirname "$0")/mm.sh"
echo "== verify_versus $(date)" >> "$MM_LOG"

restart_play
menu_item "Clear Temp Save"; menu_item "Reveal Pairs On"
keys DownArrow 4; keys RightArrow 2
check B1 "対CPU 4 人をメニューで選べる" bash -c "[[ '$(probe menu)' == *'row=VsCpu'*'players=4'* ]]"
shot B1_menu_vscpu >/dev/null
key Space; sleep 3.0
shot U3_first_turn >/dev/null
wait_idle
g=$(probe game)
check B1-2 "人間 1 人＋CPU 3 人で始まる" bash -c "[[ '$g' == *'[P1 score'* && '$g' == *'[CPU 1(CPU)'* && '$g' == *'[CPU 3(CPU)'* ]]"
check B8 "ジョーカーなし 52 枚（13×4）が裏向き" bash -c "[[ '$g' == *'layout=13x4'* ]] && [[ \$(echo '$(board)' | tr ',' '\n' | grep -c '^D') == 52 ]]"

match_one
g=$(probe game)
check B2 "ペアは自分の取得（持ち主表示）、ペア+1、同じ人が続ける" bash -c "[[ '$g' == *'[P1 score=100 pairs=1 combo=1'* && '$g' == *'turn=0'* ]] && [[ \$(echo '$(board)' | tr ',' '\n' | grep -c '@0') == 2 ]]"
match_one
a=$(first_down); pick "$a"; sleep 0.4
shot V3_trump_flip >/dev/null
b=$(other_than "$a"); pick "$b"; sleep 0.5
g=$(probe game)
check B3 "ミス: -10・コンボ0・2 枚は見え、まだ自分の手番" bash -c "[[ '$g' == *'[P1 score=290 pairs=2 combo=0'* && '$g' == *'turn=0'* && '$g' == *'hide=True'* ]]"
key Space; sleep 0.45
shot U3_turn_band >/dev/null
g=$(probe game)
check B3-2 "Space で裏に戻って次の人（CPU 1）の手番" bash -c "[[ '$g' == *'turn=1'* && '$g' == *'hide=False'* ]]"
before=$(field cursor)
key LeftArrow; key LeftArrow; key Space
check B5-1 "CPU の手番中、人間の矢印・Space は効かない" bash -c "[[ '$(probe game)' != *'[P1 score=290 pairs=2 combo=0 max=2 miss=2'* ]]"

# CPU が自動で進め、全員に順番が回って 1 人目に戻るまで待つ
seen=""
for i in $(seq 1 120); do
  t=$(field turn); [[ "$seen" != *"$t"* ]] && seen="$seen$t"
  [[ "$t" == 0 && "$seen" == *3* ]] && break
  sleep 0.5
done
check B5 "CPU が自動でめくり、ミスなら戻して交代する" bash -c "[[ '$seen' == *1*2*3* ]]"
check B6 "4 人全員に順に手番が回り、最後の次は 1 人目" bash -c "[[ '$seen' == 1230 ]]"
shot V1_versus4 >/dev/null

# 人間の手番で残りを全部そろえて終わらせる
for i in $(seq 1 30); do [[ "$(field turn)" == 0 && "$(probe game)" == *'end=None'* ]] || break; match_one; done
for i in $(seq 1 120); do [[ "$(probe game)" == *'end=Completed'* ]] && break; [[ "$(field turn)" == 0 ]] && match_one || sleep 0.5; done
g=$(probe game)
check B4 "26 ペア取得で終了（ミスでゲームオーバーにならない）" bash -c "[[ '$g' == *'end=Completed'* ]]"
sleep 0.9
shot U6_result_partial >/dev/null
sleep 2.4
r=$(probe result)
shot U7_celebration_versus >/dev/null
check B4-2 "最終スコアの順位を表示（下位から、1 位は最後）" bash -c "[[ '$r' == *'RESULT / '*'1位'* ]] && [[ '$r' == *'1位   P1'* ]]"
check U7 "人間が 1 位なら祭り演出" bash -c "[[ '$r' == *'celebrate=True'* ]]"
check R5 "対CPU は人間のスコアをランキング候補にする" bash -c "[[ '$r' == *'candidates=1'* && '$r' == *'P1  ランキング 1 位'* ]]"
key Space; sleep 0.8
p=$(probe progress)
check H10 "対CPU で 1 位 → 勝負師・卓の王者" bash -c "[[ '$p' == *'H10=20'* && '$p' == *'H11=20'* ]]"

key R; wait_idle
g=$(probe game)
check B7 "R で同じモードと人数、全員 0・1 人目の手番・新しい配置" bash -c "[[ '$g' == *'players=4'* && '$g' == *'turn=0'* && '$g' == *'[P1 score=0 pairs=0'* && '$g' == *'[CPU 3(CPU) score=0 pairs=0'* ]] && [[ \$(echo '$(board)' | tr ',' '\n' | grep -c '^D') == 52 ]]"

key Escape; sleep 0.8
check B7-2 "Esc でモード選択へ戻る" bash -c "[[ '$(probe screen)' == Menu ]]"
key DownArrow; key LeftArrow; key Space; sleep 0.8; wait_idle
g=$(probe game)
check B1-3 "対人 3 人はすべて人間" bash -c "[[ '$g' == *'players=3'* && '$g' != *'(CPU)'* ]]"
miss_one; key Space; wait_idle
check B6-2 "対人でもミスで次の人（P2）が操作できる" bash -c "[[ $(field turn) == 1 ]]"
match_one
check E3 "P2 の成立で P2 の得点とコンボ" bash -c "[[ '$(probe game)' == *'[P2 score=100 pairs=1 combo=1'* ]]"
shot V1_versus3 >/dev/null
key Escape; sleep 0.8
echo "done"
