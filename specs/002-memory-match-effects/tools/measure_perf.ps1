# SC-004: コンボ最大段階と祭り演出が重なる場面のフレームレートを測る（quickstart.md Q13）。
# ソロ EASY を全連続でクリアし（6連続目は最大段階）、最後の成立の直後に Space でリザルトを飛ばして祭り演出を重ねる。
. "$PSScriptRoot/verify_presentation.ps1" -Only none | Out-Null
function Fps { [double](Eval 'return 1f / UnityEngine.Time.unscaledDeltaTime;') }

$null = UC stop_game; Start-Sleep 2; $null = ReloadScene; $null = UseSeed 7
StartPlay | Out-Null; Raw 'space'; $null = Watch
# 1回目: 全部めくって配置を覚える（ミスはゲームオーバーまで）
$script:know = @{}; $n = 0
while ((V).Phase -notin 'GameOver','Cleared' -and $n++ -lt 20) { Mismatch }
# 2回目: 同じ配置（Play をやり直す）で全連続
StopPlay | Out-Null; StartPlay | Out-Null; Raw 'space'; $null = Watch
$v = V
while ([int]$v.Matched -lt 5) { BestPair; $v = V }
$dn = @(Down (V)); Flip2 $dn[0]; Go2 $dn[1]; WaitUnblocked
$idle = @(1..10 | % { Fps })
Raw 'space'; Start-Sleep -Milliseconds 400; Raw 'space'   # 最後の成立（最大段階）→ リザルトを飛ばして祭り演出を重ねる
$busy = @(); $sw = [Diagnostics.Stopwatch]::StartNew()
while ($sw.Elapsed.TotalSeconds -lt 2.5) { $busy += Fps }
$v = P
"phase=$($v.Phase) combo=$($v.Combo) celebrating=$($v.Celebrating)"
"idle fps: min={0:N0} avg={1:N0}" -f ($idle | Measure-Object -Minimum).Minimum, ($idle | Measure-Object -Average).Average
"busy fps: min={0:N0} avg={1:N0} samples={2}" -f ($busy | Measure-Object -Minimum).Minimum, ($busy | Measure-Object -Average).Average, $busy.Count
StopPlay | Out-Null; $null = ReloadScene
