#Requires -Version 5.1
[CmdletBinding()]
param(
    [string] $Player,
    [string] $Label=(Get-Date -Format 'yyyyMMdd-HHmmss')
)
$ErrorActionPreference='Stop'
if ($Label -notmatch '^[A-Za-z0-9_-]{1,44}$') {throw 'Invalid label'}
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if (!$Player) { $Player=Join-Path $root 'arena\out\Windows\MemeDuel.exe' }
$folder=Split-Path -Parent (Resolve-Path -LiteralPath $Player).Path
$copy=Join-Path $root "arena\out\qa\$Label-film\offline player"
$assets='MemeDuel_Data\StreamingAssets\Local'
if ((Test-Path -LiteralPath (Join-Path $folder $assets)) -or (Test-Path -LiteralPath $copy)) {
    throw 'Start with a public player and a fresh test label.'
}
[void][IO.Directory]::CreateDirectory($copy)
foreach ($item in Get-ChildItem -LiteralPath $folder | Where-Object {$_.Name -notlike '*DoNotShip*'}) {
    Copy-Item -LiteralPath $item.FullName -Destination $copy -Recurse
}
$exe=Join-Path $copy 'MemeDuel.exe'
$local=Join-Path $copy $assets
[void][IO.Directory]::CreateDirectory($local)
$file=Join-Path $local 'X1.mp4'
function Test-DuelFilm([string]$Size,[string]$Expected) {
    if ($Expected -eq 'play') {
        & ffmpeg -hide_banner -nostdin -n -loglevel error -f lavfi -i "testsrc2=size=$($Size):rate=30:duration=6" -an -vcodec libx264 -profile:v baseline -pix_fmt yuv420p -colorspace bt709 -color_trc bt709 -color_primaries bt709 -threads 3 -movflags faststart $file
        if ($LASTEXITCODE -ne 0) {throw 'Could not create local FFmpeg calibration clip.'}
    } elseif ($Size -eq 'truncated') {
        [IO.File]::WriteAllText($file,'0000ftyp00000000000000',[Text.Encoding]::ASCII)
    }
    $tag="$Label-$Size"
    & (Join-Path $PSScriptRoot 'check-player.ps1') -Player $exe -Scenario festival -ExpectFilm $Expected -Label $tag -Width 1280 -Height 720
    $log=Join-Path $root "arena\out\qa\$tag\player.log"
    $line=Select-String -LiteralPath $log -SimpleMatch 'SEAL p0-deal'
    if (!$line) {throw "Missing film measurements in $log"}
    Write-Output $line.Line
    # Keep the calibration inputs near their test traces, outside release builds.
    if ($Size -ne 'missing') {
        Move-Item -LiteralPath $file -Destination (Join-Path $copy "$Size.mp4")
    }
}
Test-DuelFilm 'missing' 'absent'
Test-DuelFilm '540x960' 'play'
Test-DuelFilm '1920x1080' 'play'
Test-DuelFilm 'truncated' 'absent'
