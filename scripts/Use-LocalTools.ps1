# Dot-source this file. Changes affect this PowerShell process only.
$projectRoot = Split-Path $PSScriptRoot -Parent
$localTools = Join-Path $projectRoot '.tools'
foreach ($relative in @('node-v24.23.0-win-x64', 'dotnet', 'terraform', 'gitleaks')) {
    $directory = Join-Path $localTools $relative
    if (Test-Path -LiteralPath $directory) { $env:PATH = "$directory;$env:PATH" }
}
if (Test-Path "$localTools/dotnet/dotnet.exe") { $env:DOTNET_ROOT = "$localTools/dotnet" }
$env:DOTNET_CLI_HOME = Join-Path $projectRoot '.cache/dotnet'
$env:NUGET_PACKAGES = Join-Path $projectRoot '.cache/nuget'
$env:npm_config_cache = Join-Path $projectRoot '.cache/npm'
$env:PLAYWRIGHT_BROWSERS_PATH = Join-Path $projectRoot '.cache/playwright'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$env:NG_CLI_ANALYTICS = 'false'
