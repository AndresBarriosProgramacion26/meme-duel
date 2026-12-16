#Requires -Version 5.1
# Zip the verified manifest, never a recursive directory (which may contain local work).
[CmdletBinding()]
param([Parameter(Mandatory)][ValidatePattern('^Release-[a-f0-9]{32}$')][string]$Package)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$out=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\arena\out'))
$build=Join-Path (Join-Path $out 'Releases') $Package
$root=(Join-Path $build 'Windows')+'\'
$tmp=Join-Path $build 'pending.zip'
$zip=Join-Path $out 'Meme-Duel-Windows.zip'
$records=Get-Content -LiteralPath (Join-Path $build 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$expected=@{}
$archive=[IO.Compression.ZipFile]::Open($tmp,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($item in $records) {
        $key=[string]$item.name
        if ($expected.ContainsKey($key) -or $key -notmatch '^[A-Za-z0-9_ -][A-Za-z0-9_ ./-]*$' -or $key.Contains('..') -or $key.Contains('//')) {
            throw "Unexpected entry $key"
        }
        $path=[IO.Path]::GetFullPath((Join-Path $root $key))
        if (!$path.StartsWith($root,[StringComparison]::OrdinalIgnoreCase)) {throw "Invalid source $key"}
        $expected[$key]=$item.sha256
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$path,$key,[IO.Compression.CompressionLevel]::Fastest)
    }
} finally {$archive.Dispose()}

$archive=[IO.Compression.ZipFile]::OpenRead($tmp)
$sha=[Security.Cryptography.SHA256]::Create()
try {
    if (!$expected.ContainsKey('MemeDuel.exe') -or $expected.Count -ne $archive.Entries.Count) {throw 'Incomplete Windows archive.'}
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
