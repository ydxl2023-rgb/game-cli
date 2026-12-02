$cli='G:/gameai/ugame-ai-cli/app/client/Library/UnityCLI/UnityCLI.exe'
$p='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client'
function Call($m,$a=''){$t=@('--project',$p,'--format','json','call','--invoke-type','LegacyAcceptanceProbe','--invoke-member',$m);if($a){$t+=@('--arg',$a)};$raw=&$cli @t;Add-Content "$PSScriptRoot/runtime.jsonl" $raw;$r=$raw|ConvertFrom-Json;if(!$r.ok){throw $r.message};return $r.data.returnSummary}
function State($name){$r=Call State;$r|Set-Content "$PSScriptRoot/$name.json";return $r}

Call Click 'Item 2: 3 区 · 本地演示'
State 'maintenance'
Call Click Enter
State 'maintenance-enter'
Call Click ServerDropdown
Call Scroll '-100'
State 'scrolled'

