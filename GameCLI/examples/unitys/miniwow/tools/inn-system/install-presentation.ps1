param(
    [string]$Label = 'presentation01',
    [ValidateSet('world', 'page')]
    [string[]]$Operations = @('world', 'page')
)

$ErrorActionPreference = 'Stop'
$innRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$innClient = Join-Path $innRoot 'client'
$innCli = Join-Path $innClient 'Library/UnityCLI/UnityCLI.exe'
$innEvidence = Join-Path $innClient "Library/GameCLI/InnSystem/$Label"
$innRequest = Join-Path $innClient 'Library/GameCLI/InnSystem/setup.request'
New-Item -ItemType Directory -Force $innEvidence | Out-Null
$env:UNITYCLI_REQUEST_TIMEOUT_SECONDS = '30'

function Invoke-InnBridge([string[]]$Arguments, [string]$Name) {
    $raw = & $innCli --project $innClient --format json @Arguments
    $raw | Set-Content (Join-Path $innEvidence "$Name.json") -Encoding utf8
    $response = ($raw -join "`n") | ConvertFrom-Json
    if (!$response.ok) { throw "Inspect $Name.json before continuing native authoring." }
    return $response
}

$innStatus = Invoke-InnBridge @('run', 'status') 'initial-editor-status'
if ($innStatus.data.isPlaying -or $innStatus.data.isPlayingOrWillChangePlaymode) {
    throw 'Inn authoring requires the integrator-owned stopped Editor.'
}
$innConsole = Invoke-InnBridge @('console', '--type', 'error', '--count', '80') 'console-before'
if ($innConsole.data.totalCount -gt 0) { throw 'Resolve Console errors before authoring.' }

foreach ($operation in $Operations) {
    foreach ($dryRun in @($true, $false)) {
        $suffix = if ($dryRun) { 'dry' } else { 'apply' }
        $result = Join-Path $innEvidence "$operation-$suffix.json"
        if ((Test-Path $result) -or (Test-Path $innRequest)) { throw 'Preserve previous/pending authoring evidence.' }
        $pendingRequest = "$innRequest.pending"
        if (Test-Path $pendingRequest) { throw 'Inspect the previous unpublished authoring request.' }
        @{ operation = $operation; dryRun = $dryRun; resultPath = $result } |
            ConvertTo-Json -Compress | Set-Content $pendingRequest -Encoding utf8
        Move-Item -LiteralPath $pendingRequest -Destination $innRequest
        $deadline = [DateTime]::UtcNow.AddSeconds(55)
        while (!(Test-Path $result) -and [DateTime]::UtcNow -lt $deadline) {
            Start-Sleep -Milliseconds 300
        }
        if (!(Test-Path $result)) { throw "Authoring result pending: $result. Inspect before issuing another request." }
        $response = Get-Content $result -Raw | ConvertFrom-Json
        if (!$response.ok) { throw "Authoring failed; inspect $result." }
        @{ operation = $operation; dryRun = $dryRun; ok = $response.ok } | ConvertTo-Json -Compress
    }
}
$innConsole = Invoke-InnBridge @('console', '--type', 'error', '--count', '80') 'console-after'
if ($innConsole.data.totalCount -gt 0) { throw 'Inspect Console after authoring.' }
$null = Invoke-InnBridge @('save') 'save'
Write-Output $innEvidence
