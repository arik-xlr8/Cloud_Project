$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Use-LocalTools.ps1"
$apiDirectory = Join-Path (Split-Path $PSScriptRoot -Parent) 'backend/CloudProject.Api'
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$process = $null
try {
    $process = Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @('bin/Release/net10.0/CloudProject.Api.dll', '--urls', 'http://127.0.0.1:5081') -WorkingDirectory $apiDirectory -WindowStyle Hidden -PassThru
    $response = $null
    for ($attempt = 0; $attempt -lt 40; $attempt++) {
        if ($process.HasExited) { throw 'Health smoke API process exited before readiness.' }
        try { $response = Invoke-RestMethod 'http://127.0.0.1:5081/api/health' -TimeoutSec 2; break } catch { Start-Sleep -Milliseconds 250 }
    }
    if ($null -eq $response -or $response.status -ne 'healthy' -or $response.service -ne 'cloud-project-api' -or $response.version -ne '1') {
        throw 'Backend health contract smoke test failed.'
    }
    Write-Output 'PASS: live GET /api/health on port 5081 returned the expected contract.'
} finally {
    if ($process -and -not $process.HasExited) { Stop-Process -Id $process.Id }
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
}
