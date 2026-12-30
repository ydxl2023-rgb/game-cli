param([ValidateSet('main','legacy','partial','forge','shade','guided','final','normal')][string]$Mode)
$ErrorActionPreference='Stop'
$client=(Resolve-Path client).Path
$r="$client/Library/GameCLI/Joint5357"
$cli="$client/Library/UnityCLI/UnityCLI.exe"
$s=& $cli --project $client --format json run status|ConvertFrom-Json
if(!$s.ok){throw 'status failed'}
if($s.data.isPlaying){
  $log="$r/stop-$(Get-Date -Format HHmmssfff).json"
  & $cli --project $client --format json run stop | Set-Content $log
  Start-Sleep 3
}
& "$PSScriptRoot/switch.ps1" $Mode
if($Mode -ne 'normal'){& "$PSScriptRoot/login.ps1" $Mode}

