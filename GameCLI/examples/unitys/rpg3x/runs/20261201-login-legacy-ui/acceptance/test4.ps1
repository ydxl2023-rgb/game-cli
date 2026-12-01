$cli='G:/gameai/ugame-ai-cli/app/client/Library/UnityCLI/UnityCLI.exe'
$p='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client'
function Call($m,$a=''){$t=@('--project',$p,'--format','json','call','--invoke-type','LegacyAcceptanceProbe','--invoke-member',$m);if($a){$t+=@('--arg',$a)};$raw=&$cli @t;Add-Content "$PSScriptRoot/runtime.jsonl" $raw;$r=$raw|ConvertFrom-Json;if(!$r.ok){throw $r.message};return $r.data.returnSummary}
function State($name){$r=Call State;$r|Set-Content "$PSScriptRoot/$name.json";return $r}

State 'v3-selected12'
Call Click Enter
State 'v3-enter12'
Call Click ServerDropdown
Call Click Blocker
State 'v3-blocker-close'
Call Life on
State 'v3-repeat-active'
Call Click ServerDropdown
Call Life off
State 'v3-off'
Call Life on
State 'v3-reopen'
Call Life cycle
State 'v3-cycle'
Call Life on
State 'v3-final'

