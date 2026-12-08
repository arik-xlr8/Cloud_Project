$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Use-LocalTools.ps1"
$failures = [System.Collections.Generic.List[string]]::new()
function Check($Name, [scriptblock]$Action) {
    Write-Output "CHECK: $Name"
    # Windows PowerShell represents native stderr (including harmless warnings)
    # as ErrorRecords when all streams are captured. Judge native tools by exit code.
    $ErrorActionPreference = 'Continue'
    try {
        $global:LASTEXITCODE = 0
        & $Action
        if ($LASTEXITCODE -ne 0) { throw "Exit $LASTEXITCODE" }
    } catch {
        $failures.Add($Name)
        Write-Warning "$Name failed: $($_.Exception.Message)"
    }
}
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    Check 'Frontend lint' { npm.cmd --prefix frontend run lint }
    Check 'Frontend production build' { npm.cmd --prefix frontend run build }
    Check 'Frontend unit tests' { npm.cmd --prefix frontend test }
    Check 'Dependency audit (high severity gate)' { npm.cmd --prefix frontend audit --audit-level=high }
    Check 'DynamoDB Local checksum and loopback launcher' { python "$PSScriptRoot/install-dynamodb-local.py" }
    Check 'Backend locked restore' { dotnet restore backend/CloudProject.slnx --locked-mode }
    Check 'Backend Release build' { dotnet build backend/CloudProject.slnx -c Release --no-restore }
    Check 'Backend integration tests' { dotnet test backend/CloudProject.slnx -c Release --no-build --no-restore }
    Check 'Live health smoke' { & "$PSScriptRoot/Test-Health.ps1" }
    Check 'Browser / real proxy integration' { npm.cmd --prefix frontend run test:e2e }
    Check 'Deterministic .NET Lambda packaging' { python "$PSScriptRoot/package-lambda.py" }
    Check 'Static edge proxy boundaries' { node --test functions/edge/static-proxy.test.mjs }
    Check 'Documentation local links' { python "$PSScriptRoot/check-doc-links.py" }
    Check 'Terraform formatting' { terraform fmt -check -recursive infra }
    Check 'Isolated Terraform schemas and mock safety tests' { python "$PSScriptRoot/validate-terraform.py" }
    Check 'Working tree secrets' { gitleaks dir . --redact --no-banner --config .gitleaks.toml --log-level error }
    git rev-parse --verify --quiet HEAD | Out-Null
    if ($LASTEXITCODE -eq 0) {
        Check 'Git history secrets' { gitleaks git . --redact --no-banner --config .gitleaks.toml --log-opts='--all' }
    } else { Write-Output 'SKIP: Git history scan; repository has no commits.' }
    git status --short --branch
} finally { Pop-Location }
if ($failures.Count -gt 0) { throw "Failed checks: $($failures -join ', ')" }
Write-Output 'All available local MVP checks passed. No cloud deployment was tested.'
