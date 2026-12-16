#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('smoke','all','click','movie','long','framing','chain','tactics','practice','drag','companions','ornaments','fieldstress','controls','settings','reader','languages','rarity','foils','academy','album','recovery','room','performance','firstopen','lan','impact','festival','curated','clip','clipaudio')][string] $Scenario='smoke',
    [string] $Label,
    [int] $Width=1600, [int] $Height=900,
    [string] $Player,
    [ValidateSet('d3d11','d3d12','auto')][string] $Graphics='d3d11',
    [string] $ExternalInviteFile,
    [switch] $FullArt,
    [ValidateRange(1,65535)][int] $Port,
    [ValidateSet('demo','chapter','effects','sample','lab','impact','festival','foils','controls','chain','response','companions','ornaments')][string] $Take='demo',
    [ValidateRange(1,6)][int] $Rounds = 1,
    [ValidateSet('','play','late','early','edge','absent')][string] $ExpectFilm='',
    [ValidateSet('24','30','60','30000/1001','24000/1001','25','50','120','variable','variable-b')][string] $ClipRate='30',
    [ValidateSet(0,90,180,270)][int] $ClipRotation=0,
    [ValidateSet('0.75','1','1.5','2')][string] $ClipSpeed='1',
    [switch] $ClipHitch,
    [ValidateSet('vi','en','ja','ko','zh-Hans','zh-Hant','es-419','pt-BR','fr','de','it')][string] $CompanionLanguage,
    [int] $Timeout=420
)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if ($Scenario -eq 'room' -and (!$Player -or !$Port)) {throw 'Specify the room test player and port.'}
if (!$Player) { $Player=Join-Path $root 'arena\out\Windows\MemeDuel.exe' }
if (!$Label) { $Label=Get-Date -Format 'yyyyMMdd-HHmmss' }
if ($Label -notmatch '^[A-Za-z0-9_-]{1,60}$') {throw 'Invalid output folder'}
if ($CompanionLanguage -and $Scenario -ne 'companions') {throw 'Use -CompanionLanguage with -Scenario companions.'}
$folder=Join-Path $root "arena\out\qa\$Label"
if (Test-Path -LiteralPath $folder) {throw "QA folder already exists. Choose a new -Label."}
[void][IO.Directory]::CreateDirectory($folder)
if ($CompanionLanguage) {
    # Only seed the isolated audit folder. A translated caption must never
    # become part of a move, a saved companion ID or the UI test's hit key.
    $profileFolder=Join-Path $folder 'profile'
    [void][IO.Directory]::CreateDirectory($profileFolder)
    $profilePath=Join-Path $profileFolder 'player.json'
    $seed=@{language=$CompanionLanguage;preferVerified=$true} | ConvertTo-Json -Compress
    [IO.File]::WriteAllText($profilePath,$seed,[Text.UTF8Encoding]::new($false))
}
# Unity suspends rendering in a fully hidden player. Position only the child test surface
# off the desktop. No keyboard, mouse, focus or system audio settings are changed.
if (-not ('MemeDuelPlayerWindow' -as [type])) { Add-Type -Path (Join-Path $PSScriptRoot 'PlayerWindow.cs') }
$log=Join-Path $folder 'player.log'
$flags=@('-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height,'-popupwindow',
          '-logFile',('"{0}"' -f $log),'-duelQA',('"{0}"' -f $folder),'-scenario',$Scenario,'-rounds',$Rounds)
if ($Graphics -ne 'auto') { $flags=@("-force-$Graphics")+$flags }
if ($FullArt) {
    if ($Scenario -ne 'lan') {throw 'Use -FullArt with the LAN scenario.'}
    $flags+=@('-duelPicks','verified')
}
$duo=$Scenario -eq 'lan' -and !$ExternalInviteFile
if ($duo) {
    $guestFolder=Join-Path $folder 'guest'
    [void][IO.Directory]::CreateDirectory($guestFolder)
    $guestFlags=@($flags | ForEach-Object { ([string]$_).Replace($folder,$guestFolder) })
    $guestFlags+=@('-duelRole','guest')
    $flags+=@('-duelRole','host')
} elseif ($Scenario -eq 'lan') {
    $invitePath=[IO.Path]::GetFullPath($ExternalInviteFile)
    if ($invitePath.Contains('"')) {throw 'Invalid invitation path'}
    $flags+=@('-duelRole','external','-duelLink',('"{0}"' -f $invitePath))
}
if ($ExpectFilm) {
    if ($Scenario -ne 'festival') {throw 'Use -ExpectFilm with -Scenario festival.'}
    $flags+=@('-duelFilm',$ExpectFilm)
}
if ($Scenario -eq 'room') { $flags+=@('-duelPort',$Port) }
if ($Scenario -eq 'movie') { $flags+=@('-duelTake',$Take) }
if ($Scenario -in 'impact','festival' -or ($Scenario -eq 'movie' -and $Take -in 'impact','festival','effects','companions')) {
    $dll=Join-Path (Split-Path $Player -Parent) 'MemeDuel_Data\Plugins\x86_64\meme_duel_core.dll'
    & python -X utf8 -B (Join-Path $PSScriptRoot 'impact-cases.py') --dll $dll
    if ($LASTEXITCODE -ne 0) {throw 'Could not verify impact cases'}
    $probes=Join-Path $root 'arena\out\guide\cases.json'
    $flags+=@('-duelProbes',('"{0}"' -f $probes))
}
if ($Scenario -eq 'clip') { $flags+=@('-duelClipSpeed',$ClipSpeed) }
elseif ($PSBoundParameters.ContainsKey('ClipSpeed')) { throw 'Use -ClipSpeed with the clip scenario.' }
if ($ClipHitch) {
    if ($Scenario -ne 'clip') {throw 'Use -ClipHitch with the clip scenario.'}
    $flags+=@('-duelHitch','1')
}
if ($ClipRotation -and $Scenario -notin 'clip','clipaudio') {throw 'Use -ClipRotation with the synthetic video clock.'}
if ($Scenario -in 'clip','clipaudio') {
    # Synthetic color clock only. Never pass a player's own file to a capture test.
    $preview=Join-Path $folder 'Clip đồng hồ.mp4'
    # Burn a 12-bit frame number into the middle of the image. Tests compare
    # rendered pixels, independent of frame numbers reported by the decoder.
    $filters=@('drawbox=x=32:y=140:w=576:h=80:color=black:t=fill')
    foreach($bit in 0..11) {
        $left=36+($bit*48)
        $mask=1 -shl $bit
        $filters+="drawbox=x=$($left):y=144:w=40:h=72:color=white:t=fill:enable='bitand(n,$mask)'"
    }
    $encoded=if($ClipRate -eq 'variable-b'){'high'}else{'baseline'}
    if($ClipRate -in 'variable','variable-b') {
        $ClipRate='60'
        $filters+="select='if(lt(t,4),not(mod(n,2)),if(lt(t,7),not(mod(n,5)),1))'"
        $flags+='-duelVariable'
        $flags+='1'
    }
    # Rotate the coded samples *opposite* the metadata. A correct player must
    # show the original upright clock with all twelve bits in the same order.
    $encodedFile=$preview
    if ($ClipRotation) {
        $encodedFile=Join-Path $folder 'coded-clock.mp4'
        $filters+=switch ($ClipRotation) {90 {'transpose=clock'} 180 {'hflip,vflip'} 270 {'transpose=cclock'}}
    }
    & ffmpeg -hide_banner -nostdin -n -loglevel error -f lavfi -i "testsrc=size=640x360:rate=$($ClipRate):duration=10" -an -vf ($filters -join ',') -fps_mode vfr -vcodec libx264 -profile:v $encoded -colorspace bt709 -color_trc bt709 -color_primaries bt709 -pix_fmt yuv420p -threads 3 -movflags faststart $encodedFile
    if ($LASTEXITCODE -ne 0) {throw 'Could not create a test clock for the X1 preview.'}
    if ($ClipRotation) {
        & ffmpeg -hide_banner -nostdin -n -loglevel error -display_rotation $ClipRotation -i $encodedFile -map 0:v -c:v copy -movflags faststart $preview
        if ($LASTEXITCODE -ne 0) {throw 'Could not mark the orientation of the test clock.'}
        $degrees=& ffprobe -v error -select_streams v:0 -show_entries stream_side_data=rotation -of default=noprint_wrappers=1:nokey=1 $preview
        if ($LASTEXITCODE -ne 0 -or (([int]$degrees+360) % 360) -ne $ClipRotation) {throw 'Test clip rotation was not preserved.'}
    }
    if ($Scenario -eq 'clipaudio') {
        $voiced=Join-Path $folder 'Đồng hồ âm.mp4'
        & ffmpeg -hide_banner -nostdin -n -loglevel error -i $preview -f lavfi -i 'aevalsrc=0.35*sin(2*PI*if(lt(t\,5)\,440\,880)*t):s=48000:d=10' -map 0:v -map 1:a -c:v copy -c:a aac -ac 2 -b:a 192k -movflags faststart $voiced
        if ($LASTEXITCODE -ne 0) {throw 'Could not add calibration audio.'}
    }
}
if ($Scenario -in 'tactics','chain' -or ($Scenario -eq 'movie' -and $Take -eq 'chain')) {
    $cases=Join-Path $PSScriptRoot 'fixtures'
    $flags+=@('-duelCases',('"{0}"' -f $cases))
}
# The desktop player persists even -popupwindow coordinates in its own Unity key.
# Serialize this short-lived test surface and restore the game's previous screen
# values only if our exact offscreen sentinel owns both X and Y at exit.
function Save-DuelGeometry {
    $old=@{}
    $prefs=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Meme Duel\Meme Duel')
    if ($prefs) {
        try {
            foreach ($name in $prefs.GetValueNames()) {
                if ($name -match '^Screenmanager (Window Position [XY]|Resolution (Window )?(Width|Height)|Resolution Use Native|Fullscreen mode)_h\d+$') {
                    $old[$name]=$prefs.GetValue($name)
                }
            }
        } finally { $prefs.Dispose() }
    }
    return $old
}
function Restore-DuelGeometry([hashtable]$Before) {
    $current=Save-DuelGeometry
    $x=$current.Keys | Where-Object { $_ -like 'Screenmanager Window Position X_*' } | Select-Object -First 1
    $y=$current.Keys | Where-Object { $_ -like 'Screenmanager Window Position Y_*' } | Select-Object -First 1
    if (!$x -or !$y -or $current[$x] -ne -23100 -or $current[$y] -ne -23100) {return}
    $prefs=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Meme Duel\Meme Duel',$true)
    if (!$prefs) {return}
    try {
        if ($prefs.GetValue($x) -ne -23100 -or $prefs.GetValue($y) -ne -23100) {return}
        foreach ($key in $current.Keys) {
            if ($Before.ContainsKey($key) -and $Before[$key] -ne -23100) {
                if ($current[$key] -ne $Before[$key]) {
                    $prefs.SetValue($key,$Before[$key],[Microsoft.Win32.RegistryValueKind]::DWord)
                }
            } else {
                # This one key was created by the test or contains its sentinel.
                $prefs.DeleteValue($key,$false)
            }
        }
    } finally { $prefs.Dispose() }
}
function Start-DuelProbe([object[]]$Arguments) {
    $clock=[DateTime]::UtcNow
    $child=Start-Process -FilePath $Player -WorkingDirectory (Split-Path $Player -Parent) -WindowStyle Hidden -ArgumentList $Arguments -PassThru
    while (!$child.HasExited -and (([DateTime]::UtcNow-$clock).TotalSeconds -lt 35)){
        if ([MemeDuelPlayerWindow]::Place($child.Id)) {break}
        Start-Sleep -Milliseconds 40
    }
    return $child
}
$screenLock=[Threading.Mutex]::new($false,'Local\MemeDuelPlayerTestSurface')
$owned=$false
try {
    try { $owned=$screenLock.WaitOne([TimeSpan]::FromMinutes(30)) }
    catch [Threading.AbandonedMutexException] { $owned=$true }
    if (!$owned) { throw 'Another QA instance is using the test window.' }
    $geometry=Save-DuelGeometry
    $job=$null
    $guest=$null
    try {
        $job=Start-DuelProbe $flags
        Write-Output "QA process $($job.Id) -> $folder"
        if ($duo) { $guest=Start-DuelProbe $guestFlags }
        $stopAt=[DateTime]::UtcNow.AddSeconds($Timeout)
        while (!$job.HasExited -or ($guest -and !$guest.HasExited)) {
            if ($guest -and $guest.HasExited -and $guest.ExitCode -ne 0) {throw "Guest failed. Inspect $guestFolder"}
            if ($job.HasExited -and $job.ExitCode -ne 0) {throw "Player failed. Inspect $log"}
            if ([DateTime]::UtcNow -gt $stopAt) { throw "Player audit timed out. Inspect $log" }
            Start-Sleep -Milliseconds 200
        }
        if ($guest) {
            if ($guest.ExitCode -ne 0 -or !(Test-Path -LiteralPath (Join-Path $guestFolder 'done.txt'))) {throw "Guest failed. Inspect $guestFolder"}
            $serverTrace=Get-FileHash -LiteralPath (Join-Path $folder 'public.trace')
            $guestTrace=Get-FileHash -LiteralPath (Join-Path $guestFolder 'public.trace')
            if ($serverTrace.Hash -ne $guestTrace.Hash) {throw 'Public round histories diverged'}
            Write-Output "Both players agree on every public revision • $($serverTrace.Hash)"
        }
    } finally {
        foreach ($child in @($job,$guest)) {
            if ($child -and !$child.HasExited) { $child.Kill(); [void]$child.WaitForExit(5000) }
        }
        Restore-DuelGeometry $geometry
    }
} finally {
    if ($owned) { $screenLock.ReleaseMutex() }
    $screenLock.Dispose()
}
$done=Join-Path $folder 'done.txt'
$bad=@()
$logs=@($log)
if ($duo) { $logs+=Join-Path $guestFolder "player.log" }
if ((Test-Path -LiteralPath $log)){
    $bad=@(Select-String -LiteralPath $logs -Pattern 'Exception|Shader error|Ignoring invalid matrix|(^|\s)Error:|Assertion failed|Could not load|MissingMethod|Audit .*hero|Meme Duel.*Rust|LAN PASS|LAN round' -Encoding UTF8)
    $bad | Select-Object -First 15 | ForEach-Object { Write-Output $_.Line }
}
if ($job.ExitCode -ne 0 -or !(Test-Path -LiteralPath $done)) {throw "QA failed ($($job.ExitCode)). Inspect $log"}
if ($CompanionLanguage) {
    $saved=Get-Content -LiteralPath $profilePath -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($saved.language -cne $CompanionLanguage -or $saved.familiar -ne 6 -or $saved.skin -ne 3) {
        throw 'The companion test fell back to another language or lost the mixed selection.'
    }
}
if ($Scenario -eq 'foils') {
    $still=Get-FileHash -LiteralPath (Join-Path $folder 'no-motion-a.png'),(Join-Path $folder 'no-motion-b.png')
    $active=Get-FileHash -LiteralPath (Join-Path $folder 'idle-a.png'),(Join-Path $folder 'idle-b.png')
    if($still[0].Hash -ne $still[1].Hash){throw 'Idle shimmer must stop in reduced motion mode.'}
    if($active[0].Hash -eq $active[1].Hash){throw 'Idle foil is static.'}
}
if ($bad | Where-Object {$_.Line -match 'Exception|Shader error|Ignoring invalid matrix|Assertion failed|Could not load|MissingMethod|(^|\s)Error:'}) {throw "Check errors in $log"}
Get-Content -LiteralPath $done
