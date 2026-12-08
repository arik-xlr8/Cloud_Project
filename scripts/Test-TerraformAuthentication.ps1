param([string]$AwsProfile='default',[string]$EvidenceDirectory='.cache/phase3a')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Use-LocalTools.ps1"
$taskRoot=Split-Path $PSScriptRoot -Parent
$evidence=[IO.Path]::GetFullPath((Join-Path $taskRoot $EvidenceDirectory))
if(!$evidence.StartsWith((Join-Path $taskRoot '.cache')+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Evidence must remain in the ignored workspace cache.'}
New-Item -ItemType Directory -Force $evidence | Out-Null
$awsCommand=Get-Command aws -ErrorAction SilentlyContinue
$aws=if($awsCommand){$awsCommand.Source}else{'C:\Program Files\Amazon\AWSCLIV2\aws.exe'}
if(!(Test-Path -LiteralPath $aws)){throw 'AWS CLI is not installed. No credentials requested.'}
$env:AWS_PAGER=''
$env:AWS_EC2_METADATA_DISABLED='true'
$encoding=[Text.UTF8Encoding]::new($false)
function Write-Utf8($Path,$Value){[IO.File]::WriteAllText($Path,$Value,$encoding)}
function Probe($Cloud,$Configuration){
    $directory=Join-Path $evidence "$Cloud-auth"
    New-Item -ItemType Directory -Force $directory | Out-Null
    Write-Utf8 (Join-Path $directory 'main.tf') $Configuration
    Copy-Item -LiteralPath "$taskRoot/infra/$Cloud/.terraform.lock.hcl" -Destination "$directory/.terraform.lock.hcl" -Force
    # These generated roots contain data sources only: no resources or remote backend.
    $ErrorActionPreference='Continue'
    $initialization=& terraform "-chdir=$directory" init -backend=false -input=false -lockfile=readonly -no-color 2>&1
    $initCode=$LASTEXITCODE
    if($initCode -ne 0){Write-Utf8 "$directory/init.log" ($initialization | Out-String);return @{status='INIT_FAILED';exitCode=$initCode}}
    $plan=& terraform "-chdir=$directory" plan -input=false -no-color -detailed-exitcode 2>&1
    $planCode=$LASTEXITCODE
    # Never emit raw identity IDs, credentials, state or plan content.
    Write-Utf8 "$directory/probe.log" ($plan | Out-String)
    return @{status=$(if($planCode -eq 0){'VERIFIED_READ_ONLY_DATA_PLAN'}else{'AUTH_OR_READ_FAILED'});exitCode=$planCode}
}
$awsConfiguration=@'
terraform {
  required_version = ">= 1.17.3, < 1.18.0"
  required_providers {
    aws = { source = "hashicorp/aws", version = "~> 6.75.0" }
  }
}
provider "aws" { region = "eu-north-1" }
data "aws_caller_identity" "current" {}
data "aws_region" "current" {}
'@
$savedProfile=$env:AWS_PROFILE
$savedConfig=$env:AWS_CONFIG_FILE
try {
    $env:AWS_PROFILE=$AwsProfile
    $native=Probe 'aws' $awsConfiguration
    $result=@{awsNative=$native;awsCredentialProcess=@{status='NOT_NEEDED'}}
    if($native.status -ne 'VERIFIED_READ_ONLY_DATA_PLAN'){
        $ErrorActionPreference='Continue'
        $loginSession=& $aws configure get login_session --profile $AwsProfile 2>$null
        $ErrorActionPreference='Stop'
        if(!$loginSession){$result.awsCredentialProcess=@{status='SOURCE_LOGIN_SESSION_NOT_AVAILABLE'}}
        else {
            # Non-secret configuration only. The CLI reads its existing login cache;
            # export-credentials stdout goes directly to the provider, never to logs.
            $processConfig=@"
[profile source-login]
login_session = $loginSession
region = eu-north-1
[profile terraform-login]
credential_process = "$($aws.Replace('\','/'))" configure export-credentials --profile source-login --format process
region = eu-north-1
"@
            $env:AWS_CONFIG_FILE=Join-Path $evidence 'aws-process.config'
            Write-Utf8 $env:AWS_CONFIG_FILE $processConfig
            $env:AWS_PROFILE='terraform-login'
            $result.awsCredentialProcess=Probe 'aws' $awsConfiguration
        }
    }
}finally{$env:AWS_PROFILE=$savedProfile;$env:AWS_CONFIG_FILE=$savedConfig}
$account=& az.cmd account show --output json --only-show-errors 2>$null | ConvertFrom-Json
if($LASTEXITCODE -ne 0){throw 'Azure CLI session is unavailable; no token was printed.'}
$savedSubscription=$env:ARM_SUBSCRIPTION_ID
$savedTenant=$env:ARM_TENANT_ID
try {
    $env:ARM_SUBSCRIPTION_ID=$account.id
    $env:ARM_TENANT_ID=$account.tenantId
    $result.azure=Probe 'azure' @'
terraform {
  required_version = ">= 1.17.3, < 1.18.0"
  required_providers {
    azurerm = { source = "hashicorp/azurerm", version = "~> 5.16.0" }
    azuread = { source = "hashicorp/azuread", version = "~> 3.10.0" }
  }
}
provider "azurerm" {
  features {}
  resource_provider_registrations = "none"
}
provider "azuread" {}
data "azurerm_subscription" "current" {}
data "azuread_client_config" "current" {}
'@
}finally{$env:ARM_SUBSCRIPTION_ID=$savedSubscription;$env:ARM_TENANT_ID=$savedTenant}
$result | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 "$evidence/terraform-authentication.json"
$result | ConvertTo-Json -Depth 5
if($result.azure.status -ne 'VERIFIED_READ_ONLY_DATA_PLAN' -or ($result.awsNative.status -ne 'VERIFIED_READ_ONLY_DATA_PLAN' -and $result.awsCredentialProcess.status -ne 'VERIFIED_READ_ONLY_DATA_PLAN')){throw 'At least one read-only provider authentication probe failed. Inspect ignored local evidence without sharing raw logs.'}
