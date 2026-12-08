$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Use-LocalTools.ps1"
$taskRoot = Split-Path $PSScriptRoot -Parent
if (!(Test-Path "$taskRoot/.local/tls/localhost.pfx")) { & "$PSScriptRoot/Initialize-LocalHttps.ps1" }
New-Item -ItemType Directory -Force "$taskRoot/.cache" | Out-Null
$running = Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue | Where-Object { $_.LocalPort -in @(4200,5080,5443) }
if ($running) { throw '4200, 5080 veya 5443 kullanımda. Önce mevcut proje sunucularını kapatın (Stop-Local.ps1).' }
$processes = @()
foreach ($service in @('Backend','Frontend')) {
    $scriptPath = Join-Path $PSScriptRoot "Start-$service.ps1"
    $process = Start-Process powershell.exe -WindowStyle Hidden -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File',"`"$scriptPath`"") -WorkingDirectory $taskRoot -RedirectStandardOutput "$taskRoot/.cache/$service.log" -RedirectStandardError "$taskRoot/.cache/$service-error.log" -PassThru
    $processes += [pscustomobject]@{ Id=$process.Id; Script=$scriptPath; StartedAt=$process.StartTime.ToUniversalTime().ToString('O') }
}
$processes | ConvertTo-Json | Set-Content -Encoding UTF8 "$taskRoot/.cache/local-processes.json"
Write-Output 'Tooth Fairy başlatılıyor: https://localhost:4200'
Write-Output 'İlk açılışta, yalnızca localhost için yerel sertifika uyarısını geçin. Sistem sertifika deposu değiştirilmedi.'
Write-Output 'Günlükler: .cache/Backend.log ve .cache/Frontend.log. Durdur: ./scripts/Stop-Local.ps1'
