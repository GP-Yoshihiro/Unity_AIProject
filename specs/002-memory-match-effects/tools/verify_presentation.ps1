# 002 演出強化の実証（quickstart.md Q1〜Q11）。裏の絵柄は読まず、めくって見えたものだけを覚える。
# 先に Edit Mode で `. specs/001-memory-match/tools/mm.ps1; UseSeed 7` を行う。最後に ReloadScene。
param([string[]]$Only = @())
$t001 = "$PSScriptRoot/../../001-memory-match/tools"
. "$t001/mm.ps1"; . "$t001/lib2.ps1"
$script:ev = "$script:root\specs\002-memory-match-effects\evidence"
New-Item -ItemType Directory -Force $script:ev | Out-Null
$script:ng = 0

function P { $p = (UC get_component_values '{"gameObjectName":"Game","componentType":"MemoryGame"}').data.properties; $o = @{}; foreach ($n in $p.PSObject.Properties.Name) { $o[$n] = $p.$n.value }; [pscustomobject]$o }
function PS1($v) { "$($v.Mode)$($v.Difficulty) $($v.Phase) step='$($v.EffectStep)' block=$($v.Blocking) score=[$($v.Scores)] shown=[$($v.ShownScores)] result=$($v.ResultRevealed) celebrate=$($v.Celebrating) menu=$($v.MenuRow) bgm=$($v.BgmVolume) se=$($v.SeVolume)" }
function Chk3($name, $cond, $v) { if (-not $cond) { $script:ng++ }; "{0} {1} | {2}" -f $(if ($cond) {'OK '} else {'NG '}), $name, (PS1 $v) }
function Raw($k) { $null = UC input_keyboard (@{ key = $k; action = 'press'; holdSeconds = 0.05 } | ConvertTo-Json -Compress) }
function Shot2([string]$n) {
    $r = UC capture_screenshot '{"captureMode":"game","includeUI":true,"width":1280,"height":720}'
    if (-not $r.success) { return "shot failed $n" }
    Copy-Item $r.data.path "$script:ev\$n.png"; "shot $n"
}
# 手順名が変わるたびに記録しながら、待ち演出が終わるまで待つ。shots は @{ 手順名 = 撮影名 }
function Watch([hashtable]$shots = @{}, [double]$limit = 8) {
    $sw = [Diagnostics.Stopwatch]::StartNew(); $seen = @(); $taken = @{}
    while ($sw.Elapsed.TotalSeconds -lt $limit) {
        $v = P
        if ($v.EffectStep -and ($seen.Count -eq 0 -or $seen[-1] -ne $v.EffectStep)) { $seen += $v.EffectStep }
        if ($v.EffectStep -and $shots[$v.EffectStep] -and -not $taken[$v.EffectStep]) { $taken[$v.EffectStep] = 1; Shot2 $shots[$v.EffectStep] | Out-Null }
        if (-not $v.Blocking) { break }
    }
    [pscustomobject]@{ Steps = $seen; Seconds = [math]::Round($sw.Elapsed.TotalSeconds, 2); Last = $v }
}
function Want($name) { $Only.Count -eq 0 -or $Only -contains $name }
function ToMenuTop { for ($k = 0; $k -lt 12; $k++) { FastKey 'upArrow' } }

# 見えたものを覚えながら、指定どおりにめくる（lib2 の Flip2 は Blocking を待ってから押す）
$script:know = @{}
function Learn { (Up (V)).GetEnumerator() | % { $script:know[$_.Key] = (Rank $_.Value) } }
function Mismatch {
    $v = V; if ($v.Phase -eq 'ShowingMiss') { FastKey 'space'; $v = V }
    $dn = @(Down $v); $unk = @($dn | ? { -not $script:know.ContainsKey($_) })
    if ($unk.Count -ge 2) { $a = $unk[0]; $c = $unk[1] }
    else { $a = $dn[0]; $c = $dn | ? { -not $script:know.ContainsKey($_) -or $script:know[$_] -ne $script:know[$a] } | ? { $_ -ne $a } | select -First 1 }
    Flip2 $a; Learn; Flip2 $c; Learn
}
function BestPair {
    $v = V; if ($v.Phase -eq 'ShowingMiss') { FastKey 'space'; $v = V }
    $dn = @(Down $v)
    $a = $dn | ? { $x = $_; $script:know.ContainsKey($x) -and @($dn | ? { $_ -ne $x -and $script:know[$_] -eq $script:know[$x] }).Count } | select -First 1
    if ($null -eq $a) { $a = $dn | ? { -not $script:know.ContainsKey($_) } | select -First 1 }
    Flip2 $a; Learn
    $c = $dn | ? { $_ -ne $a -and $script:know.ContainsKey($_) -and $script:know[$_] -eq $script:know[$a] } | select -First 1
    if ($null -eq $c) { $c = $dn | ? { $_ -ne $a -and -not $script:know.ContainsKey($_) } | select -First 1 }
    if ($null -eq $c) { $c = $dn | ? { $_ -ne $a } | select -First 1 }
    Flip2 $c; Learn
}
function WaitHumanTurn([double]$limit = 30) { $sw = [Diagnostics.Stopwatch]::StartNew(); while ($sw.Elapsed.TotalSeconds -lt $limit) { $v = P; if ($v.Phase -in 'Cleared','GameOver' -or ([int]$v.CurrentPlayer -eq 0 -and -not $v.Blocking)) { return }; Learn; Start-Sleep -Milliseconds 200 } }

if (Want 'menu') {
    "-- Q10 前半: メニューの音量行"
    StartPlay
    $v = P; $bgm0 = [int]$v.BgmVolume; $se0 = [int]$v.SeVolume
    Chk3 'S4 メニューは Mode 行から' ($v.MenuRow -eq 'Mode' -and $v.Phase -eq 'Menu') $v
    for ($k = 0; $k -lt 10; $k++) { FastKey 'downArrow' }; FastKey 'rightArrow'
    $v = P; Chk3 'S4 BGM 行で右 → +1' ($v.MenuRow -eq 'Bgm' -and [int]$v.BgmVolume -eq [math]::Min(10, $bgm0 + 1) -and $v.Mode -eq 'VsHuman') $v
    FastKey 'downArrow'; FastKey 'leftArrow'
    $v = P; Chk3 'S4 SE 行で左 → -1（モードは変わらない）' ($v.MenuRow -eq 'Se' -and [int]$v.SeVolume -eq [math]::Max(0, $se0 - 1) -and $v.Mode -eq 'VsHuman') $v
    Shot2 'S4_menu_volume'
    StopPlay; StartPlay
    $v = P; Chk3 'S5 Play を止めて再開しても保持' ([int]$v.BgmVolume -eq [math]::Min(10, $bgm0 + 1) -and [int]$v.SeVolume -eq [math]::Max(0, $se0 - 1)) $v
    Chk3 'S3 BGM 再生中' ($v.BgmPlaying -eq $true) $v
    for ($k = 0; $k -lt 10; $k++) { FastKey 'downArrow' }; FastKey 'leftArrow'; FastKey 'downArrow'; FastKey 'rightArrow'
    $v = P; Chk3 'S5 元の音量に戻す' ([int]$v.BgmVolume -eq $bgm0 -and [int]$v.SeVolume -eq $se0) $v
    StopPlay
}

if (Want 'solo') {
    "-- Q1〜Q4, Q6: ソロ EASY"
    StartPlay
    Raw 'space'
    $w = Watch @{ Fade = 'U1_fade'; Ready = 'U2_ready' }
    $v = $w.Last
    Chk3 "F1/U1/U2 暗転→配る→READY の順（$($w.Steps -join '>') $($w.Seconds)s）" (($w.Steps -join '>') -eq 'Fade>Deal>Ready' -and -not $v.Blocking -and $v.Phase -eq 'PickFirst') $v
    Chk3 'F1 配り終えて全部裏' (@(Down (V)).Count -eq 12) $v
    "-- Q2: R の直後に Space で飛ばす"
    Raw 'r'; Start-Sleep -Milliseconds 150; $v = P
    Chk3 'U9/R は演出中でも有効、配り直しが始まる' ($v.EffectStep -eq 'Deal' -and $v.Blocking) $v
    Raw 'space'; Start-Sleep -Milliseconds 250; $v = P
    Chk3 'F6 Space で即座に操作可能・めくれていない' (-not $v.Blocking -and @(Down (V)).Count -eq 12 -and $v.Phase -eq 'PickFirst') $v
    "-- Q3: めくりの回転"
    # 0.24 秒の回転は CLI の往復より短いので、この確認の間だけ時間を 0.2 倍にする（ルールの状態には触れない）
    $null = Eval 'UnityEngine.Time.timeScale = 0.2f; return 1;'
    Raw 'space'; $w = Watch @{} 4
    $null = Eval 'UnityEngine.Time.timeScale = 1f; return 1;'
    Chk3 "F2 めくりは待ち演出 Flip（0.2倍速で $($w.Seconds)s）" (($w.Steps -contains 'Flip') -and -not $w.Last.Blocking -and $w.Seconds -lt 2.5) $w.Last
    Learn
    Chk3 'F2 ルールは即座に表（Cards）' ((V).Phase -eq 'PickSecond') (P)
    $before = P; Raw 'space'; Start-Sleep -Milliseconds 30; Raw 'space'; Start-Sleep -Milliseconds 400
    Chk3 'Edge 回転中の Space は飛ばすだけで2枚目をめくらない（同じカードなので変化なし）' ((V).Phase -eq 'PickSecond') (P)
    "-- Q4: 成立と数え上げ"
    $n = 0
    while ([int](V).Matched -eq 0 -and $n++ -lt 12) { BestPair }
    $v = P
    $sw = [Diagnostics.Stopwatch]::StartNew(); $counting = $false; $collect = $false
    while ($sw.Elapsed.TotalSeconds -lt 2) { $v = P; if ($v.ShownScores -ne $v.Scores) { $counting = $true; $collect = $true } else { break } }
    Chk3 "U4 数え上げが終わると表示と得点が一致（途中=$counting）" ($v.ShownScores -eq $v.Scores -and [int]$v.Score -gt 0) $v
    "-- Q6: ゲームオーバー"
    $n = 0
    while ((V).Phase -notin 'GameOver','Cleared' -and $n++ -lt 20) { Mismatch }
    $v = P; $first = $v.ResultRevealed
    $w = Watch @{ Reveal = 'U5_solo_result_partial' } 6
    Start-Sleep -Milliseconds 500; $v = P; Shot2 'U8_dim' | Out-Null
    Chk3 "U5 ソロのリザルトを1項目ずつ（最初=$first → $($v.ResultRevealed)）" ($v.Phase -eq 'GameOver' -and $v.ResultRevealed -eq '4/4' -and $first -ne '4/4') $v
    Chk3 'U8 ゲームオーバーは祭り演出なし' ($v.Celebrating -eq $false) $v
    "-- Q6: 同じ配置でクリア（Play をやり直すとシード7の最初の配置に戻る）"
    StopPlay; StartPlay; Raw 'space'; $null = Watch; FastKey 'r'; $null = Watch  # R 後の2番目の配置（ゲームオーバーにした配置）
    $n = 0
    while ((V).Phase -notin 'Cleared','GameOver' -and $n++ -lt 30) { BestPair }
    $v = P; $null = Watch @{} 6
    $sw = [Diagnostics.Stopwatch]::StartNew(); while (-not (P).Celebrating -and $sw.Elapsed.TotalSeconds -lt 2) { }
    Start-Sleep -Milliseconds 400; $v = P; Shot2 'U7_celebration_solo' | Out-Null
    Chk3 'U5/U7 クリアは全項目のあと祭り演出' ($v.Phase -eq 'Cleared' -and $v.ResultRevealed -eq '4/4' -and $v.Celebrating -eq $true) $v
    Shot2 'U5_solo_result' | Out-Null
    "-- Q9: 祭り演出中の R"
    Raw 'r'; Start-Sleep -Milliseconds 200; $v = P
    Chk3 'U9 R で祭り演出も止まり配り直し' ($v.Celebrating -eq $false -and $v.Phase -eq 'PickFirst' -and $v.EffectStep -eq 'Deal') $v
    StopPlay
}

if (Want 'vscpu') {
    "-- Q1, Q5, Q8: 対CPU（2人、トランプ52枚）"
    StartPlay; for ($k = 0; $k -lt 4; $k++) { FastKey 'downArrow' }; Raw 'space'
    $w = Watch @{ Deal = 'F1_deal'; Banner = 'U3_banner_first' } 10
    Chk3 "F1/U3 配る→READY→最初の手番の帯（$($w.Steps -join '>') $($w.Seconds)s）" (($w.Steps -join '>') -eq 'Fade>Deal>Ready>Banner' -and -not $w.Last.Blocking) $w.Last
    $script:know = @{}
    Mismatch
    FastKey 'space'
    $w = Watch @{ Banner = 'U3_banner' } 4
    $v = P
    Chk3 "U3 ミスで交代すると CPU の帯（$($w.Steps -join '>')）" (($w.Steps -contains 'Banner') -and [int]$v.CurrentPlayer -eq 1) $v
    "-- Q8: 人間はわざと外し続け、CPU だけが1位になるのを待つ"
    $n = 0
    while ((P).Phase -ne 'Cleared' -and $n++ -lt 80) {
        WaitHumanTurn
        if ((P).Phase -eq 'Cleared') { break }
        Mismatch
        if ((V).Phase -eq 'ShowingMiss') { FastKey 'space' }
    }
    $null = Watch @{ Reveal = 'U6_versus_result_partial' } 8
    Start-Sleep -Milliseconds 500; $v = P; Shot2 'U6_versus_result_cpu' | Out-Null
    Chk3 "U6/U8 下位から発表し、CPU だけが1位なら祭り演出なし（scores=[$($v.Scores)]）" ($v.Phase -eq 'Cleared' -and $v.ResultRevealed -eq '2/2' -and $v.Celebrating -eq $false -and ([int]($v.Scores -split ' ')[1] -gt [int]($v.Scores -split ' ')[0])) $v
    StopPlay
}

if (Want 'vshuman') {
    "-- Q7: 対人 2人を最後まで"
    StartPlay; for ($k = 0; $k -lt 5; $k++) { FastKey 'downArrow' }; Raw 'space'; $null = Watch @{} 10
    $script:know = @{}
    $n = 0; $collectShot = $false
    while ((V).Phase -ne 'Cleared' -and $n++ -lt 120) {
        $m = [int](V).Matched; BestPair
        if (-not $collectShot -and [int](V).Matched -gt $m) { $collectShot = $true }
        if ((V).Phase -eq 'ShowingMiss') { FastKey 'space' }
    }
    $v = P; $r1 = $v.ResultRevealed; Shot2 'U6_versus_partial' | Out-Null
    $null = Watch @{} 8
    $sw = [Diagnostics.Stopwatch]::StartNew(); while (-not (P).Celebrating -and $sw.Elapsed.TotalSeconds -lt 2) { }
    Start-Sleep -Milliseconds 400; $v = P; Shot2 'U7_celebration_versus' | Out-Null
    Chk3 "U6/U7 対人は1位が人間なので祭り演出（最初=$r1）" ($v.Phase -eq 'Cleared' -and $v.Celebrating -eq $true) $v
    Shot2 'U6_versus_result' | Out-Null
    "-- Q9: Esc でメニューへ（暗転つき）"
    Raw 'escape'; $w = Watch @{} 3; $v = P
    Chk3 "U1 Esc は暗転してメニュー（$($w.Steps -join '>')）" ($v.Phase -eq 'Menu' -and ($w.Steps -contains 'Fade') -and $v.Celebrating -eq $false) $v
    "-- Q11: 効果音の種類"
    $v = P; $ids = 'Cursor','Flip','TurnBack','Deal','Match','Miss','Turn','Ready','Go','Tick','Reveal','Win','Lose','MenuMove','MenuSelect','VolumeCheck'
    $have = @($v.SoundCounts -split ' ' | % { ($_ -split '=')[0] })
    $miss = @($ids | ? { $have -notcontains $_ })
    Chk3 "S1 この Play で鳴った種類（未発生: $($miss -join ',')）" ($miss.Count -le 2) $v
    StopPlay
}

if (Want 'mute') {
    "-- Q10 後半: SE=0 では鳴らさない"
    StartPlay
    for ($k = 0; $k -lt 11; $k++) { FastKey 'downArrow' }
    $se0 = [int](P).SeVolume; for ($k = 0; $k -lt 10; $k++) { FastKey 'leftArrow' }
    $before = (P).SoundCounts
    ToMenuTop; Raw 'space'; $null = Watch; Mismatch; FastKey 'space'
    $v = P; Chk3 "S1 SE=0 で回数が増えない（$before → $($v.SoundCounts)）" ([int]$v.SeVolume -eq 0 -and $v.SoundCounts -eq $before) $v
    Raw 'escape'; $null = Watch @{} 3
    for ($k = 0; $k -lt 11; $k++) { FastKey 'downArrow' }; for ($k = 0; $k -lt $se0; $k++) { FastKey 'rightArrow' }
    $v = P; Chk3 'S5 SE を元に戻す' ([int]$v.SeVolume -eq $se0) $v
    StopPlay
}

"NG=$script:ng"
