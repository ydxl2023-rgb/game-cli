$ErrorActionPreference = 'Stop'
$project = 'G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client'
$cli = "$project/Library/GameCLI/CLI/unity-cli.exe"
function Invoke-Excel([string[]]$tokens) {
    $raw = & $cli excel @tokens --project $project --json
    Add-Content "$PSScriptRoot/config-cli.jsonl" $raw
    $result = $raw | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0 -or !$result.ok) { throw $raw }
}
function Add-Row([string]$file, [hashtable]$values) {
    $json = ConvertTo-Json -Compress -InputObject $values
    $header = if ($file -like '*CommonText*') { '2' } else { '1' }
    Invoke-Excel @('insert','--file',$file,'--header-row',$header,'--values-json',$json,'--dry-run')
    Invoke-Excel @('insert','--file',$file,'--header-row',$header,'--values-json',$json)
}
Add-Row '../config/propFunctionSystem.xlsx' @{ID='SYSTEM_MASTER';NumID='2';ClassType='MasterSystem';InstallOnStartup='1'}
Add-Row '../config/propFunctionSystem.xlsx' @{ID='SYSTEM_HOME';NumID='3';ClassType='HomeSystem';InstallOnStartup='0'}
Invoke-Excel @('create','--file','../config/propScene.xlsx','--sheet','Scene','--headers-json','["ID","NumID","Path"]','--dry-run')
Invoke-Excel @('create','--file','../config/propScene.xlsx','--sheet','Scene','--headers-json','["ID","NumID","Path"]')
Add-Row '../config/propScene.xlsx' @{ID='ID';NumID='NumID';Path='Path'}
Add-Row '../config/propScene.xlsx' @{ID='int';NumID='int';Path='string'}
Add-Row '../config/propScene.xlsx' @{ID='SCENE_HOME';NumID='1';Path='Assets/Scenes/Home.unity'}
Add-Row '../config/propCommonText.xlsx' @{ID='LOGIN_HOME_LOADING';NumID='1012';Context='正在进入主城…'}
Add-Row '../config/propCommonText.xlsx' @{ID='LOGIN_HOME_FAILED';NumID='1013';Context='主城加载失败，请重试'}
& "$project/../config/bin/Release/net8.0/e2cs.exe" -i '../../../' -o '../../../data' -f Config -l propLanguage.xlsx
if ($LASTEXITCODE -ne 0) { throw 'Configuration export failed.' }
Copy-Item "$project/../config/data/csharp/*" "$project/Assets/Scripts/Config" -Recurse -Force
Copy-Item "$project/../config/data/json/*" "$project/Assets/Data/Jsons/Excels" -Recurse -Force
