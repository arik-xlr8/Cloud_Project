$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$record = Join-Path $taskRoot '.cache/local-processes.json'
if (!(Test-Path -LiteralPath $record)) { Write-Output 'Bu komutla başlatılmış sunucu kaydı yok.'; return }
$all = Get-CimInstance Win32_Process
function Stop-RecordedTree([int]$TargetId) {
    foreach ($child in $all | Where-Object ParentProcessId -eq $TargetId) { Stop-RecordedTree $child.ProcessId }
    Stop-Process -Id $TargetId -Force -ErrorAction SilentlyContinue
}
# Assign first: Windows PowerShell 5.1 emits a JSON array as one pipeline item.
$entries = Get-Content -Raw -Encoding UTF8 -LiteralPath $record | ConvertFrom-Json
foreach ($entry in $entries) {
    $process = $all | Where-Object ProcessId -eq $entry.Id
    if ($process -and $process.CommandLine.Contains($entry.Script) -and [Math]::Abs(($process.CreationDate.ToUniversalTime() - [DateTime]::Parse($entry.StartedAt).ToUniversalTime()).TotalSeconds) -lt 2) { Stop-RecordedTree $entry.Id }
}
Remove-Item -LiteralPath $record
Write-Output 'Kaydedilmiş yerel sunucular durduruldu.'
