param([string]$Label = 'alignment01')
$ErrorActionPreference = 'Stop'
$alignmentClient = [IO.Path]::GetFullPath("$PSScriptRoot/../../client")
$alignmentCli = "$alignmentClient/Library/UnityCLI/UnityCLI.exe"
$alignmentEvidence = "$alignmentClient/Library/GameCLI/ConsumableAlignment/$Label"
$alignmentRequest = "$alignmentClient/Library/GameCLI/HospitalSystem/setup.request"
New-Item -ItemType Directory -Path $alignmentEvidence -Force | Out-Null

$alignmentIdentity = Get-Content -LiteralPath "$alignmentClient/ProjectSettings/GameCLIProject.json" -Raw |
    ConvertFrom-Json
if ($alignmentIdentity.projectId -ne 'p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3' -or
    $alignmentIdentity.unityProjectId -ne '83c29c9f-21c1-4597-9691-6707ca146fa7') {
    throw 'The explicitly targeted Miniwow project identity does not match.'
}
$alignmentStatus = (& $alignmentCli --project $alignmentClient --format json run status | ConvertFrom-Json)
if (!$alignmentStatus.ok -or $alignmentStatus.data.isPlaying -or $alignmentStatus.data.isPlayingOrWillChangePlaymode) {
    throw 'Native recipe alignment requires the integrator-owned stopped Editor.'
}
$alignmentConsole = (& $alignmentCli --project $alignmentClient --format json console --type error --count 100 |
    ConvertFrom-Json)
if (!$alignmentConsole.ok -or $alignmentConsole.data.totalCount) { throw 'Resolve current Console errors first.' }

foreach ($alignmentDryRun in @($true, $false)) {
    $alignmentOperation = if ($alignmentDryRun) { 'dry' } else { 'write' }
    $alignmentOutput = "$alignmentEvidence/native-$alignmentOperation.json"
    if ((Test-Path -LiteralPath $alignmentRequest) -or (Test-Path -LiteralPath "$alignmentRequest.pending") -or
        (Test-Path -LiteralPath $alignmentOutput)) { throw 'Preserve existing requests and authoring evidence.' }
    $alignmentPayload = @{operation='recipe-alignment';dryRun=$alignmentDryRun;resultPath=$alignmentOutput} |
        ConvertTo-Json -Compress
    [IO.File]::WriteAllText("$alignmentRequest.pending", $alignmentPayload)
    Move-Item -LiteralPath "$alignmentRequest.pending" -Destination $alignmentRequest
    $alignmentDeadline = [DateTime]::UtcNow.AddSeconds(55)
    while (!(Test-Path -LiteralPath $alignmentOutput) -and [DateTime]::UtcNow -lt $alignmentDeadline) {
        Start-Sleep -Milliseconds 200
    }
    if (!(Test-Path -LiteralPath $alignmentOutput)) { throw 'Native alignment result is still pending.' }
    $alignmentResult = Get-Content -LiteralPath $alignmentOutput -Raw | ConvertFrom-Json
    if (!$alignmentResult.ok) { throw "Native alignment failed; inspect $alignmentOutput." }
    @{operation=$alignmentOperation;ok=$alignmentResult.ok;result=$alignmentOutput} | ConvertTo-Json -Compress
}
