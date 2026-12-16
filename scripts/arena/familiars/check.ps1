#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$Unity = $env:UNITY_EDITOR,
    [string]$Workspace = (Join-Path ([IO.Path]::GetTempPath()) 'MemeDuel-FamiliarCheck'),
    [switch]$Video,
    [switch]$FloorSweep,
    [string]$FFmpeg,
    [string]$Repo = (Join-Path $PSScriptRoot '..\..\..')
)

$ErrorActionPreference = 'Stop'
$Repo = [IO.Path]::GetFullPath($Repo)
$Workspace = [IO.Path]::GetFullPath($Workspace)
$source = Join-Path $Repo 'unity\MemeDuel'
if (!$Unity) {
    $local = Join-Path (Split-Path -Parent $Repo) 'tooling\Unity-6000.3.30f1\Editor\Unity.exe'
    $hub = Join-Path $env:ProgramFiles 'Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe'
    $Unity = @($local,$hub) | Where-Object {Test-Path -LiteralPath $_} | Select-Object -First 1
}
if (!$Unity -or !(Test-Path -LiteralPath $Unity)) {throw 'Pass -Unity with the path to Unity.exe.'}
if ($Video -and !$FFmpeg) {$FFmpeg=Get-Command 'ffmpeg.exe' -CommandType Application | Select-Object -First 1 -ExpandProperty Source}
if ($Video -and !(Test-Path -LiteralPath $FFmpeg)) {throw 'Pass -FFmpeg with the path to ffmpeg.exe.'}
if (!(Test-Path -LiteralPath (Join-Path $source 'ProjectSettings\ProjectVersion.txt'))) {
    throw 'Cannot locate unity\MemeDuel. Pass -Repo with the Meme Duel checkout.'
}

# Keep Unity imports, cache and renders separate from both the checkout and the running match.
$stamp = Join-Path $Workspace '.meme-duel-familiar-tests'
if ((Test-Path -LiteralPath $Workspace) -and !(Test-Path -LiteralPath $stamp) -and
    (Get-ChildItem -LiteralPath $Workspace -Force | Select-Object -First 1)) {
    throw 'Choose an empty -Workspace for the isolated Unity project.'
}
[void][IO.Directory]::CreateDirectory($Workspace)
[IO.File]::WriteAllText($stamp,'Meme Duel familiar tests')
$project = Join-Path $Workspace 'Project'
$output = Join-Path $Workspace ('Reports\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
[void][IO.Directory]::CreateDirectory($output)

function Copy-FamiliarInputs([string]$From,[string]$To,[string[]]$Patterns) {
    [void][IO.Directory]::CreateDirectory($To)
    foreach ($pattern in $Patterns) {
        foreach($file in Get-ChildItem -LiteralPath $From -File -Filter $pattern) {
            $target = Join-Path $To $file.Name
            if (!(Test-Path -LiteralPath $target) -or
                (Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash) {
                Copy-Item -LiteralPath $file.FullName -Destination $target -Force
            }
        }
    }
}

foreach ($dir in @('ProjectSettings','Packages','Assets\Scripts\Familiars','Assets\Resources\Familiars',
                   'Assets\Scripts\Headliner','Assets\Resources\Headliner')) {
    Copy-FamiliarInputs (Join-Path $source $dir) (Join-Path $project $dir) @('*')
}
Copy-FamiliarInputs (Join-Path $PSScriptRoot 'probes') (Join-Path $project 'Assets\Scripts\Familiars') @('DuelFamiliar.GroundAudit.cs')
$studio = Join-Path $project 'Assets\Resources\Studio'
Copy-FamiliarInputs (Join-Path $Repo 'arena\assets\fonts') $studio @('*.ttf')
Copy-FamiliarInputs $PSScriptRoot $studio @('*.shader')
Copy-FamiliarInputs $PSScriptRoot (Join-Path $project 'Assets\Editor') @('*.cs')

if (!$env:ALLUSERSPROFILE) {$env:ALLUSERSPROFILE=$env:ProgramData}
if (!$env:HOMEPATH) {$env:HOMEPATH=$env:USERPROFILE.Substring(2)}
if (!$env:ProgramW6432) {$env:ProgramW6432=$env:ProgramFiles}
if (!$env:PUBLIC) {$env:PUBLIC=Join-Path $env:SystemDrive 'Users\Public'}
$log = Join-Path $output 'unity.log'
$flags = @('-batchmode','-quit','-force-d3d11','-projectPath',('"{0}"' -f $project),
           '-logFile',('"{0}"' -f $log),'-executeMethod','MemeDuel.FamiliarDiagnostics.Run',
           '-familiarOutput',('"{0}"' -f $output))
$flags+=@('-familiarFloor',$(if ($FloorSweep) {'sweep'} else {'standard'}))
if ($Video) {$flags+=@('-familiarFFmpeg',('"{0}"' -f $FFmpeg))}
$process = Start-Process -FilePath $Unity -WindowStyle Hidden -ArgumentList $flags -PassThru
$process.WaitForExit()
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'Meme Duel familiar checks passed') -or
    (Select-String -LiteralPath $log -Pattern 'Shader error|error CS\d+|Familiar error')) {
    Select-String -LiteralPath $log -Pattern 'Shader error|error CS|Exception:|Familiar error' | Select-Object -Last 20
    throw "Unity exited with $($process.ExitCode). See $log"
}

$verified = @(Select-String -LiteralPath $log -Pattern 'Verified familiar ([0-7]) ' |
    ForEach-Object { $_.Matches[0].Groups[1].Value } | Sort-Object -Unique)
if (($verified -join ',') -ne '0,1,2,3,4,5,6,7') {
    throw "Missing familiar checks. Verified IDs = $($verified -join ','). See $log"
}
if (!(Select-String -LiteralPath $log -SimpleMatch 'Verified floor clearance')) {throw 'No floor report.'}
$expected = @('Floor\worst.csv','MemeDuel-8-linh-thu.png','Bo-suu-tap-linh-thu.png','MuopAtlas.png','BitNova.png','YuzuZen.png','QuacNitro.png')
if ($Video) {$expected+=@('MemeDuel-8-linh-thu.mp4','Bo-suu-tap-linh-thu.mp4')}
foreach ($name in $expected) {
    $file=Get-Item -LiteralPath (Join-Path $output $name)
    if ($file.Length -lt 1024) {throw "Empty render $name"}
}
(Select-String -LiteralPath $log -Pattern '^Verified ').Line
Write-Output $output
