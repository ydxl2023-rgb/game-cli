param([string]$Label, [switch]$Production, [switch]$Quick)
$ErrorActionPreference = "Stop"
$u="./Library/UnityCLI/UnityCLI.exe"
function Invoke-SampleMethod([string]$method,[string]$value) {
    $params = @("call","--invoke-type","VillagePerf","--invoke-member",$method)
    if ($value) { $params += @("--arg",$value) }
    & $u @params
    if ($LASTEXITCODE) { throw $method }
}
if (!((& $u run status) -match 'isPlayingOrWillChangePlaymode: False')) { throw 'Stop Play before sampling' }
if ($Label -notmatch '^[a-zA-Z0-9_-]+$') { throw 'Invalid sample label' }
python "$PSScriptRoot/verify_prefs.py"
if ($LASTEXITCODE) { throw 'Check the Windows Editor backup before continuing' }
if (!(Test-Path Assets/Scripts/Systems/Home/VillagePerf.cs)) { throw 'Stage and compile the probe first' }
New-Item Library/MWPerf/isolated -Force -ItemType File
& $u run play
Start-Sleep 8
try {
    Invoke-SampleMethod Enter
    Start-Sleep 8
    $cases = @("trace","idle","walk","long")
    if ($Quick) { $cases = @() }
    foreach ($case in $cases) {
        Invoke-SampleMethod Start "$Label-$case"
        Start-Sleep (@{trace=4;idle=18;walk=24;long=90}[$case])
        Invoke-SampleMethod Stop
    }
    if ($Production) {
        Invoke-SampleMethod Production $Label
        Start-Sleep 1
        Invoke-SampleMethod SaveLedger "$Label-work"
        Invoke-SampleMethod Start "$Label-production"
        Start-Sleep 20
        Invoke-SampleMethod Stop
        Invoke-SampleMethod SaveLedger "$Label-done"
        & $u run pause
        Start-Sleep 1
        & $u run resume
        Start-Sleep 1
        & $u run stop
        Start-Sleep 5
        & $u run play
        Start-Sleep 8
        Invoke-SampleMethod Resume
        Start-Sleep 5
        Invoke-SampleMethod SaveLedger "$Label-reload"
    }
} finally {
    # Services can persist attachment cleanup during shutdown. Clean the isolated keys at Login.
    & $u run stop
    Start-Sleep 5
    if (!((& $u run status) -match 'isPlayingOrWillChangePlaymode: False')) { throw 'Waiting for stopped editor' }
    & $u run play
    try {
        Start-Sleep 9
        Invoke-SampleMethod Clean
    } finally {
        & $u run stop
        Start-Sleep 5
    }
    python "$PSScriptRoot/verify_prefs.py"
    if ($LASTEXITCODE) { throw 'Verify the three protected keys and isolated namespace' }
}
