$ErrorActionPreference='Stop'
$project='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client'
$Cli="$project/Library/UnityCLI/UnityCLI.exe"
$asset='Assets/Data/Widgets/Skill/UISkill.prefab'
function Invoke-Cli([string[]]$Arguments) { $r=& $Cli --project $project @Arguments --format json | ConvertFrom-Json; if(!$r.ok){throw ($r|ConvertTo-Json -Depth 5 -Compress)} }
function Has($p,$t){ $r=& $Cli --project $project prefab inspect --prefab $asset --recursive --format json | ConvertFrom-Json; return @($r.data.nodes | Where-Object path -eq $p | ForEach-Object components | Where-Object { $_.type -eq $t -or $_.type.EndsWith('.'+$t) }).Count -gt 0 }
function Add($p,$t){if(Has $p $t){return};Invoke-Cli @('components','add','--asset',$asset,'--path',$p,'--component',$t)}
function Remove($p,$t){if(!(Has $p $t)){return};Invoke-Cli @('components','remove','--asset',$asset,'--path',$p,'--component',$t)}
function Set-Field($p,$t,$f,$v){Invoke-Cli @('modify','--asset',$asset,'--path',$p,'--component',$t,'--property',$f,'--value',[string]$v)}
function Metadata($p,$vm,$fields){
 Add $p 'Metadata'; Set-Field $p 'Metadata' 'className' $vm
 Set-Field $p 'Metadata' 'metadatas.Array.size' $fields.Count
 for($i=0;$i -lt $fields.Count;$i++){
  $f=$fields[$i];$prefix="metadatas.Array.data[$i]"
  Set-Field $p 'Metadata' "$prefix.name" $f[0]; Set-Field $p 'Metadata' "$prefix.type" $f[1]
  $targets=@($f[2]);$components=@($f[3])
  Set-Field $p 'Metadata' "$prefix.targets.Array.size" $targets.Count; Set-Field $p 'Metadata' "$prefix.components.Array.size" $targets.Count
  for($j=0;$j -lt $targets.Count;$j++){Set-Field $p 'Metadata' "$prefix.targets.Array.data[$j]" "@$($targets[$j])";Set-Field $p 'Metadata' "$prefix.components.Array.data[$j]" "@$($targets[$j])#$($components[$j])"}
 }
}

foreach($spec in @(@('Hero','UISkillHero','154,154'),@('Skill','UISkillEntry','737.5,160'))){
 $cell="UISkill/Panel/$($spec[0])Template";$view="UISkill/Panel/$($spec[0])Grid";$content="$view/$($spec[0])Content"
 Add $cell $spec[1];Add $cell 'Oathx.Widget.FancyGridScrollViewCell'
 Set-Field $cell 'RectTransform' 'm_Pivot' '0.5,0.5'
 Add $view 'UnityEngine.UI.Image';Set-Field $view 'Image' 'm_Color' '0,0,0,0'
 Add $view 'UnityEngine.UI.RectMask2D';Add $view 'Oathx.Widget.FancyGridScrollView'
 Set-Field $view 'Scroller' 'viewport' "@$view#RectTransform"
 Set-Field $view 'FancyGridScrollView' 'cellContainer' "@$content#RectTransform"
 Set-Field $view 'FancyGridScrollView' 'cellPrefab' "@$cell#FancyGridScrollViewCell"
 Set-Field $view 'FancyGridScrollView' 'cellSize' $spec[2]
 Set-Field $view 'FancyGridScrollView' 'startAxisCellCount' '1'
 Set-Field $view 'FancyGridScrollView' 'spacing' $(if($spec[0] -eq 'Skill'){'20'}else{'0'})
 Set-Field $view 'FancyGridScrollView' 'paddingHead' $(if($spec[0] -eq 'Skill'){'2'}else{'0'})
 Set-Field $content 'RectTransform' 'm_AnchorMin' '0,0'
 Set-Field $content 'RectTransform' 'm_AnchorMax' '1,1'
 Set-Field $content 'RectTransform' 'm_Pivot' '0.5,0.5'
 Set-Field $content 'RectTransform' 'm_SizeDelta' '0,0'
 Set-Field $content 'RectTransform' 'm_AnchoredPosition' '0,0'
}
$hero='UISkill/Panel/HeroTemplate'
Metadata $hero 'VMSkillHero' @(
 ,@('portrait','SyncImage',@("$hero/Head/Portrait"),@('Image'))
 ,@('scale','SyncScale',@($hero),@('RectTransform'))
)
Add "$hero/Head" 'UnityEngine.UI.Mask'
Set-Field "$hero/Head" 'Mask' 'm_ShowMaskGraphic' 'true'
Set-Field "$hero/Head" 'Image' 'm_Type' '0'
Set-Field "$hero/Head" 'Image' 'm_FillMethod' '4'
Set-Field "$hero/Head" 'Image' 'm_FillAmount' '1'
$skill='UISkill/Panel/SkillTemplate'
Metadata $skill 'VMSkillEntry' @(
 ,@('skillName','SyncText',@("$skill/SkillName"),@('Text'))
 ,@('description','SyncText',@("$skill/Description"),@('Text'))
 ,@('icon','SyncImage',@("$skill/Slot/Icon"),@('Image'))
 ,@('learnVisible','SyncVisible',@("$skill/LearnVisible"),@('RectTransform'))
 ,@('learnedVisible','SyncVisible',@("$skill/LearnedVisible"),@('RectTransform'))
 ,@('learnClick','SyncClick',@("$skill/LearnVisible/LearnClick"),@('Button'))
 ,@('backgroundMaterial','SyncMaterial',@("$skill/RowBack"),@('Image'))
)
Add 'UISkill' 'UISkill'
Set-Field 'UISkill' 'UISkill' 'unlearnedMaterial' 'Assets/Data/Widgets/Skill/SkillUnlearned.mat'
Metadata 'UISkill' 'VMSkill' @(
 ,@('closeClick','SyncClick',@('UISkill/Panel/CloseClick'),@('Button'))
 ,@('heros','SyncFancyGridScrollView',@('UISkill/Panel/HeroGrid'),@('FancyGridScrollView'))
 ,@('heroClick','SyncFancyGridClick',@('UISkill/Panel/HeroGrid'),@('FancyGridScrollView'))
 ,@('skills','SyncFancyGridScrollView',@('UISkill/Panel/SkillGrid'),@('FancyGridScrollView'))
 ,@('heroTemplate','SyncVisible',@('UISkill/Panel/HeroTemplate'),@('RectTransform'))
 ,@('skillTemplate','SyncVisible',@('UISkill/Panel/SkillTemplate'),@('RectTransform'))
 ,@('resultText','SyncText',@('UISkill/Panel/ResultText'),@('Text'))
)
$nodes=(Get-Content "$project/UNITY-CLI/UISkill/UISkill.payload.json" -Raw | ConvertFrom-Json).design.nodes
$lookup=@{};foreach($n in $nodes){$lookup[$n.id]=$n}
foreach($n in $nodes | Where-Object type -eq 'Text'){
 $parts=[Collections.Generic.List[string]]::new();$cur=$n
 while($cur){$parts.Insert(0,$cur.name);$cur=if($cur.parent){$lookup[$cur.parent]}else{$null}}
 Set-Field ($parts -join '/') 'Text' 'm_FontData.m_Font' 'Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf'
}
foreach($n in $nodes | Where-Object {$_.type -in @('Image','Text')}) {
 $parts=[Collections.Generic.List[string]]::new();$cur=$n
 while($cur){$parts.Insert(0,$cur.name);$cur=if($cur.parent){$lookup[$cur.parent]}else{$null}}
 $type=if($n.type -eq 'Text'){'Text'}else{'Image'}
 Set-Field ($parts -join '/') $type 'm_RaycastTarget' 'false'
}
Set-Field 'UISkill/Shade' 'Image' 'm_RaycastTarget' 'true'
Invoke-Cli @('save')

