# Local token entry only. Do not pass tokens in arguments, environment or logs.
param(
  [Parameter(Mandatory)][ValidatePattern('^\d{17,20}$')][string]$ApplicationId,
  [Parameter(Mandatory)][string]$PrivateDir
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Net.Http
[System.Windows.Forms.Application]::EnableVisualStyles()
$dialog = New-Object Windows.Forms.Form
$dialog.Text = 'Meme Duel Bot | Discord'
$dialog.StartPosition = 'CenterScreen'
$dialog.FormBorderStyle = 'FixedDialog'
$dialog.MaximizeBox = $false
$dialog.TopMost = $true
$dialog.ClientSize = New-Object Drawing.Size(502,216)
$dialog.Font = New-Object Drawing.Font('Segoe UI',10)
$info = New-Object Windows.Forms.Label
$info.SetBounds(18,14,466,72)
$info.Text = "Discord Developer Portal > Bot > Reset Token > Copy" + [Environment]::NewLine +
  "Paste the bot token for app $ApplicationId below." + [Environment]::NewLine +
  "Windows will encrypt it for this user. Never send it in chat."
$box = New-Object Windows.Forms.TextBox
$box.SetBounds(18,92,466,30)
$box.UseSystemPasswordChar = $true
$save = New-Object Windows.Forms.Button
$save.SetBounds(295,163,189,37)
$save.Text = 'Verify and save locally'
$status = New-Object Windows.Forms.Label
$status.SetBounds(18,128,467,30)
$status.ForeColor = [Drawing.Color]::DarkRed
$dialog.Controls.AddRange(@($info,$box,$save,$status))
$dialog.AcceptButton = $save
$save.Add_Click({
  $save.Enabled = $false
  $status.Text = 'Checking the bot identity with Discord...'
  $dialog.Refresh()
  $client = New-Object Net.Http.HttpClient
  $client.Timeout = [TimeSpan]::FromSeconds(12)
  try {
    $value = $box.Text.Trim()
    if ($value -notmatch '^[a-zA-Z0-9._-]{32,200}$') { throw 'Invalid input' }
    $client.DefaultRequestHeaders.Authorization = New-Object Net.Http.Headers.AuthenticationHeaderValue('Bot',$value)
    $client.DefaultRequestHeaders.UserAgent.ParseAdd('DiscordBot (https://github.com/JameSteven404/meme-duel, 1.0.0)')
    $me = $client.GetStringAsync('https://discord.com/api/v10/users/@me').GetAwaiter().GetResult() | ConvertFrom-Json
    if (!$me.bot -or [string]$me.id -ne $ApplicationId) { throw 'Wrong bot' }
    $protectedValue = ConvertTo-SecureString -String $value -AsPlainText -Force | ConvertFrom-SecureString
    [IO.File]::WriteAllText((Join-Path $PrivateDir 'bot.dpapi'),$protectedValue)
    $box.Clear()
    $dialog.DialogResult = 'OK'
    $dialog.Close()
  } catch {
    $status.Text = 'Not saved. Check the bot, token and connection. Try again.'
  } finally {
    $client.Dispose()
    $value = $null
    $save.Enabled = $true
  }
})
try { [void]$dialog.ShowDialog() } finally { $dialog.Dispose() }
