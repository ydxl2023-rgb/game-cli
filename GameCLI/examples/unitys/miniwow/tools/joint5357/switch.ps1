param([ValidateSet('main','legacy','partial','forge','shade','guided','final','normal')]$Mode)
$ErrorActionPreference='Stop'
$client=(Resolve-Path client).Path
$r="$client/Library/GameCLI/Joint5357"
$exe='D:/Program Files/Unity 2022.3.61f1/Editor/Unity.exe'
$u=Get-Process Unity
if($u.Count -ne 1 -or $u.MainWindowTitle -notmatch '^client - App - Android' -or !(Get-CimInstance Win32_Process -Filter "ProcessId=$($u.Id)").CommandLine.Contains($client)){throw 'unexpected editor'}
$s=& "$client/Library/UnityCLI/UnityCLI.exe" --project $client --format json run status|ConvertFrom-Json
if(!$s.ok -or $s.data.isPlayingOrWillChangePlaymode){throw 'not idle'}
if($Mode -ne 'normal'){
    $env:MINIWOW_SAVE_DIR=(Resolve-Path "$r/isolated-closeout-$Mode").Path
}else{Remove-Item Env:MINIWOW_SAVE_DIR -ErrorAction SilentlyContinue}
if(!$u.CloseMainWindow() -or !$u.WaitForExit(40000)){throw 'close failed'}
$log="$r/$Mode-$(Get-Date -Format HHmmss).log"
Start-Process -FilePath $exe -ArgumentList @('-projectPath',$client,'-logFile',$log) -WindowStyle Normal -PassThru|Select-Object Id



