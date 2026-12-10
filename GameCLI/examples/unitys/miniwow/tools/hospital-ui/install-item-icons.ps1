param([string]$EvidenceDirectory)
$ErrorActionPreference = 'Stop'
$hospitalProject = [IO.Path]::GetFullPath("$PSScriptRoot/../../client")
if ([string]::IsNullOrWhiteSpace($EvidenceDirectory)) {
    $hospitalIconStamp = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmssZ')
    $EvidenceDirectory = "$hospitalProject/Library/GameCLI/HospitalSystem/item-icons-authoring/$hospitalIconStamp"
}
New-Item -ItemType Directory -Path $EvidenceDirectory -Force | Out-Null
$hospitalQueue = "$hospitalProject/Library/GameCLI/HospitalSystem/setup.request"
if (Test-Path -LiteralPath $hospitalQueue) { throw 'Another hospital authoring request is pending.' }

foreach ($dryRun in @($true, $false)) {
    $operation = if ($dryRun) { 'dry-run' } else { 'write' }
    $output = [IO.Path]::GetFullPath("$EvidenceDirectory/native-$operation.json")
    if (Test-Path -LiteralPath $output) { throw "Retain prior icon evidence: $output" }
    $request = @{ operation = 'item-icons'; dryRun = $dryRun; resultPath = $output } | ConvertTo-Json
    $temporary = "$hospitalQueue.pending"
    [IO.File]::WriteAllText($temporary, $request)
    Move-Item -LiteralPath $temporary -Destination $hospitalQueue
    $completed = $false
    for ($attempt = 0; $attempt -lt 150; $attempt++) {
        if (Test-Path -LiteralPath $output) {
            $result = Get-Content -LiteralPath $output -Raw | ConvertFrom-Json
            if (!$result.ok) { throw "Hospital item icon authoring failed: $($result.error)" }
            $completed = $true
            break
        }
        Start-Sleep -Milliseconds 200
    }
    if (!$completed) { throw "Hospital item icon $operation did not finish; retain the pending evidence." }
}
@{ evidenceDirectory = [IO.Path]::GetFullPath($EvidenceDirectory); ok = $true } | ConvertTo-Json -Compress
