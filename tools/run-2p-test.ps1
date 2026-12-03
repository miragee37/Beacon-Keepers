# Two-instance network playtest of the built exe (Build\BeaconKeepers.exe):
# host  : -autohost -autotest -autotest-full -autotest-fastnight -nomic -nickname Kaptan -profile qa_host
# client: -autojoin 127.0.0.1 (same flags) -nickname Tayfa -profile qa_client
# Both windowed 1280x720, logs to tools\logs\play_host.log / play_client.log, screenshots to tools\screens\play_*.png
#   -Scenario full        (default) full loop: bell, two-person barrel, fuel pour, delivery, repair, ghost + spirit bell, dawn, results, hub, host quits
#   -Scenario basic       old short scenario (carry + pour + climb)
#   -Scenario disconnect  client leaves mid-night, host keeps playing
#   -Scenario latejoin    host starts the night alone, client joins mid-night and must get a lantern
#   -Scenario playground  Playground modu: tüm kurulumlar kurulu+hazır mı, tetikler, kapı, gece; host mancınık(elde dal)/vinç/ray arabası, client zipline (OK/FAIL satırları). Örn. -Scenario playground -TimeoutSec 300
#   -Relay                host via Unity Relay (-autohostrelay); join code is read from a temp file and given to the client (-autojoincode)
#   -KillClientAfterSec N kill the client process N s after it starts (hard disconnect; use with -Scenario disconnect)
#   -Lang tr|en           force the game language for both instances (default: saved setting / system language)
param([int]$TimeoutSec = 900, [int]$ClientDelaySec = 6, [string]$Scenario = "full", [switch]$Relay, [int]$KillClientAfterSec = 0, [string]$Lang = "", [switch]$Demo, [int]$StartNight = 0, [string]$Exe = "")
$ErrorActionPreference = "Stop"
$root = Resolve-Path "$PSScriptRoot\.."
$exe = if ($Exe -ne "") { $Exe } else { Join-Path $root "Build\BeaconKeepers.exe" }
if (-not (Test-Path $exe)) { Write-Output "ERROR: $exe yok. Önce BuildPlayerBatch."; exit 2 }
$logs = Join-Path $root "tools\logs"; New-Item -ItemType Directory -Force $logs | Out-Null
$screens = Join-Path $root "tools\screens"; New-Item -ItemType Directory -Force $screens | Out-Null
Get-ChildItem $screens -Filter "play_*.png" -ErrorAction SilentlyContinue | Remove-Item -Force
$hostLog = Join-Path $logs "play_host.log"; $clientLog = Join-Path $logs "play_client.log"
Remove-Item $hostLog, $clientLog -ErrorAction SilentlyContinue
$common = @("-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720", "-autotest", "-nomic", "-mute", "-autotest-time", "$($TimeoutSec - 30)")
if ($Demo) { $common += "-demo" } # [DEMO] normal build'de demo modunu açar
if ($Lang -ne "") { $common += @("-lang", $Lang) }
if ($StartNight -gt 1) { $common += @("-startnight", "$StartNight") } # [0.15.1] 5 gecelik QA: N. geceden başla
switch ($Scenario) {
    "full"       { $common += @("-autotest-full", "-autotest-fastnight") }
    "disconnect" { $common += @("-autotest-scenario", "disconnect") }
    "latejoin"   { $common += @("-autotest-scenario", "latejoin"); if ($ClientDelaySec -lt 25) { $ClientDelaySec = 25 } }
    "playground" { $common += @("-autotest-scenario", "playground", "-playground") } # [v0.15.1] normal exe + -playground ya da -Exe ..\BeaconKeepers_Playground_0.X\BeaconKeepers_Playground.exe (exe adı/klasörü farklıysa da çalışır)
    default      { }
}
$codeFile = Join-Path $env:TEMP "fener_joincode.txt"
Remove-Item $codeFile -ErrorAction SilentlyContinue
if ($Relay) { $hostArgs = @("-autohostrelay", "-joincodefile", "`"$codeFile`"", "-autotest-players", "2") } else { $hostArgs = @("-autohost") }
$h = Start-Process -FilePath $exe -ArgumentList ($common + $hostArgs + @("-nickname", "Kaptan", "-profile", "qa_host", "-logFile", "`"$hostLog`"")) -PassThru
if ($Relay) {
    $deadline = (Get-Date).AddSeconds(60)
    while ((Get-Date) -lt $deadline -and -not (Test-Path $codeFile) -and -not $h.HasExited) { Start-Sleep -Seconds 1 }
    $code = if (Test-Path $codeFile) { (Get-Content $codeFile -Raw).Trim() } else { "" }
    Write-Output "Relay join code file: '$code'"
    if ($code -eq "" -or $code.StartsWith("FAIL")) {
        Write-Output "RELAY FAILED on host: $code"
        Start-Sleep -Seconds 3
        if (-not $h.HasExited) { $h.Kill() }
        Select-String -Path $hostLog -Pattern "Relay|Unity Services|JOINCODE|Durum|Exception" | ForEach-Object { $_.Line.Trim() } | Select-Object -First 40
        exit 4
    }
    $clientArgs = @("-autojoincode", $code, "-autotest-players", "2")
} else {
    Start-Sleep -Seconds $ClientDelaySec
    $clientArgs = @("-autojoin", "127.0.0.1")
}
$c = Start-Process -FilePath $exe -ArgumentList ($common + $clientArgs + @("-nickname", "Tayfa", "-profile", "qa_client", "-logFile", "`"$clientLog`"")) -PassThru
if ($KillClientAfterSec -gt 0) { Start-Sleep -Seconds $KillClientAfterSec; if (-not $c.HasExited) { Write-Output "KILL client (hard disconnect)"; $c.Kill() } }
$deadline = (Get-Date).AddSeconds($TimeoutSec)
while ((Get-Date) -lt $deadline -and (-not $h.HasExited -or -not $c.HasExited)) { Start-Sleep -Seconds 2 }
foreach ($p in @($h, $c)) { if (-not $p.HasExited) { Write-Output "TIMEOUT: killing $($p.Id)"; $p.Kill() } }
Write-Output "host exit=$($h.ExitCode) client exit=$($c.ExitCode)"
foreach ($pair in @(@("HOST", $hostLog), @("CLIENT", $clientLog))) {
    Write-Output "==== $($pair[0]) ===="
    if (Test-Path $pair[1]) {
        Select-String -Path $pair[1] -Pattern "\[FENER\] AutoPlaytest|Exception|NullReference|\[FENER\]\[Net\]|NetworkVariable is written" | ForEach-Object { $_.Line.Trim() } | Where-Object { $_ -notmatch "durum:" } | Select-Object -First 200
    } else { Write-Output "(log yok)" }
}
