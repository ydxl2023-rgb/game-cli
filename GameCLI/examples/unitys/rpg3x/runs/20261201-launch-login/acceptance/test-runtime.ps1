$ErrorActionPreference='Stop'
$cli='G:/gameai/ugame-ai-cli/app/client/Library/UnityCLI/UnityCLI.exe'
$project='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client'
$out=$PSScriptRoot
function Call([string]$method,[string[]]$arguments=@()) {
 $tokens=@('--project',$project,'--format','json','call','--invoke-type','Rpg3xAcceptanceProbe','--invoke-member',$method)
 foreach($argument in $arguments){$tokens+=@('--arg',$argument)}
 $raw=& $cli @tokens
 Add-Content "$out/runtime.jsonl" $raw
 $r=$raw|ConvertFrom-Json
 if(!$r.ok){throw $r.message}
 if($method -eq 'Screenshot'){return $r.data.returnSummary}
 return $r.data.returnSummary|ConvertFrom-Json
}
function State([string]$name) {
 $s=Call 'State';$s|ConvertTo-Json -Depth 30|Set-Content "$out/$name.json"
 [PSCustomObject]@{step=$name;login=$s.loginCount;selector=$s.selectorCount;selected=$s.selected;canEnter=$s.canEnter;message=$s.message}|ConvertTo-Json -Compress|Write-Output
}
& $cli --project $project --format json screenshot --output Library/acceptance-trigger.png | Out-Null
Call 'Click' @('Change')|Out-Null
State 'selector-recommended'
Call 'Click' @('text:1-10区')|Out-Null
State 'selector-first-group'
Call 'Screenshot' @('selector-first-group.png')|Out-Null
& $cli --project $project --format json screenshot --output Library/acceptance-trigger.png | Out-Null
Call 'Click' @('text:3 区 · 本地演示')|Out-Null
State 'maintenance-selected'
Call 'Click' @('Enter')|Out-Null
State 'maintenance-enter'
Call 'Click' @('Change')|Out-Null
Call 'Click' @('text:11-20区')|Out-Null
State 'selector-second-group'
Call 'Click' @('text:12 区 · 本地演示')|Out-Null
State 'last-server-selected'
Call 'Click' @('Change')|Out-Null
Call 'Click' @('Close')|Out-Null
State 'selector-closed'
Call 'Click' @('Change')|Out-Null
State 'selector-reopened'
Call 'Click' @('Close')|Out-Null
Call 'EntityIntegrity'|ConvertTo-Json -Compress|Write-Output
Call 'RefreshTwice'|Out-Null
Call 'Click' @('Enter')|Out-Null
State 'repeated-refresh-enter'
Call 'Lifecycle' @('activate')|Out-Null
State 'duplicate-activate'
Call 'Lifecycle' @('deactivate')|Out-Null
State 'deactivated'
Call 'Lifecycle' @('activate')|Out-Null
& $cli --project $project --format json screenshot --output Library/acceptance-trigger.png | Out-Null
State 'reactivated'
Call 'Click' @('Change')|Out-Null
Call 'Lifecycle' @('deactivate')|Out-Null
State 'selector-deactivated'
Call 'Lifecycle' @('activate')|Out-Null
& $cli --project $project --format json screenshot --output Library/acceptance-trigger.png | Out-Null
Call 'Click' @('Change')|Out-Null
Call 'Click' @('text:1 区 · 本地演示')|Out-Null
State 'restored-initial-selection'
