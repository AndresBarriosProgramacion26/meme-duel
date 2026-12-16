#Requires -Version 5.1
[CmdletBinding()]
param(
    [string] $Unity = $env:UNITY_EDITOR,
    [switch] $StageOnly,
    [switch] $SkipRust,
    [switch] $SkipPrint,
    [switch] $ReleaseZip,
    [switch] $RoomLab,
    [switch] $Timings,
    [string] $LogName = 'unity-build'
)
$ErrorActionPreference='Stop'
if ($Timings -and ($RoomLab -or $ReleaseZip)) { throw 'Use -Timings for a separate profiling player only.' }
if ($ReleaseZip -and $StageOnly) {throw 'A ZIP needs a full Windows player.'}
if ($RoomLab -and $ReleaseZip) {throw 'The loopback test player cannot be released.'}
if ($LogName -notmatch '^[A-Za-z0-9_-]{1,60}$') {throw 'Invalid log name'}
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$project=Join-Path $root 'unity\MemeDuel'
$out=Join-Path $root 'arena\out'
$assets=Join-Path $project 'Assets'
$plugin=Join-Path $assets 'Plugins\x86_64'
$art=Join-Path $assets 'Resources\GameArt'
$guide=Join-Path $out 'guide'
$print=Join-Path $assets 'StreamingAssets\Print'
$rawArt=Join-Path $assets 'StreamingAssets\Art'
$target=$env:CARGO_TARGET_DIR
if (!$target) { $target=Join-Path $root 'target' }
function Assert-DuelPublicAssets([string]$Data) {
    # Local footage stays in a private copy of a built player. StreamingAssets
    # is otherwise copied wholesale, including files ignored by git.
    $localPath=Join-Path $Data 'StreamingAssets\Local'
    if (Test-Path -LiteralPath $localPath) {
        throw "The Local folder is reserved for a private player copy. Keep it outside the build tree. $localPath"
    }
}
function Assert-DuelSuccess([string]$Step) {
    if ($LASTEXITCODE -ne 0) { throw "$Step ($LASTEXITCODE)" }
}
function Copy-DuelFile([string]$Source,[string]$Destination){
    $old=Get-Item -LiteralPath $Destination -ErrorAction SilentlyContinue
    $new=Get-Item -LiteralPath $Source
    if (!$old -or $old.Length -ne $new.Length -or $old.LastWriteTimeUtc -ne $new.LastWriteTimeUtc) {
        Copy-Item -LiteralPath $Source -Destination $Destination -Force
    }
}
# Avoid embedding workstation paths in the release DLLs. U+001F keeps a
# path containing spaces inside one argument, including on PowerShell 5.1.
function Get-DuelReleaseFlags {
    $separator=[string][char]31
    $prior=$env:CARGO_ENCODED_RUSTFLAGS
    if ($null -eq $prior) {
        $plain=$env:RUSTFLAGS
        if ($null -eq $plain) {
            $hostLine=rustc -vV | Where-Object {$_ -like 'host: *'}
            Assert-DuelSuccess 'Rust target'
            $triple=($hostLine -replace '^host: ','').ToUpperInvariant().Replace('-','_')
            $plain=[Environment]::GetEnvironmentVariable("CARGO_TARGET_${triple}_RUSTFLAGS")
        }
        if ($null -eq $plain) {$plain=$env:CARGO_BUILD_RUSTFLAGS}
        $prior=([string]$plain).Trim() -split '\s+' -join $separator
    }
    $cargoHome=if($env:CARGO_HOME){$env:CARGO_HOME}else{Join-Path $env:USERPROFILE '.cargo'}
    $cargoHome=[IO.Path]::GetFullPath($cargoHome)
    return (@($prior,"--remap-path-prefix=$root=/game","--remap-path-prefix=$cargoHome=/cargo") | Where-Object {$_}) -join $separator
}
$previousFlags=$env:CARGO_ENCODED_RUSTFLAGS
Push-Location $root
try {
    if ($ReleaseZip -and !$SkipRust) { $env:CARGO_ENCODED_RUSTFLAGS=Get-DuelReleaseFlags }
    foreach($dir in @($plugin,$art,$guide,$out)){ [void][IO.Directory]::CreateDirectory($dir) }
    if (!$SkipRust) {
        cargo build --workspace --locked --release
        Assert-DuelSuccess 'Rust'
        # A retired print may still appear in the lead-in to someone else's example.
        cargo run --release --locked -p meme-duel-core --example album_lines -- --check
        Assert-DuelSuccess 'Album (regenerate with cargo run --release --locked -p meme-duel-core --example album_lines)'
    }
    $lab=Join-Path $target 'release\meme-lab.exe'
    Copy-DuelFile (Join-Path $target 'release\meme_duel_core.dll') (Join-Path $plugin 'meme_duel_core.dll')
    Copy-DuelFile (Join-Path $target 'release\meme_duel_image.dll') (Join-Path $plugin 'meme_duel_image.dll')
    Copy-DuelFile (Join-Path $target 'release\meme_duel_clip.dll') (Join-Path $plugin 'meme_duel_clip.dll')
    Copy-DuelFile (Join-Path $target 'release\meme_duel_lan.dll') (Join-Path $plugin 'meme_duel_lan.dll')
    node scripts/arena/check-scenery.mjs
    Assert-DuelSuccess 'Interactive field meshes'
    node scripts/arena/familiars/check-docks.mjs
    Assert-DuelSuccess 'Field companion stands'
    node scripts/arena/review.mjs --unity
    Assert-DuelSuccess 'Meme identity'
    & $lab catalog $guide
    Assert-DuelSuccess 'Catalog'
    if (!$SkipPrint) {
        node scripts/arena/brand.mjs
        Assert-DuelSuccess 'Brand'
        node scripts/arena/story.mjs
        Assert-DuelSuccess 'Season'
    }
    node scripts/arena/foil/pack.mjs --unity
    Assert-DuelSuccess 'Foil masks'
    node scripts/arena/languages.mjs --unity
    Assert-DuelSuccess 'Game languages'
    Copy-DuelFile (Join-Path $root 'arena\data\practice-archive.json') (Join-Path $art 'practice-archive.json')
    Copy-DuelFile (Join-Path $root 'arena\data\practice.json') (Join-Path $art 'practice.json')
    Copy-DuelFile (Join-Path $root 'arena\data\album-lines.json') (Join-Path $art 'album-lines.json')
    Copy-DuelFile (Join-Path $root 'arena\data\search.txt') (Join-Path $art 'search.txt')
    Copy-DuelFile (Join-Path $root 'arena\data\academy.json') (Join-Path $art 'academy.json')
    Copy-DuelFile (Join-Path $root 'arena\data\chain-study.json') (Join-Path $art 'chain-study.json')
    Copy-DuelFile (Join-Path $root 'arena\data\tutorials.json') (Join-Path $art 'tutorials.json')
    Copy-DuelFile (Join-Path $root 'arena\data\showcase.json') (Join-Path $art 'showcase.json')
    foreach ($item in (Get-ChildItem -File -Path 'arena\assets\*.png','arena\assets\fonts\*.ttf')) {
        Copy-DuelFile $item.FullName (Join-Path $art $item.Name)
    }
    if (!$SkipPrint) {
        & $lab art $rawArt
        Assert-DuelSuccess 'Art'
        cargo run --release --locked -p meme-duel-arena --example card_thumbnails
        Assert-DuelSuccess 'Small album prints'
        node scripts/arena/sources.mjs
        Assert-DuelSuccess 'Sources'
        node scripts/arena/web-frames.mjs --rendered
        Assert-DuelSuccess 'Approved web frames'
        node scripts/arena/print.mjs
        Assert-DuelSuccess 'Print'
        node scripts/arena/album.mjs
        Assert-DuelSuccess 'Album'
        node scripts/arena/inbox/build.mjs
        Assert-DuelSuccess 'Picture intake'
    }
    if ($StageOnly) {return}
    Assert-DuelPublicAssets $assets
    if (!$Unity) {
        $local=Join-Path (Split-Path -Parent $root) 'tooling\Unity-6000.3.30f1\Editor\Unity.exe'
        $default=Join-Path $env:ProgramFiles 'Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe'
        $Unity=@($default,$local) | Where-Object {Test-Path -LiteralPath $_}|Select-Object -First 1
    }
    if (!$Unity -or !(Test-Path -LiteralPath $Unity)) {throw 'Pass the path to Unity.exe with -Unity'}
    if (!$env:ALLUSERSPROFILE) {$env:ALLUSERSPROFILE=$env:ProgramData}
    if (!$env:HOMEPATH) {$env:HOMEPATH=$env:USERPROFILE.Substring(2)}
    if (!$env:ProgramW6432) {$env:ProgramW6432=$env:ProgramFiles}
    if (!$env:PUBLIC) {$env:PUBLIC=Join-Path $env:SystemDrive 'Users\Public'}
    $logs=Join-Path $out 'Logs'
    [void][IO.Directory]::CreateDirectory($logs)
    $log=Join-Path $logs "$LogName.log"
    $method=if ($RoomLab) {'MemeDuel.ArenaBuild.BuildRoomLab'} elseif ($Timings) {'MemeDuel.ArenaBuild.BuildTimings'} else {'MemeDuel.ArenaBuild.BuildWindows'}
    $flags=@('-batchmode','-quit','-nographics','-projectPath',('"{0}"' -f $project),'-logFile',('"{0}"' -f $log),'-executeMethod',$method)
    $playerArgs=@('--player')
    if ($ReleaseZip) {
        $package='Release-'+[Guid]::NewGuid().ToString('N')
        $build=Join-Path (Join-Path $out 'Releases') $package
        if (Test-Path -LiteralPath $build) {throw 'Release directory already exists.'}
        node studio/art-index.mjs --check-art
        Assert-DuelSuccess 'Printed art'
        node scripts/arena/sources.mjs --check
        Assert-DuelSuccess 'Approved sources'
        node scripts/arena/check-release.mjs stage $package
        Assert-DuelSuccess 'Release input'
        $flags+=@('-duelPackage',$package)
        $playerArgs+="--package=$package"
    }
    $proc=Start-Process -FilePath $Unity -ArgumentList $flags -PassThru -WindowStyle Hidden
    $proc.WaitForExit()
    if ($proc.ExitCode -ne 0 -or (Select-String -LiteralPath $log -Pattern 'Shader error in |error CS[0-9]{4}:' -Quiet)) {
        Select-String -LiteralPath $log -Pattern 'error CS|error [A-Z]|BuildFailed|compilation errors|Shader error|Exception:|No valid Unity|Build completed|failed building' | Select-Object -Last 20
        throw "Unity exited with $($proc.ExitCode). See $log"
    }
    $win=if ($ReleaseZip) {Join-Path $build 'Windows'} elseif ($RoomLab) {Join-Path $out 'RoomLab'} elseif ($Timings) {Join-Path $out 'Timings'} else {Join-Path $out 'Windows'}
    if (!(Test-Path -LiteralPath (Join-Path $win 'MemeDuel.exe'))) {throw 'No Windows player.'}
    if ($Timings -or $RoomLab) {Write-Output (Join-Path $win 'MemeDuel.exe');return}
    $legal=Join-Path $win 'Licenses'
    [void][IO.Directory]::CreateDirectory($legal)
    foreach ($ofl in Get-ChildItem -File 'arena\assets\fonts\*OFL.txt'){
        Copy-DuelFile $ofl.FullName (Join-Path $legal $ofl.Name)
    }
    if (Test-Path -LiteralPath 'LICENSE') {Copy-DuelFile 'LICENSE' (Join-Path $legal 'LICENSE.txt')}
    if (Test-Path -LiteralPath 'docs\rust\CHOI-NGAY.md') {Copy-DuelFile 'docs\rust\CHOI-NGAY.md' (Join-Path $win 'CHOI-NGAY.md')}
    if (!$SkipPrint -or $ReleaseZip) {
        node scripts/arena/album.mjs @playerArgs
        Assert-DuelSuccess 'Windows guide'
        if ($SkipPrint) {
            node scripts/arena/inbox/build.mjs
            Assert-DuelSuccess 'Picture intake'
        }
        foreach ($name in 'Gom-anh.html','Danh-sach-anh.csv','Thu-muc-anh.zip') {
            Copy-DuelFile (Join-Path $guide $name) (Join-Path $win $name)
        }
    }
    if ($ReleaseZip) {
        Assert-DuelPublicAssets (Join-Path $win 'MemeDuel_Data')
        node scripts/arena/check-release.mjs player $package
        Assert-DuelSuccess 'Release output'
        & (Join-Path $PSScriptRoot 'pack-player.ps1') -Package $package
    }
    Write-Output (Join-Path $win 'MemeDuel.exe')
} finally {
    if ($ReleaseZip -and !$SkipRust) { $env:CARGO_ENCODED_RUSTFLAGS=$previousFlags }
    Pop-Location
}
