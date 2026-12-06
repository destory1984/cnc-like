param([int]$SmokeSeconds = 30, [int]$RenderSeconds = 10)
# Rebuilds the Skirmish scene, builds Builds/Windows/CncLike.exe, then runs the built game twice:
#  1. $SmokeSeconds seconds without graphics: a match keeps running and nothing logs an error.
#  2. $RenderSeconds seconds with graphics (no window): one frame is saved to Logs/smoke.png and must look drawn.
# Exit code 0 = both ok.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'run-method.ps1') -Method Game.EditorTools.SkirmishSceneBuilder.Build
if ($LASTEXITCODE -ne 0) { Write-Host 'scene build failed'; exit 1 }
& (Join-Path $PSScriptRoot 'run-method.ps1') -Method Game.EditorTools.WindowsBuild.Build
if ($LASTEXITCODE -ne 0) { Write-Host 'player build failed'; exit 1 }
$exe = Join-Path $repo 'Builds\Windows\CncLike.exe'
if (-not (Test-Path $exe)) { Write-Host "missing $exe"; exit 1 }

function Invoke-Smoke([string]$Name, [int]$Seconds, [string[]]$Extra) {
    $log = Join-Path $repo "Logs\$Name.log"
    $argList = @('-batchmode') + $Extra + @('-smoke', "$Seconds", '-logFile', $log)
    # Start-Process joins arguments with spaces; quote each so a path with spaces stays one argument.
    $quoted = $argList | ForEach-Object { '"' + $_ + '"' }
    $p = Start-Process -FilePath $exe -ArgumentList $quoted -PassThru -NoNewWindow
    # Without -Wait, ExitCode stays empty unless the handle is opened now (and the exit is waited on again below).
    $null = $p.Handle
    # A game that never quits (no SmokeRun in the scene, a hang) is a failure, not a wait forever.
    $exited = $p.WaitForExit(($Seconds + 60) * 1000)
    if (-not $exited) { $p.Kill(); Write-Host "${Name}: game did not quit within $($Seconds + 60) s" }
    if (Test-Path $log) { Select-String -Path $log -Pattern '\[smoke\]' | Select-Object -Last 3 | ForEach-Object { Write-Host $_.Line } }
    if (-not $exited) { return 1 }
    $p.WaitForExit()
    if ($null -eq $p.ExitCode) { Write-Host "${Name}: no exit code"; return 1 }
    Write-Host "$Name exit $($p.ExitCode)"
    return $p.ExitCode
}

$headless = Invoke-Smoke 'smoke' $SmokeSeconds @('-nographics')
$shot = Join-Path $repo 'Logs\smoke.png'
$rendered = Invoke-Smoke 'smoke-render' $RenderSeconds @('-shot', $shot)
if ($headless -ne 0 -or $rendered -ne 0) { exit 1 }
exit 0
