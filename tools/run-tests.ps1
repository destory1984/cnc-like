param(
    [Parameter(Mandatory = $true)][ValidateSet('EditMode', 'PlayMode')][string]$Platform,
    [string]$Filter = ''
)
# Runs Unity tests in batch mode. Exit code 0 = all passed, 1 = failure or run error.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$unity = if ($env:UNITY_EXE) { $env:UNITY_EXE } else { 'C:\Program Files\Unity\Hub\Editor\6000.3.27f1\Editor\Unity.exe' }
$resultDir = Join-Path $repo 'TestResults'
$logDir = Join-Path $repo 'Logs'
New-Item -ItemType Directory -Force $resultDir, $logDir | Out-Null
$xml = Join-Path $resultDir "$Platform.xml"
$log = Join-Path $logDir "test-$Platform.log"
if (Test-Path $xml) { Remove-Item $xml -Force }

$unityArgs = @('-batchmode', '-projectPath', $repo, '-runTests', '-testPlatform', $Platform,
    '-testResults', $xml, '-logFile', $log)
if ($Filter) { $unityArgs += @('-testFilter', $Filter) }
$p = Start-Process -FilePath $unity -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow

if (-not (Test-Path $xml)) {
    Write-Host "No test results (Unity exit $($p.ExitCode)). See $log"
    Select-String -Path $log -Pattern 'error CS|Exception|license' | Select-Object -Last 15 | ForEach-Object { $_.Line }
    exit 1
}
[xml]$doc = Get-Content $xml
$run = $doc.'test-run'
Write-Host "$Platform : $($run.passed) passed, $($run.failed) failed, $($run.skipped) skipped (result $($run.result))"
$doc.SelectNodes("//test-case[@result='Failed']") | ForEach-Object {
    Write-Host "FAIL $($_.fullname)"
    Write-Host ("  " + ($_.failure.message.'#cdata-section' -replace "`r?`n", ' ').Trim())
}
if ([int]$run.failed -gt 0 -or $run.result -notlike 'Passed*') { exit 1 }
exit 0
