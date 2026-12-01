$ErrorActionPreference = 'Stop'
$project = 'G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client'
$cli = "$project/Library/GameCLI/CLI/unity-cli.exe"
function Invoke-Excel([string[]]$tokens) {
    $raw = & $cli excel @tokens --project $project --json
    $result = $raw | ConvertFrom-Json
    Add-Content "$PSScriptRoot/config-cli.jsonl" $raw
    if ($LASTEXITCODE -ne 0 -or $result.ok -eq $false) { throw $raw }
}
function Add-Row([string]$file, [int]$header, [hashtable]$values) {
    $json = ConvertTo-Json -Compress -InputObject $values
    Invoke-Excel @('insert','--file',$file,'--header-row',"$header",'--values-json',$json,'--dry-run')
    Invoke-Excel @('insert','--file',$file,'--header-row',"$header",'--values-json',$json)
}
function New-Table([string]$name, [string]$sheet, [string[]]$headers, [hashtable]$types) {
    $file = "../config/$name.xlsx"
    $json = ConvertTo-Json -Compress -InputObject $headers
    Invoke-Excel @('create','--file',$file,'--sheet',$sheet,'--headers-json',$json,'--dry-run')
    Invoke-Excel @('create','--file',$file,'--sheet',$sheet,'--headers-json',$json)
    $names = @{}
    foreach ($header in $headers) { $names[$header] = $header }
    Add-Row $file 1 $names
    Add-Row $file 1 $types
}
New-Table 'propLoginServer' 'LoginServer' @('ID','NumID','Name','State','Recommended') @{
    ID='int'; NumID='int'; Name='string'; State='int'; Recommended='int'
}
for ($i=1; $i -le 12; $i++) {
    $state = if ($i -eq 3) { 2 } elseif ($i -eq 2) { 1 } else { 0 }
    $recommended = if ($i -le 2) { 1 } else { 0 }
    Add-Row '../config/propLoginServer.xlsx' 2 @{
        ID="LOGIN_SERVER_$i"; NumID="$i"; Name="$i 区 · 本地演示"; State="$state"; Recommended="$recommended"
    }
}
New-Table 'propFunctionSystem' 'FunctionSystem' @('ID','NumID','ClassType','InstallOnStartup') @{
    ID='int'; NumID='int'; ClassType='string'; InstallOnStartup='int'
}
Add-Row '../config/propFunctionSystem.xlsx' 2 @{
    ID='SYSTEM_LOGIN'; NumID='1'; ClassType='LoginSystem'; InstallOnStartup='1'
}
Invoke-Excel @('schema','--file','../config/propCommonText.xlsx','--header-row','2')
Invoke-Excel @('query','--file','../config/propCommonText.xlsx','--header-row','2','--count','50')
Add-Row '../config/propCommonText.xlsx' 2 @{ID='LOGIN_AUTH_PENDING';NumID='1008';Context='登录服务尚未接入，当前为界面演示'}
Add-Row '../config/propCommonText.xlsx' 2 @{ID='LOGIN_FEATURE_PENDING';NumID='1009';Context='此功能尚未接入'}
Add-Row '../config/propCommonText.xlsx' 2 @{ID='LOGIN_PREVIEW';NumID='1010';Context='本地演示 · 未连接登录服务'}
Add-Row '../config/propCommonText.xlsx' 2 @{ID='LOGIN_NOTICE_PENDING';NumID='1011';Context='公告服务尚未接入'}
