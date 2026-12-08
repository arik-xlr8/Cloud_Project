param([string]$EvidenceDirectory='.cache/operator-console')
$ErrorActionPreference='Stop'
if($env:OS -ne 'Windows_NT') { throw 'This focused native-console regression requires Windows.' }
$root=Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
  . ./scripts/Use-LocalTools.ps1
  $evidence=[IO.Path]::GetFullPath((Join-Path $root $EvidenceDirectory))
  $cachePrefix=[IO.Path]::GetFullPath((Join-Path $root '.cache'))+[IO.Path]::DirectorySeparatorChar
  if(-not $evidence.StartsWith($cachePrefix,[StringComparison]::OrdinalIgnoreCase)) { throw 'Evidence must remain under the ignored project cache.' }
  New-Item -ItemType Directory -Path $evidence -Force | Out-Null
  dotnet build tests/console -c Release -m:1 -nodeReuse:false -p:UseSharedCompilation=false
  if($LASTEXITCODE -ne 0) { throw 'Console probe build failed.' }
  $probe=(Resolve-Path 'tests/console/bin/Release/net10.0/ConsoleEncodingProbe.exe').Path
  foreach($codePage in @(437,850,857,1254,65001)) {
    foreach($mode in @('original','fixed')) {
      $file=Join-Path $evidence "console-$codePage-$mode.json"
      $p=Start-Process -FilePath $probe -ArgumentList @($codePage,$mode,('"'+$file+'"')) -WindowStyle Hidden -PassThru
      if(-not $p.WaitForExit(10000)) { $p.Kill(); throw 'Synthetic console probe timed out.' }
      if($p.ExitCode -ne 0) { throw "Synthetic console probe failed: $codePage / $mode" }
      $r=Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json
      [pscustomobject]@{ CodePage=$codePage; Mode=$mode; ExactUsernames=$r.exactCount; Total=6; EncodingRestored=$r.restored }
    }
  }
} finally { Pop-Location }
