#Requires -Version 5.1
[CmdletBinding()]
param(
    [string] $Label = ('room-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff')),
    [string] $Player,
    [ValidateRange(0, 65535)][int] $Port = 0,
    [ValidateRange(1, 3600)][int] $Timeout = 240,
    [int] $Width = 1600,
    [int] $Height = 900
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if (!$Player) { $Player = Join-Path $root 'arena\out\RoomLab\MemeDuel.exe' }
if (!(Test-Path -LiteralPath $Player -PathType Leaf)) { throw 'Build the local QA player with scripts/arena/build.ps1 -RoomLab first.' }
$Player = (Resolve-Path -LiteralPath $Player).Path
if ($Label -notmatch '^[A-Za-z0-9_-]{1,60}$') { throw 'Invalid QA output folder.' }
$folder = Join-Path $root "arena\out\qa\$Label"
if (Test-Path -LiteralPath $folder) { throw 'Choose an unused QA label.' }
foreach ($file in 'local.mjs', 'build\manifest.mjs', 'build\rules.wasm', 'node_modules\miniflare\package.json') {
    if (!(Test-Path -LiteralPath (Join-Path $root "experiments\rooms\$file") -PathType Leaf)) {
        throw "The local room lab needs experiments/rooms/$file."
    }
}

# Port zero lets the listener choose a free port without a check/bind race.
# Only the child gets these settings. No persistent room database or external requests.
$info = [Diagnostics.ProcessStartInfo]::new()
$info.FileName = (Get-Command -Name node -CommandType Application | Select-Object -First 1).Source
$info.WorkingDirectory = $root
$info.Arguments = 'experiments/rooms/local.mjs --stdin'
$info.UseShellExecute = $false
$info.CreateNoWindow = $true
$info.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$info.RedirectStandardInput = $true
$info.RedirectStandardOutput = $true
$info.RedirectStandardError = $true
$info.EnvironmentVariables['DUEL_LAB_PORT'] = [string]$Port
$info.EnvironmentVariables['DUEL_LAB_EPHEMERAL'] = '1'
$info.EnvironmentVariables['WRANGLER_SEND_METRICS'] = 'false'
$info.EnvironmentVariables['NO_PROXY'] = '127.0.0.1'
$server = [Diagnostics.Process]::new()
$server.StartInfo = $info
$running = $false
try {
    $running = $server.Start()
    if (!$running) { throw 'Could not launch the loopback server.' }
    # Drain both streams. Never forward an HTTP path, headers or message body to the QA log.
    $errors = $server.StandardError.ReadToEndAsync()
    $banner = $server.StandardOutput.ReadLineAsync()
    if (!$banner.Wait(30000)) { throw 'The loopback server did not become ready.' }
    $line = $banner.GetAwaiter().GetResult()
    if (!$line -or $line -notmatch 'http://127\.0\.0\.1:(\d{1,5})\s*$') {
        throw 'The local room server did not announce a loopback endpoint. Check the room build and port.'
    }
    $actual = [int]$Matches[1]
    if ($actual -lt 1 -or $actual -gt 65535 -or ($Port -ne 0 -and $Port -ne $actual)) {
        throw 'Unexpected local room port.'
    }
    $output = $server.StandardOutput.ReadToEndAsync()
    if ($server.HasExited) { throw 'The loopback lab stopped before the player connected.' }
    Write-Output "Room QA on 127.0.0.1 port $actual"
    & (Join-Path $PSScriptRoot 'check-player.ps1') -Scenario room -Port $actual -Player $Player `
        -Label $Label -Width $Width -Height $Height -Timeout $Timeout
    if ($server.HasExited) { throw 'The loopback server stopped during the room test.' }
} finally {
    try {
        if ($running -and !$server.HasExited) {
            # --stdin treats EOF as a request to dispose Miniflare and close its worker.
            try { $server.StandardInput.Close() } catch { }
            if (!$server.WaitForExit(15000)) {
                if (!$server.HasExited) {
                    if ($server.GetType().GetMethod('Kill', [type[]] @([bool]))) { $server.Kill($true) }
                    else { $server.Kill() }
                }
                [void]$server.WaitForExit(5000)
                throw 'The loopback server did not terminate cleanly.'
            }
        }
    } finally { $server.Dispose() }
}

foreach ($file in 'room-home.png', 'room-away.png', 'room-summary.json') {
    $path = Join-Path $folder $file
    if (!(Test-Path -LiteralPath $path -PathType Leaf) -or (Get-Item -LiteralPath $path).Length -eq 0) {
        throw "Missing room QA result $file."
    }
}
# Log only a pass/fail label. Never echo any matching line if a new diagnostic leaks a credential.
$privateFields = 'Bearer\s+[0-9a-f]{64}|/v1/rooms/[23456789ABCDEFGHJKLMNPQRSTUVWXYZ]{12}|"(ticket|tape|seed|code)"\s*:'
foreach ($file in 'room-home.log', 'room-away.log', 'player.log', 'room-summary.json') {
    $path = Join-Path $folder $file
    if ((Test-Path -LiteralPath $path) -and (Select-String -LiteralPath $path -Pattern $privateFields -Quiet -Encoding UTF8)) {
        throw 'Unexpected private room data in the local QA output.'
    }
}
$homeShotHash = (Get-FileHash -LiteralPath (Join-Path $folder 'room-home.png')).Hash
$awayShotHash = (Get-FileHash -LiteralPath (Join-Path $folder 'room-away.png')).Hash
if ($homeShotHash -eq $awayShotHash) { throw 'The two private captures were identical.' }
$report = Get-Content -LiteralPath (Join-Path $folder 'room-summary.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($report.rules -ne 2 -or $report.protocol -ne 1 -or $report.winner -notin @(-1, 0, 1) `
    -or $report.homePlays -le 0 -or $report.awayPlays -le 0 -or $report.rev -ne ($report.homePlays + $report.awayPlays) `
    -or $report.duplicateRev -le 0 -or $report.reconnectRev -le 0 -or $report.captureRev -le 0 `
    -or $report.captureRev -ge $report.rev -or $report.projected -lt (2 * ($report.rev + 1))) {
    throw 'Room QA did not verify both seats and recovery.'
}
Write-Output "Room QA verified $($report.rev) moves, reconnect at $($report.reconnectRev), both captures at $($report.captureRev)."
