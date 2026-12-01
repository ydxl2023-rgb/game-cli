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
    Add-Row '../config/propLoginServer.xlsx' 1 @{
        ID="LOGIN_SERVER_$i"; NumID="$i"; Name="$i 区 · 本地演示"; State="$state"; Recommended="$recommended"
    }
}
New-Table 'propFunctionSystem' 'FunctionSystem' @('ID','NumID','ClassType','InstallOnStartup') @{
    ID='int'; NumID='int'; ClassType='string'; InstallOnStartup='int'
}
Add-Row '../config/propFunctionSystem.xlsx' 1 @{
    ID='SYSTEM_LOGIN'; NumID='1'; ClassType='LoginSystem'; InstallOnStartup='1'
}
