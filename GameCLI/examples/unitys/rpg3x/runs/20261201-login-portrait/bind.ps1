$ErrorActionPreference='Stop'
$cli='G:/gameai/ugame-ai-cli/app/client/Library/UnityCLI/UnityCLI.exe'
$project='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client'
$asset='Assets/Data/Widgets/Login/Login.prefab'
function Invoke-Unity([string[]]$tokens){$out=& $cli --project $project --format json @tokens;Add-Content "$PSScriptRoot/binding.jsonl" $out;$r=$out|ConvertFrom-Json;if(!$r.ok){throw $r.message}}
function Mod($path,$component,$property,$value){Invoke-Unity @('modify','--asset',$asset,'--path',$path,'--component',$component,'--property',$property,'--value',[string]$value)}
function Add($path,$component){Invoke-Unity @('components','add','--asset',$asset,'--path',$path,'--component',$component)}
$d='Login/ServerDropdown';$t="$d/Template";$v="$t/Viewport";$c="$v/Content";$i="$c/Item"
Add $d 'Dropdown'
Mod $d 'Dropdown' 'm_TargetGraphic' "@$d#Image"
Mod $d 'Dropdown' 'm_Template' "@$t#RectTransform"
Mod $d 'Dropdown' 'm_CaptionText' "@$d/Label#Text"
Mod $d 'Dropdown' 'm_ItemText' "@$i/ItemLabel#Text"
Add $t 'ScrollRect'
Mod $t 'ScrollRect' 'm_Content' "@$c#RectTransform"
Mod $t 'ScrollRect' 'm_Viewport' "@$v#RectTransform"
Mod $t 'ScrollRect' 'm_Horizontal' false
Mod $t 'ScrollRect' 'm_Vertical' true
Mod $t 'ScrollRect' 'm_MovementType' 2
Mod $t 'ScrollRect' 'm_ScrollSensitivity' 30
Add $v 'RectMask2D'
Add $i 'Toggle'
Mod $i 'Toggle' 'm_TargetGraphic' "@$i/ItemBackground#Image"
Mod $i 'Toggle' 'm_IsOn' false
Mod $c 'RectTransform' 'm_AnchorMin' '0,1'
Mod $c 'RectTransform' 'm_AnchorMax' '1,1'
Mod $c 'RectTransform' 'm_Pivot' '0.5,1'
Mod $c 'RectTransform' 'm_SizeDelta' '0,50'
Mod $c 'RectTransform' 'm_AnchoredPosition' '0,0'
Mod $i 'RectTransform' 'm_AnchorMin' '0,0.5'
Mod $i 'RectTransform' 'm_AnchorMax' '1,0.5'
Mod $i 'RectTransform' 'm_SizeDelta' '0,50'
Mod $i 'RectTransform' 'm_AnchoredPosition' '0,0'
Mod 'Login/Background' 'RawImage' 'm_RaycastTarget' false
Mod 'Login/Logo' 'Image' 'm_RaycastTarget' false
Add 'Login' 'Metadata'
Mod 'Login' 'Metadata' 'className' 'VMLogin'
Mod 'Login' 'Metadata' 'classGuid' '68a650d213c8d7c42ae59d51dc4f7fcb'
Mod 'Login' 'Metadata' 'metadatas.Array.size' 3
$fields=@(@('enterClick','SyncClick','Login/Enter','Button'),@('canEnter','SyncInteractable','Login/Enter','Button'),@('message','SyncText','Login/Message','Text'))
for($x=0;$x -lt $fields.Count;$x++){$f=$fields[$x];$p="metadatas.Array.data[$x]";Mod 'Login' 'Metadata' "$p.name" $f[0];Mod 'Login' 'Metadata' "$p.type" $f[1];Mod 'Login' 'Metadata' "$p.targets.Array.size" 1;Mod 'Login' 'Metadata' "$p.components.Array.size" 1;Mod 'Login' 'Metadata' "$p.targets.Array.data[0]" ('@'+$f[2]);Mod 'Login' 'Metadata' "$p.components.Array.data[0]" ('@'+$f[2]+'#'+$f[3])}
Add 'Login' 'UILogin'
Mod 'Login' 'UILogin' 'serverDropdown' "@$d#Dropdown"
Invoke-Unity @('console','--type','error','--count','20')
Write-Output 'Login and dropdown bindings complete.'




Mod 'Login/ServerDropdown' 'Image' 'm_RaycastTarget' true
Mod 'Login/ServerDropdown/Template/Viewport/Content/Item/ItemBackground' 'Image' 'm_RaycastTarget' true
Mod 'Login/ServerDropdown/Template' 'RectTransform' 'm_AnchorMin' '0,1'
Mod 'Login/ServerDropdown/Template' 'RectTransform' 'm_AnchorMax' '1,1'
Mod 'Login/ServerDropdown/Template' 'RectTransform' 'm_Pivot' '0.5,0'
Mod 'Login/ServerDropdown/Template' 'RectTransform' 'm_AnchoredPosition' '0,8'
Mod 'Login/ServerDropdown/Template' 'RectTransform' 'm_SizeDelta' '0,300'
