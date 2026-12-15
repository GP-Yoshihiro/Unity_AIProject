#!/usr/bin/env bash
# 002 F1〜F6, U1〜U4, U9, S1〜S6, FR-012 をキー入力だけで確かめる。
source "$(dirname "$0")/mm.sh"
echo "== verify_effects $(date)" >> "$MM_LOG"

restart_play
menu_item "Clear Temp Save"; menu_item "Reveal Pairs On"

# S4/S5: 音量（11 段階、SE 変更で確認音）
keys DownArrow 10
key RightArrow
check S4 "BGM 行の右で音量 6" bash -c "[[ '$(probe menu)' == *'bgm=6'* ]]"
key DownArrow; key LeftArrow; sleep 0.2
check S4-2 "SE 行の左で音量 6、確認用の音が鳴る" bash -c "[[ '$(probe menu)' == *'se=6'* && '$(probe fx)' == *'VolumeCheck'* ]]"
shot S4_menu_volume >/dev/null
restart_play
check S5 "再起動後も音量が保たれる" bash -c "[[ '$(probe menu)' == *'bgm=6 se=6'* ]]"
keys DownArrow 10; key LeftArrow; key DownArrow; key RightArrow; keys UpArrow 11

# U1, F1, F6: 暗転→明転、配る、Space で飛ばす
key Space; sleep 0.45
h=$(probe history)
check U1 "モード決定で暗転→明転" bash -c "[[ '$h' == *':fade'* ]]"
check F1 "カードを 1 枚ずつ配る（待ち演出）" bash -c "[[ '$h' == *'wait:deal'* ]]"
shot F1_deal >/dev/null
key Space; sleep 0.15
check F6-0 "配る途中の Space は飛ばしとして扱う" bash -c "[[ '$(probe history)' == *'skip:'* ]]"
check F6 "Space で配る演出を飛ばし、すぐ操作できる。その Space ではめくらない" bash -c "[[ '$(probe fx)' == *'wait= '* ]] && [[ '$(board)' != *U* ]]"

key R; sleep 0.9
f=$(probe fx)
check U2 "配り終えると READY → GO!（待ち演出）" bash -c "[[ '$f' == *'wait=ready'* || '$f' == *'wait=go'* || '$f' == *'sfx=Ready'* ]]"
shot U2_ready >/dev/null
check FR-012 "R は演出中も有効で、やり直しになる" bash -c "[[ '$(probe game)' == *'score=0 pairs=0'* ]]"
wait_idle

a=$(first_down); pick "$a"
check F2 "めくると横回転（めくりは待ち演出）" bash -c "[[ '$(probe history)' == *'wait:flip'* ]]"
wait_idle
b=$(pair_of "$a"); pick "$b"; sleep 0.3
check E1 "成立で粒が出る（段階 1 は 10 粒）" bash -c "[[ '$(probe history)' == *'combo:1:tier1:particles10'* ]]"
shot F5_collect_solo >/dev/null
sleep 0.5
check U4 "スコアは数え上がり、控えめな連続音" bash -c "[[ '$(probe fx)' == *'Tick:'* ]]"
c=$(first_down); d=$(other_than "$c"); pick "$c"; pick "$d"; sleep 0.25
shot E5_miss_shake >/dev/null
wait_idle; key Space; wait_idle

# U9: リザルトの発表を Space で飛ばす
for i in 1 2 3 4; do match_one; done
a=$(first_down); b=$(pair_of "$a"); pick "$a"; pick "$b"
sleep 1.2
key Space; sleep 0.15
r2=$(probe result)
check U9 "リザルトの途中の Space で全行が出そろう" bash -c "[[ '$(probe history)' == *'skip:result'* && '$r2' == *'スコア'* ]]"
key Space; sleep 0.5

# S1: 出来事ごとの効果音（ここまでと、対戦の手番交代・ゲームオーバー）
key Escape; sleep 0.8
keys DownArrow 4; key Space; sleep 0.8; wait_idle
miss_one; key Space; sleep 0.3
shot U3_band >/dev/null
check U3 "手番交代で次の人の名前と色の帯（待ち演出）" bash -c "[[ '$(probe history)' == *'wait:turn'* ]]"
key Escape; sleep 0.8; keys UpArrow 4
keys DownArrow 2; key Space; sleep 0.3
check L2-sound "未解放は決定できない音" bash -c "[[ '$(probe fx)' == *'sfx=Locked'* && '$(probe screen)' == Menu ]]"
keys UpArrow 2; key Space; sleep 0.8; wait_idle
for i in 1 2 3 4 5; do miss_one; [[ "$(probe game)" == *'end=None'* ]] && key Space; wait_idle; done
sleep 1.5
cnt=$(probe fx | grep -o 'counts=[^ ]*')
missing=""
for s in Cursor Flip Hide Deal Match Miss Turn Ready Go Tick Reveal Fanfare GameOver MenuMove MenuSelect Locked VolumeCheck Achievement; do
  [[ "$cnt" == *"$s:"* ]] || missing="$missing $s"
done
echo "  sounds: $cnt  missing:${missing:-none}" | tee -a "$MM_LOG"
check S1 "S1 の各出来事で異なる効果音が鳴った" bash -c "[[ -z '$missing' ]]"
check S6 "プロジェクトに音声ファイルがない" bash -c "[[ -z \"\$(find '$MM_ROOT/Assets' -iname '*.wav' -o -iname '*.mp3' -o -iname '*.ogg' -o -iname '*.aif*')\" ]]"
key Escape; sleep 0.8
echo "done"
