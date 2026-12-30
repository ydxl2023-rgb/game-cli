param([ValidateSet('gate','gear','retry','map','shop','poor','terminal','normal')][string]$Mode)
$ErrorActionPreference='Stop'
$c=(Resolve-Path client).Path
$r="$c/Library/GameCLI/Side81"
$cli="$c/Library/UnityCLI/UnityCLI.exe"
function Read-EditorRunState {
    $s=& $cli --project $c --format json run status | ConvertFrom-Json
    if(!$s.ok){throw 'Editor unavailable'}
    return $s.data
}
if((Read-EditorRunState).isPlaying){
    $stop="$r/stop-$(Get-Date -Format HHmmssfff).json"
    & $cli --project $c --format json run stop | Set-Content $stop
    Start-Sleep 4
}
if((Read-EditorRunState).isPlayingOrWillChangePlaymode){throw 'Stop failed'}
& "$PSScriptRoot/switch.ps1" $Mode
if($Mode -ne 'normal'){ & "$PSScriptRoot/login.ps1" $Mode }
