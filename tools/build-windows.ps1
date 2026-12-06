param([int]$SmokeSeconds = 30)
# Rebuilds the Skirmish scene, builds Builds/Windows/CncLike.exe, then runs the built game for
# $SmokeSeconds seconds without graphics and checks that a match kept running. Exit code 0 = ok.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'run-method.ps1') -Method Game.EditorTools.SkirmishSceneBuilder.Build
if ($LASTEXITCODE -ne 0) { Write-Host 'scene build failed'; exit 1 }
& (Join-Path $PSScriptRoot 'run-method.ps1') -Method Game.EditorTools.WindowsBuild.Build
if ($LASTEXITCODE -ne 0) { Write-Host 'player build failed'; exit 1 }
$exe = Join-Path $repo 'Builds\Windows\CncLike.exe'
if (-not (Test-Path $exe)) { Write-Host "missing $exe"; exit 1 }
$log = Join-Path $repo 'Logs\smoke.log'
$p = Start-Process -FilePath $exe -ArgumentList @('-batchmode', '-nographics', '-smoke', "$SmokeSeconds", '-logFile', $log) -PassThru -NoNewWindow
# Without -Wait, ExitCode stays empty unless the handle is opened now (and the exit is waited on again below).
$null = $p.Handle
# A game that never quits (no SmokeRun in the scene, a hang) is a failure, not a wait forever.
$exited = $p.WaitForExit(($SmokeSeconds + 60) * 1000)
if (-not $exited) { $p.Kill(); Write-Host "smoke: game did not quit within $($SmokeSeconds + 60) s" }
if (Test-Path $log) { Select-String -Path $log -Pattern '\[smoke\]' | ForEach-Object { $_.Line } }
if (-not $exited) { exit 1 }
$p.WaitForExit()
if ($null -eq $p.ExitCode) { Write-Host 'smoke: no exit code'; exit 1 }
Write-Host "smoke exit $($p.ExitCode)"
exit $p.ExitCode
