$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Use-LocalTools.ps1"
if (!(Test-Path "$PSScriptRoot/../.local/tls/localhost.pfx")) { & "$PSScriptRoot/Initialize-LocalHttps.ps1" }
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_Kestrel__Certificates__Default__Path = [IO.Path]::GetFullPath("$PSScriptRoot/../.local/tls/localhost.pfx")
dotnet run --project "$PSScriptRoot/../backend/CloudProject.Api" --no-launch-profile -- --urls 'https://localhost:5443;http://127.0.0.1:5080'
exit $LASTEXITCODE
