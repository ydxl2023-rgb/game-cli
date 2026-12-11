param([switch]$CellsOnly, [switch]$BindOnly)
$ErrorActionPreference = 'Stop'
$hospitalProject = [IO.Path]::GetFullPath("$PSScriptRoot/../../client")
$hospitalCli = "$hospitalProject/Library/UnityCLI/UnityCLI.exe"
$hospitalEvidence = "$hospitalProject/Library/GameCLI/HospitalSystem/ui-authoring"
New-Item -ItemType Directory -Path $hospitalEvidence -Force | Out-Null

function Invoke-HospitalAuthor([string[]]$arguments) {
    $raw = & $hospitalCli --project $hospitalProject --format json @arguments
    $result = ($raw -join "`n") | ConvertFrom-Json
    @{ arguments = $arguments; result = $result } | ConvertTo-Json -Compress -Depth 60 |
        Add-Content -LiteralPath "$hospitalEvidence/formal-cli.jsonl" -Encoding utf8
    if (!$result.ok) { throw ($raw -join "`n") }
}

if (!$BindOnly) {
    & python -X utf8 "$PSScriptRoot/prepare-full-page.py"
    if ($LASTEXITCODE -ne 0) { throw 'Hospital original cell input preparation failed.' }
    foreach ($name in @('UIHospitalProduct', 'UIHospitalMaterial', 'UIHospitalPatient')) {
        $prefab = "Assets/Data/Widgets/Hospital/Parts/$name.prefab"
        $arguments = @('ugui', $name, '--json', "$PSScriptRoot/$name.json", '--manifest',
            "$PSScriptRoot/$name.materials.json", '--prefab', $prefab, '--no-scene-replace')
        Invoke-HospitalAuthor ($arguments + @('--dry-run'))
        Invoke-HospitalAuthor $arguments
        $widget = if ($name -eq 'UIHospitalPatient') { $name } else { 'UIHospitalItem' }
        Invoke-HospitalAuthor @('components', 'add', '--asset', $prefab, '--path', $name, '--component', $widget)
    }
}

if ($CellsOnly) { return }
foreach ($dryRun in @($true, $false)) {
    $operation = if ($dryRun) { 'dry-run' } else { 'write' }
    $output = "$hospitalEvidence/native-$operation.json"
    $request = @{ dryRun = $dryRun; configureCells = !$BindOnly; resultPath = $output } | ConvertTo-Json
    $queue = "$hospitalProject/Library/GameCLI/HospitalSystem/setup.request"
    $temporary = "$queue.pending"
    [IO.File]::WriteAllText($temporary, $request)
    $requestedAt = [DateTime]::UtcNow
    Move-Item -LiteralPath $temporary -Destination $queue -Force
    $completed = $false
    for ($attempt = 0; $attempt -lt 150; $attempt++) {
        if ((Test-Path -LiteralPath $output) -and (Get-Item -LiteralPath $output).LastWriteTimeUtc -ge $requestedAt) {
            $result = Get-Content -LiteralPath $output -Raw | ConvertFrom-Json
            if (!$result.ok) { throw "Hospital native authoring failed: $($result.error)" }
            $completed = $true
            break
        }
        Start-Sleep -Milliseconds 200
    }
    if (!$completed) { throw "Hospital native $operation did not finish; raw request is preserved." }
}
