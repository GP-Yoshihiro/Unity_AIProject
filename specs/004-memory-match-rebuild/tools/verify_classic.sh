#!/usr/bin/env bash
# 001 M1〜M6, A1〜A4, D1〜D3, E1/E2, V2 と 003 H1/L3 の一部を、キー入力だけで確かめる。
source "$(dirname "$0")/mm.sh"
echo "== verify_classic $(date)" >> "$MM_LOG"

restart_play
menu_item "Clear Temp Save"; menu_item "Reveal Pairs On"
start_mode 0 0

g=$(probe game)
check M1 "12 枚すべて裏・成立0・ミス0・スコア0・終了表示なし" \
  bash -c "[[ '$(board)' != *U* && '$(board)' != *M* ]] && [[ '$g' == *'layout=4x3'* && '$g' == *'score=0 pairs=0'* && '$g' == *'miss=0'* && '$g' == *'end=None'* ]]"
shot M1_initial >/dev/null

key LeftArrow; key UpArrow
check FR-02 "カーソルは左上から始まり端で止まる" bash -c "[[ $(field cursor) == 0 ]]"

a=$(first_down); pick "$a"; sleep 0.35
check M2 "1 枚だけ表になる" bash -c "[[ \$(echo '$(board)' | tr ',' '\n' | grep -c '^U') == 1 ]]"
shot M2_flip >/dev/null
b=$(pair_of "$a"); pick "$b"; sleep 0.35
g=$(probe game)
check M3a "成立: 2 枚が表のまま・成立+1・スコア+100" bash -c "[[ '$g' == *'score=100 pairs=1 combo=1'* ]] && [[ \$(echo '$(board)' | tr ',' '\n' | grep -c '^M') == 2 ]]"
shot M3_match >/dev/null
wait_idle

c=$(first_down); d=$(other_than "$c"); pick "$c"; pick "$d"; sleep 0.4
g=$(probe game)
check M3b "ミス: ミス+1・-10・2 枚が見え続ける" bash -c "[[ '$g' == *'score=90 pairs=1 combo=0 max=1 miss=1'* && '$g' == *'hide=True'* ]]"
shot M3_miss >/dev/null
check A2 "ミスで連続数が 0 に戻る" bash -c "[[ '$g' == *'combo=0'* ]]"
e=$(first_down); pick "$e"; sleep 0.4
check M3b-2 "次の Space は戻すだけで新しいカードをめくらない" bash -c "[[ \$(echo '$(board)' | tr ',' '\n' | grep -c '^U') == 0 ]]"

m=$(board | python -c "import sys; print(next(j for j,x in enumerate(sys.stdin.read().strip().split(',')) if x[0]=='M'))")
before=$(board); pick "$m"; sleep 0.3
check M4 "成立済みのカードで Space を押しても変わらない" bash -c "[[ '$(board)' == '$before' ]]"

# A1: R で新しい配置から 6 連続成立 → 100,200,300,400,500,500 = 2000
key R; wait_idle
g=$(probe game)
check M6 "R で全部裏・0 に戻り、カーソルも左上" bash -c "[[ '$g' == *'score=0 pairs=0 combo=0 max=0 miss=0'* && '$g' == *'cursor=0'* && '$(board)' != *U* && '$(board)' != *M* ]]"
for i in 1 2 3 4; do match_one; done
a=$(first_down); b=$(pair_of "$a"); pick "$a"; pick "$b"; sleep 0.3
shot E1_combo5 >/dev/null
g=$(probe game)
check A1 "5 連続目の成立で +500（合計 1500）" bash -c "[[ '$g' == *'score=1500 pairs=5 combo=5'* ]]"
check A3 "画面の COMBO 枠が連続数を表示" bash -c "[[ '$g' == *'COMBO=5'* ]]"
wait_idle
a=$(first_down); b=$(pair_of "$a"); pick "$a"; pick "$b"; sleep 0.25
g=$(probe game)
check M5a "最後のペアでクリア（6 連続目も +500 で 2000）" bash -c "[[ '$g' == *'score=2000 pairs=6 combo=6'* && '$g' == *'end=Cleared'* ]]"
sleep 2.5
shot M5_clear >/dev/null
r=$(probe result)
check U5 "ソロのリザルト: CLEAR! → ペア → ミス → スコア" bash -c "[[ '$r' == *'CLEAR! / ペア 6 / ミス 0 / スコア'* ]]"
check R3 "上位 10 件に入りイニシャル入力が出る（初期値 AAA）" bash -c "[[ '$r' == *'[AAA]'* ]]"
cur=$(field cursor); key RightArrow
check M5a-2 "クリア後は矢印でカーソルが動かない" bash -c "[[ $(field cursor) == $cur ]]"
key UpArrow; key UpArrow; key RightArrow; key DownArrow; sleep 0.2
check R3-2 "上下で文字・左右で位置（循環）" bash -c "[[ '$(probe result)' == *'[ACZ]'* ]]"
key Space; sleep 0.5
p=$(probe progress)
check R3-3 "Space で確定し、イニシャルが保存される" bash -c "[[ '$p' == *'initials=ACZ'* ]]"
sleep 0.3
check H1 "実績解除の通知が出る（H01 はじめてのクリア）" bash -c "[[ '$(probe fx)' == *'実績解除'* || '$p' == *'H01=20'* ]]"
shot H1_toast >/dev/null
check H1-2 "H01・H04・H05・H12 を達成" bash -c "[[ '$p' == *'H01=20'* && '$p' == *'H04=20'* && '$p' == *'H05=20'* && '$p' == *'H12=20'* ]]"

# M5 ゲームオーバー
key R; wait_idle
for i in 1 2 3 4; do miss_one; key Space; wait_idle; done
a=$(first_down); b=$(other_than "$a"); pick "$a"; pick "$b"; sleep 0.4
g=$(probe game)
check M5b "5 回目のミスで即ゲームオーバー、最後の 2 枚は表のまま" bash -c "[[ '$g' == *'end=GameOver'* && '$g' == *'miss=5'* ]] && [[ \$(echo '$(board)' | tr ',' '\n' | grep -c '^U') == 2 ]]"
sleep 1.8
shot M5_gameover >/dev/null
check U8 "ゲームオーバーは祭り演出なし" bash -c "[[ '$(probe result)' == *'celebrate=False'* ]]"
before=$(board); key Space; key LeftArrow; sleep 0.2
check M5b-2 "終了後は R 以外を受け付けない" bash -c "[[ '$(board)' == '$before' ]]"
key R; wait_idle
check M6-2 "終了後の R で再び遊べる" bash -c "[[ '$(probe game)' == *'end=None'* && '$(board)' != *U* ]]"
shot M6_restart >/dev/null

# D1〜D3（NORMAL と HARD は H01/H02 で解放済み → H02 未達なので Unlock All を使う）
key Escape; sleep 0.8
menu_item "Unlock All"; sleep 0.3
key RightArrow; key Space; sleep 0.8; wait_idle
check D1-N "NORMAL は 16 枚（4×4）・ミス上限 10" bash -c "[[ '$(probe game)' == *'layout=4x4'* && '$(probe game)' == *'ミス=0/10'* ]]"
shot D1_NORMAL >/dev/null
key Escape; sleep 0.8; key RightArrow; key Space; sleep 0.8; wait_idle
check D1-H "HARD は 24 枚（6×4）・ミス上限 20" bash -c "[[ '$(probe game)' == *'layout=6x4'* && '$(probe game)' == *'ミス=0/20'* ]]"
shot D1_HARD >/dev/null
match_one; key R; wait_idle
check D3 "R で同じ難易度の初期状態" bash -c "[[ '$(probe game)' == *'layout=6x4'* && '$(probe game)' == *'score=0 pairs=0'* ]]"
key Escape; sleep 0.8
echo "done"
