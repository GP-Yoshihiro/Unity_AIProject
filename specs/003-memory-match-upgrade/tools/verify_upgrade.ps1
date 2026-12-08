# 003 バージョンアップの実証（quickstart.md の要所: Q1〜Q6, Q10, Q11）。裏の絵柄は読まず、めくって見えたものだけを覚える。
# 先に Play を止めておく。保存先は検証用（verify_progress.txt）に替え、プレイヤーの記録には触れない。最後に ReloadScene。
param([string[]]$Only = @())
$t001 = "$PSScriptRoot/../../001-memory-match/tools"
. "$t001/mm.ps1"; . "$t001/lib2.ps1"
$script:ev = "$script:root\specs\003-memory-match-upgrade\evidence"
New-Item -ItemType Directory -Force $script:ev | Out-Null
$script:ng = 0

function P { $p = (UC get_component_values '{"gameObjectName":"Game","componentType":"MemoryGame"}').data.properties; $o = @{}; foreach ($n in $p.PSObject.Properties.Name) { $o[$n] = $p.$n.value }; [pscustomobject]$o }
function D($v) { "$($v.Screen) $($v.Mode)$($v.Difficulty) $($v.Phase) stage=$($v.Stage) clock=$($v.Clock) run=$($v.ClockRunning) pairs=$($v.TotalPairs) left=$($v.MissesLeft) miss=$($v.Misses)/$($v.TotalMisses) score=$($v.Score) best=$($v.Best) ach=[$($v.Achieved)] toast=[$($v.ToastLog)]" }
function Chk($name, $cond, $v) { if (-not $cond) { $script:ng++ }; "{0} {1} | {2}" -f $(if ($cond) {'OK '} else {'NG '}), $name, (D $v) }
function Shot3([string]$n) {
    $null = UC manage_windows '{"action":"focus","windowType":"GameView"}'; Start-Sleep -Milliseconds 300
    $r = UC capture_screenshot '{"captureMode":"game","includeUI":true,"width":1280,"height":720}'
    if ($r.success) { Copy-Item $r.data.path "$script:ev\$n.png"; "shot $n" } else { "shot failed $n" }
}
function WaitFor([scriptblock]$cond, [double]$limit = 20) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt $limit) { $v = P; if (& $cond $v) { return $v }; Start-Sleep -Milliseconds 200 }
    Write-Host "TIMEOUT"; P
}
function SetUnlockAll([bool]$on) { $null = UC stop_game; Start-Sleep 3; Eval ('var g=UnityEngine.GameObject.Find("Game").GetComponent("MemoryGame"); var so=new UnityEditor.SerializedObject(g); so.FindProperty("unlockAll").boolValue=' + $(if ($on) {'true'} else {'false'}) + '; so.ApplyModifiedPropertiesWithoutUndo(); return "unlockAll=' + $on + '";') }
function ToMenuLine([int]$line) { for ($k = 0; $k -lt 12; $k++) { FastKey 'upArrow' }; for ($k = 0; $k -lt $line; $k++) { FastKey 'downArrow' } }

# 見えたカードを覚えながら、今の盤面を全部そろえる。misses 回だけ、わざと違う2枚をめくる
$script:seen = @{}
function Learn { $a = (V).Cards -split ' '; for ($i = 0; $i -lt $a.Count; $i++) { if ($a[$i] -ne '--' -and -not $a[$i].EndsWith('*')) { $script:seen[$i] = $a[$i] } elseif ($a[$i].EndsWith('*')) { $script:seen.Remove($i) } } }
function Turn { if ((V).Phase -eq 'ShowingMiss') { FastKey 'space'; Start-Sleep -Milliseconds 200 } }
function SolveBoard([int]$misses = 0) {
    $script:seen = @{}
    $startStage = (P).Stage
    for ($n = 0; $n -lt 80; $n++) {
        $v = P
        if ($v.Phase -in 'Cleared', 'GameOver' -or $v.Stage -ne $startStage) { return }
        Turn; Learn
        $down = @(Down (V))
        if ($misses -gt 0) {
            $known = @($script:seen.Keys | ? { $down -contains $_ })
            $pair = $null
            foreach ($a in $known) { foreach ($b in $known) { if ($a -ne $b -and $script:seen[$a] -ne $script:seen[$b]) { $pair = @($a, $b) } } }
            if ($pair) { Flip2 $pair[0]; Flip2 $pair[1]; Learn; $misses--; continue }
            $unknown = @($down | ? { -not $script:seen.ContainsKey($_) })
            Flip2 $unknown[0]; Learn; Flip2 $unknown[1]; Learn; continue
        }
        $groups = $script:seen.Keys | ? { $down -contains $_ } | Group-Object { $script:seen[$_] } | ? Count -ge 2
        if ($groups) { $g = @($groups)[0].Group; Flip2 $g[0]; Flip2 $g[1]; Learn; continue }
        $unknown = @($down | ? { -not $script:seen.ContainsKey($_) })
        if ($unknown.Count -eq 0) { return }
        Flip2 $unknown[0]; Learn
        $code = $script:seen[$unknown[0]]
        $mate = @($script:seen.Keys | ? { $_ -ne $unknown[0] -and $down -contains $_ -and $script:seen[$_] -eq $code })
        if ($mate) { Flip2 $mate[0] } elseif ($unknown.Count -gt 1) { Flip2 $unknown[1] }
        Learn
    }
}
function StartMode([int]$line, [int]$right = 0) { ToMenuLine $line; for ($k = 0; $k -lt $right; $k++) { FastKey 'rightArrow' }; FastKey 'space'; WaitFor { param($v) $v.Screen -eq 'Game' -and -not $v.Blocking } | Out-Null }
function Enter([int]$ups = 0) {
    $v = WaitFor { param($v) $v.Screen -eq 'Initials' -or ($v.ResultRevealed -match '^(\d+)/\1$' -and -not $v.Blocking) } 30
    if ($v.Screen -ne 'Initials') { return $v }
    for ($k = 0; $k -lt $ups; $k++) { FastKey 'upArrow' }
    FastKey 'space'; Start-Sleep -Milliseconds 300; P
}

$null = UC stop_game; Start-Sleep 3; ReloadScene | Out-Null; UseSeed 7 | Out-Null; UseVerifySave $false | Out-Null
StartPlay | Out-Null

"-- L1/L2 鍵（記録なし）"
$v = P; Chk 'L1 記録なしで実績0・解放なし' ($v.Achieved -eq '' -and $v.Unlocked -eq '') $v
FastKey 'downArrow'; $v = P; Chk 'L2 TIME ATTACK は鍵' ($v.MenuLocked -eq $true) $v
FastKey 'space'; Start-Sleep -Milliseconds 600; $v = P; Chk 'L2 鍵の行では始まらない' ($v.Screen -eq 'Menu' -and $v.Phase -eq 'Menu') $v
FastKey 'upArrow'; FastKey 'rightArrow'; $v = P; Chk 'L2 NORMAL は鍵' ($v.MenuLocked -eq $true) $v
Shot3 'L2_locked'
FastKey 'leftArrow'

"-- R3/H1 クラシック EASY をノーミスでクリア → イニシャル → 実績・解放"
StartMode 0
SolveBoard
$v = WaitFor { param($v) $v.Screen -eq 'Initials' } 30
Chk 'R3 上位に入りイニシャル入力（初期値 AAA）' ($v.Screen -eq 'Initials' -and $v.Initials -eq 'AAA') $v
FastKey 'upArrow'; FastKey 'rightArrow'; FastKey 'downArrow'; $v = P
Chk 'R3 ↑で次の文字・↓で前の文字（A の前は Z）' ($v.Initials -eq 'BZA') $v
Shot3 'R3_initials'
FastKey 'space'; Start-Sleep -Milliseconds 500; $v = P
Chk 'H1 H01・H12 を達成（ミス0なら H04 も）' ($v.Achieved -match 'H01' -and $v.Achieved -match 'H12' -and (($v.Achieved -match 'H04') -eq ([int]$v.Misses -eq 0))) $v
Chk 'L3 NORMAL・TIME ATTACK を解放して通知' ($v.ToastLog -match 'ACH:H01' -and $v.ToastLog -match 'ACH:H12' -and $v.ToastLog -match 'NEW:Normal' -and $v.ToastLog -match 'NEW:TimeAttack' -and $v.Unlocked -match 'TimeAttack') $v
Start-Sleep -Milliseconds 400; Shot3 'H1_toast'
Chk 'R4 Solo-EASY の1位に登録' ($v.RankingCategory -eq 'Solo-EASY' -and $v.RankingLines -match '^1 BZA ') $v

"-- A1〜A4 タイムアタック EASY（ミス2回）"
FastKey 'escape'; WaitFor { param($v) $v.Screen -eq 'Menu' -and -not $v.Blocking } | Out-Null
ToMenuLine 1; $v = P; Chk 'L3 TIME ATTACK が選べる' ($v.MenuLocked -eq $false) $v
FastKey 'space'
$v = WaitFor { param($v) $v.Screen -eq 'Game' -and -not $v.Blocking }
$sw = [Diagnostics.Stopwatch]::StartNew()
Chk 'A1 GO の後に時計が動く' ($v.ClockRunning -eq $true) $v
SolveBoard 2
$wall = $sw.Elapsed.TotalSeconds
$v = P
$clock = [double]$v.Clock
$expect = $wall + 5 * [int]$v.Misses
Chk ("A2/A3 ミス{2}回で +{3}秒、終了で止まる（時計 {0:0.0} / 実時間+ペナルティ {1:0.0}、CLI の往復ぶん最大1.5秒の差を許す）" -f $clock, $expect, $v.Misses, (5 * [int]$v.Misses)) ($v.Phase -eq 'Cleared' -and [int]$v.Misses -ge 2 -and $v.ClockRunning -eq $false -and [math]::Abs($clock - $expect) -lt 1.5) $v
Shot3 'A3_result'
$v = Enter
Chk 'A4 TimeAttack-EASY にタイム（十分の一秒）で記録' ($v.Best -eq $v.Clock) $v

"-- 再起動後も残る（R6）"
StopPlay | Out-Null; StartPlay | Out-Null; $v = P
Chk 'R6 実績・解放・ランキングが残る' ($v.Achieved -match 'H01' -and $v.Unlocked -match 'TimeAttack' -and $v.RankingLines -match '^1 BZA ') $v

"-- T1〜T5 制限時間 EASY（全解放）"
SetUnlockAll $true | Out-Null; StartPlay | Out-Null
StartMode 2
$v = P; Chk 'T1 残り 60 秒から' ([double]$v.Clock -le 60 -and [double]$v.Clock -gt 55) $v
SolveBoard
$v = WaitFor { param($v) $v.EffectStep -in 'StageClear', 'Deal', 'Ready' } 5
Chk 'T3 配り直しの間は時計が止まる' ($v.ClockRunning -eq $false) $v
Shot3 'T3_redeal'
$v = WaitFor { param($v) $v.Stage -eq 2 -and -not $v.Blocking } 10
Chk 'T3 新しい盤面（ステージ2）、合計6ペア' ($v.Stage -eq 2 -and $v.TotalPairs -eq 6 -and $v.Cards -notmatch '\*') $v
$v = WaitFor { param($v) $v.Phase -eq 'GameOver' } 90
Chk 'T4 0 秒で終了' ($v.Phase -eq 'GameOver' -and $v.Clock -eq '0.0') $v
$v = Enter

"-- N1〜N4 エンドレス"
FastKey 'escape'; WaitFor { param($v) $v.Screen -eq 'Menu' -and -not $v.Blocking } | Out-Null
StartMode 3
$v = P; Chk 'N1 ステージ1は 4×3、残りミス10' ($v.Columns -eq 4 -and $v.Rows -eq 3 -and $v.MissesLeft -eq 10) $v
SolveBoard 1
$v = WaitFor { param($v) $v.Stage -eq 2 -and -not $v.Blocking } 10
$left2 = [math]::Min(10, 10 - [int]$v.TotalMisses + 3)
Chk "N2/N3 ステージ2は 4×4、残りミス = min(10, 10-$($v.TotalMisses)+3)" ($v.Columns -eq 4 -and $v.Rows -eq 4 -and $v.MissesLeft -eq $left2) $v
$m2 = [int]$v.TotalMisses
SolveBoard 3
$v = WaitFor { param($v) $v.Stage -eq 3 -and -not $v.Blocking } 10
$left3 = [math]::Min(10, $left2 - ([int]$v.TotalMisses - $m2) + 3)
Chk "N3 ステージ3は 6×4、残りミスがミスで減りクリアで+3（期待 $left3）" ($v.Columns -eq 6 -and $v.Rows -eq 4 -and $v.MissesLeft -eq $left3) $v
Shot3 'N1_stage3'
SolveBoard 10
$v = P; Chk 'N3 残りミス0でゲームオーバー' ($v.Phase -eq 'GameOver' -and $v.MissesLeft -eq 0) $v
$v = Enter
FastKey 'escape'; WaitFor { param($v) $v.Screen -eq 'Menu' -and -not $v.Blocking } | Out-Null
ToMenuLine 6; FastKey 'space'; $v = WaitFor { param($v) $v.Screen -eq 'Ranking' -and -not $v.Blocking }
for ($k = 0; $k -lt 9; $k++) { FastKey 'rightArrow' }
$v = P; Chk 'N4 Endless にステージ3が残る' ($v.RankingCategory -eq 'Endless' -and $v.RankingLines -match '^1 \w{3} \d+ 3 ') $v
Shot3 'R4_ranking'
FastKey 'escape'; WaitFor { param($v) $v.Screen -eq 'Menu' -and -not $v.Blocking } | Out-Null

"-- L4 見た目"
ToMenuLine 8; FastKey 'rightArrow'; FastKey 'downArrow'; FastKey 'rightArrow'; FastKey 'rightArrow'; FastKey 'rightArrow'
$v = P; Chk 'L4 カード裏・テーブルを切り替え' ($v.CardBack -eq 'Blue' -and $v.TableColor -eq 'Purple') $v
Shot3 'L4_look'

"-- FR-020 壊れた保存データ"
$file = (P).SaveFile
StopPlay | Out-Null
Set-Content -Path $file -Value "MMPROGRESS`t1`nGARBAGE" -Encoding utf8
SetUnlockAll $false | Out-Null; StartPlay | Out-Null
$v = P; Chk 'FR-020 読めない保存データでも起動し、記録なし・.bad が残る' ($v.Phase -eq 'Menu' -and $v.Achieved -eq '' -and (Test-Path "$file.bad")) $v

StopPlay | Out-Null
Remove-Item $file, "$file.bad", "$file.tmp" -ErrorAction SilentlyContinue
ReloadScene | Out-Null
"NG=$script:ng"
