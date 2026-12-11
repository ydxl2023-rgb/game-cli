$ErrorActionPreference = 'Stop'
$hospitalProject = [IO.Path]::GetFullPath("$PSScriptRoot/../../client")
$hospitalCli = "$hospitalProject/Library/UnityCLI/UnityCLI.exe"
$hospitalEvidence = "$hospitalProject/Library/GameCLI/HospitalSystem/material-bubble-authoring"
New-Item -ItemType Directory -Path $hospitalEvidence -Force | Out-Null

function Invoke-HospitalBubbleAuthor([string[]]$arguments) {
    $raw = & $hospitalCli --project $hospitalProject --format json @arguments
    $result = ($raw -join "`n") | ConvertFrom-Json
    @{ arguments = $arguments; result = $result } | ConvertTo-Json -Compress -Depth 60 |
        Add-Content -LiteralPath "$hospitalEvidence/formal-cli.jsonl" -Encoding utf8
    if (!$result.ok) { throw ($raw -join "`n") }
}

& python -X utf8 "$PSScriptRoot/prepare-material-bubble.py"
if ($LASTEXITCODE -ne 0) { throw 'Original hospital material bubble input preparation failed.' }
$prefab = 'Assets/Data/Widgets/Hospital/UIHospitalMaterialBubble.prefab'
$arguments = @('ugui', 'UIHospitalMaterialBubble', '--json', "$PSScriptRoot/UIHospitalMaterialBubble.json",
    '--manifest', "$PSScriptRoot/UIHospitalMaterialBubble.materials.json", '--prefab', $prefab, '--no-scene-replace')
Invoke-HospitalBubbleAuthor ($arguments + @('--dry-run'))
Invoke-HospitalBubbleAuthor $arguments
Invoke-HospitalBubbleAuthor @('components', 'add', '--asset', $prefab, '--path', 'UIHospitalMaterialBubble',
    '--component', 'UIHospitalMaterialBubble')

foreach ($dryRun in @($true, $false)) {
    $operation = if ($dryRun) { 'dry-run' } else { 'write' }
    $output = "$hospitalEvidence/native-$operation.json"
    $request = @{ operation = 'material-bubble'; dryRun = $dryRun; resultPath = $output } | ConvertTo-Json
    $queue = "$hospitalProject/Library/GameCLI/HospitalSystem/setup.request"
    $temporary = "$queue.pending"
    [IO.File]::WriteAllText($temporary, $request)
    $requestedAt = [DateTime]::UtcNow
    Move-Item -LiteralPath $temporary -Destination $queue -Force
    $completed = $false
    for ($attempt = 0; $attempt -lt 150; $attempt++) {
        if ((Test-Path -LiteralPath $output) -and (Get-Item -LiteralPath $output).LastWriteTimeUtc -ge $requestedAt) {
            $result = Get-Content -LiteralPath $output -Raw | ConvertFrom-Json
            if (!$result.ok) { throw "Hospital material bubble authoring failed: $($result.error)" }
            $completed = $true
            break
        }
        Start-Sleep -Milliseconds 200
    }
    if (!$completed) { throw "Hospital material bubble $operation did not finish; raw request is preserved." }
}
