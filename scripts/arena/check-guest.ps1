#Requires -Version 5.1
# Optional. Start an existing Linux peer inside a WSL2 guest and join with the Windows player.
# Does not install a distribution, publish a port or edit Windows network policy.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $LinuxPeer,
    [string] $Distro='Ubuntu',
    [string] $Deck='meo',
    [string] $Label,
    [switch] $FullArt,
    [string] $Player,
    [int] $Width=1600,
    [int] $Height=900
)
$ErrorActionPreference='Stop'
if (!$Label) { $Label='guest-'+(Get-Date -Format 'yyyyMMdd-HHmmss') }
if ($Label -notmatch '^[a-zA-Z0-9_-]{1,54}$' -or $Deck -notmatch '^[a-z0-9-]+$' -or $Distro -notmatch '^[a-zA-Z0-9_.-]+$') {throw 'Invalid probe name'}
$directory=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\..\arena\out\qa\$Label-linux"))
if (Test-Path -LiteralPath $directory) {throw 'Use an unused test label'}
[void][IO.Directory]::CreateDirectory($directory)
$note=Join-Path $directory 'room.once'
$log=Join-Path $directory 'server.jsonl'
$peer=Get-Item -LiteralPath $LinuxPeer
function ConvertTo-GuestPath([string]$WindowsPath) {
    if ($WindowsPath -notmatch '^([A-Za-z]):\\' -or $WindowsPath.Contains('"')) {throw 'Use a path on a mounted drive.'}
    '/mnt/'+$Matches[1].ToLowerInvariant()+'/'+$WindowsPath.Substring(3).Replace('\','/')
}
$target=ConvertTo-GuestPath $peer.FullName
$ticket=ConvertTo-GuestPath $note
$addresses=(& wsl.exe -d $Distro --exec hostname -I) -split '\s+'
$ipv4=@($addresses|Where-Object {$_ -match '^(10\.|172\.(1[6-9]|2\d|3[01])\.|192\.168\.)\d+(\.\d+){1,2}$'})|Select-Object -First 1
if (!$ipv4) {throw 'No private IPv4 on the guest network.'}
$flags=@('-d',$Distro,'--exec','timeout','300',('"{0}"' -f $target),'host',$ipv4,'0',$Deck,('"{0}"' -f $ticket),'9')
$guest=Start-Process -FilePath wsl.exe -WindowStyle Hidden -PassThru -ArgumentList $flags -RedirectStandardOutput $log -RedirectStandardError (Join-Path $directory 'errors.txt')
try {
    $limit=[DateTime]::UtcNow.AddSeconds(30)
    while (!(Test-Path -LiteralPath $note) -or (Get-Item -LiteralPath $note).Length -lt 60) {
        if ($guest.HasExited -or [DateTime]::UtcNow -gt $limit) {throw 'Guest did not open a room. Inspect errors.txt.'}
        Start-Sleep -Milliseconds 100
    }
    & (Join-Path $PSScriptRoot 'check-player.ps1') -Scenario lan -Label $Label -Player $Player -ExternalInviteFile $note -FullArt:$FullArt -Width $Width -Height $Height -Timeout 225
    if (!$guest.WaitForExit(15000) -or $guest.ExitCode -ne 0) {throw 'Linux peer failed'}
    $records=Get-Content -LiteralPath $log -Encoding UTF8 | Where-Object { $_.StartsWith('{') } | ForEach-Object {$_|ConvertFrom-Json}
    $complete=$records | Where-Object {$_.kind -eq 'complete'} | Select-Object -Last 1
    if (!$complete -or $complete.moves -lt 1) {throw 'Missing completed match.'}
    $public=Join-Path (Split-Path $directory -Parent) "$Label\public.trace"
    $trace=Get-Content -LiteralPath $public -Encoding UTF8
    if ($trace.Count -ne $complete.moves+1) {throw 'Revision count differs.'}
    $positions=@{}
    foreach ($step in $records | Where-Object {$_.kind -eq 'step'}) {
        $i=[int]$step.rev
        if ($i -lt 0 -or $i -ge $trace.Count -or $step.unity -notmatch '^[A-F0-9]{64}$' -or $trace[$i] -cne "1 $i $($step.unity)") {
            throw "Public position mismatch at revision $i."
        }
        $positions[$i]=$true
    }
    if ($positions.Count -ne $trace.Count) {throw 'Missing revisions on the host.'}
    $messages=Get-Content -LiteralPath (Join-Path (Split-Path $public -Parent) 'player.log') -Encoding UTF8
    $winner=if ($complete.winner -lt 0) {-1} else {1-$complete.winner}
    if (!($messages -match "LAN round 1 .*moves $($complete.moves) .*result $winner ")) {throw 'Result differs.'}
    if (Test-Path -LiteralPath $note) {throw 'Invitation was not retired.'}
    Write-Output "PASS Linux guest host and Windows player. $($complete.moves) moves, $($positions.Count) matching public positions, $($complete.reconnects) reconnects."
} finally {
    if (!$guest.HasExited) {$guest.Kill()}
}
