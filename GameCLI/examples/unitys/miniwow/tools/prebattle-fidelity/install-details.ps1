$ErrorActionPreference='Stop'
. "$PSScriptRoot/../hospital-ui/bridge.ps1"
Invoke-HospitalBridge @('run','stop') | Out-Null
Invoke-HospitalBridge @('asset','refresh') | Out-Null
Invoke-HospitalBridge @('compile','--wait') | Out-Null
foreach ($item in @(@('UITaskFinish','toast','Assets/Data/Widgets/Task/UITaskFinish.prefab'),@('UIHomeStory','story','Assets/Data/Widgets/Opening/Story/UIHomeStory.prefab'))) {
    $layout=@('ugui',$item[0],'--json',"$PSScriptRoot/$($item[1])-ui.json",'--manifest',"$PSScriptRoot/$($item[1])-materials.json",'--prefab',$item[2],'--no-scene-replace')
    Invoke-HospitalBridge ($layout+@('--dry-run')) | Out-Null
    Invoke-HospitalBridge $layout | Out-Null
}
Invoke-HospitalBridge @('components','add','--asset','Assets/Data/Widgets/Task/UITaskFinish.prefab','--path','UITaskFinish','--component','UITaskFinish') | Out-Null
foreach ($item in @(@('TaskFinish','toast','Assets/Data/Widgets/Task/Finish'),@('Recruit','recruit','Assets/Data/Scenes/Home/Opening/Recovered'))) {
    $clip="$($item[2])/$($item[0]).anim"; $controller="$($item[2])/$($item[0]).controller"
    $animation=@('animator','clip','import-json','--clip',$clip,'--json',"$PSScriptRoot/$($item[1])-animation.json")
    Invoke-HospitalBridge ($animation+@('--dry-run')) | Out-Null
    Invoke-HospitalBridge $animation | Out-Null
    Invoke-HospitalBridge @('animator','controller','create','--controller',$controller,'--dry-run') | Out-Null
    Invoke-HospitalBridge @('animator','controller','create','--controller',$controller) | Out-Null
    Invoke-HospitalBridge @('animator','state','add','--controller',$controller,'--state',$item[0],'--clip',$clip,'--dry-run') | Out-Null
    Invoke-HospitalBridge @('animator','state','add','--controller',$controller,'--state',$item[0],'--clip',$clip) | Out-Null
}
$started=[DateTime]::UtcNow
Set-Content "$PSScriptRoot/details.request" install
for($index=0;$index -lt 120;$index++) {
    if ((Test-Path "$PSScriptRoot/details-result.json") -and (Get-Item "$PSScriptRoot/details-result.json").LastWriteTimeUtc -ge $started) { break }
    Start-Sleep -Milliseconds 500
}
if ($index -eq 120) { throw 'Story binding timed out.' }
$result=Get-Content "$PSScriptRoot/details-result.json" -Raw | ConvertFrom-Json
if (!$result.ok) { throw $result.error }
foreach($item in @(@('UIHomeHospital','VMHomeHospital','Assets/Data/Widgets/Hospital/UIHomeHospital.prefab'),@('UITaskFinish','VMTaskFinish','Assets/Data/Widgets/Task/UITaskFinish.prefab'),@('UIHomeOpening','VMHomeOpening','Assets/Data/Widgets/Opening/UIHomeOpening.prefab'))) {
    $metadata=@('widget-metadata',$item[0],'--vm',$item[1],'--prefab',$item[2])
    Invoke-HospitalBridge ($metadata+@('--dry-run')) | Out-Null
    Invoke-HospitalBridge $metadata | Out-Null
}
