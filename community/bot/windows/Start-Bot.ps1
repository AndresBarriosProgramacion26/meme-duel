# Run from an owner-controlled copy of the bot, outside any working checkout.
param(
  [ValidateSet('serve','check','setup')][string]$Mode='serve',
  [Parameter(Mandatory)][string]$PrivateDir,
  [Parameter(Mandatory)][string]$Node
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$entry = (Resolve-Path (Join-Path $PSScriptRoot '../index.mjs')).Path
$secretPath = Join-Path $PrivateDir 'bot.dpapi'
$log = Join-Path $PrivateDir 'service.log'
$guard = $null
if ($Mode -eq 'serve') {
  try {
    $guard = [IO.File]::Open((Join-Path $PrivateDir 'running.lock'),'OpenOrCreate','ReadWrite','None')
  } catch { throw 'Bot instance already running, or state directory inaccessible.' }
}
function Start-DuelClient {
  $secure = (Get-Content -LiteralPath $secretPath -Raw) | ConvertTo-SecureString
  $cred = [Net.NetworkCredential]::new('bot',$secure)
  $psi = [Diagnostics.ProcessStartInfo]::new()
  $psi.FileName = $Node
  $psi.WorkingDirectory = Split-Path $entry
  $psi.Arguments = '"' + $entry + '" --' + $Mode
  $psi.UseShellExecute = $false
  $psi.CreateNoWindow = $true
  $psi.RedirectStandardInput = $true
  $psi.RedirectStandardOutput = $true
  $psi.RedirectStandardError = $true
  $psi.EnvironmentVariables.Remove('NODE_OPTIONS')
  $psi.EnvironmentVariables.Remove('NODE_PATH')
  $p = [Diagnostics.Process]::Start($psi)
  try {
    $p.StandardInput.WriteLine($cred.Password)
    $p.StandardInput.Close()
    $cred = $null
    $errors = $p.StandardError.ReadToEndAsync()
    while ($null -ne ($line=$p.StandardOutput.ReadLine())) {
      if ($line -notmatch '^[0-9TZ:.+-]+ (Commands registered |Role menu |READY |Client error |Startup failed |Interaction error |Unable to authenticate)') { continue }
      if ($Mode -eq 'serve') {
        if ((Test-Path $log) -and (Get-Item $log).Length -gt 1048576) { [IO.File]::WriteAllText($log,'') }
        Add-Content -LiteralPath $log -Value $line
      } else { Write-Host $line }
    }
    $p.WaitForExit()
    return $p.ExitCode
  } finally {
    if (!$p.HasExited) { $p.Kill() }
    $p.Dispose()
    $secure.Dispose()
  }
}
try {
  $delay = 10
  do {
    $started = Get-Date
    $resultCode = Start-DuelClient
    if ($Mode -ne 'serve') { exit $resultCode }
    if (((Get-Date) - $started).TotalMinutes -ge 5) { $delay = 10 }
    Start-Sleep -Seconds $delay
    $delay = [Math]::Min(300, 2*$delay)
  } while ($true)
} finally { if ($null -ne $guard) { $guard.Dispose() } }
