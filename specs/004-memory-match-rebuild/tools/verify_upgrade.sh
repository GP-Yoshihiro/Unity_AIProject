#!/usr/bin/env bash
# 003 A1〜A4, T1〜T5, N1〜N4, R1〜R6, H1〜H3, L1〜L5, FR-019, FR-020 をキー入力だけで確かめる。
source "$(dirname "$0")/mm.sh"
echo "== verify_upgrade $(date)" >> "$MM_LOG"

restart_play
menu_item "Clear Temp Save"; menu_item "Reveal Pairs On"
m=$(probe menu); p=$(probe progress)
check L1 "記録なし: クラシック EASY・対CPU・対人だけ。裏は赤、テーブルは緑だけ" \
  bash -c "[[ '$p' == *'backs=Red tables=Green'* ]]"
key DownArrow; sleep 0.2
check L2 "未解放のモードに鍵と解放条件" bash -c "[[ '$(probe menu)' == *'lock=クラシックをクリアで解放'* ]]"
shot L2_locked >/dev/null
key Space; sleep 0.3
check L2-2 "決定しても始まらない" bash -c "[[ '$(probe screen)' == Menu ]]"
key UpArrow; key RightArrow; sleep 0.2
check L2-3 "未解放の難易度にも鍵" bash -c "[[ '$(probe menu)' == *'difficulty=Normal'*'lock=クラシックをクリアで解放'* ]]"
key LeftArrow

# L3: クラシック EASY をクリアして H01 → NORMAL とタイムアタックが解放
key Space; sleep 0.8; wait_idle
while [[ "$(probe game)" == *'end=None'* ]]; do match_one; done
sleep 3.2; key Space; sleep 0.6
shot H1_toast_unlock >/dev/null
sleep 8; h=$(probe history)
check L3 "実績の通知に続いて NEW: の通知" bash -c "[[ '$h' == *'toast:実績解除:_はじめてのクリア'*'toast:NEW:_NORMAL'*'toast:NEW:_タイムアタック'* ]]"
key Escape; sleep 0.8
key DownArrow; sleep 0.2
check L3-2 "メニューに戻るとタイムアタックが選べる" bash -c "[[ '$(probe menu)' == *'row=TimeAttack'*'lock=-'* ]]"

# タイムアタック（A1〜A4）
key Space; sleep 0.8; wait_idle
t0=$(field time); sleep 1.5; t1=$(field time)
check A1 "GO から 0.1 秒単位で経過時間を数える" bash -c "[[ '$(probe history)' == *'clock:start:0.0'* ]] && python -c 'import sys; sys.exit(0 if float(\"$t1\") > float(\"$t0\") + 1.0 else 1)'"
before=$(field time); miss_one; after=$(field time)
check A2 "ミスで +5 秒（ゲームオーバーにならない）" bash -c "python -c 'import sys; sys.exit(0 if float(\"$after\") - float(\"$before\") >= 5.0 else 1)' && [[ '$(probe game)' == *'end=None'* ]]"
shot A2_penalty >/dev/null
key Space; wait_idle
while [[ "$(probe game)" == *'end=None'* ]]; do match_one; done
tA=$(field time); sleep 1; tB=$(field time)
check A3 "最後の成立で時間が止まる" bash -c "[[ '$tA' == '$tB' ]] && [[ '$(probe game)' == *'end=Cleared'* ]]"
sleep 2.5
r=$(probe result)
check A3-2 "リザルトにタイム・ミス数・スコア" bash -c "[[ '$r' == *'タイム '*' 秒 / ミス 1 / スコア'* ]]"
shot A3_result >/dev/null
key Space; sleep 0.5
check A4 "タイムの記録（短いほど上位）が保存される" bash -c "[[ '$(probe progress)' == *'H07=20'* ]] || grep -q '^rec ta-easy ' \"$(probe progress | grep -o 'save=[^ ]*' | cut -d= -f2)\""

# 全解放して、制限時間とエンドレス
key Escape; sleep 0.8
menu_item "Unlock All"; sleep 0.3
key DownArrow; keys LeftArrow 2; key RightArrow; key Space; sleep 0.8; wait_idle
g=$(probe game)
check T1 "制限時間は残り 60.0 秒から、盤面は選んだ難易度" bash -c "[[ '$g' == *'layout=4x4'* ]] && python -c 'import sys; sys.exit(0 if 58.0 < float(\"$(field time)\") <= 60.0 else 1)'"
match_one
check T2 "成立で +3 秒（+3.0 を表示）" bash -c "[[ '$(probe history)' == *'time:TimeBonus:+3'* ]]"
pen0=$(probe history | grep -o 'time:TimePenalty' | wc -l)
miss_one
pen1=$(probe history | grep -o 'time:TimePenalty' | wc -l)
check T2-2 "ミスで時間は減らない（ペナルティなし、-10 点）" bash -c "[[ $pen0 == $pen1 && '$(probe game)' == *'miss=1'* ]]"
key Space; wait_idle
while [[ "$(probe game)" == *'pairs='[1-7]' '* ]]; do a=$(first_down); b=$(pair_of "$a"); pick "$a"; pick "$b"; sleep 0.4; done
tA=$(field time); sleep 0.8; tB=$(field time)
shot T3_redeal >/dev/null
check T3 "盤面をそろえると配り直し、その間は時間が止まる" bash -c "[[ '$(probe history)' == *'wait:stage-clear'* ]] && [[ '$tA' == '$tB' ]]"
wait_idle
g=$(probe game)
check T3-2 "同じ枚数の新しい盤面、コンボは続く" bash -c "[[ '$g' == *'layout=4x4'* && '$g' == *'combo=7'* ]] && [[ '$(board)' != *M* ]]"
match_one
a=$(first_down); pick "$a"
echo "  waiting for time up..."
for i in $(seq 1 200); do [[ "$(probe game)" == *'end=TimeUp'* ]] && break; sleep 0.5; done
sleep 2.6
g=$(probe game); r=$(probe result)
check T4 "0 秒で終了、リザルトに成立ペア数（合計）とスコア" bash -c "[[ '$g' == *'end=TimeUp'* && '$r' == *'TIME UP / 成立ペア 9 / スコア'* ]]"
shot T4_result >/dev/null
key Space; sleep 0.5
check T5 "スコアの記録" bash -c "grep -q '^rec tl-normal ' \"$(probe progress | grep -o 'save=[^ ]*' | cut -d= -f2)\""

key Escape; sleep 0.8; key DownArrow; key Space; sleep 0.8; wait_idle
g=$(probe game)
check N1 "エンドレス STAGE 1 は 12 枚（4×3）、残りミス 10" bash -c "[[ '$g' == *'layout=4x3'* && '$g' == *'stage=1 missesLeft=10'* && '$g' == *'STAGE=1'* ]]"
miss_one; key Space; wait_idle
check N3 "ミスで残りミスが 1 減る" bash -c "[[ '$(field missesLeft)' == 9 ]]"
while [[ "$(field stage)" == 1 ]]; do match_one; done
shot N2_stage_clear >/dev/null
check N2 "STAGE CLEAR の後に次のステージ" bash -c "[[ '$(probe history)' == *'wait:stage-clear'* ]]"
wait_idle
g=$(probe game)
check N1-2 "STAGE 2 は 16 枚（4×4）、スコアを引き継ぎ、残りミスは 3 回復（上限 10）" bash -c "[[ '$g' == *'layout=4x4'* && '$g' == *'stage=2 missesLeft=10'* && '$g' != *'score=0 '* ]]"
while [[ "$(field stage)" == 2 ]]; do match_one; done; wait_idle
g=$(probe game)
check N1-3 "STAGE 3 以降は 24 枚（6×4）" bash -c "[[ '$g' == *'layout=6x4'* && '$g' == *'stage=3'* ]]"
shot N1_stage3 >/dev/null
for i in $(seq 1 10); do miss_one; [[ "$(probe game)" == *'end=None'* ]] && key Space; wait_idle; done
sleep 2.4
check N4 "残りミス 0 でゲームオーバー、到達ステージを表示" bash -c "[[ '$(probe game)' == *'end=GameOver'* && '$(probe result)' == *'到達ステージ 3'* ]]"
key Space; sleep 0.5

# R4 ランキング画面
key Escape; sleep 0.8
keys DownArrow 3; key Space; sleep 0.8
r=$(probe result)
check R4 "ランキング画面に順位・イニシャル・値・日付" bash -c "[[ '$(probe screen)' == Ranking && '$r' == *'category=classic-easy'*'AAA:'* ]]"
shot R4_ranking >/dev/null
keys RightArrow 3
check R4-2 "左右で区分を切り替える（タイムアタック EASY）" bash -c "[[ '$(probe result)' == *'category=ta-easy'* ]]"
shot R4_ranking_ta >/dev/null
key Escape; sleep 0.8
key DownArrow; key Space; sleep 0.8
check H2 "実績一覧（未達成も条件とともに）" bash -c "[[ '$(probe screen)' == Achievements ]]"
shot H2_achievements >/dev/null
key Escape; sleep 0.8

# L4 見た目
key DownArrow; key RightArrow; key DownArrow; key RightArrow; sleep 0.3
check L4 "カード裏とテーブルを解放済みから選べる" bash -c "[[ '$(probe menu)' == *'back=Blue table=Red'* ]]"
shot L4_menu_look >/dev/null
keys UpArrow 9; key Space; sleep 0.8; wait_idle
shot L4_game_look >/dev/null

# R6 / SC-002: 再起動しても残る
saved=$(cat "$(probe progress | grep -o 'save=[^ ]*' | cut -d= -f2)")
restart_play
p=$(probe progress)
now=$(cat "$(echo "$p" | grep -o 'save=[^ ]*' | cut -d= -f2)")
check R6 "再起動後もランキング・実績・見た目・イニシャルが残る" bash -c "[[ '$p' == *'H01=20'* ]] && [[ '$(probe menu)' == *'back=Blue table=Red'* ]] && [[ '$now' == '$saved' ]]"

# FR-019: 途中でやり直したゲームは何も変えない
key Space; sleep 0.8; wait_idle
for i in 1 2 3 4 5; do match_one; done
key R; wait_idle; key Escape; sleep 0.8
now=$(cat "$(probe progress | grep -o 'save=[^ ]*' | cut -d= -f2)")
check FR-019 "途中でやり直した・戻ったゲームは記録も実績も変えない" bash -c "[[ '$now' == '$saved' ]]"

# FR-020: 壊れた保存データ
menu_item "Corrupt Temp Save"; sleep 0.3
check FR-020 "壊れた保存データでも記録のない状態で遊べる" bash -c "[[ '$(probe progress)' == *'achieved=[H01=-'* && '$(probe screen)' == Menu ]]"
key Space; sleep 0.8; wait_idle; match_one
check FR-020-2 "その状態でゲームが進む" bash -c "[[ '$(probe game)' == *'pairs=1'* ]]"
key Escape; sleep 0.8
menu_item "Clear Temp Save"
echo "done"
