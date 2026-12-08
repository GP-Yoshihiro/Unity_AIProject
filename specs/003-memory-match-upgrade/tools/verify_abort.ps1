# 003 の補足: 途中でやめたゲームは記録しない（SC-006, FR-019）／イニシャル入力中の R は確定してから従う（R3）。
# 先に Play を止めておく。保存先は検証用（verify_progress.txt）。最後に ReloadScene。
$t001 = "$PSScriptRoot/../../001-memory-match/tools"
. "$t001/mm.ps1"; . "$t001/lib2.ps1"
$script:ng = 0

function P { $p = (UC get_component_values '{"gameObjectName":"Game","componentType":"MemoryGame"}').data.properties; $o = @{}; foreach ($n in $p.PSObject.Properties.Name) { $o[$n] = $p.$n.value }; [pscustomobject]$o }
function D($v) { "$($v.Screen) $($v.Mode)$($v.Difficulty) $($v.Phase) reveal=$($v.ResultRevealed) ach=[$($v.Achieved)] rank=[$($v.RankingLines)] initials=$($v.Initials)" }
function Chk($name, $cond, $v) { if (-not $cond) { $script:ng++ }; "{0} {1} | {2}" -f $(if ($cond) {'OK '} else {'NG '}), $name, (D $v) }
function WaitFor([scriptblock]$cond, [double]$limit = 20) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt $limit) { $v = P; if (& $cond $v) { return $v }; Start-Sleep -Milliseconds 200 }
    Write-Host "TIMEOUT"; P
}
function FileText { $f = (P).SaveFile; if (Test-Path $f) { Get-Content $f -Raw } else { '' } }

# 見えたカードだけを覚えて盤面を全部そろえる（verify_upgrade.ps1 と同じ考え方の簡易版）
function SolveBoard {
    $seen = @{}
    for ($n = 0; $n -lt 60; $n++) {
        $v = V
        if ($v.Phase -in 'Cleared', 'GameOver') { return }
        if ($v.Phase -eq 'ShowingMiss') { FastKey 'space'; continue }
        $a = $v.Cards -split ' '; for ($i = 0; $i -lt $a.Count; $i++) { if ($a[$i] -ne '--' -and -not $a[$i].EndsWith('*')) { $seen[$i] = $a[$i] } }
        $down = @(Down $v)
        $g = $seen.Keys | ? { $down -contains $_ } | Group-Object { $seen[$_] } | ? Count -ge 2 | Select -First 1
        if ($g) { Flip2 $g.Group[0]; Flip2 $g.Group[1]; continue }
        $unknown = @($down | ? { -not $seen.ContainsKey($_) })
        Flip2 $unknown[0]
        $code = ((V).Cards -split ' ')[$unknown[0]]; $seen[$unknown[0]] = $code
        $mate = @($seen.Keys | ? { $_ -ne $unknown[0] -and $down -contains $_ -and $seen[$_] -eq $code })
        if ($mate) { Flip2 $mate[0] } elseif ($unknown.Count -gt 1) { Flip2 $unknown[1] }
    }
}

$null = UC stop_game; Start-Sleep 3; ReloadScene | Out-Null; UseSeed 7 | Out-Null; UseVerifySave $false | Out-Null
StartPlay | Out-Null

"-- SC-006 途中の R・Esc"
FastKey 'space'; WaitFor { param($v) $v.Screen -eq 'Game' -and -not $v.Blocking } | Out-Null
Flip2 0; Flip2 1; Flip2 2
FastKey 'r'; $v = WaitFor { param($v) -not $v.Blocking }
Chk 'R で中断: 実績・ランキングなし、保存ファイルなし' ($v.Achieved -eq '' -and $v.RankingLines -eq '' -and (FileText) -eq '') $v
SolveBoard
$v = P
Chk '終了直後はリザルトの発表中（まだ記録していない）' ($v.Phase -in 'Cleared', 'GameOver' -and $v.ResultRevealed -notmatch '^(\d+)/\1$' -and $v.Screen -eq 'Game') $v
$null = UC input_keyboard '{"key":"r","action":"press","holdSeconds":0.05}'; Start-Sleep -Milliseconds 500
$v = WaitFor { param($v) -not $v.Blocking }
Chk '終了直後（リザルト発表中）の R でも記録しない' ($v.Achieved -eq '' -and $v.RankingLines -eq '' -and (FileText) -eq '') $v
Flip2 0
FastKey 'escape'; $v = WaitFor { param($v) $v.Screen -eq 'Menu' -and -not $v.Blocking }
Chk 'Esc で中断: 記録しない' ($v.Achieved -eq '' -and (FileText) -eq '') $v

"-- R3 イニシャル入力中の R"
FastKey 'space'; WaitFor { param($v) $v.Screen -eq 'Game' -and -not $v.Blocking } | Out-Null
SolveBoard
$v = WaitFor { param($v) $v.Screen -eq 'Initials' } 30
Chk '終了してイニシャル入力' ($v.Screen -eq 'Initials') $v
FastKey 'upArrow'; FastKey 'upArrow'
FastKey 'r'; $v = WaitFor { param($v) $v.Screen -eq 'Game' -and -not $v.Blocking }
Chk 'R は今の文字（CAA）で確定してからやり直す（H12 達成、記録は保存済み）' ($v.RankingLines -match '^1 CAA ' -and $v.Achieved -match 'H12' -and $v.Phase -eq 'PickFirst' -and (FileText) -match 'CAA') $v

StopPlay | Out-Null
$f = (P).SaveFile
$dir = Eval 'return UnityEngine.Application.persistentDataPath;'
Remove-Item (Join-Path $dir 'verify_progress.txt*') -ErrorAction SilentlyContinue
ReloadScene | Out-Null
"NG=$script:ng"
