param([Parameter(Mandatory = $true)][string]$Method)
# Runs a static editor method in batch mode. Returns Unity's exit code.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$unity = if ($env:UNITY_EXE) { $env:UNITY_EXE } else { 'C:\Program Files\Unity\Hub\Editor\6000.3.27f1\Editor\Unity.exe' }
$logDir = Join-Path $repo 'Logs'
New-Item -ItemType Directory -Force $logDir | Out-Null
$log = Join-Path $logDir "batch-$Method.log"
$p = Start-Process -FilePath $unity -ArgumentList @('-batchmode', '-quit', '-projectPath', $repo,
    '-executeMethod', $Method, '-logFile', $log) -Wait -PassThru -NoNewWindow
Write-Host "$Method exit $($p.ExitCode)"
if ($p.ExitCode -ne 0) {
    Select-String -Path $log -Pattern 'error CS|Exception|Error' | Select-Object -Last 15 | ForEach-Object { $_.Line }
}
exit $p.ExitCode
