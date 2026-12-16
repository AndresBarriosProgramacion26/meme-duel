#Requires -Version 5.1
# Exercise the actual packer with tiny, inert fixture files. No Unity install,
# game files, downloads, native executables or administrator rights required.
$ErrorActionPreference='Stop'
$parent=Join-Path ([IO.Path]::GetTempPath()) ('Meme Duel ZIP '+[Guid]::NewGuid().ToString('N'))
$scripts=Join-Path $parent 'scripts\arena'
$out=Join-Path $parent 'arena\out'
$zip=Join-Path $out 'Meme-Duel-Windows.zip'
$packer=Join-Path $scripts 'pack-player.ps1'
$runtime='UnityPlayer.dll'
$player='MemeDuel.exe'
$files=@(
    $player,'CHOI-NGAY.md','UnityCrashHandler64.exe','D3D12/D3D12Core.dll',
    'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll','MonoBleedingEdge/EmbedRuntime/MonoPosixHelper.dll',
    'MemeDuel_Data/Managed/Assembly-CSharp.dll','MemeDuel_Data/Managed/mscorlib.dll',
    'MemeDuel_Data/globalgamemanagers','MemeDuel_Data/resources.assets','MemeDuel_Data/ScriptingAssemblies.json',
    'MemeDuel_Data/Plugins/x86_64/meme_duel_core.dll','MemeDuel_Data/Plugins/x86_64/meme_duel_image.dll',
    'MemeDuel_Data/Plugins/x86_64/meme_duel_clip.dll','MemeDuel_Data/Plugins/x86_64/meme_duel_lan.dll',
    'MemeDuel_Data/StreamingAssets/Print/1.jpg',$runtime
)
function New-TestArchive([string]$Mode) {
    $id='Release-'+[Guid]::NewGuid().ToString('N')
    $build=Join-Path (Join-Path $out 'Releases') $id
    $windows=Join-Path $build 'Windows'
    $rows=foreach ($name in $files) {
        if ($Mode -eq 'missing' -and $name -eq $runtime) {continue}
        if ($Mode -eq 'mono' -and $name -like '*mono-2.0-bdwgc.dll') {continue}
        $path=Join-Path $windows $name
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
        $bytes=[Text.Encoding]::ASCII.GetBytes('fixture '+$name)
        if ($Mode -eq 'empty' -and $name -eq $runtime) {$bytes=[byte[]]::new(0)}
        [IO.File]::WriteAllBytes($path,$bytes)
        $digest=(Get-FileHash -LiteralPath $path).Hash
        if ($Mode -eq 'damage' -and $name -eq $runtime) {
            $bytes[0]=$bytes[0] -bxor 1
            [IO.File]::WriteAllBytes($path,$bytes)
        }
        [pscustomobject]@{name=$name;sha256=$digest}
    }
    if ($Mode -eq 'duplicate') {$rows+=$rows[0]}
    $rows | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $build 'manifest.json') -Encoding ascii
    & $packer -Package $id | Out-Null
}

[void][IO.Directory]::CreateDirectory($scripts)
try {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'pack-player.ps1') -Destination $packer
    New-TestArchive 'valid'
    $baseline=(Get-FileHash -LiteralPath $zip).Hash
    $archive=[IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $order=@($archive.Entries | ForEach-Object {$_.FullName})
        if ($order.Count -ne $files.Count -or $order[0] -cne $runtime -or $order[-1] -cne $player) {
            throw 'Bad extraction order'
        }
        if (Compare-Object $files $order -CaseSensitive) {throw 'Changed file list'}
    } finally {$archive.Dispose()}
    $failures=@{
        missing='Missing runtime file: UnityPlayer.dll'
        mono='Missing runtime file: MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll'
        empty='Empty runtime file: UnityPlayer.dll'
        damage='ZIP content changed: UnityPlayer.dll'
        duplicate='Unexpected entry MemeDuel.exe'
    }
    foreach ($case in $failures.Keys) {
        $caught=$false
        try {New-TestArchive $case}
        catch {
            if ($_.Exception.Message -cne $failures[$case]) {throw}
            $caught=$true
        }
        if (!$caught -or (Get-FileHash -LiteralPath $zip).Hash -ne $baseline) {
            throw "A broken runtime should never replace the previous ZIP: $case"
        }
    }
    Write-Output "PASS Windows ZIP: entry order, missing DLL, missing Mono, empty DLL, hash mismatch, duplicate entry"
} finally {
    $full=[IO.Path]::GetFullPath($parent)
    if ([IO.Path]::GetDirectoryName($full) -eq ([IO.Path]::GetFullPath([IO.Path]::GetTempPath())).TrimEnd('\') -and
        [IO.Path]::GetFileName($full) -match '^Meme Duel ZIP [a-f0-9]{32}$') {
        Remove-Item -LiteralPath $full -Recurse -Force
    }
}
