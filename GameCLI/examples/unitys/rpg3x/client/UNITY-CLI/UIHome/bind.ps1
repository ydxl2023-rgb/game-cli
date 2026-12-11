$ErrorActionPreference='Stop'
$uiProject='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client'
$uiCli=Join-Path $uiProject 'Library/UnityCLI/UnityCLI.exe'
$prefab='Assets/Data/Widgets/Home/UIHome.prefab'
$evidence=[Collections.Generic.List[object]]::new()
function Bridge([string[]]$Arguments) {
 $raw=& $uiCli --project $uiProject --format json @Arguments
 $result=($raw -join "`n") | ConvertFrom-Json
 if (!$result.ok) { throw ($raw -join "`n") }
 $evidence.Add(@{args=$Arguments;result=$result})
}
Bridge @('widget-metadata','UIHome','--vm','VMHome','--prefab',$prefab)
Bridge @('components','add','--asset',$prefab,'--path','UIHome/SafeArea','--component','Oathx.UnityCLI.UnityCliSafeArea')
$nodes=(Get-Content (Join-Path $uiProject 'UNITY-CLI/UIHome/UIHome.payload.json') -Raw | ConvertFrom-Json).design.nodes
$lookup=@{};foreach($node in $nodes){$lookup[$node.id]=$node}
function NodePath($node) {
 $parts=[Collections.Generic.List[string]]::new()
 while($null -ne $node){$parts.Insert(0,$node.name);$node=if($node.parent){$lookup[$node.parent]}else{$null}}
 return $parts -join '/'
}
foreach($node in $nodes | Where-Object type -eq 'Text') {
 $font=if($node.id -match 'Entry40\dLabel'){'hanyijingkai'}else{'fangzhenglanting'}
 Bridge @('modify','--asset',$prefab,'--path',(NodePath $node),'--component','Text','--property','m_FontData.m_Font','--value',"Assets/Data/Widgets/Common/Fonts/$font.ttf")
}
foreach($node in $nodes | Where-Object {$_.id -match 'Locked$'}) {
 Bridge @('modify','--asset',$prefab,'--path',(NodePath $node),'--component','Image','--property','m_Color','--value','0.086,0.075,0.051,0.35')
}
Bridge @('modify','--asset',$prefab,'--path','UIHome/SafeArea/SkillFeedback','--component','Text','--property','m_RaycastTarget','--value','false')
Bridge @('save')
$evidence | ConvertTo-Json -Depth 35 | Set-Content (Join-Path $uiProject '../runs/20261207-home-ui/binding.json')
Write-Output "Bound $($evidence.Count) operations"
