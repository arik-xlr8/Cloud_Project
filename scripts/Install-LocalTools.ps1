$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = Split-Path $PSScriptRoot -Parent
$toolDir = Join-Path $root '.tools'
New-Item -ItemType Directory -Force $toolDir | Out-Null

function Get-VerifiedArchive($Url, $Name, $Hash, $Algorithm, $Destination) {
    $archive = Join-Path $toolDir $Name
    if (-not (Test-Path -LiteralPath $archive)) {
        Invoke-WebRequest -UseBasicParsing $Url -OutFile $archive
    }
    if ((Get-FileHash -LiteralPath $archive -Algorithm $Algorithm).Hash -ne $Hash) {
        throw "Checksum mismatch: $Name. Remove this archive and retry."
    }
    New-Item -ItemType Directory -Force $Destination | Out-Null
    Expand-Archive -LiteralPath $archive -DestinationPath $Destination -Force
}

if (-not (Test-Path "$toolDir/node-v24.23.0-win-x64/node.exe")) {
    $sums = (Invoke-WebRequest -UseBasicParsing 'https://nodejs.org/dist/v24.23.0/SHASUMS256.txt').Content
    $hash = (($sums -split "`n" | Where-Object { $_ -match ' node-v24.23.0-win-x64.zip$' }) -split '\s+')[0]
    Get-VerifiedArchive 'https://nodejs.org/dist/v24.23.0/node-v24.23.0-win-x64.zip' 'node.zip' $hash 'SHA256' $toolDir
}
if (-not (Test-Path "$toolDir/dotnet/dotnet.exe")) {
    Get-VerifiedArchive 'https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.404/dotnet-sdk-10.0.404-win-x64.zip' 'dotnet.zip' '330ddd2665b43cd2e428216a0d8ea1ac7bb19b5434fdc530e62010dc3b52823a620bf95489d628e1ed6f5122401793ee4887cca4a019122361a1231497f632ee' 'SHA512' "$toolDir/dotnet"
}
if (-not (Test-Path "$toolDir/terraform/terraform.exe")) {
    $sums = (Invoke-WebRequest -UseBasicParsing 'https://releases.hashicorp.com/terraform/1.17.3/terraform_1.17.3_SHA256SUMS').Content
    $hash = (($sums -split "`n" | Where-Object { $_ -match 'terraform_1.17.3_windows_amd64.zip$' }) -split '\s+')[0]
    Get-VerifiedArchive 'https://releases.hashicorp.com/terraform/1.17.3/terraform_1.17.3_windows_amd64.zip' 'terraform.zip' $hash 'SHA256' "$toolDir/terraform"
}
if (-not (Test-Path "$toolDir/gitleaks/gitleaks.exe")) {
    $sums = (Invoke-WebRequest -UseBasicParsing 'https://github.com/gitleaks/gitleaks/releases/download/v8.30.1/gitleaks_8.30.1_checksums.txt').Content
    if ($sums -is [byte[]]) { $sums = [Text.Encoding]::UTF8.GetString($sums) }
    $hash = (($sums -split "`n" | Where-Object { $_ -match 'gitleaks_8.30.1_windows_x64.zip$' }) -split '\s+')[0]
    Get-VerifiedArchive 'https://github.com/gitleaks/gitleaks/releases/download/v8.30.1/gitleaks_8.30.1_windows_x64.zip' 'gitleaks.zip' $hash 'SHA256' "$toolDir/gitleaks"
}
Write-Output 'Tools installed in .tools only. Run: . ./scripts/Use-LocalTools.ps1'
