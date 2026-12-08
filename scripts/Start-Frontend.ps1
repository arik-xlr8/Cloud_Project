$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Use-LocalTools.ps1"
if (!(Test-Path "$PSScriptRoot/../.local/tls/localhost.crt")) { & "$PSScriptRoot/Initialize-LocalHttps.ps1" }
npm.cmd --prefix "$PSScriptRoot/../frontend" start
exit $LASTEXITCODE
