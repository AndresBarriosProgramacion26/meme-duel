#Requires -Version 5.1
# Zip the verified manifest, never a recursive directory (which may contain local work).
[CmdletBinding()]
param([Parameter(Mandatory)][ValidatePattern('^Release-[a-f0-9]{32}$')][string]$Package)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$out=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\arena\out'))
$build=Join-Path (Join-Path $out 'Releases') $Package
$root=(Join-Path $build 'Windows')+'\'
$tmp=Join-Path $build 'pending.zip'
$zip=Join-Path $out 'Meme-Duel-Windows.zip'
[object[]]$records=Get-Content -LiteralPath (Join-Path $build 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$expected=@{}
# Explorer can show the first files while thousands of game assets are still
# extracting. Put UnityPlayer.dll first and expose the game entry point last.
# Never publish a partial runtime, even if the manifest itself is truncated.
$runtime='UnityPlayer.dll'
$player='MemeDuel.exe'
$required=@(
    $runtime,$player,'UnityCrashHandler64.exe','D3D12/D3D12Core.dll',
    'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll','MonoBleedingEdge/EmbedRuntime/MonoPosixHelper.dll',
    'MemeDuel_Data/globalgamemanagers','MemeDuel_Data/resources.assets',
    'MemeDuel_Data/Managed/Assembly-CSharp.dll','MemeDuel_Data/Managed/mscorlib.dll','MemeDuel_Data/ScriptingAssemblies.json',
    'MemeDuel_Data/Plugins/x86_64/meme_duel_core.dll','MemeDuel_Data/Plugins/x86_64/meme_duel_image.dll',
    'MemeDuel_Data/Plugins/x86_64/meme_duel_clip.dll','MemeDuel_Data/Plugins/x86_64/meme_duel_lan.dll'
)
$middle=[Collections.Generic.List[string]]::new()
foreach ($item in $records) {
    $key=[string]$item.name
    if ($expected.ContainsKey($key) -or $key -notmatch '^[A-Za-z0-9_ -][A-Za-z0-9_ ./-]*$' -or $key.Contains('..') -or $key.Contains('//')) {
        throw "Unexpected entry $key"
    }
    if ($item.sha256 -notmatch '^[0-9a-f]{64}$') {throw "Invalid manifest hash: $key"}
    $expected[$key]=$item.sha256
    if ($key -cne $player -and $key -cne $runtime) {$middle.Add($key)}
}
foreach ($key in $required) {
    if ($records.name -cnotcontains $key) {throw "Missing runtime file: $key"}
    $file=Get-Item -LiteralPath (Join-Path $root $key)
    if ($file.PSIsContainer -or $file.Length -le 0) {throw "Empty runtime file: $key"}
}
$archive=[IO.Compression.ZipFile]::Open($tmp,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($key in (@($runtime) + $middle.ToArray() + @($player))) {
        $path=[IO.Path]::GetFullPath((Join-Path $root $key))
        if (!$path.StartsWith($root,[StringComparison]::OrdinalIgnoreCase)) {throw "Invalid source $key"}
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$path,$key,[IO.Compression.CompressionLevel]::Fastest)
    }
} finally {$archive.Dispose()}

$archive=[IO.Compression.ZipFile]::OpenRead($tmp)
$sha=[Security.Cryptography.SHA256]::Create()
try {
    if ($expected.Count -ne $archive.Entries.Count) {throw 'Incomplete Windows archive.'}
    if ($archive.Entries[0].FullName -cne $runtime -or $archive.Entries[$archive.Entries.Count-1].FullName -cne $player) {
        throw 'The ZIP must contain UnityPlayer.dll first and MemeDuel.exe last.'
    }
    foreach ($entry in $archive.Entries) {
        $stream=$entry.Open()
        try {$actual=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')}
        finally {$stream.Dispose()}
        if ($actual -ne $expected[$entry.FullName]) {throw "ZIP content changed: $($entry.FullName)"}
        $expected.Remove($entry.FullName)
    }
    if ($expected.Count -ne 0) {throw 'Missing files in ZIP.'}
} finally {$archive.Dispose();$sha.Dispose()}
if ([IO.File]::Exists($zip)) {
    [IO.File]::Replace($tmp,$zip,(Join-Path $build 'previous.zip'))
} else {
    [IO.File]::Move($tmp,$zip)
}
Write-Output "Verified $($records.Count) archived files."
Get-FileHash -LiteralPath $zip
