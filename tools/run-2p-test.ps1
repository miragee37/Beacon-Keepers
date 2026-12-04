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
#   -Players 2|3|4        [4P QA] 3/4 ise ek istemciler (Gemici / Lostromo, profil qa_extra1/qa_extra2, log play_extra1.log/play_extra2.log)
#                         "-autotest-role extra" ile girer (FullExtra: hazır ol, hayatta kal, değerli topla/teslim et, evreleri raporla);
#                         tüm kopyalara "-autotest-players N" verilir, pencereler 960x540. -Players 2 = eski davranış birebir.
#                         Örn. -Players 4 -StartNight 3 -TimeoutSec 1500
#   -ExtraDelaySec N      ek istemciler ana istemciden N sn sonra (birbirinden de N sn arayla) girer (varsayılan 5)
param([int]$TimeoutSec = 900, [int]$ClientDelaySec = 6, [string]$Scenario = "full", [switch]$Relay, [int]$KillClientAfterSec = 0, [string]$Lang = "", [switch]$Demo, [int]$StartNight = 0, [string]$Exe = "", [int]$Players = 2, [int]$ExtraDelaySec = 5)
$ErrorActionPreference = "Stop"
if ($Players -lt 2 -or $Players -gt 4) { Write-Output "ERROR: -Players 2..4 olmalı (verilen $Players)"; exit 2 }
$root = Resolve-Path "$PSScriptRoot\.."
$exe = if ($Exe -ne "") { $Exe } else { Join-Path $root "Build\BeaconKeepers.exe" }
if (-not (Test-Path $exe)) { Write-Output "ERROR: $exe yok. Önce BuildPlayerBatch."; exit 2 }
$logs = Join-Path $root "tools\logs"; New-Item -ItemType Directory -Force $logs | Out-Null
$screens = Join-Path $root "tools\screens"; New-Item -ItemType Directory -Force $screens | Out-Null
Get-ChildItem $screens -Filter "play_*.png" -ErrorAction SilentlyContinue | Remove-Item -Force
$hostLog = Join-Path $logs "play_host.log"; $clientLog = Join-Path $logs "play_client.log"
Remove-Item $hostLog, $clientLog -ErrorAction SilentlyContinue
# [4P QA] ek istemciler (yalnız -Players 3/4)
$extraNames = @("Gemici", "Lostromo")
$extraLogs = @(); for ($i = 1; $i -le $Players - 2; $i++) { $extraLogs += (Join-Path $logs "play_extra$i.log") }
foreach ($l in @((Join-Path $logs "play_extra1.log"), (Join-Path $logs "play_extra2.log"))) { Remove-Item $l -ErrorAction SilentlyContinue }
$winW = if ($Players -gt 2) { "960" } else { "1280" }; $winH = if ($Players -gt 2) { "540" } else { "720" }
$playersArg = if ($Players -gt 2) { @("-autotest-players", "$Players") } else { @() }
$common = @("-screen-fullscreen", "0", "-screen-width", $winW, "-screen-height", $winH, "-autotest", "-nomic", "-mute", "-autotest-time", "$($TimeoutSec - 30)")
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
if ($Relay) { $hostArgs = @("-autohostrelay", "-joincodefile", "`"$codeFile`"", "-autotest-players", "$Players") } else { $hostArgs = @("-autohost") + $playersArg }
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
    $clientArgs = @("-autojoincode", $code, "-autotest-players", "$Players")
    $joinArgs = @("-autojoincode", $code)
} else {
    Start-Sleep -Seconds $ClientDelaySec
    $clientArgs = @("-autojoin", "127.0.0.1") + $playersArg
    $joinArgs = @("-autojoin", "127.0.0.1")
}
$c = Start-Process -FilePath $exe -ArgumentList ($common + $clientArgs + @("-nickname", "Tayfa", "-profile", "qa_client", "-logFile", "`"$clientLog`"")) -PassThru
$clientStarted = Get-Date
# [4P QA] ek istemciler: ana istemciden birkaç sn sonra, sırayla (istemci kimliği 2, 3 → ana istemci her zaman kimlik 1)
$extras = @()
for ($i = 1; $i -le $Players - 2; $i++) {
    Start-Sleep -Seconds $ExtraDelaySec
    $xArgs = $common + $joinArgs + @("-autotest-players", "$Players", "-autotest-role", "extra", "-autotest-extra", "$i", "-nickname", $extraNames[$i - 1], "-profile", "qa_extra$i", "-logFile", "`"$($extraLogs[$i - 1])`"")
    $extras += Start-Process -FilePath $exe -ArgumentList $xArgs -PassThru
}
if ($KillClientAfterSec -gt 0) {
    $left = $KillClientAfterSec - [int]((Get-Date) - $clientStarted).TotalSeconds
    if ($left -gt 0) { Start-Sleep -Seconds $left }
    if (-not $c.HasExited) { Write-Output "KILL client (hard disconnect)"; $c.Kill() }
}
$all = @($h, $c) + $extras
$deadline = (Get-Date).AddSeconds($TimeoutSec)
while ((Get-Date) -lt $deadline -and (@($all | Where-Object { -not $_.HasExited }).Count -gt 0)) { Start-Sleep -Seconds 2 }
foreach ($p in $all) { if (-not $p.HasExited) { Write-Output "TIMEOUT: killing $($p.Id)"; $p.Kill() } }
Write-Output "host exit=$($h.ExitCode) client exit=$($c.ExitCode)"
for ($i = 0; $i -lt $extras.Count; $i++) { Write-Output "extra$($i + 1) exit=$($extras[$i].ExitCode)" }
$pairs = @(@("HOST", $hostLog), @("CLIENT", $clientLog))
for ($i = 0; $i -lt $extraLogs.Count; $i++) { $pairs += ,@("EXTRA$($i + 1) ($($extraNames[$i]))", $extraLogs[$i]) }
foreach ($pair in $pairs) {
    Write-Output "==== $($pair[0]) ===="
    if (Test-Path $pair[1]) {
        Select-String -Path $pair[1] -Pattern "\[FENER\] AutoPlaytest|Exception|NullReference|\[FENER\]\[Net\]|NetworkVariable is written" | ForEach-Object { $_.Line.Trim() } | Where-Object { $_ -notmatch "durum:" } | Select-Object -First 200
    } else { Write-Output "(log yok)" }
}
