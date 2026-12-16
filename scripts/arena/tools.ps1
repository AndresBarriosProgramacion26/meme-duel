#Requires -Version 5.1
# Dot-source to use these tools in the current shell. No registry, PATH or profile edits.
[CmdletBinding()]
param(
    [string] $Root = (Join-Path $PSScriptRoot '..\..\arena\out\tools'),
    [switch] $Install,
    [switch] $Verify,
    [switch] $IncludeGraphics
)
$duelTools = [IO.Path]::GetFullPath($Root)
if ($duelTools -notmatch '^[A-Za-z]:\\' -or $duelTools -match '^[Cc]:') {
    throw 'Use a local drive other than C, for example -Root E:\MemeDuelTools'
}
$duelBin = Join-Path $duelTools 'bin'
$duelPkg = Join-Path $duelTools 'downloads'
$duelCache = @{
    TEMP='tmp'; TMP='tmp'; TMPDIR='tmp'; XDG_CACHE_HOME='cache'
    CARGO_HOME='cargo'; NPM_CONFIG_CACHE='npmcache'; PIP_CACHE_DIR='pipcache'
    UPM_CACHE_ROOT='upmcache'; PLAYWRIGHT_BROWSERS_PATH='browsers'; GH_CACHE_DIR='gh'
    NUGET_PACKAGES='nuget'; DOTNET_CLI_HOME='dotnet'; UV_CACHE_DIR='uvcache'
    PYTHONPYCACHEPREFIX='pycache'; YARN_CACHE_FOLDER='yarn'
}
foreach ($duelKey in $duelCache.Keys) {
    [Environment]::SetEnvironmentVariable($duelKey,(Join-Path $duelTools $duelCache[$duelKey]),'Process')
}
foreach ($duelPath in @($duelBin,$duelPkg,$env:TEMP)) {
    [void][IO.Directory]::CreateDirectory($duelPath)
}
if (($env:PATH -split ';') -notcontains $duelBin) { $env:PATH="$duelBin;$env:PATH" }

function Test-DuelToolHash([string]$File,[string]$Hash) {
    (Test-Path -LiteralPath $File -PathType Leaf) -and
        (Get-FileHash -Algorithm SHA256 -LiteralPath $File).Hash -eq $Hash
}

function Install-DuelTool($Item) {
    $name = [string]$Item.command
    $url = [uri]$Item.url
    if ($url.Scheme -ne 'https' -or $url.Host -ne 'github.com' -or
        $url.AbsolutePath -notmatch '^/[\w.-]+/[\w.-]+/releases/download/[\w./-]+$' -or
        $name -notmatch '^[\w-]+$' -or $Item.sha256 -notmatch '^[0-9a-f]{64}$') {throw 'Bad tool manifest.'}
    $file = Join-Path $duelPkg ([IO.Path]::GetFileName($url.AbsolutePath))
    $target = Join-Path $duelBin ($name+'.exe')
    if (!(Test-DuelToolHash $file $Item.sha256)) {
        if (!$Install) {throw "Missing or changed archive for $name"}
        $partial = "$file.$PID.part"
        try {
            Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $partial -ErrorAction Stop
            if ((Get-Item -LiteralPath $partial).Length -ne $Item.size -or
                !(Test-DuelToolHash $partial $Item.sha256)) {throw "Digest mismatch for $name"}
            Move-Item -LiteralPath $partial -Destination $file -Force -ErrorAction Stop
        } finally {
            if (Test-Path -LiteralPath $partial) {Remove-Item -LiteralPath $partial -Force}
        }
    }
    if ($file -match '\.exe$') { $exe = $file }
    else {
        # MinGW and some Rust toolchains add a tar that cannot list ZIPs.
        # Use Windows' libarchive for both ZIP and tar.gz regardless of PATH.
        $archiveTool = Join-Path ([Environment]::SystemDirectory) 'tar.exe'
        if (!(Test-Path -LiteralPath $archiveTool -PathType Leaf)) {
            $archiveTool = (Get-Command tar.exe -CommandType Application -ErrorAction Stop).Source
        }
        $folder = Join-Path $duelPkg ($Item.sha256 + '-' + [guid]::NewGuid().ToString('N'))
        [void][IO.Directory]::CreateDirectory($folder)
        # Only extract the single program from the verified release. Keep licenses in its archive.
        $entry = @(& $archiveTool -tf $file | Where-Object { $_ -match "^(?:[\w.-]+/)*$name\.exe$" -and $_ -notmatch '\.\.' })
        if ($LASTEXITCODE -ne 0 -or $entry.Count -ne 1) {throw "Unexpected archive for $name"}
        & $archiveTool -xf $file -C $folder -- $entry[0]
        if ($LASTEXITCODE -ne 0) {throw "Extraction failed for $name"}
        $exe = Join-Path $folder $entry[0]
    }
    $digest = (Get-FileHash -Algorithm SHA256 -LiteralPath $exe).Hash
    if (!(Test-DuelToolHash $target $digest)) {
        if (!$Install) {throw "Missing or modified executable for $name"}
        if (Test-Path -LiteralPath $target) {throw "Use a new tools directory to keep the existing $target"}
        Copy-Item -LiteralPath $exe -Destination $target -ErrorAction Stop
        if (!(Test-DuelToolHash $target $digest)) {throw "Copy failed for $name"}
    }
    if ($exe -ne $file) {
        Remove-Item -LiteralPath $exe -Force -ErrorAction Stop
        # Keep the archive, discard only empty folders created for this extraction.
        $dir = [IO.DirectoryInfo](Split-Path -Parent $exe)
        while ($dir -and ($dir.FullName -eq $folder -or $dir.FullName.StartsWith($folder+'\'))) {
            if ($dir.GetFileSystemInfos().Length -gt 0) {break}
            $dir.Delete(); $dir = $dir.Parent
        }
    }
    Write-Output "OK $name $($Item.tag) $digest"
}
if ($Install -or $Verify) {
    $duelPackages = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'tools.windows.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    foreach ($duelPackage in $duelPackages) {
        if ($IncludeGraphics -or $duelPackage.command -ne 'PresentMon') {Install-DuelTool $duelPackage}
    }
}
