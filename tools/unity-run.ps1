# Runs the Unity editor in batchmode on the oyundeneme project, serialized with a system-wide mutex
# so several agents can call it without colliding on the project lock.
# Usage:
#   powershell -File tools\unity-run.ps1                      -> just import + compile, report errors
#   powershell -File tools\unity-run.ps1 -Method Ns.Class.Fn  -> also run a static editor method
#   add -Graphics to run WITH a GPU (needed for screenshots / rendering tests)
param(
    [string]$Method = "",
    [switch]$Graphics,
    [int]$TimeoutSec = 900
)
$ErrorActionPreference = "Stop"
$unity   = "C:\Program Files\Unity\Hub\Editor\6000.3.12f1\Editor\Unity.exe"
$project = (Resolve-Path "$PSScriptRoot\..\oyundeneme").Path
$logDir  = "$PSScriptRoot\logs"
New-Item -ItemType Directory -Force $logDir | Out-Null
$stamp = Get-Date -Format "yyyyMMdd_HHmmss_fff"
$log   = "$logDir\unity_$stamp.log"

$mutex = New-Object System.Threading.Mutex($false, "Global\FenerUnityBatchLock")
Write-Output "Waiting for Unity batch lock..."
[void]$mutex.WaitOne()
try {
    if (Get-Process -Name Unity -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle -like "*oyundeneme*" }) {
        Write-Output "ERROR: The Unity editor has oyundeneme open. Ask the user to close it."
        exit 2
    }
    $args = @("-batchmode", "-projectPath", "`"$project`"", "-logFile", "`"$log`"")
    if (-not $Graphics) { $args += "-nographics" }
    if ($Method -ne "") { $args += @("-executeMethod", $Method) } else { $args += "-quit" }
    Write-Output "Running Unity ($Method) log=$log"
    $p = Start-Process -FilePath $unity -ArgumentList $args -PassThru
    if (-not $p.WaitForExit($TimeoutSec * 1000)) { $p.Kill(); Write-Output "TIMEOUT after $TimeoutSec s" }
    $code = $p.ExitCode
    Write-Output "Unity exit code: $code"
    $errs = Select-String -Path $log -Pattern "error CS\d+|Compilation failed|Scripts have compiler errors|\[FENER\]|Exception|NullReference" |
        Where-Object { $_.Line -notmatch "Licensing|Start importing|Refreshing native plugins|ValidationExceptions" } | ForEach-Object { $_.Line.Trim() } | Select-Object -Unique -First 80
    if ($errs) { Write-Output "---- relevant log lines ----"; $errs }
    else { Write-Output "No compile errors / FENER lines found." }
    exit $code
}
finally { $mutex.ReleaseMutex() }
