#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('demo','chapter','effects','sample','lab','impact','festival')][string]$Take='demo',
    [string]$Label,
    [string]$Player,
    [ValidateRange(720,2160)][int]$Height=1080,
    [switch]$EncodeOnly,
    [string]$Name
)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if(!$Label) {$Label='movie-'+$Take+'-'+(Get-Date -Format 'yyyyMMdd-HHmmss')}
if($Label -notmatch '^[A-Za-z0-9_-]{1,60}$'){throw 'Invalid take label'}
$folder=Join-Path $root "arena\out\qa\$Label"
if(!$Name) {
    $Name=@{demo='Meme-Duel-Demo';chapter='Meme-Duel-Tap-1';effects='Meme-Duel-Trieu-Hoi';sample='Thu-Mo-Dau';lab='Thu-Tranh';impact='Meme-Duel-Va-Cham';festival='Meme-Duel-Phong-An'}[$Take]
}
if($Name -notmatch '^[a-zA-Z0-9_-]{1,64}$'){throw 'Invalid video name'}
$guide=Join-Path $root 'arena\out\guide'
[void][IO.Directory]::CreateDirectory($guide)
$destination=Join-Path $guide ($Name+'.mp4')
$width=2*[int][Math]::Round(8*$Height/9)
if(!$EncodeOnly){
    & (Join-Path $PSScriptRoot 'check-player.ps1') -Scenario movie -Take $Take -Label $Label -Player $Player -Width $width -Height $Height -Timeout 2400
}
Push-Location $folder
try {
    $done=Get-Content -LiteralPath 'done.txt' -Encoding UTF8 -Raw
    if ($done -notmatch '^PASS movie (\d+)$'){throw 'Incomplete Unity take'}
    $frames=[int]$Matches[1]
    if(!(Select-String -LiteralPath 'player.log' -Encoding UTF8 -Pattern "Movie PASS.*$Take.* $frames frames" -Quiet)){throw 'Take mismatch'}
    if((Get-ChildItem -File -Filter '?????.jpg').Count -ne $frames){throw 'Missing frames'}
    $sound=& ffprobe -v error -of json -show_streams audio.wav | ConvertFrom-Json
    if($sound.streams[0].duration_ts -ne $frames*800 -or $sound.streams[0].channels -ne 2 -or $sound.streams[0].sample_rate -ne 24000){
        throw 'PCM and picture lengths disagree'
    }
    $lines=@(Get-Content -LiteralPath 'chapters.tsv' -Encoding UTF8)
    $meta=[Collections.Generic.List[string]]::new()
    $meta.Add(';FFMETADATA1')
    $meta.Add("title=$Name")
    $meta.Add("artist=Meme Duel")
    for($i=0;$i -lt $lines.Count;$i++){
        $parts=$lines[$i].Split([char]9)
        $lo=if ($i -eq 0) {0} else {[int]$parts[0]}
        $hi=if ($i+1 -lt $lines.Count) {[int]$lines[$i+1].Split([char]9)[0]} else {$frames}
        if($lo -ge $hi -or $hi -gt $frames){throw 'Chapter markers out of order'}
        $title=($parts[1] -replace '([\\=;#])','\$1')
        $meta.Add('[CHAPTER]')
        $meta.Add('TIMEBASE=1/30')
        $meta.Add("START=$lo")
        $meta.Add("END=$hi")
        $meta.Add("title=$title")
    }
    $map=Join-Path $folder 'chapters.txt'
    [IO.File]::WriteAllLines($map,$meta,[Text.UTF8Encoding]::new($false))
    $fall=[Math]::Max(0,$frames-9)
    $start=[Math]::Max(0,$frames*1600-14400)
    # The only editorial transitions are a closing nine-frame fade and chapter markers.
    $options=@('-hide_banner','-loglevel','error','-y','-framerate','30','-start_number','0','-i','%05d.jpg',
        '-i','audio.wav','-f','ffmetadata','-i','chapters.txt','-map','0:v','-map','1:a','-map_metadata','2','-map_chapters','2',
        '-vf',"scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p,fade=t=out:s=${fall}:n=9",
        '-af',"aresample=48000,afade=t=out:ss=${start}:ns=14400",
        '-c:v','libx264','-crf','16','-preset','medium','-threads','6','-colorspace','bt709','-color_primaries','bt709',
        '-color_trc','bt709','-c:a','aac','-b:a','192k','-movflags','+faststart','render.mp4')
    & ffmpeg @options
    if ($LASTEXITCODE -ne 0) {throw 'Video encoding failed'}
    $probe=& ffprobe -loglevel error -of json -show_chapters -show_streams render.mp4 | ConvertFrom-Json
    $video=$probe.streams[0]
    $audio=$probe.streams[1]
    if($video.codec_name -ne 'h264' -or $video.pix_fmt -ne 'yuv420p' -or $video.nb_frames -ne $frames -or
        $video.width -ne $width -or $video.height -ne $Height -or $audio.codec_name -ne 'aac' -or $audio.channels -ne 2 -or
        $probe.chapters.Count -ne $lines.Count -or [Math]::Abs([double]$video.duration-[double]$audio.duration) -gt 0.032){
        throw 'Unexpected frame count, codec, chapters, dimensions or audio sync'
    }
    & ffmpeg -hide_banner -loglevel error -xerror -threads 6 -i render.mp4 -map 0:v -map 0:a -f null -
    if ($LASTEXITCODE -ne 0) {throw 'Unable to decode the full export'}
    Copy-Item -LiteralPath 'render.mp4' -Destination $destination -Force
    Write-Output "$frames frames, $($video.width)x$($video.height) 30p, $($video.duration) s, stereo AAC. $destination"
}finally{Pop-Location}
