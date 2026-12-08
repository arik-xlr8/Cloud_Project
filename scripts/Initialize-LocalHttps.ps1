$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Use-LocalTools.ps1"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:TOOTH_FAIRY_ROOT = Split-Path $PSScriptRoot -Parent
dotnet run --project "$PSScriptRoot/../tools/ToothFairy.Local" -- certificate
if ($LASTEXITCODE -ne 0) { throw 'Yerel HTTPS sertifikası oluşturulamadı.' }
