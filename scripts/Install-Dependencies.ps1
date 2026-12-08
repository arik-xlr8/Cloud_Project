$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Use-LocalTools.ps1"
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    npm.cmd --prefix frontend ci --no-fund
    if ($LASTEXITCODE -ne 0) { throw 'npm ci failed' }
    dotnet restore backend/CloudProject.slnx --locked-mode
    if ($LASTEXITCODE -ne 0) { throw 'dotnet restore failed' }
    Push-Location frontend
    try {
        npx.cmd playwright install chromium
        if ($LASTEXITCODE -ne 0) { throw 'Browser install failed' }
    } finally { Pop-Location }
} finally { Pop-Location }
